// Slice 750 N2 (Slice 733 part B): the Maestro install script, run with fake tools (no network): the zip fallback only installs, the parent finishes once.
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { chmodSync, existsSync, mkdirSync, mkdtempSync, readFileSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';

const HERE = dirname(fileURLToPath(import.meta.url));
const SCRIPT = join(HERE, 'ios-sim-install-maestro.sh');
const onWindows = process.platform === 'win32';

function tool(folder, name, body) {
    const file = join(folder, name);
    writeFileSync(file, `#!/bin/bash\n${body}\n`);
    chmodSync(file, 0o755);
}

/** A PATH of fake tools: `maestro` appends to maestro.log, `curl` fails for the installer when asked to, and writes small files for the zip source. */
function sandbox({ installerWorks }) {
    const root = mkdtempSync(join(tmpdir(), 'maestro-install-'));
    const bin = join(root, 'bin');
    mkdirSync(bin);
    const home = join(root, 'home');
    mkdirSync(home);
    const log = join(root, 'maestro.log');
    tool(bin, 'java', 'echo "openjdk 21" >&2');
    tool(bin, 'shasum', 'cat >/dev/null; exit 0');
    tool(bin, 'sleep', 'exit 0');
    tool(bin, 'unzip', `dest=""; while [ $# -gt 0 ]; do [ "$1" = "-d" ] && dest="$2"; shift; done
mkdir -p "$dest/maestro/bin"; printf '#!/bin/bash\\necho "maestro $*" >> "${log}"\\n' > "$dest/maestro/bin/maestro"; chmod +x "$dest/maestro/bin/maestro"`);
    tool(bin, 'curl', `out=""; url=""; while [ $# -gt 0 ]; do case "$1" in -o) out="$2"; shift;; http*) url="$1";; esac; shift; done
if [ -n "$out" ]; then echo "abc  maestro.zip" > "$out"; exit 0; fi
case "$url" in
  https://get.maestro.mobile.dev) ${installerWorks
    ? `printf 'mkdir -p "$HOME/.maestro/bin"; printf "#!/bin/bash\\\\necho maestro \\\\$*  >> ${log}\\\\n" > "$HOME/.maestro/bin/maestro"; chmod +x "$HOME/.maestro/bin/maestro"\\n'`
    : 'exit 22'};;
  *) exit 22;;
esac`);
    return { root, bin, home, log, githubPath: join(root, 'github_path') };
}

function runScript(box, args = []) {
    return spawnSync('bash', [SCRIPT, ...args], {
        encoding: 'utf8',
        env: { ...process.env, PATH: `${box.bin}:${process.env.PATH}`, HOME: box.home, GITHUB_PATH: box.githubPath, MAESTRO_VERSION: '9.9.9' },
    });
}

const lines = (file) => (existsSync(file) ? readFileSync(file, 'utf8').trim().split('\n').filter(Boolean) : []);

test('--from-zip installs and stops: it neither appends GITHUB_PATH nor runs maestro (the parent does that once)', { skip: onWindows }, () => {
    const box = sandbox({ installerWorks: false });
    const result = runScript(box, ['--from-zip']);
    assert.equal(result.status, 0, result.stderr);
    assert.ok(existsSync(join(box.home, '.maestro', 'bin', 'maestro')), 'the zip was not installed');
    assert.deepEqual(lines(box.githubPath), []);
    assert.deepEqual(lines(box.log), []);
});

test('when the installer script works, the PATH line is written once and maestro runs once', { skip: onWindows }, () => {
    const box = sandbox({ installerWorks: true });
    const result = runScript(box);
    assert.equal(result.status, 0, result.stderr);
    assert.deepEqual(lines(box.githubPath), [join(box.home, '.maestro', 'bin')]);
    assert.deepEqual(lines(box.log), ['maestro --version']);
});

test('the zip source is this script run with --from-zip, as the second source of the retry helper', () => {
    const text = readFileSync(SCRIPT, 'utf8');
    assert.match(text, /retry\.mjs .*--fallback "bash '\$0' --from-zip"/);
});
