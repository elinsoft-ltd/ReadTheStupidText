// Slice 733 part A: may release-dino publish without the iPhone build? Only when no Mac ever took it.
// Run by release-dino.yml's `release-publish-dino` job with GH_REPO, RUN_ID, RUN_ATTEMPT and RUN_CANCELLED (the `cancelled()` of the run);
// reads the jobs of this attempt (needs `actions: read`), exits 0 when the iPhone build is the no-runner job and the release may go without its .ipa, else 1 with the reason.
import { execFileSync } from 'node:child_process';
import { isNoRunner } from './rerun-no-runner.mjs';
import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';

/** The attempt jobs API names a called workflow's job `<caller job> / <called job>` (probe, 2026-12-24, run 51629337961). */
export const IOS_JOB_NAME = 'build-dinoios / build';
/** The first run attempt that may publish without the .ipa: the iPhone build's one retry (rerun-no-runner) is used up. */
export const FIRST_ATTEMPT = 2;
const GH_MAX_BUFFER_BYTES = 1 << 26;

/** The decision for one attempt: `{ publishWithoutIpa, reason }`. Never yes for a cancelled run, attempt 1, a build that ran, or a build job that cannot be found exactly once. */
export function decideNoIpa({ attempt, runCancelled, jobs }) {
    const no = (reason) => ({ publishWithoutIpa: false, reason });
    if (runCancelled) return no('the run itself was cancelled');
    if (!(attempt >= FIRST_ATTEMPT)) return no(`attempt ${attempt}: the iPhone build's retry is not used up yet`);
    const builds = jobs.filter((job) => job.name === IOS_JOB_NAME);
    if (builds.length !== 1) return no(`found ${builds.length} jobs named "${IOS_JOB_NAME}", expected 1`);
    const [build] = builds;
    if (!isNoRunner({ ...build, steps: build.steps ?? [{}] })) return no(`"${IOS_JOB_NAME}" ended ${build.conclusion ?? build.status} with ${build.steps?.length ?? '?'} steps: it ran or is not cancelled`);
    return { publishWithoutIpa: true, reason: `no Mac took "${IOS_JOB_NAME}" (cancelled, no steps) in attempt ${attempt}` };
}

function required(name) {
    const value = process.env[name];
    if (!value) throw new Error(`${name} is not set`);
    return value;
}

function readJobs(repo, runId, attempt) {
    const out = execFileSync('gh', ['api', '-X', 'GET', `repos/${repo}/actions/runs/${runId}/attempts/${attempt}/jobs`, '-f', 'per_page=100', '--jq', '.jobs'], { encoding: 'utf8', maxBuffer: GH_MAX_BUFFER_BYTES });
    return JSON.parse(out);
}

function main() {
    const attempt = Number(required('RUN_ATTEMPT'));
    const jobs = readJobs(required('GH_REPO'), required('RUN_ID'), attempt);
    const decision = decideNoIpa({ attempt, runCancelled: process.env.RUN_CANCELLED === 'true', jobs });
    if (decision.publishWithoutIpa) { console.log(`::warning::Publishing without the iPhone build: ${decision.reason}.`); return; }
    console.error(`::error::The iPhone build did not finish and no-runner does not apply: ${decision.reason}.`);
    process.exitCode = 1;
}

if (isEntryPoint(import.meta.url)) main();
