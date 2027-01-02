// Slice 633 item 8: the decision of the "Check the flow input" step of dinoreader-ios-sim.yml.
// The input is untrusted text (it arrives in the FLOW environment value, never inline in the shell): every entry must be
// a .yaml file directly under .maestro/dino/. A flow that needs a fresh install carries one fixed comment line,
//   # run-alone: <reason>
// and is refused in a list of more than one flow, because one run installs the app once for its whole list.
import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';

export const FLOW_DIR = '.maestro/dino/';
export const MAX_FLOWS = 12;
/** The only flow a release_spans run may start: a Release build has no test hooks, and this flow needs none (Slice 672). */
export const STALL_FLOW = `${FLOW_DIR}ios-release-stall-spans.yaml`;
const RUN_ALONE = /^#\s*run-alone:\s*(\S.*?)\s*$/m;
// Slice 825 part C: a flow that cannot run on the iPhone simulator carries one fixed comment line, `# android-only: <reason>`, and is refused in any list.
const ANDROID_ONLY = /^#\s*android-only:\s*(\S.*?)\s*$/m;

/** The reason a flow gives for running on Android only, or null when its text carries no marker. */
export function androidOnlyReason(text) {
    const match = ANDROID_ONLY.exec(String(text ?? ''));
    return match ? match[1] : null;
}

/** The flows of the raw input: comma, space or newline separated, empty entries dropped. */
export function splitFlows(input) {
    return String(input ?? '').replace(/,/g, ' ').split(/\s+/).filter(Boolean);
}

/** The reason a flow gives for needing its own run, or null when its text carries no marker. */
export function runAloneReason(text) {
    const match = RUN_ALONE.exec(String(text ?? ''));
    return match ? match[1] : null;
}

function pathProblem(flow) {
    if (!flow.startsWith(FLOW_DIR) || !flow.endsWith('.yaml')) return `flow must be a .yaml directly under ${FLOW_DIR}, got: ${flow}`;
    const rest = flow.slice(FLOW_DIR.length);
    if (rest.includes('/') || rest.includes('..')) return `flow must not contain a further path or '..': ${flow}`;
    return null;
}

function entryProblem(flow, exists) {
    return pathProblem(flow) ?? (exists(flow) ? null : `no such flow file: ${flow}`);
}

function androidOnlyProblem(flows, read) {
    for (const flow of flows) {
        const reason = androidOnlyReason(read(flow));
        if (reason) return `${flow} runs on Android only and is not run on the iPhone simulator: ${reason}. Take it out of the list.`;
    }
    return null;
}

function batchProblem(flows, read) {
    if (flows.length < 2) return null;
    for (const flow of flows) {
        const reason = runAloneReason(read(flow));
        if (reason) return `${flow} needs its own run (a flow list of one): ${reason}. Run it alone or take it out of the list of ${flows.length}.`;
    }
    return null;
}

function releaseSpansProblem(flows) {
    if (flows.length === 1 && flows[0] === STALL_FLOW) return null;
    return `release_spans builds Release, which has no test hooks, so it runs only ${STALL_FLOW} alone; set flow to it and leave flows empty (got: ${flows.join(' ')})`;
}

/** { flows } when the input is fine, else { error } with the first problem. `exists`, `read` and `releaseSpans` are injected so a test needs no files. */
export function checkFlows(input, { exists, read, releaseSpans = false }) {
    const flows = splitFlows(input);
    for (const flow of flows) {
        const problem = entryProblem(flow, exists);
        if (problem) return { error: problem };
    }
    if (flows.length === 0) return { error: 'no flow given' };
    if (flows.length > MAX_FLOWS) return { error: `at most ${MAX_FLOWS} flows per run, got ${flows.length}` };
    const problem = androidOnlyProblem(flows, read) ?? (releaseSpans ? releaseSpansProblem(flows) : null) ?? batchProblem(flows, read);
    return problem ? { error: problem } : { flows };
}

function main() {
    const result = checkFlows(process.env.FLOW, { exists: existsSync, read: (flow) => readFileSync(flow, 'utf8'), releaseSpans: process.env.RELEASE_SPANS === 'true' });
    if (result.error) {
        console.log(`::error::${result.error}`);
        process.exit(1);
    }
    writeFileSync(join(process.env.RUNNER_TEMP, 'flows.txt'), result.flows.map((flow) => `${flow}\n`).join(''));
    console.log(`flows (${result.flows.length}):`);
    console.log(result.flows.join('\n'));
}

if (process.argv[1] && import.meta.url === new URL(`file://${process.argv[1]}`).href) main();
