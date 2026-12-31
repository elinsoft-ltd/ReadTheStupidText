// Slice 613: branching of tools/cloud/ensure-dotnet.sh with stub curl and docker on PATH (no network, no Docker).
import { test as nodeTest } from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, mkdirSync, writeFileSync, readFileSync, existsSync, rmSync, chmodSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, dirname, delimiter } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const script = join(here, 'ensure-dotnet.sh');
const repoRoot = join(here, '..', '..');

// Finds a bash that understands the script. On Windows plain `bash` can be WSL's System32 one, so only Git Bash counts.
function findBash() {
  const candidates = process.platform === 'win32'
    ? [process.env.ProgramFiles, process.env['ProgramFiles(x86)'], process.env.LOCALAPPDATA && join(process.env.LOCALAPPDATA, 'Programs')]
        .filter(Boolean).map((d) => join(d, 'Git', 'bin', 'bash.exe')).filter(existsSync)
    : ['bash'];
  for (const b of candidates) {
    const r = spawnSync(b, ['-c', 'command -v mktemp >/dev/null && echo ok'], { encoding: 'utf8' });
    if (r.status === 0 && r.stdout.trim() === 'ok') return b;
  }
  return null;
}
const bash = findBash();
const skip = bash ? false : 'no usable bash (Git Bash on Windows, bash elsewhere) found on this machine';
const test = (name, fn) => nodeTest(name, { skip }, fn);

// A fake `dotnet` that lists one SDK.
const fakeDotnet = '#!/usr/bin/env bash\n[ "$1" = "--list-sdks" ] && echo "11.0.101 [/x]"\nexit 0\n';

function stub(dir, name, body) {
  writeFileSync(join(dir, name), `#!/usr/bin/env bash\n${body}\n`);
  chmodSync(join(dir, name), 0o755);
}

// Converts to a path bash understands (Git Bash on Windows, plain on Linux).
const posix = (p) => p.replace(/\\/g, '/').replace(/^([A-Za-z]):/, (_, d) => `/${d.toLowerCase()}`);

function setup({ curl, docker, remote = 'true', preinstalled = false, dotnet = fakeDotnet, extraEnv = {}, envPre = '', globalVersion = null }) {
  const root = mkdtempSync(join(tmpdir(), 'ensure-dotnet-'));
  const home = join(root, 'home');
  const bin = join(root, 'bin');
  mkdirSync(home); mkdirSync(bin);
  let repo = repoRoot;
  if (globalVersion) {
    repo = join(root, 'repo');
    mkdirSync(repo);
    writeFileSync(join(repo, 'global.json'), `{\n  "sdk": {\n    "version": "${globalVersion}",\n    "rollForward": "latestPatch"\n  }\n}\n`);
  }
  const envFile = join(root, 'env.sh');
  const calls = join(root, 'calls.log');
  if (envPre) writeFileSync(envFile, envPre);
  if (preinstalled) {
    mkdirSync(join(home, '.dotnet'));
    writeFileSync(join(home, '.dotnet', 'dotnet'), dotnet);
    chmodSync(join(home, '.dotnet', 'dotnet'), 0o755);
  }
  if (curl) stub(bin, 'curl', `echo "curl $*" >> "${posix(calls)}"\n${curl}`);
  if (docker) stub(bin, 'docker', `echo "docker $*" >> "${posix(calls)}"\n${docker}`);
  const env = {
    ...process.env,
    HOME: posix(home),
    CLAUDE_ENV_FILE: posix(envFile),
    REPO_ROOT: posix(repo),
    // Platform delimiter and native paths; Git Bash puts its own folders first, so the stubs are re-prepended inside bash.
    PATH: `${bin}${delimiter}${process.env.PATH}`,
    STUB_BIN: posix(bin),
    ...extraEnv,
  };
  if (remote === null) delete env.CLAUDE_CODE_REMOTE; else env.CLAUDE_CODE_REMOTE = remote;
  const r = spawnSync(bash, ['-c', 'PATH="$STUB_BIN:$PATH"; exec bash "$0"', posix(script)], { env, encoding: 'utf8' });
  const read = (f) => (existsSync(f) ? readFileSync(f, 'utf8') : '');
  return { r, envText: read(envFile), callText: read(calls), home, root };
}

// A curl that writes an install script which "installs" the fake SDK.
const fakeInstaller = `#!/usr/bin/env bash
mkdir -p "$HOME/.dotnet"
cat > "$HOME/.dotnet/dotnet" <<'EOF'
${fakeDotnet}EOF
chmod +x "$HOME/.dotnet/dotnet"
`;
const curlOk = `out=""; while [ $# -gt 0 ]; do [ "$1" = "-o" ] && out="$2"; shift; done
cat > "$out" <<'INSTALLER'
${fakeInstaller}INSTALLER`;
const curlFail = 'echo "curl: (22) The requested URL returned error: 403" >&2; exit 22';
// A docker whose `cp` drops the fake SDK into the target folder.
const dockerOk = `case "$1" in
  info) exit 0;;
  pull) exit 0;;
  create) echo cid123;;
  cp) mkdir -p "\${3}"; printf '%s' '${fakeDotnet.replace(/'/g, "'\\''")}' > "\${3}/dotnet"; chmod +x "\${3}/dotnet";;
  rm) exit 0;;
esac`;
const dockerFail = 'case "$1" in info) exit 0;; pull) echo "pull denied" >&2; exit 1;; esac';

test('not a cloud session: exits 0 and touches nothing', () => {
  const t = setup({ curl: curlOk, docker: dockerOk, remote: null });
  assert.equal(t.r.status, 0);
  assert.equal(t.r.stdout, '');
  assert.equal(t.callText, '');
  assert.equal(t.envText, '');
  assert.equal(existsSync(join(t.home, '.dotnet')), false);
  rmSync(t.root, { recursive: true, force: true });
});

test('CLAUDE_CODE_REMOTE other than true counts as not remote', () => {
  const t = setup({ curl: curlOk, remote: 'false' });
  assert.equal(t.r.status, 0);
  assert.equal(t.callText, '');
  rmSync(t.root, { recursive: true, force: true });
});

test('SDK already installed: skips, no download', () => {
  const t = setup({ curl: curlOk, docker: dockerOk, preinstalled: true });
  assert.equal(t.r.status, 0);
  assert.match(t.r.stdout, /already in .*skipped/);
  assert.equal(t.callText, '');
  assert.match(t.envText, /export DOTNET_ROOT=/);
  rmSync(t.root, { recursive: true, force: true });
});

test('source (a) works: env lines written, docker never called', () => {
  const t = setup({ curl: curlOk, docker: dockerOk });
  assert.equal(t.r.status, 0, t.r.stderr);
  assert.match(t.r.stdout, /11\.0\.101 ready via dotnet-install\.sh \(dot\.net\) in \d+s/);
  assert.match(t.envText, /export DOTNET_ROOT=".*\/home\/\.dotnet"/);
  assert.match(t.envText, /export PATH=".*\/\.dotnet:.*\/\.dotnet\/tools:\$PATH"/);
  assert.match(t.envText, /DOTNET_CLI_TELEMETRY_OPTOUT=1/);
  assert.match(t.envText, /DOTNET_NOLOGO=1/);
  assert.doesNotMatch(t.callText, /docker/);
  rmSync(t.root, { recursive: true, force: true });
});

test('source (a) fails, (b) works: mcr image copied, env lines written', () => {
  const t = setup({ curl: curlFail, docker: dockerOk });
  assert.equal(t.r.status, 0, t.r.stderr);
  assert.match(t.r.stdout, /ready via mcr\.microsoft\.com image/);
  assert.match(t.callText, /docker pull mcr\.microsoft\.com\/dotnet\/sdk:11\.0\.101/);
  assert.match(t.callText, /docker cp cid123:\/usr\/share\/dotnet\/\./);
  assert.match(t.callText, /docker rm cid123/);
  assert.match(t.envText, /export DOTNET_ROOT=/);
  rmSync(t.root, { recursive: true, force: true });
});

test('both fail: loud warning naming each error, exit 0, no env lines', () => {
  const t = setup({ curl: curlFail, docker: dockerFail });
  assert.equal(t.r.status, 0);
  assert.match(t.r.stdout, /No \.NET SDK in this cloud session: C# will not compile; put 'C# not compiled' at the top of the PR body/);
  assert.match(t.r.stdout, /dotnet-install\.sh: download failed/);
  assert.match(t.r.stdout, /mcr image: pull .* failed/);
  assert.equal(t.envText, '');
  rmSync(t.root, { recursive: true, force: true });
});

// A fake dotnet that lists an SDK but only starts (--version) with invariant globalization (no libicu).
const noIcuDotnet = `#!/usr/bin/env bash
[ "$1" = "--list-sdks" ] && { echo "11.0.101 [/x]"; exit 0; }
[ "$DOTNET_SYSTEM_GLOBALIZATION_INVARIANT" = "1" ] && exit 0
echo "Couldn't find a valid ICU package" >&2; exit 134
`;
const brokenDotnet = `#!/usr/bin/env bash
[ "$1" = "--list-sdks" ] && { echo "11.0.101 [/x]"; exit 0; }
exit 134
`;

test('finding 2: SDK that lists but cannot start only works with invariant globalization: env line written', () => {
  const t = setup({ preinstalled: true, dotnet: noIcuDotnet });
  assert.equal(t.r.status, 0, t.r.stderr);
  assert.match(t.r.stdout, /already in .*skipped/);
  assert.match(t.envText, /export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1/);
  rmSync(t.root, { recursive: true, force: true });
});

test('finding 2: a healthy SDK gets no invariant line', () => {
  const t = setup({ preinstalled: true });
  assert.doesNotMatch(t.envText, /GLOBALIZATION_INVARIANT/);
  rmSync(t.root, { recursive: true, force: true });
});

test('finding 2: an SDK that never starts is not reported ready', () => {
  const t = setup({ preinstalled: true, dotnet: brokenDotnet, curl: curlFail, docker: dockerFail });
  assert.doesNotMatch(t.r.stdout, /ready via|skipped/);
  assert.match(t.r.stdout, /No \.NET SDK in this cloud session/);
  assert.equal(t.envText, '');
  rmSync(t.root, { recursive: true, force: true });
});

test('finding 4: a failed download reports the real curl exit code and cause', () => {
  const t = setup({ curl: curlFail, docker: dockerFail });
  assert.match(t.r.stdout, /download failed: curl exit 22 .*403/);
  assert.doesNotMatch(t.r.stdout, /curl exit 0/);
  rmSync(t.root, { recursive: true, force: true });
});

test('finding 4: a silent curl failure still shows a non-zero exit code', () => {
  const t = setup({ curl: 'exit 7', docker: dockerFail });
  assert.match(t.r.stdout, /download failed: curl exit 7/);
  rmSync(t.root, { recursive: true, force: true });
});

test('finding 5: a resumed session with our env block already there gets no duplicate exports', () => {
  const first = setup({ preinstalled: true });
  const pre = first.envText;
  assert.match(pre, /^# ensure-dotnet \(Slice 613\)$/m);
  const second = setup({ preinstalled: true, envPre: pre.replaceAll(posix(first.home), 'HOMEX') });
  assert.equal(second.envText.match(/ensure-dotnet \(Slice 613\)/g).length, 2, 'foreign-home block is not ours: rewritten');
  const same = setup({ preinstalled: true });
  const again = spawnSync(bash, [posix(script)], {
    env: { ...process.env, HOME: posix(same.home), CLAUDE_ENV_FILE: posix(join(same.root, 'env.sh')), REPO_ROOT: posix(repoRoot), CLAUDE_CODE_REMOTE: 'true' },
    encoding: 'utf8',
  });
  assert.equal(again.status, 0);
  assert.equal(readFileSync(join(same.root, 'env.sh'), 'utf8'), same.envText);
  for (const t of [first, second, same]) rmSync(t.root, { recursive: true, force: true });
});

test('finding 2 (round 2): another hook\'s DOTNET_ROOT without our PATH line still gets our block', () => {
  const t = setup({ preinstalled: true, envPre: 'export DOTNET_ROOT=/usr/lib/dotnet\n' });
  assert.match(t.envText, /export PATH=".*\/\.dotnet:.*\/\.dotnet\/tools:\$PATH"/);
  assert.match(t.envText, /export DOTNET_ROOT=".*\/home\/\.dotnet"/);
  rmSync(t.root, { recursive: true, force: true });
});

test('finding 1 (round 2): global.json asks 11.0.200, an installed 11.0.203 counts as present', () => {
  const dotnet = fakeDotnet.replace('11.0.101', '11.0.203');
  const t = setup({ preinstalled: true, dotnet, globalVersion: '11.0.200', curl: curlFail, docker: dockerFail });
  assert.match(t.r.stdout, /11\.0\.203 already in .*skipped/);
  assert.equal(t.callText, '');
  rmSync(t.root, { recursive: true, force: true });
});

test('finding 1 (round 2): an SDK of another feature band does not count', () => {
  const t = setup({ preinstalled: true, globalVersion: '11.0.200', curl: curlFail, docker: dockerFail });
  assert.doesNotMatch(t.r.stdout, /skipped/);
  assert.match(t.r.stdout, /No \.NET SDK in this cloud session/);
  rmSync(t.root, { recursive: true, force: true });
});

test('Slice 729: an installed 11.0.100 is below the 11.0.101 floor and does not count', () => {
  const dotnet = fakeDotnet.replace('11.0.101', '11.0.100');
  const t = setup({ preinstalled: true, dotnet, curl: curlFail, docker: dockerFail });
  assert.doesNotMatch(t.r.stdout, /skipped/);
  assert.match(t.r.stdout, /No \.NET SDK in this cloud session/);
  rmSync(t.root, { recursive: true, force: true });
});

test('Slice 729: an installed 11.0.102 is at or above the 11.0.101 floor and counts', () => {
  const dotnet = fakeDotnet.replace('11.0.101', '11.0.102');
  const t = setup({ preinstalled: true, dotnet, curl: curlFail, docker: dockerFail });
  assert.match(t.r.stdout, /11\.0\.102 already in .*skipped/);
  rmSync(t.root, { recursive: true, force: true });
});

test('finding 3 (round 2): a docker that hangs on info is cut by the time limits and the warning prints', () => {
  const dockerHang = 'case "$1" in info) sleep 30;; esac';
  const t = setup({ curl: curlFail, docker: dockerHang, extraEnv: { DOTNET_DOCKER_INFO_MAX_TIME: '1', DOTNET_DOCKER_WAIT_TIME: '2' } });
  assert.match(t.r.stdout, /mcr image: docker daemon not running/);
  assert.match(t.r.stdout, /No \.NET SDK in this cloud session/);
  rmSync(t.root, { recursive: true, force: true });
});

test('finding 4 (round 2): docker create stderr is not part of the container id', () => {
  const dockerWarn = dockerOk.replace('create) echo cid123;;', 'create) echo "WARNING: platform mismatch" >&2; echo cid123;;');
  const t = setup({ curl: curlFail, docker: dockerWarn });
  assert.match(t.r.stdout, /ready via mcr\.microsoft\.com image/);
  assert.match(t.callText, /docker cp cid123:\/usr\/share\/dotnet\/\./);
  assert.doesNotMatch(t.callText, /WARNING.*:\/usr/);
  rmSync(t.root, { recursive: true, force: true });
});

test('finding 5: running twice writes the block once', () => {
  const t = setup({ curl: curlOk, docker: dockerOk });
  const first = t.envText;
  const again = spawnSync(bash, [posix(script)], {
    env: { ...process.env, HOME: posix(t.home), CLAUDE_ENV_FILE: posix(join(t.root, 'env.sh')), REPO_ROOT: posix(repoRoot), CLAUDE_CODE_REMOTE: 'true' },
    encoding: 'utf8',
  });
  assert.equal(again.status, 0);
  assert.equal(readFileSync(join(t.root, 'env.sh'), 'utf8'), first);
  rmSync(t.root, { recursive: true, force: true });
});

test('finding 7: exact image tag fails, the major.minor tag works', () => {
  const dockerTagFallback = dockerOk.replace('pull) exit 0;;', 'pull) case "$2" in *:11.0.101) echo denied >&2; exit 1;; *) exit 0;; esac;;');
  const t = setup({ curl: curlFail, docker: dockerTagFallback });
  assert.match(t.r.stdout, /ready via mcr\.microsoft\.com image/);
  assert.match(t.callText, /docker pull mcr\.microsoft\.com\/dotnet\/sdk:11\.0\.101/);
  assert.match(t.callText, /docker pull mcr\.microsoft\.com\/dotnet\/sdk:11\.0\r?\n/);
  rmSync(t.root, { recursive: true, force: true });
});

test('finding 1: a hanging installer is cut by the time limit and the warning still prints', () => {
  const hangInstaller = curlOk.replace('mkdir -p "$HOME/.dotnet"', 'sleep 30');
  const t = setup({ curl: hangInstaller, docker: dockerFail, extraEnv: { DOTNET_INSTALL_MAX_TIME: '1' } });
  assert.equal(t.r.status, 0);
  assert.match(t.r.stdout, /install failed \(exit 124/);
  assert.match(t.r.stdout, /No \.NET SDK in this cloud session/);
  rmSync(t.root, { recursive: true, force: true });
});

test('finding 1: curl is called with connect and total time limits', () => {
  const t = setup({ curl: curlFail, docker: dockerFail });
  assert.match(t.callText, /curl .*--connect-timeout 15 --max-time 60/);
  rmSync(t.root, { recursive: true, force: true });
});
