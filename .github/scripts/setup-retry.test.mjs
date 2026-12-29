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

// Slice 760 item 10: the checkout of a job that gates a pull request hung until the job's own limit (up to 29 min). Every job of these files with a checkout has 3 short tries that fit inside
// the job's limit, or a line in SINGLE_TRY_JOBS. A new job with a bare checkout fails here.
const GATE_FILES = ['release-scripts.yml', 'tools-selftests.yml', 'shared-debug-hooks.yml', 'dinoreader-windows.yml', 'pr-gate.yml'];
/** Jobs still on one checkout without a limit of its own; the list only gets shorter. */
const SINGLE_TRY_JOBS = {
    'tools-selftests.yml': ['reader-schema-selftest', 'audio-alignment', 'content-from-bucket', 'flow-lint', 'tool-tests', 'selftests', 'selftests-slow'],
    'dinoreader-windows.yml': ['version', 'build'], // release-dino.yml calls them too
    'pr-gate.yml': ['all-checks'], // two different sparse checkouts, the second only when the first has no gate script
};
const CHECKOUT = /^\s+(?:- )?uses:\s*actions\/checkout@/m;

function checkoutJobs(text) {
    const body = text.slice(text.search(/^jobs:/m));
    return [...body.matchAll(/^ {2}([\w-]+):/gm)].map((m) => m[1]).filter((job) => macJobSteps(body, job).some((s) => CHECKOUT.test(s)));
}

export function gateCheckoutProblems(raw, job) {
    const text = raw.replaceAll('\r\n', '\n');
    const body = text.slice(text.search(/^jobs:/m));
    const steps = macJobSteps(body, job);
    const first = steps.findIndex((s) => CHECKOUT.test(s));
    const tries = steps.filter((s) => CHECKOUT.test(s));
    if (tries.length !== 3) return [`${job}: ${tries.length} checkout step(s), not 3 tries`];
    const [t1, wait2, t2, wait3, t3, failed] = steps.slice(first, first + 6);
    if (![t1, t2, t3].every((s) => CHECKOUT.test(s ?? ''))) return [`${job}: the tries are not one wait apart`];
    const out = [];
    const settings = (s) => withBlock(s).replace(/\s+#.*$/gm, '').trimEnd();
    if (new Set(tries.map(settings)).size !== 1) out.push(`${job}: the tries differ in with`);
    tries.forEach((s, n) => {
        if (!/^\d+$/.test(field(s, 'timeout-minutes') ?? '')) out.push(`${job}: try ${n + 1} has no timeout-minutes`);
        if (field(s, 'continue-on-error') !== 'true') out.push(`${job}: try ${n + 1} has no continue-on-error: true`);
    });
    const after = (step, n) => ifOf(step ?? '') === `steps.${field(tries[n - 1], 'id')}.outcome == 'failure'`;
    [[wait2, 1, 'wait 2'], [t2, 1, 'try 2'], [wait3, 2, 'wait 3'], [t3, 2, 'try 3'], [failed, 3, 'the failing step']].forEach(([step, n, what]) => {
        if (!after(step, n)) out.push(`${job}: ${what} does not run only when try ${n} failed`);
    });
    if (!/^\s+exit 1$/m.test(failed ?? '')) out.push(`${job}: nothing fails the job after try 3`);
    const jobLimit = Number(body.slice(body.search(new RegExp(`^  ${job}:`, 'm'))).split(/^ {4}steps:/m)[0].match(/^ {4}timeout-minutes:\s*(\d+)/m)?.[1] ?? 0);
    const waits = [wait2, wait3].reduce((sum, s) => sum + Number(s.match(/^\s+sleep (\d+)$/m)?.[1] ?? 0), 0) / 60;
    const needed = tries.reduce((sum, s) => sum + Number(field(s, 'timeout-minutes')), 0) + waits;
    if (!(jobLimit > needed)) out.push(`${job}: the tries take up to ${needed} min, the job's limit is ${jobLimit || 'not set'}`);
    return out;
}

const readWorkflow = (file) => readFileSync(fileURLToPath(new URL(`../workflows/${file}`, import.meta.url)), 'utf8').replaceAll('\r\n', '\n');

for (const file of GATE_FILES) {
    test(`${file}: every gate job's checkout has 3 short tries inside the job's limit`, () => {
        const text = readWorkflow(file);
        const single = SINGLE_TRY_JOBS[file] ?? [];
        const jobs = checkoutJobs(text);
        assert.ok(jobs.length > 0, 'the file has a job with a checkout');
        assert.deepEqual(single.filter((job) => !jobs.includes(job)), [], 'a job of SINGLE_TRY_JOBS is gone: remove its line');
        assert.deepEqual(jobs.filter((job) => !single.includes(job)).flatMap((job) => gateCheckoutProblems(text, job)), []);
    });
}

test('a gate job with a bare checkout, no job limit, a too short one or no failing step is reported', () => {
    const bare = 'jobs:\n  scope:\n    timeout-minutes: 5\n    steps:\n      - uses: actions/checkout@v7\n      - name: Next\n        run: echo\n';
    assert.deepEqual(checkoutJobs(bare), ['scope']);
    assert.deepEqual(gateCheckoutProblems(bare, 'scope'), ['scope: 1 checkout step(s), not 3 tries']);

    const good = readWorkflow('shared-debug-hooks.yml');
    const breakIt = (from, to) => {
        assert.ok(good.includes(from), from);
        return gateCheckoutProblems(good.replace(from, to), 'changed').join('\n');
    };
    assert.match(breakIt('    timeout-minutes: 10\n', ''), /limit is not set/);
    assert.match(breakIt('    timeout-minutes: 10\n', '    timeout-minutes: 5\n'), /up to 7 min, the job's limit is 5/);
    assert.match(breakIt('        timeout-minutes: 2\n', ''), /try 1 has no timeout-minutes/);
    assert.match(breakIt('          exit 1\n', ''), /nothing fails the job/);
    assert.match(breakIt("steps.co2.outcome == 'failure'", 'always()'), /wait 3 does not run only when try 2 failed/);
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
