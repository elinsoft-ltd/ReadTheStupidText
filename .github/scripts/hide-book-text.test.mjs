import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import test from 'node:test';
import { fileURLToPath } from 'node:url';

import { HIDDEN, LINE_HIDDEN, hideBookText } from './hide-book-text.mjs';

const SCRIPT = fileURLToPath(new URL('./hide-book-text.mjs', import.meta.url));

// Sentences as the book text holds them: dialogue with straight quotes, curly quotes, nested quotes, apostrophes, a line break, Farsi, Japanese.
const SENTENCES = [
    '"Open sesame!" said Ali.',
    'He said "hello" and she said "bye" LEAKWORD',
    '\u201CCurly\u201D said the \u2018LEAKWORD\u2019 Captain.',
    'It\u2019s the captain\u2019s "LEAKWORD "inner" voice"',
    'First half LEAKWORD\nsecond half LEAKWORD2 "quoted"',
    'LEAKWORD " alone',
    '\u0639\u0644\u06CC \u06AF\u0641\u062A: "\u0628\u0627\u0632 \u0634\u0648" LEAKWORD',
    '\u300C\u3072\u3089\u3051\u3054\u307E\u300D\u3068\u30A2\u30EA\u304C\u8A00\u3063\u305F LEAKWORD',
    'line one LEAKWORD\r\nline two LEAKWORD',
];

/** The raw shapes BookBuilder prints for a sentence (AudioCoverage.AddNoClip and AddStale, with Shorten applied by the caller already). */
const shapesFor = (text) => [
    `ali-baba fa: 3 of 90 sentence(s) have no clip (first: position 4 "${text}"; position 5 "${text}")`,
    `ali-baba ja: 2 clip(s) are for text that no longer exists (first: position 7 "${text}")`,
    `ali-baba en: the book cannot be read to compare with (${text})`,
    `ali-baba en: the manifest cannot be read (${text})`,
    `ali-baba en: the manifest is for language "${text}", not "en"`,
    `ali-baba en: the app rejects the manifest (${text})`,
    `TOOL ERROR ali-baba: check-audio itself failed (InvalidOperationException: ${text})`,
];

test('no sentence text reaches the output, whatever quotes, line breaks or script it holds', () => {
    for (const sentence of SENTENCES) {
        for (const shape of shapesFor(sentence)) {
            const out = hideBookText(`${shape}\n`);
            for (const secret of ['LEAKWORD', 'Open sesame', 'said Ali', 'hello', 'bye', 'Curly', 'inner', 'second half', 'quoted', 'alone', '\u0628\u0627\u0632', '\u3072\u3089\u3051\u3054\u307E', 'line two', 'captain']) {
                assert.ok(!out.includes(secret), `${JSON.stringify(secret)} leaked from ${JSON.stringify(shape)} into ${JSON.stringify(out)}`);
            }
        }
    }
});

test('a sentence with its own quotes keeps only the book, language, count and position', () => {
    assert.equal(hideBookText('ali-baba en: 3 of 90 sentence(s) have no clip (first: position 4 ""Open sesame!" said Ali."; position 5 "x")'),
        `ali-baba en: 3 of 90 sentence(s) have no clip (first: position 4 ${HIDDEN})`);
    assert.equal(hideBookText('ali-baba en: 2 clip(s) are for text that no longer exists (first: position 9 "a")'),
        `ali-baba en: 2 clip(s) are for text that no longer exists (first: position 9 ${HIDDEN})`);
});

test('the lines of a sentence that ran over a line break are hidden whole, even when they look like a message', () => {
    const out = hideBookText('ali-baba en: 1 of 9 sentence(s) have no clip (first: position 1 "He said:\nthe wolf: ran away"\nhe said: hello\n');
    assert.deepEqual(out.split('\n'), [`ali-baba en: 1 of 9 sentence(s) have no clip (first: position 1 ${HIDDEN})`, LINE_HIDDEN, LINE_HIDDEN, '']);
});

test('every message BookBuilder prints without text passes unchanged', () => {
    const lines = [
        'ali-baba fa: no audio pack: audio/fa/manifest.json is missing',
        'ali-baba fa: the manifest is a pointer, not the file: run node tools/dino/content/content.mjs pull --dir content/dino --include "content/dino/*/audio/*/manifest.json" first',
        'ali-baba fa: 2 position(s) have more than one manifest entry (first: 3, 4); an orphan or conflicting clip',
        'ali-baba fa: 2 clip file(s) the manifest names are missing (first: 0001.m4a, (an entry with no clip name))',
        'ali-baba fa: 1 clip file(s) are empty (zero length) (first: 0002.m4a)',
        'ali-baba fa: audio-cast.json has no audioPacks record for this language: run build-audio',
        'ali-baba fa: audio-cast.json lists no listening track length for this language: run build-audio, then build-listen',
        'ali-baba fa: the listening track audio/fa/listen-fa-v3.m4a is missing: run build-listen on the PC and commit it',
        'ali-baba fa: the listening track audio/fa/listen-fa-v3.m4a is empty: run build-listen on the PC and commit it',
        'ali-baba fa: the listening track audio/fa/listen-fa-v3-t2.m4a is missing: run build-listen on the PC and commit it',
        'ali-baba fa: the clips changed since the pack record (version 3) and its listening track were made: run build-audio, then build-listen',
        'ali-baba fa: the live store lists no audio pack',
        'ali-baba fa: the live pack has no manifest.json',
        'ali-baba: not in the live store list',
        'ali-baba: the live store has v2, behind content/dino/ali-baba/book.json v3',
        'check-audio failed on 2 book(s): a tool error, not a manifest problem.',
        'No audio manifest found to check (a mistyped book name, or the manifests are not pulled: run node tools/dino/content/content.mjs pull --dir content/dino --include "content/dino/*/audio/*/manifest.json").',
        'All 14 audio manifests line up with the sentences the app reads.',
        '3 of 14 audio manifest(s) do not line up.',
        'status=2',
        'status=lfs',
    ];
    assert.equal(hideBookText(`${lines.join('\n')}\n`), `${lines.join('\n')}\n`);
});

test('a TOOL ERROR keeps the book and the exception type only, and an unknown line is hidden', () => {
    assert.equal(hideBookText('TOOL ERROR ali-baba: check-audio itself failed (JsonException: bad "text" at line 3)'),
        `TOOL ERROR ali-baba: check-audio itself failed (JsonException: ${HIDDEN})`);
    assert.equal(hideBookText('Unhandled exception. System.Exception: the sentence'), LINE_HIDDEN);
    assert.equal(hideBookText('ali-baba fa: something new with "a quote"'), LINE_HIDDEN);
    assert.equal(hideBookText('ali-baba fa: a new message with no quote at all'), LINE_HIDDEN);
});

test('Slice 648 E: the preview commands keep book, language and counts and hide every other word', () => {
    const text = ['preview bee: 2 pages', 'preview bee [fa]: no manifest.json of the pack ("Once upon a time")', 'built bee preview v4 (2 pages)', 'built bee preview audio fa v2 (1234 bytes)'].join('\n');
    assert.equal(hideBookText(text), ['preview bee: 2 pages', `preview bee [fa]: ${HIDDEN}`, 'built bee preview v4 (2 pages)', 'built bee preview audio fa v2 (1234 bytes)'].join('\n'));
});

test('Slice 648 E: the real proof lines of PreviewPack.Prove pass whole; the same line with extra words is hidden whole', () => {
    const real = [
        'preview bee: 2 pages: the book has 2 page(s), a preview needs more',
        'preview bee: 3 pages: piece 4 of a later page is in the cut',
        'preview bee: 2 pages: [fa] the cut has 0 spoken pieces, the whole book 31',
        'preview bee: 2 pages: [fa] spoken piece 1 of the cut differs from the whole book\'s (position)',
        'preview bee: 3 pages: [pt-BR] spoken piece 7 of the cut differs from the whole book\'s (text hash; length 41 in the whole book, 40 in the cut; source length 38 and 38)',
        'preview bee: 2 pages: [de] the title, ending or now-story line of the cut differs from the whole book\'s',
    ];
    assert.equal(hideBookText(real.join('\n')), real.join('\n'));
    const extra = ['preview bee: 2 pages: piece 4 of a later page is in the cut "Open sesame"', 'preview bee: 2 pages: [fa] spoken piece 1 of the cut differs from the whole book\'s (position) Open sesame', 'preview bee: 2 pages: [fa] a new message with words'];
    assert.equal(hideBookText(extra.join('\n')), extra.map(() => LINE_HIDDEN).join('\n'));
});

test('a CRLF input keeps its line endings and an empty line stays empty', () => {
    assert.equal(hideBookText('status=1\r\n\r\nnew thing\r\n'), `status=1\r\n\r\n${LINE_HIDDEN}\r\n`);
});

test('the command reads stdin, writes the hidden text and exits 0 with the status line through', () => {
    const input = 'ali-baba fa: 1 of 2 sentence(s) have no clip (first: position 1 "secret")\nstatus=1\n';
    const result = spawnSync(process.execPath, [SCRIPT], { input, encoding: 'utf8' });
    assert.equal(result.status, 0);
    assert.equal(result.stdout, `ali-baba fa: 1 of 2 sentence(s) have no clip (first: position 1 ${HIDDEN})\nstatus=1\n`);
});
