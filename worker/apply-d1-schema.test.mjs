import assert from "node:assert/strict";
import { existsSync, mkdtempSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { isAbsolute, join } from "node:path";
import test from "node:test";
import { executeArgs, planSchemaRun, schemaFiles } from "./apply-d1-schema.mjs";

test("off unless the owner sets D1_SCHEMA_GATE=1", () => {
  const plan = planSchemaRun({ WORKERS_CI_BRANCH: "main" }, []);
  assert.equal(plan.run, false);
  assert.match(plan.reason, /NOT applied/);
});

test("on for the main branch of Workers Builds with the gate set", () => {
  assert.equal(planSchemaRun({ D1_SCHEMA_GATE: "1", WORKERS_CI_BRANCH: "main" }, []).run, true);
});

test("a preview branch or a local build never writes to the remote database", () => {
  assert.equal(planSchemaRun({ D1_SCHEMA_GATE: "1", WORKERS_CI_BRANCH: "feat/x" }, []).run, false);
  assert.equal(planSchemaRun({ D1_SCHEMA_GATE: "1" }, []).run, false);
});

test("--force applies from the desk", () => {
  assert.equal(planSchemaRun({}, ["--force"]).run, true);
});

test("runs wrangler d1 execute against the remote database, one file each", () => {
  assert.deepEqual(executeArgs("worker/schema/stats.sql"), ["wrangler", "d1", "execute", "dino-stats", "--remote", "--file", "worker/schema/stats.sql"]);
});

test("applies every .sql file in worker/schema, sorted, by absolute path, whatever the cwd", () => {
  const dir = mkdtempSync(join(tmpdir(), "d1-schema-"));
  for (const name of ["b.sql", "a.sql", "notes.txt", "c.sql"]) writeFileSync(join(dir, name), "");
  assert.deepEqual(schemaFiles(dir), ["a.sql", "b.sql", "c.sql"].map((n) => join(dir, n)));
  const real = schemaFiles();
  assert.ok(real.length >= 2 && real.every((f) => isAbsolute(f) && existsSync(f)));
  assert.ok(real.some((f) => f.endsWith("stats.sql")) && real.some((f) => f.endsWith("sonos-homes.sql")));
});
