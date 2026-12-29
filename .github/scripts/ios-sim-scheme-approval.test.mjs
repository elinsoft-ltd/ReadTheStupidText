import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

// Slice 760 items 1 and 3: every simulator run, also a replacement one, gets the URL-scheme approval; the cold start has bounded simctl calls.
const here = dirname(fileURLToPath(import.meta.url));
const read = (name) => readFileSync(join(here, name), 'utf8').replace(/\r\n/g, '\n');
const workflow = read('../workflows/dinoreader-ios-sim.yml');

test('the plain boot step writes the scheme approval, without Reduce Motion', () => {
    assert.match(workflow, /STORE_PREFS_SCHEME_ONLY=1 SIM_BEFORE_BOOT_SCRIPT=/);
});

test('the prefs script stops after the scheme approval when asked', () => {
    const prefs = read('ios-sim-store-prefs.sh');
    assert.ok(prefs.indexOf('STORE_PREFS_SCHEME_ONLY') < prefs.indexOf('ReduceMotionEnabled integer 1'));
});

test('a replacement simulator is booted with the scheme approval unless the caller chose a boot script', () => {
    const replace = read('ios-sim-replace.sh');
    assert.match(replace, /use_scheme_approval "\$app"\n/);
    assert.match(replace, /\[ -z "\$\{SIM_BEFORE_BOOT_SCRIPT:-\}" \] \|\| return 0/);
});

test('the cold start bounds the launch and the launchctl call', () => {
    const step = workflow.split('name: Cold-start the app without Maestro')[1].split('- name:')[0];
    assert.match(step, /retry\.mjs --label "cold-start launch"/);
    assert.match(step, /retry\.mjs --label "cold-start launchctl list"/);
});
