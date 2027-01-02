// Slice 633 item 8: the flow-input check of dinoreader-ios-sim.yml.
import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { checkFlows, androidOnlyReason, runAloneReason, splitFlows, MAX_FLOWS, STALL_FLOW } from './ios-sim-flows.mjs';

const path = (name) => `.maestro/dino/${name}.yaml`;
const files = (marked = []) => ({
    exists: () => true,
    read: (flow) => (marked.includes(flow) ? '# Slice 1: title\n# run-alone: needs the first-run page\nappId: x\n' : '# Slice 1: title\nappId: x\n'),
});

test('a marked flow alone is accepted', () => {
    const one = path('ios-store-prices-retry');
    assert.deepEqual(checkFlows(one, files([one])), { flows: [one] });
});

test('a marked flow in a batch is refused with its name and reason', () => {
    const marked = path('ios-subscription-flip');
    const result = checkFlows(`${path('a')} ${marked}`, files([marked]));
    assert.match(result.error, /ios-subscription-flip\.yaml needs its own run/);
    assert.match(result.error, /needs the first-run page/);
});

test('unmarked flows in a batch are accepted, any separator', () => {
    const list = [path('a'), path('b'), path('c')];
    assert.deepEqual(checkFlows(`${list[0]},${list[1]}\n${list[2]}`, files()), { flows: list });
});

test('the marker reads only a comment line with a reason', () => {
    assert.equal(runAloneReason('# run-alone: fresh install\n'), 'fresh install');
    assert.equal(runAloneReason('# run-alone:\n'), null);
    assert.equal(runAloneReason('appId: x # run-alone: no\n'), null);
    assert.equal(runAloneReason(undefined), null);
});

test('the limits the step had before still hold', () => {
    assert.match(checkFlows('', files()).error, /no flow given/);
    assert.match(checkFlows('ios-x.yaml', files()).error, /directly under \.maestro\/dino\//);
    assert.match(checkFlows('.maestro/dino/ios-x.yml', files()).error, /directly under/);
    assert.match(checkFlows('.maestro/dino/sub/x.yaml', files()).error, /further path/);
    assert.match(checkFlows('.maestro/dino/..x.yaml', files()).error, /further path/);
    assert.match(checkFlows(path('gone'), { exists: () => false, read: () => '' }).error, /no such flow file/);
    const many = Array.from({ length: MAX_FLOWS + 1 }, (_, i) => path(`f${i}`));
    assert.match(checkFlows(many.join(' '), files()).error, /at most 12 flows/);
    assert.equal(checkFlows(many.slice(0, MAX_FLOWS).join(' '), files()).flows.length, MAX_FLOWS);
});

test('a glob or shell text in the input is only text', () => {
    assert.deepEqual(splitFlows('.maestro/dino/*.yaml;rm'), ['.maestro/dino/*.yaml;rm']);
    assert.match(checkFlows('.maestro/dino/*.yaml', { exists: () => false, read: () => '' }).error, /no such flow file/);
});

test('the ten real flows that need a fresh install carry the marker and are refused in a batch', () => {
    const names = ['ios-store-prices-retry', 'ios-store-payment-required', 'ios-subscription-flip', 'ios-store-ownership-silent', 'ios-store-ownership-silent-earlier-plan', 'ios-store-locked-shelf-buy', 'ios-store-thank-you', 'ios-store-payments-blocked', 'ios-store-purchase-finishing', 'ios-picture-swipe-back'];
    const real = { exists: existsSync, read: (flow) => readFileSync(flow, 'utf8') };
    for (const name of names) {
        const flow = path(name);
        assert.deepEqual(checkFlows(flow, real), { flows: [flow] }, name);
        assert.match(checkFlows(`${flow} ${path('ios-back-cover')}`, real).error ?? '', /needs its own run/, name);
    }
});

test('an android-only flow is refused alone and in a list, with its name and reason (Slice 825 part C)', () => {
    const marked = path('record-save-fails');
    const read = (flow) => (flow === marked ? '# Slice 1: title\n# android-only: no microphone on the simulator\nappId: x\n' : 'appId: x\n');
    for (const input of [marked, `${path('a')} ${marked}`]) {
        const result = checkFlows(input, { exists: () => true, read });
        assert.match(result.error, /record-save-fails\.yaml runs on Android only/);
        assert.match(result.error, /no microphone on the simulator/);
    }
    assert.equal(androidOnlyReason('# android-only:\n'), null);
    assert.equal(androidOnlyReason('appId: x # android-only: no\n'), null);
});

test('the real record-save-fails flow carries the android-only marker and is refused', () => {
    const real = { exists: existsSync, read: (flow) => readFileSync(flow, 'utf8') };
    assert.match(checkFlows(path('record-save-fails'), real).error ?? '', /runs on Android only/);
});

test('a release_spans run is refused with the default flow, a list or any other flow', () => {
    for (const input of [path('ios-read-back-reread-background'), `${STALL_FLOW} ${path('a')}`, path('a')]) {
        assert.match(checkFlows(input, { ...files(), releaseSpans: true }).error, /release_spans builds Release, which has no test hooks/);
    }
});

test('a release_spans run accepts the stall flow alone, and other runs are not held to it', () => {
    assert.deepEqual(checkFlows(STALL_FLOW, { ...files(), releaseSpans: true }), { flows: [STALL_FLOW] });
    assert.deepEqual(checkFlows(path('a'), { ...files(), releaseSpans: false }), { flows: [path('a')] });
});
