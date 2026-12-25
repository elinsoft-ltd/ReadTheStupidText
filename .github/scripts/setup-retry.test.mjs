// Slice 733 C1: every setup action in a Mac job is tried 3 times, inline, then falls back or marks an outside cause.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const SETUP = /^\s+uses:\s*(actions\/(?:checkout|setup-dotnet|setup-java|setup-node)@\S+)/;
const JOBS = [
    ['dinoreader-ios.yml', 'build'],
    ['dinoreader-ios-sim.yml', 'simulator'],
    ['store-screenshots.yml', 'shots'],
];

export function macJobSteps(text, job) {
    const lines = text.split('\n');
    const start = lines.findIndex((l) => l.startsWith(`  ${job}:`));
    assert.ok(start >= 0, `job ${job} exists`);
    let end = lines.findIndex((l, i) => i > start && /^  [\w-]+:/.test(l));
    if (end < 0) end = lines.length;
    const steps = [];
    for (const l of lines.slice(start, end)) {
        if (/^      - /.test(l)) steps.push([]);
        if (steps.length) steps.at(-1).push(l);
    }
    return steps.map((s) => s.join('\n'));
}

const field = (step, name) => step.match(new RegExp(`^\\s+(?:- )?${name}:\\s*(.*)$`, 'm'))?.[1];
const withBlock = (step) => step.match(/^\s+with:\n((?:\s{10}.*\n?)*)/m)?.[1] ?? '';

export function problems(text, job) {
    const steps = macJobSteps(text, job);
    const out = [];
    const setupIdx = steps.map((s, i) => (SETUP.test(s.split('\n').find((l) => SETUP.test(l)) ?? '') ? i : -1)).filter((i) => i >= 0);
    if (setupIdx.length % 3 !== 0 || setupIdx.length === 0) out.push(`${job}: ${setupIdx.length} setup steps, not groups of 3`);
    for (let g = 0; g + 2 < setupIdx.length; g += 3) {
        const tries = setupIdx.slice(g, g + 3).map((i) => steps[i]);
        const uses = tries.map((s) => s.match(SETUP) ?? s.split('\n').map((l) => l.match(SETUP)).find(Boolean));
        const name = uses[0]?.[1];
        if (new Set(uses.map((u) => u?.[1])).size !== 1) out.push(`${job}: group ${g / 3} differs in uses`);
        if (new Set(tries.map(withBlock)).size !== 1) out.push(`${job}: ${name} tries differ in with`);
        tries.forEach((s, n) => {
            if (!field(s, 'timeout-minutes')) out.push(`${job}: ${name} try ${n + 1} has no timeout-minutes`);
            if (field(s, 'continue-on-error') !== 'true') out.push(`${job}: ${name} try ${n + 1} has no continue-on-error: true`);
        });
        const ids = tries.map((s) => field(s, 'id'));
        for (const n of [1, 2]) {
            const re = new RegExp(`steps\\.${ids[n - 1]}\\.outcome\\s*==\\s*'failure'`);
            if (!ids[n - 1] || !re.test(field(tries[n], 'if') ?? '')) out.push(`${job}: ${name} try ${n + 1} not conditioned on try ${n}`);
        }
        const last = steps[setupIdx[g + 2] + 1 + steps.slice(setupIdx[g + 2] + 1).findIndex((s) => /OUTSIDE_CAUSE=1/.test(s))];
        const re3 = new RegExp(`steps\\.${ids[2]}\\.outcome\\s*==\\s*'failure'`);
        if (!last || !re3.test(field(last, 'if') ?? '') || !/OUTSIDE_CAUSE=1/.test(last)) out.push(`${job}: ${name} has no OUTSIDE_CAUSE=1 step on try 3 failing`);
    }
    return out;
}

for (const [file, job] of JOBS) {
    test(`${file} ${job}: setup actions have 3 inline tries`, () => {
        const text = readFileSync(fileURLToPath(new URL(`../workflows/${file}`, import.meta.url)), 'utf8');
        assert.deepEqual(problems(text, job), []);
    });
}

test('a single-try setup step is reported', () => {
    const old = '  build:\n    steps:\n      - name: Checkout\n        uses: actions/checkout@v7\n';
    assert.ok(problems(old, 'build').length > 0);
});
