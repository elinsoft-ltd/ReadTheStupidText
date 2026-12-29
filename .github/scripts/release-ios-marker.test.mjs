// Slice 750 N2 (Slice 733 part A): the shell of release-publish-dino's publish step, run with a fake `gh` (no network):
// the published-release guard, `mark_ios` and `seed_ios_marker` are cut out of the workflow text and executed, so they cannot drift from what is tested.
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { chmodSync, existsSync, mkdirSync, mkdtempSync, readFileSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';

const HERE = dirname(fileURLToPath(import.meta.url));
// The checkout may be CRLF (core.autocrlf on Windows); the patterns below match LF.
const read = (name) => readFileSync(join(HERE, '..', 'workflows', name), 'utf8').replace(/\r\n/g, '\n');
const RELEASE_DINO = read('release-dino.yml');
const onWindows = process.platform === 'win32';

function between(text, from, to) {
    const start = text.indexOf(from);
    const end = text.indexOf(to, start);
    assert.ok(start >= 0 && end > start, `cannot find ${from} .. ${to} in release-dino.yml`);
    return text.slice(start, end).split('\n').map((line) => line.replace(/^ {10}/, '')).join('\n');
}
const GUARD = between(RELEASE_DINO, '          # Slice 733 A4:', '          # Slice 733 A2:');
const FUNCTIONS = between(RELEASE_DINO, '          # Slice 733 A2:', '          ipa=true');

const FAKE_GH = `#!/bin/bash
echo "gh $*" >> "$FAKE_LOG"
case "$*" in
  "release view dino-v"*"--json isDraft"*) [ "\${FAKE_DRAFT:-true}" = fail ] && { echo "release not found" >&2; exit 1; }; echo "\${FAKE_DRAFT:-true}";;
  "api repos/o/r/git/ref/tags/dino-v"*) [ -n "\${FAKE_TAG_FAIL:-}" ] && { echo "HTTP 404" >&2; exit 1; }; echo "\${FAKE_SHA:-abc123}";;
  "api --paginate repos/o/r/git/matching-refs/tags/dino-ios-v"*|"api repos/o/r/git/matching-refs/tags/dino-ios-v"*) [ -n "\${FAKE_MARKERS:-}" ] && printf '%s\\n' $FAKE_MARKERS; exit 0;;
  "api repos/o/r/git/refs "*) [ -n "\${FAKE_POST_FAIL:-}" ] && { echo "HTTP 422" >&2; exit 1; }; exit 0;;
  "release list "*) [ -n "\${FAKE_RELEASES:-}" ] && printf '%s\\n' $FAKE_RELEASES; exit 0;;
  "release view dino-v"*"--json assets"*) tag="\${3}"; f="$FAKE_DIR/assets-\${tag}"; [ -f "$f" ] && cat "$f"; exit 0;;
  *) echo "unexpected gh call: $*" >&2; exit 9;;
esac
`;

function sandbox(env = {}) {
    const dir = mkdtempSync(join(tmpdir(), 'release-marker-'));
    const bin = join(dir, 'bin');
    mkdirSync(bin);
    writeFileSync(join(bin, 'gh'), FAKE_GH);
    chmodSync(join(bin, 'gh'), 0o755);
    const log = join(dir, 'gh.log');
    const output = join(dir, 'output');
    writeFileSync(log, '');
    return { dir, log, output, env: { ...process.env, PATH: `${bin}:${process.env.PATH}`, REPO: 'o/r', VERSION: '1.2.3', FAKE_LOG: log, FAKE_DIR: dir, GITHUB_OUTPUT: output, RUNNER_TEMP: dir, ...env } };
}

function bash(box, script) {
    const result = spawnSync('bash', ['-c', `set -euo pipefail\n${script}`], { encoding: 'utf8', env: box.env });
    return { ...result, calls: readFileSync(box.log, 'utf8').trim().split('\n').filter(Boolean), out: result.stdout + result.stderr };
}
const posted = (calls) => calls.filter((call) => call.startsWith('gh api repos/o/r/git/refs '));

test('mark_ios called in `|| echo` does not say Marked when the tag lookup failed, and posts nothing', { skip: onWindows }, () => {
    const result = bash(sandbox({ FAKE_TAG_FAIL: '1' }), `${FUNCTIONS}\nmark_ios 1.2.3 || echo FELL-BACK`);
    assert.match(result.out, /FELL-BACK/);
    assert.doesNotMatch(result.out, /Marked/);
    assert.deepEqual(posted(result.calls), []);
});

test('mark_ios does not say Marked when creating the tag failed', { skip: onWindows }, () => {
    const result = bash(sandbox({ FAKE_POST_FAIL: '1' }), `${FUNCTIONS}\nmark_ios 1.2.3 || echo FELL-BACK`);
    assert.match(result.out, /FELL-BACK/);
    assert.doesNotMatch(result.out, /Marked/);
});

test('mark_ios creates dino-ios-v<version> at the release commit, once', { skip: onWindows }, () => {
    const result = bash(sandbox({ FAKE_SHA: 'c0ffee', FAKE_MARKERS: 'refs/tags/dino-ios-v1.2.0' }), `${FUNCTIONS}\nmark_ios 1.2.3 || echo FELL-BACK`);
    assert.match(result.out, /Marked dino-ios-v1\.2\.3 at c0ffee/);
    assert.equal(posted(result.calls).length, 1);
    assert.match(posted(result.calls)[0], /ref=refs\/tags\/dino-ios-v1\.2\.3 -f sha=c0ffee/);
});

test('mark_ios never moves the marker back: a newer one stays and nothing is posted', { skip: onWindows }, () => {
    const result = bash(sandbox({ FAKE_MARKERS: 'refs/tags/dino-ios-v1.3.0' }), `${FUNCTIONS}\nmark_ios 1.2.3`);
    assert.equal(result.status, 0);
    assert.match(result.out, /already at or past 1\.2\.3/);
    assert.deepEqual(posted(result.calls), []);
});

test('seed_ios_marker puts the first marker on the newest published release with its own .ipa, and stops when there is none', { skip: onWindows }, () => {
    const box = sandbox({ FAKE_RELEASES: 'dino-v1.2.2 dino-v1.2.1 rtst-v9.9.9 dino-v1.2.0' });
    writeFileSync(join(box.dir, 'assets-dino-v1.2.2'), 'DinoReader-1.2.2.aab\n');
    writeFileSync(join(box.dir, 'assets-dino-v1.2.1'), 'DinoReader-1.2.1.ipa\n');
    const seeded = bash(box, `${FUNCTIONS}\nseed_ios_marker`);
    assert.equal(seeded.status, 0, seeded.out);
    assert.match(seeded.out, /Marked dino-ios-v1\.2\.1/);

    const none = bash(sandbox({ FAKE_RELEASES: 'dino-v1.2.2' }), `${FUNCTIONS}\nseed_ios_marker`);
    assert.equal(none.status, 1);
    assert.match(none.out, /No published Dino release carries its own \.ipa/);

    const already = bash(sandbox({ FAKE_MARKERS: 'refs/tags/dino-ios-v1.0.0' }), `${FUNCTIONS}\nseed_ios_marker`);
    assert.equal(already.status, 0);
    assert.deepEqual(posted(already.calls), []);
});

test('the guard leaves a published release alone and says the store and Play jobs are left out on purpose', { skip: onWindows }, () => {
    const box = sandbox({ FAKE_DRAFT: 'false' });
    const result = bash(box, GUARD);
    assert.equal(result.status, 0, result.out);
    assert.match(result.out, /already published; leaving it exactly as it is/);
    assert.match(result.out, /store, Play and TestFlight jobs of this run are left out on purpose/);
    assert.equal(readFileSync(box.output, 'utf8'), 'released=false\nipa=false\n');
});

test('the guard names a missing release instead of a bare gh error, and goes on for a draft', { skip: onWindows }, () => {
    const missing = bash(sandbox({ FAKE_DRAFT: 'fail' }), GUARD);
    assert.equal(missing.status, 1);
    assert.match(missing.out, /::error::dino-v1\.2\.3 has no release/);
    const draft = sandbox({ FAKE_DRAFT: 'true' });
    assert.equal(bash(draft, GUARD).status, 0);
    assert.equal(existsSync(draft.output) ? readFileSync(draft.output, 'utf8') : '', '');
});

// Slice 733 A6: the claim that a published release is skipped before any store or Play job: re-read in the workflow files.
test('release-shared skips an already published version, and every send of release-dino needs a release this run published', () => {
    const shared = read('release-shared.yml');
    assert.match(shared, /false\)\n\s+echo "::notice::Release \$TAG is already published[^\n]*\n\s+echo "proceed=false" >> "\$GITHUB_OUTPUT"\n\s+exit 0/);
    const section = (name) => {
        const rest = RELEASE_DINO.slice(RELEASE_DINO.indexOf(`\n  ${name}:\n`) + 1);
        const next = rest.slice(1).search(/\n  [a-z][\w-]*:\n/);
        return next < 0 ? rest : rest.slice(0, next + 1);
    };
    assert.match(section('release-publish-dino'), /needs\.shared\.outputs\.proceed == 'true'/);
    for (const job of ['store-submit-dino', 'play-test-dino', 'testflight-submit-dino', 'testflight-submit-dino-mac']) {
        assert.match(section(job), /needs\.release-publish-dino\.outputs\.released == 'true'/, job);
    }
});
