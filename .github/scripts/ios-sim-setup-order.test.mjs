import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

// Slice 728 B: nothing heavy runs beside a simulator's first boot. Maestro installs before the restore, the build and the boot,
// and the boot is one foreground step after the build (no background boot).
const file = join(dirname(fileURLToPath(import.meta.url)), '..', 'workflows', 'dinoreader-ios-sim.yml');
const text = readFileSync(file, 'utf8');
const names = [...text.matchAll(/^ {6}- name: (.+)$/gm)].map((m) => m[1].trim());
const at = (name) => names.indexOf(name);

test('Install Maestro runs after Java, before the restore, the build and the boot', () => {
    const maestro = at('Install Maestro');
    assert.ok(maestro >= 0, 'Install Maestro step missing');
    assert.equal(names.filter((n) => n === 'Install Maestro').length, 1);
    assert.ok(maestro > at('Set up Java 21 (try 3)'), 'Maestro must follow the Java setup');
    assert.ok(maestro < at('Restore NuGet packages'), 'Maestro must come before the restore');
    assert.ok(maestro < at('Build the simulator app'), 'Maestro must come before the build');
    assert.ok(maestro < at('Boot an iPhone simulator'), 'Maestro must come before the boot');
});

test('the boot is one foreground step after the build', () => {
    assert.equal(names.filter((n) => n === 'Boot an iPhone simulator').length, 1);
    assert.ok(at('Boot an iPhone simulator') > at('Build the simulator app'));
    assert.doesNotMatch(text, /BG_BOOT|Start the simulator boot|simboot/);
});

test('the log-only device step is gone', () => {
    assert.ok(!names.includes('Show the booted device type and runtime'));
});
