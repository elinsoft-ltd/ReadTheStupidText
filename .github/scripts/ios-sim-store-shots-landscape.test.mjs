// Slice 504: the iPad 13" store shots are turned upright only when the app's own last [Landscape] line says landscape (app_laid_out_landscape in ios-sim-store-shots.sh).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

const script = fileURLToPath(new URL('./ios-sim-store-shots.sh', import.meta.url));
const source = readFileSync(script, 'utf8').replace(/\r/g, '');
const fn = /^app_laid_out_landscape\(\) \{\n[\s\S]*?^\}$/m.exec(source)[0];

// Plain `bash` on a Windows PC can be the WSL launcher; Git Bash lives beside git.
const bash = process.platform === 'win32' ? join(execFileSync('git', ['--exec-path'], { encoding: 'utf8' }).trim(), '../../../bin/bash.exe') : 'bash';

function landscape(logLine) {
    const dir = mkdtempSync(join(tmpdir(), 'landscape-'));
    try {
        mkdirSync(join(dir, 'Library'));
        writeFileSync(join(dir, 'Library', 'test-hook.log'), `${logLine}\n`);
        const stub = `xcrun() { echo '${dir.replace(/\\/g, '/')}'; }\nHOOK_LOG_LINES_BEFORE=0\n${fn}\napp_laid_out_landscape udid bundle`;
        return spawnSync(bash, ['-c', stub], { encoding: 'utf8' }).status === 0;
    } finally {
        rmSync(dir, { recursive: true, force: true });
    }
}

const shelf = (layout, grownUp, upright, corner) => `RTST-TEST: [Landscape] shelf layout=${layout} columns=4 grownUp=${grownUp} railWidth=0 tabletUpright=${upright} tabletCorner=${corner}`;

test('the grown-ups corner of a sideways tablet (bottom bar) is landscape', () => {
    assert.equal(landscape(shelf('grid', 'True', 'False', 'False')), true);
});

test('an upright tablet is not landscape', () => {
    assert.equal(landscape(shelf('grid', 'True', 'False', 'True')), false);
    assert.equal(landscape(shelf('rail', 'False', 'True', 'False')), false);
});

test('a kids grid proves nothing', () => {
    assert.equal(landscape(shelf('grid', 'False', 'False', 'False')), false);
});

test('the sideways rail shelf and reading page stay landscape', () => {
    assert.equal(landscape(shelf('rail', 'False', 'False', 'False')), true);
    assert.equal(landscape('RTST-TEST: [Landscape] reading laid out landscape=True page=1'), true);
});
