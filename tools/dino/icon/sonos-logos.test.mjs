// Slice 716: the Sonos brand files keep the names, sizes and form Sonos asks for (https://docs.sonos.com/docs/add-logos). No packages needed.
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { test } from "node:test";
import { fileURLToPath } from "node:url";

const FOLDER = join(dirname(fileURLToPath(import.meta.url)), "..", "..", "..", "docs", "design", "dino-reader", "sonos");
const text = (name) => readFileSync(join(FOLDER, name), "utf8");

const PNGS = [...[20, 40, 80, 112, 200, 400].map((size) => [`service-logo-${size}.png`, size, size]), ["support-banner.png", 800, 200]];
const SVGS = [["service-logo-40.svg", 40, 40], ["service-logo-400.svg", 400, 400], ["badge-40.svg", 40, 40], ["full-logo.svg", 180, 20], ["support-banner.svg", 800, 200]];
const ALLOWED_ELEMENTS = new Set(["svg", "g", "rect", "path"]);
const MAX_SVG_BYTES = 150 * 1024;
const PNG_RGB = 2; // colour type 2: red, green and blue, no transparency
const FLAT_GROUND = /^<svg [^>]*><rect width="\d+" height="\d+" fill="(#[0-9A-Fa-f]{6})"\/>/;
const SONOS_GREYS = ["#D8D8D8", "#262626"]; // Sonos draws the logo on these two, so the ground must differ

for (const [name, width, height] of PNGS) {
  test(`${name} is ${width} x ${height} and not transparent`, () => {
    const png = readFileSync(join(FOLDER, name));
    assert.equal(png.toString("latin1", 1, 4), "PNG");
    assert.deepEqual([png.readUInt32BE(16), png.readUInt32BE(20), png[25]], [width, height, PNG_RGB]);
  });
}

for (const [name, width, height] of SVGS) {
  test(`${name} is SVG Basic 1.1 of ${width} x ${height}, plain shapes only, under 150 KB`, () => {
    const svg = text(name);
    const root = /<svg [^>]*>/.exec(svg)[0];
    assert.match(root, /version="1\.1"/);
    assert.match(root, /baseProfile="basic"/);
    assert.match(root, new RegExp(`width="${width}" height="${height}"`));
    const elements = new Set([...svg.matchAll(/<([a-zA-Z][\w:-]*)/g)].map((m) => m[1]));
    assert.deepEqual([...elements].filter((e) => !ALLOWED_ELEMENTS.has(e)), []);
    assert.doesNotMatch(svg, /display=|visibility=|opacity=|style=|href=/);
    assert.ok(Buffer.byteLength(svg) < MAX_SVG_BYTES, `${Buffer.byteLength(svg)} bytes`);
  });
}

for (const name of ["service-logo-40.svg", "service-logo-400.svg"]) {
  test(`${name} stands on one flat colour that is not one of Sonos's greys`, () => {
    const ground = FLAT_GROUND.exec(text(name));
    assert.ok(ground, "the first shape is not a full flat square");
    assert.ok(!SONOS_GREYS.includes(ground[1].toUpperCase()));
  });
}

for (const name of ["badge-40.svg", "full-logo.svg"]) {
  test(`${name} is solid white on transparent`, () => {
    const svg = text(name);
    const fills = new Set([...svg.matchAll(/fill="([^"]+)"/g)].map((m) => m[1].toUpperCase()));
    assert.deepEqual([...fills], ["#FFFFFF"]);
    assert.doesNotMatch(svg, /<rect|stroke=/);
  });
}
