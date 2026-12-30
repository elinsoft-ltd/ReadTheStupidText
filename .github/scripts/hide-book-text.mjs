#!/usr/bin/env node
/**
 * Slice 675 part C4: the books leave the public repository, and the logs of a public repository are public. BookBuilder's checks quote a
 * book's sentences in their messages (`position 12 "Once upon a time..."`) and carry file content in exception messages, so a workflow pipes
 * those messages through this filter: stdin to stdout.
 *
 * It fails closed: a line is kept only when it matches a message BookBuilder itself prints (AudioCoverage.cs, AudioAlignment.cs,
 * LiveAudioCheck.cs, ListenTrackFiles.cs, the summary lines), and then only its safe parts survive (book, language, position and
 * clip numbers, counts, versions, fixed wording). Everything after a quote, after an exception message and every other line (a sentence
 * that ran over a line break, a stack trace, anything new) becomes `<line hidden ...>`. Run BookBuilder check-audio on the PC to read the text.
 * A `status=<word>` line passes (a workflow reads it); the command's exit code is always 0, the workflow keeps the checked command's own.
 *
 * Usage: dotnet run ... check-audio 2> "$RUNNER_TEMP/err.txt" || status=$?; node .github/scripts/hide-book-text.mjs < "$RUNNER_TEMP/err.txt" >&2
 */

import { readFileSync } from 'node:fs';

import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';

export const HIDDEN = '<text hidden>';
export const LINE_HIDDEN = '<line hidden: not a known check message>';
const STDIN_FD = 0;

const STEM = '[a-z0-9][a-z0-9-]*';
const LANG = '[A-Za-z]{2,3}(?:-[A-Za-z0-9]+)?';
const FILE = '(?:[A-Za-z0-9_-]+\\.[A-Za-z0-9]{2,4}|\\(an entry with no clip name\\))';
const REST = '[^\\n]*';

/** Messages that are fixed wording plus numbers and names of a shape that cannot carry a sentence: kept whole. */
const KEEP = [
    new RegExp(`^no audio pack: audio/${LANG}/manifest\\.json is missing$`),
    /^the manifest is a pointer, not the file: run node tools\/dino\/content\/content\.mjs pull --dir content\/dino --include "content\/dino\/\*\/audio\/\*\/manifest\.json" first$/, // Slice 675 part D wording
    /^audio-cast\.json has no audioPacks record for this language: run build-audio$/,
    /^audio-cast\.json lists no listening track length for this language: run build-audio, then build-listen$/,
    new RegExp(`^the listening track audio/${LANG}/listen-${LANG}-v\\d+(?:-t\\d+)?\\.m4a is (?:missing|empty): run build-listen on the PC and commit it$`),
    /^the clips changed since the pack record \(version \d+\) and its listening track were made: run build-audio, then build-listen$/,
    /^\d+ position\(s\) have more than one manifest entry \(first: \d+(?:, \d+)*\); an orphan or conflicting clip$/,
    new RegExp(`^\\d+ clip file\\(s\\) (?:the manifest names are missing|are empty \\(zero length\\)) \\(first: ${FILE}(?:, ${FILE})*\\)$`),
    /^the live store lists no audio pack$/,
    /^the live pack has no manifest\.json$/,
];

/** Messages that end in free text: `[pattern, render]`, the pattern captures only the safe parts, the rest of the line is dropped. */
const CUT = [
    [/^(\d+) of (\d+) sentence\(s\) have no clip \(first: position (\d+) "[^\n]*$/, (a, b, c) => `${a} of ${b} sentence(s) have no clip (first: position ${c} ${HIDDEN})`],
    [/^(\d+) clip\(s\) are for text that no longer exists \(first: position (\d+) "[^\n]*$/, (a, b) => `${a} clip(s) are for text that no longer exists (first: position ${b} ${HIDDEN})`],
    [/^the book cannot be read to compare with \([^\n]*$/, () => `the book cannot be read to compare with (${HIDDEN})`],
    [/^the manifest cannot be read \([^\n]*$/, () => `the manifest cannot be read (${HIDDEN})`],
    [/^the manifest is for language "[^\n]*$/, () => `the manifest is for language ${HIDDEN}`],
    [/^the app rejects the manifest \([^\n]*$/, () => `the app rejects the manifest (${HIDDEN})`],
];

const PREFIXED = new RegExp(`^(${STEM} ${LANG}): (${REST})$`);

/** Lines that are whole: no book-and-language prefix. */
const WHOLE = [
    [new RegExp(`^TOOL ERROR (${STEM}): check-audio itself failed \\(([A-Za-z_][A-Za-z0-9_.]*): ${REST}$`), (stem, type) => `TOOL ERROR ${stem}: check-audio itself failed (${type}: ${HIDDEN})`],
    [new RegExp(`^(${STEM}): not in the live store list$`), (stem) => `${stem}: not in the live store list`],
    [new RegExp(`^(${STEM}): the live store has v(\\d+), behind content/dino/(${STEM})/book\\.json v(\\d+)$`), (stem, live, again, repo) => (again === stem ? `${stem}: the live store has v${live}, behind content/dino/${stem}/book.json v${repo}` : null)],
    [/^check-audio failed on (\d+) book\(s\): a tool error, not a manifest problem\.$/, (n) => `check-audio failed on ${n} book(s): a tool error, not a manifest problem.`],
    [/^(No audio manifest found to check \(a mistyped book name, or the manifests are not pulled: run node tools\/dino\/content\/content\.mjs pull --dir content\/dino --include "content\/dino\/\*\/audio\/\*\/manifest\.json"\)\.)$/, (line) => line],
    [/^All (\d+) audio manifests line up with the sentences the app reads\.$/, (n) => `All ${n} audio manifests line up with the sentences the app reads.`],
    [/^(\d+) of (\d+) audio manifest\(s\) do not line up\.$/, (a, b) => `${a} of ${b} audio manifest(s) do not line up.`],
    [/^(status=[A-Za-z0-9_-]+)$/, (line) => line],
    // Slice 648 part E: the preview commands (preview-needs, build-preview) name the book, language and counts; whatever follows a language is hidden.
    [new RegExp(`^preview (${STEM}): (\\d+) pages$`), (stem, pages) => `preview ${stem}: ${pages} pages`],
    [new RegExp(`^preview (${STEM}) \\[(${LANG})\\]: ${REST}$`), (stem, language) => `preview ${stem} [${language}]: ${HIDDEN}`],
    // The proof lines of PreviewPack.Prove, exactly as it prints them (stem, page count, language code, positions and lengths only); a line with any other word stays hidden whole.
    [new RegExp(`^(preview ${STEM}: \\d+ pages: (?:the book has \\d+ page\\(s\\), a preview needs more|piece \\d+ of a later page is in the cut|\\[${LANG}\\] (?:the cut has \\d+ spoken pieces, the whole book \\d+|spoken piece \\d+ of the cut differs from the whole book's \\((?:position|text hash; length \\d+ in the whole book, \\d+ in the cut; source length \\d+ and \\d+)\\)|the title, ending or now-story line of the cut differs from the whole book's)))$`), (line) => line],
    [new RegExp(`^built (${STEM}) preview v(\\d+) \\((\\d+) pages\\)$`), (stem, version, pages) => `built ${stem} preview v${version} (${pages} pages)`],
    [new RegExp(`^built (${STEM}) preview audio (${LANG}) v(\\d+) \\((\\d+) bytes\\)$`), (stem, language, version, bytes) => `built ${stem} preview audio ${language} v${version} (${bytes} bytes)`],
];

/** The safe form of a message after `<book> <language>: `, or null when it is not a known message. */
function safeGap(gap) {
    if (KEEP.some((pattern) => pattern.test(gap))) return gap;
    for (const [pattern, render] of CUT) {
        const match = pattern.exec(gap);
        if (match) return render(...match.slice(1));
    }
    return null;
}

function safeLine(line) {
    const prefixed = PREFIXED.exec(line);
    if (prefixed) {
        const gap = safeGap(prefixed[2]);
        if (gap !== null) return `${prefixed[1]}: ${gap}`;
    }
    for (const [pattern, render] of WHOLE) {
        const match = pattern.exec(line);
        const rendered = match ? render(...match.slice(1)) : null;
        if (rendered !== null) return rendered;
    }
    return null;
}

/** Pure: the text with every line that is not a known BookBuilder message (or that carries a sentence) hidden. */
export function hideBookText(text) {
    return text.split('\n').map((line) => {
        const body = line.endsWith('\r') ? line.slice(0, -1) : line;
        if (body === '') return line;
        return `${safeLine(body) ?? LINE_HIDDEN}${line.endsWith('\r') ? '\r' : ''}`;
    }).join('\n');
}

if (isEntryPoint(import.meta.url)) process.stdout.write(hideBookText(readFileSync(STDIN_FD, 'utf8')));
