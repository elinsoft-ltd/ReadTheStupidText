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
        out.push(...conditionProblems(job, name, steps, setupIdx[g], setupIdx[g + 2], tries[0]));
        const last = steps[setupIdx[g + 2] + 1 + steps.slice(setupIdx[g + 2] + 1).findIndex((s) => /OUTSIDE_CAUSE=1/.test(s))];
        const re3 = new RegExp(`steps\\.${ids[2]}\\.outcome\\s*==\\s*'failure'`);
        if (!last || !re3.test(field(last, 'if') ?? '') || !/OUTSIDE_CAUSE=1/.test(last)) out.push(`${job}: ${name} has no OUTSIDE_CAUSE=1 step on try 3 failing`);
    }
    return out;
}

const ifOf = (step) => (field(step, 'if') ?? '').replace(/^\$\{\{\s*|\s*\}\}$/g, '');

/** Slice 750 part O (733c #1): try 1's own condition (say `env.DUO == 'yes'`) stays on every later try, wait and fallback step of its group; the fallback step has its own body. */
export function conditionProblems(job, name, steps, first, third, try1) {
    const out = [];
    const original = ifOf(try1);
    const group = steps.slice(first + 1, third + 2);
    if (original) {
        group.forEach((step, n) => {
            if (!ifOf(step).includes(original)) out.push(`${job}: ${name} step ${first + 1 + n + 1} of the group lost the original if (${original})`);
        });
    }
    const fallback = steps[third + 1] ?? '';
    const version = try1.match(/^\s+(?:node|java)-version:\s*'?(\d+)'?/m)?.[1];
    if (/setup-java/.test(name) && !(/JAVA_HOME_21_arm64/.test(fallback) && /JAVA_HOME=/.test(fallback) && /GITHUB_PATH/.test(fallback))) out.push(`${job}: setup-java fallback does not use the image's JAVA_HOME_21_arm64`);
    if (/setup-node/.test(name) && !(version && fallback.includes('process.versions.node') && fallback.includes(`"${version}"`))) out.push(`${job}: setup-node fallback does not match the Node major ${version}`);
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

test('a later try, wait or fallback that drops the original if is reported, and so is a fallback with no image Java or Node check', () => {
    const t1 = "      - name: Set up Node\n        id: nd1\n        if: ${{ env.DUO == 'yes' }}\n        uses: actions/setup-node@v7\n        with:\n          node-version: 26";
    const wait = "      - name: Wait\n        if: ${{ env.DUO == 'yes' && steps.nd1.outcome == 'failure' }}";
    const t2 = "      - name: t2\n        if: ${{ steps.nd1.outcome == 'failure' }}";
    const fb = "      - name: fb\n        if: ${{ env.DUO == 'yes' && steps.nd3.outcome == 'failure' }}\n        run: |\n          echo none";
    const out = conditionProblems('simulator', 'actions/setup-node@v7', [t1, wait, t2, "      - name: t3\n        if: ${{ env.DUO == 'yes' && steps.nd2.outcome == 'failure' }}", fb], 0, 3, t1);
    assert.equal(out.length, 2, out.join('\n'));
    assert.match(out[0], /lost the original if/);
    assert.match(out[1], /Node major 26/);
    assert.deepEqual(conditionProblems('simulator', 'actions/setup-java@v6', ['t', 'a', 'b', 'c', 'echo JAVA_HOME_21_arm64 JAVA_HOME= GITHUB_PATH'], 0, 3, 't'), []);
});
