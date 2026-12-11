// Slice 518 item 11: apply the D1 schema files before the Worker deploys, so a deploy never runs ahead of its tables.
// NOT YET WIRED: it is not in `build.command` of either wrangler config (Slice 518 item 11 stays open). Once wired, wrangler runs it before
// every deploy (Workers Builds included) and a failure here fails the build, so the deploy does not happen. It applies every
// worker/schema/*.sql, sorted. The files are idempotent (`CREATE ... IF NOT EXISTS`); `ALTER` statements (a column added to an
// existing table) are NOT covered and still need to be run by hand first (docs/DEPLOYING.md).
//
// Off by default: it needs a Workers Builds token with D1 edit permission, which is the owner's setting. It runs only on the production
// branch of Workers Builds when the build variable D1_SCHEMA_GATE=1 is set, or when called with --force from the desk. Otherwise it says it was skipped.
import { spawnSync } from "node:child_process";
import { readdirSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

export const DATABASE = "dino-stats";
export const SCHEMA_DIR = join(dirname(fileURLToPath(import.meta.url)), "schema");

/** Every worker/schema/*.sql, sorted, as absolute paths from this script's own folder (never the cwd), so a new file is not skipped. */
export function schemaFiles(dir = SCHEMA_DIR) {
  return readdirSync(dir).filter((name) => name.endsWith(".sql")).sort().map((name) => join(dir, name));
}
export const PRODUCTION_BRANCH = "main";

/** Decides whether the schema is applied: { run, reason }. Pure, so a test can read every branch. */
export function planSchemaRun(env, argv) {
  if (argv.includes("--force")) return { run: true, reason: "--force" };
  if (env.D1_SCHEMA_GATE !== "1") return { run: false, reason: "D1_SCHEMA_GATE is not 1: schema NOT applied, the deploy is not gated" };
  if (env.WORKERS_CI_BRANCH !== PRODUCTION_BRANCH) return { run: false, reason: `not a ${PRODUCTION_BRANCH} Workers Builds run: schema not applied` };
  return { run: true, reason: "Workers Builds on main with D1_SCHEMA_GATE=1" };
}

/** The wrangler arguments that apply one schema file to the remote database. */
export function executeArgs(file) {
  return ["wrangler", "d1", "execute", DATABASE, "--remote", "--file", file];
}

function main() {
  const plan = planSchemaRun(process.env, process.argv.slice(2));
  console.log(`[d1-schema] ${plan.run ? "applying" : "skipped"}: ${plan.reason}`);
  if (!plan.run) return 0;
  for (const file of schemaFiles()) {
    const result = spawnSync("npx", executeArgs(file), { stdio: "inherit", shell: process.platform === "win32" });
    if (result.error || result.status !== 0) {
      const why = result.error ? `could not start npx: ${result.error.message}` : `exit ${result.status}`;
      console.error(`[d1-schema] FAILED on ${file} (${why}): the deploy is blocked until the schema applies.`);
      return 1;
    }
    console.log(`[d1-schema] applied ${file}`);
  }
  return 0;
}

if (process.argv[1]?.endsWith("apply-d1-schema.mjs")) process.exit(main());
