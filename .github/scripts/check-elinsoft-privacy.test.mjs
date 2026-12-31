import test from 'node:test';
import assert from 'node:assert/strict';

import { createServer } from 'node:http';

import { LIVE_TIMEOUT_MS, comparePolicies, decodeEntities, extractPolicy, main } from './check-elinsoft-privacy.mjs';

const OURS = `<!DOCTYPE html><html><head><title>x</title><style>p{}</style></head><body>
<h1>Privacy &mdash; Dino</h1>
<p class="eff"><strong>Effective date:</strong> 25 December 2026</p>
<p class="lede">The app (&ldquo;Dino&rdquo;) is for children &amp; grown-ups.</p>
<h2>Contact</h2>
<p>Send it by email to
<a href="mailto:a@b.c">a@b.c</a>.</p>
<ul><li>First &ndash; one</li><li>Second&rsquo;s two</li></ul>
<footer>&copy; 2026 <a href="./">Dino</a></footer></body></html>`;

const LIVE = `<html><body><header><a>Home</a></header><main><h1 data-astro-cid-x>Privacy</h1><div class="prose" data-astro-cid-x>
<p data-astro-cid-x><strong data-astro-cid-x>Effective date:</strong> 25 December 2026</p>
<p data-astro-cid-x>The app (“Dino”) is for children &#38; grown-ups.</p><h2 data-astro-cid-x>Contact</h2>
<p data-astro-cid-x>Send it by email to<a href="mailto:a@b.c" data-astro-cid-x>a@b.c</a>.</p>
<ul><li>First – one</li><li>Second’s two</li></ul><div>inner</div></div></main><footer>site footer</footer></body></html>`;

const ours = () => extractPolicy(OURS);
const live = (html = LIVE) => extractPolicy(html, { prose: true });

test('entities are decoded, named and numeric', () => {
    assert.equal(decodeEntities('&mdash;&rsquo;&amp;&#38;&#x2013;&unknown;'), '—’&&–&unknown;');
});

test('a live copy with an extra paragraph is not equal', () => {
    const result = comparePolicies(ours(), live());
    assert.equal(result.ok, false, 'the live copy has an extra "inner" paragraph');
});

test('pages that differ only in whitespace, entities, attributes and chrome are equal', () => {
    const same = comparePolicies(ours(), live(LIVE.replace('<div>inner</div>', '')));
    assert.deepEqual(same.ok, true, same.message);
});

test('a live server that never answers ends as "privacy check failed" with exit code 1, within the limit', async () => {
    const server = createServer(() => {}); // accepts the request and never answers
    await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
    const errors = [];
    const original = console.error;
    console.error = (line) => errors.push(line);
    const started = Date.now();
    try {
        const code = await main([`http://127.0.0.1:${server.address().port}/`], 200);
        assert.equal(code, 1);
    } finally {
        console.error = original;
        server.closeAllConnections();
        await new Promise((resolve) => server.close(resolve));
    }
    assert.ok(Date.now() - started < 5000, 'the check must not hang');
    assert.match(errors.join('\n'), /^privacy check failed: .*within 200 ms/);
    assert.equal(LIVE_TIMEOUT_MS, 30_000);
});

test('a live server that sends the headers and then stalls the body ends as "privacy check failed" with exit code 1', async () => {
    const server = createServer((request, response) => {
        response.writeHead(200, { 'content-type': 'text/html' });
        response.write('<html><body><p>partial'); // the headers and a part of the body, then nothing
    });
    await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
    const errors = [];
    const original = console.error;
    console.error = (line) => errors.push(line);
    const started = Date.now();
    try {
        const code = await main([`http://127.0.0.1:${server.address().port}/`], 200);
        assert.equal(code, 1);
    } finally {
        console.error = original;
        server.closeAllConnections();
        await new Promise((resolve) => server.close(resolve));
    }
    assert.ok(Date.now() - started < 5000, 'the check must not hang');
    assert.match(errors.join('\n'), /^privacy check failed: .*within 200 ms/);
});

test('a changed date fails', () => {
    const result = comparePolicies(ours(), live(LIVE.replace('<div>inner</div>', '').replace('25 December', '10 December')));
    assert.equal(result.ok, false);
    assert.match(result.message, /effective date differs.*25 December 2026.*10 December 2026/);
});

test('a changed paragraph fails and is the one named', () => {
    const result = comparePolicies(ours(), live(LIVE.replace('<div>inner</div>', '').replace('Second’s two', 'Second’s three')));
    assert.equal(result.ok, false);
    assert.match(result.message, /^paragraph 5 differs/);
    assert.match(result.message, /Second’s two/);
    assert.match(result.message, /Second’s three/);
});

test('a missing and an extra paragraph fail', () => {
    const base = LIVE.replace('<div>inner</div>', '');
    const missing = comparePolicies(ours(), live(base.replace('<li>Second’s two</li>', '')));
    assert.equal(missing.ok, false);
    assert.match(missing.message, /paragraph 5 differs[\s\S]*live: \(none\)/);
    const extra = comparePolicies(ours(), live(base.replace('</ul>', '</ul><p>More.</p>')));
    assert.equal(extra.ok, false);
    assert.match(extra.message, /paragraph 6 differs[\s\S]*repo: \(none\)/);
});

test('a page with no policy text fails', () => {
    assert.equal(comparePolicies(ours(), live('<html><body><main>nothing</main></body></html>')).ok, false);
    assert.match(comparePolicies(ours(), live('<html></html>')).message, /no policy text/);
    assert.equal(comparePolicies(extractPolicy('<body></body>'), live()).ok, false);
});

test('the footer and the heading are not policy text', () => {
    assert.deepEqual(ours().paragraphs.at(-1), 'Second’s two');
    assert.equal(ours().date, '25 December 2026');
});
