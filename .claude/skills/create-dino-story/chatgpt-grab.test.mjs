// Slice 541: chatgpt-grab.js run against a hand-made page (no browser, no timers: the clock moves when the script waits).
import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import vm from 'node:vm';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const source = readFileSync(join(here, 'chatgpt-grab.js'), 'utf8');
const PROMPT = 'Draw the pigs by the  brick house';

const picture = (width, src = 'https://chatgpt.com/img/1', complete = true) => ({ src, naturalWidth: width, complete });

// state: composer enabled?, file input present?, attached thumbnails, user messages, assistant turn(s), stop button, page text.
function page(overrides = {}) {
  const state = {
    composerEnabled: true, fileInput: true, thumbnails: 1, users: 0, assistant: null, streaming: false, text: '', login: false,
    onSend: null, typed: null, blockInsert: false, account: 'Alpha', accounts: ['Alpha', 'Beta'], menuOpen: false, notices: [], ...overrides,
  };
  const box = {
    disabled: false, innerText: '', getAttribute: () => (state.composerEnabled ? null : 'true'),
    focus: () => { }, closest: sel => (sel === 'form' ? { querySelectorAll: s => (/button/.test(s) ? formButtons(s) : Array.from({ length: state.thumbnails }, (_, i) => picture(40, 'https://chatgpt.com/attached/' + i))) } : null),
  };
  const send = { disabled: false, offsetParent: {}, getAttribute: () => 'Send', click: () => { state.sent = true; if (state.onSend) state.onSend(state); } };
  // A "Send" button outside the composer form (a dialog); clicking it sends nothing.
  const foreignSend = { disabled: false, offsetParent: {}, getAttribute: () => 'Send', click: () => { state.foreignClicked = true; } };
  // The composer form's buttons, as measured live: the real Send is the only submit button; the others are plain buttons.
  const formButtons = s => (/type="submit"/.test(s) ? (state.sendMode === 'form' || state.sendMode === 'dialog' ? [send] : []) : (state.sendMode === 'dialog' && /aria-label="Send"/.test(s) ? [send] : []));
  const pageSends = () => (state.sendMode === 'dialog' ? [foreignSend, send] : (state.sendMode === 'form' ? [] : [send]));
  // Measured live: two "Open profile menu" buttons (a hidden empty one first); the profile menu's first row opens a submenu of "<name> / <email>" rows.
  const hiddenProfile = { disabled: false, innerText: '', offsetWidth: 0, offsetHeight: 0, getAttribute: () => null, dispatchEvent: () => { }, click: () => { } };
  const profile = {
    disabled: false, get innerText() { if (state.loadingLeft > 0) { state.loadingLeft--; return 'Loading profile\nBS'; } if (state.pending && state.delayReads-- <= 0) { state.account = state.pending; state.pending = null; } return state.profileText !== undefined ? state.profileText : ((state.buttonAlias && state.buttonAlias[state.account]) || state.account) + '\nFree'; }, offsetWidth: 10, offsetHeight: 10,
    getAttribute: a => (a === 'aria-label' ? state.profileLabel || null : (a === 'title' ? state.profileTitle || null : null)),
    get childNodes() { return state.profileChildren || []; }, get textContent() { return (state.profileChildren || []).map(n => n.textContent).join(''); },
    dispatchEvent: () => { }, click: () => { if (state.stuckMenu && state.menuOpen) return; state.menuOpen = state.menuOpen ? 0 : 1; if (!state.menuOpen) state.closedByProfile = (state.closedByProfile || 0) + 1; },
  };
  const trigger = () => ({ get innerText() { return state.triggerText !== undefined ? state.triggerText : (state.triggerName || state.account) + ' / Free'; }, offsetWidth: 10, getAttribute: a => (a === 'aria-haspopup' ? 'menu' : null), dispatchEvent: () => { }, click: () => { state.menuOpen = 2; } });
  // state.mark: the menu marks the current account's row (aria-checked).
  const row = name => ({ innerText: name + ' / ' + name.toLowerCase().replace(/\s/g, '') + '@mail.com', offsetWidth: 10, getAttribute: a => (a === 'aria-checked' && state.mark && state.account === name ? 'true' : null), dispatchEvent: () => { }, click: () => { if (state.rowNoop) return; if (state.delayReads) { state.pending = name; } else { state.account = name; } if (state.loadingReads) state.loadingLeft = state.loadingReads; state.menuOpen = 0; } });
  const document = {
    body: { get innerText() { return state.text; }, appendChild: () => { }, dispatchEvent: () => { }, click: () => { state.bodyPressed = (state.bodyPressed || 0) + 1; if (state.stuckMenu && !state.stickyBody) state.menuOpen = 0; } },
    execCommand: (cmd, _ui, value) => {
      if (cmd === 'selectAll') { state.selected = true; box.innerText = state.blockInsert ? box.innerText : ''; }
      if (cmd === 'insertText' && !state.blockInsert) box.innerText = value;
      return true;
    },
    querySelector: sel => {
      if (/prompt-textarea/.test(sel)) return box;
      if (/type=file/.test(sel)) return state.fileInput ? {} : null;
      // sendMode 'aria': only <button aria-label="Send"> matches; 'form': nothing in the document matches, only the form's submit button.
      if (state.sendMode && /aria-label="Send/.test(sel)) return state.sendMode === 'aria' && /aria-label="Send"\]/.test(sel) ? send : null;
      if (/send-button/.test(sel)) return send;
      if (/stop-button/.test(sel)) return state.streaming ? {} : null;
      if (/login-button/.test(sel)) return state.login ? {} : null;
      if (/accounts-profile-button/.test(sel)) return profile;
      return null;
    },
    querySelectorAll: sel => {
      if (/aria-label="Send"/.test(sel)) return pageSends();
      if (/Open profile menu/.test(sel)) return [hiddenProfile, profile];
      if (/role="menu"/.test(sel)) return state.menuOpen === 2 ? state.accounts.map(row) : (state.menuOpen === 1 ? [...(state.rowsBefore || []), trigger()] : (state.foreignMenu || []));
      if (/role="dialog"/.test(sel)) return state.notices.map(n => ({ innerText: n.text, closest: s => (n.sidebar && /nav/.test(s) ? {} : null) }));
      if (/author-role="user"/.test(sel)) return state.userNodes || Array.from({ length: state.users }, () => ({}));
      if (/author-role="assistant"/.test(sel)) return state.assistants || (state.assistant ? [state.assistant] : []);
      return [];
    },
    createElement: () => ({ click() { state.downloaded = { href: this.href, name: this.download }; }, remove() { } }),
  };
  return { state, document, box };
}

const assistantTurn = (words, pictures = []) => ({ innerText: words, closest: () => null, querySelectorAll: sel => (sel === 'img' ? pictures : []) });

function load(p, extra = {}) {
  const clock = { now: 1000000 };
  const window = extra.window || { location: { href: 'https://chatgpt.com/c/abc' } };
  const stored = {};
  const context = {
    window, document: p.document, Promise, console, Math, Array, String, Number, Blob,
    PointerEvent: class { constructor(type) { this.type = type; } }, MouseEvent: class { constructor(type) { this.type = type; } },
    Date: { now: () => clock.now },
    setTimeout: (fn, ms) => { clock.now += ms; fn(); return 0; },
    localStorage: { setItem: (k, v) => { stored[k] = v; } },
    sessionStorage: extra.session || { getItem: () => null, setItem: () => { } },
    URL: { createObjectURL: () => 'blob:chatgpt' },
    ...extra,
  };
  const result = vm.runInNewContext(source, context);
  return { window, stored, result, clock };
}

test('the file stores itself in localStorage, and chatgpt-draw.md names the same version', () => {
  const { stored, result } = load(page());
  const version = stored.chatver;
  assert.match(version, /^[0-9a-f]{8}$/);
  assert.equal(result, 'ready ' + version);
  assert.match(stored.chatsrc, /^\(function chatMain\(\)/);
  const agent = readFileSync(join(here, '..', '..', 'agents', 'chatgpt-draw.md'), 'utf8');
  assert.ok(agent.includes(`localStorage.chatver==='${version}'`), `chatgpt-draw.md helper check must name the hash of chatgpt-grab.js: ${version}`);
});

test('the extension loads chatgpt-grab.js into the page world of every chatgpt.com tab, and still loads gemini-grab.js', () => {
  const manifest = JSON.parse(readFileSync(join(here, 'manifest.json'), 'utf8'));
  assert.equal(manifest.manifest_version, 3);
  const entry = manifest.content_scripts.find(s => s.js.includes('chatgpt-grab.js'));
  assert.deepEqual(entry.matches, ['https://chatgpt.com/*']);
  assert.equal(entry.world, 'MAIN');
  assert.equal(entry.run_at, 'document_start');   // Slice 612: before ChatGPT's own scripts, so the fetch wrapper sees every upload call
  assert.ok(!entry.all_frames);
  assert.ok(manifest.content_scripts.some(s => s.js.includes('gemini-grab.js') && s.matches.includes('https://gemini.google.com/*')));
});

test('no key events anywhere in the helper', () => {
  assert.ok(!/KeyboardEvent|keydown|keyup|keypress|dispatchKey|sendKeys|\.type\(/i.test(source));
});

test('a stale banner never makes draw LIMIT: a plain text reply with a limit banner on the page is TEXT (review #1); a banner alone at the timeout is NOT DRAWN (review #2)', async () => {
  const banner = [{ text: "You're out of images. Try again tomorrow at 9:41 PM." }];
  const texted = page({ notices: banner, onSend: s => { s.users = 1; s.assistant = assistantTurn('Here is a description of the scene.', []); } });
  assert.match(await load(texted).window.__chatgptDraw(PROMPT, 1), /^TEXT: Here is a description/);
  const silent = page({ notices: banner, onSend: s => { s.users = 1; } });
  const answer = await load(silent).window.__chatgptDraw(PROMPT, 1);
  assert.doesNotMatch(answer, /^LIMIT/);
});

test('a limit in the new reply is LIMIT even while the stop button still shows (review #3)', async () => {
  const text = "You're out of images. Try again tomorrow at 9:41 PM.";
  const p = page({ streaming: true, onSend: s => { s.users = 1; s.assistant = assistantTurn(text); } });
  assert.match(await load(p).window.__chatgptDraw(PROMPT, 1), /^LIMIT: You're out of images/);
});

test('health: OK, LOADING, SIGNED OUT, LIMIT', () => {
  assert.equal(load(page()).window.__chatgptHealth(), 'OK');
  assert.equal(load(page({ composerEnabled: false })).window.__chatgptHealth(), 'LOADING');
  assert.equal(load(page({ login: true })).window.__chatgptHealth(), 'SIGNED OUT');
  assert.match(load(page({ notices: [{ text: 'Image generation limit reached, try later' }] })).window.__chatgptHealth(), /^OK \| NOTICE: Image generation limit/);
});

test('ready: READY at once, LOADING <s> when the composer never comes within one call', async () => {
  assert.equal(await load(page()).window.__chatgptReady(), 'READY');
  const slow = load(page({ composerEnabled: false }));
  assert.match(await slow.window.__chatgptReady(), /^LOADING \d+$/);
});

test('attached counts the composer thumbnails', () => {
  assert.equal(load(page({ thumbnails: 2 })).window.__chatgptAttached(), 2);
});

test('draw refuses a chat that already has a message, a composer not ready, and too few pictures; nothing is sent', async () => {
  for (const [overrides, pattern] of [[{ users: 1 }, /already has a message/], [{ composerEnabled: false }, /composer not ready/], [{ thumbnails: 0 }, /0 picture\(s\) attached, expected 1/]]) {
    const p = page(overrides);
    assert.match(await load(p).window.__chatgptDraw(PROMPT, 1), new RegExp('^REFUSED: .*' + pattern.source));
    assert.ok(!p.state.sent);
  }
});

test('draw refuses when the composer text differs from the prompt', async () => {
  const p = page({ blockInsert: true });
  assert.equal(await load(p).window.__chatgptDraw(PROMPT, 1), 'REFUSED: prompt differs');
  assert.ok(!p.state.sent);
});

test('draw without a new user message is UNCONFIRMED', async () => {
  const p = page();
  assert.match(await load(p).window.__chatgptDraw(PROMPT, 1), /^UNCONFIRMED/);
});

test('draw finds the live send button: <button type="submit" aria-label="Send"> by its label, or as the composer form\'s submit button', async () => {
  for (const sendMode of ['aria', 'form']) {
    const p = page({ sendMode, onSend: s => { s.users = 1; s.assistant = assistantTurn('', [picture(1024)]); } });
    assert.equal(await load(p).window.__chatgptDraw(PROMPT, 1), 'READY | chat=https://chatgpt.com/c/abc', sendMode);
    assert.ok(p.state.sent, sendMode);
  }
});

test('draw clicks the composer form\'s own Send, never a page-level "Send" button outside the form (a dialog)', async () => {
  const p = page({ sendMode: 'dialog', onSend: s => { s.users = 1; s.assistant = assistantTurn('', [picture(1024)]); } });
  assert.equal(await load(p).window.__chatgptDraw(PROMPT, 1), 'READY | chat=https://chatgpt.com/c/abc');
  assert.ok(p.state.sent);
  assert.ok(!p.state.foreignClicked);
});

test('draw: sent, new message, picture appears -> READY with the chat url (whitespace in the prompt is normalised)', async () => {
  const p = page({ onSend: s => { s.users = 1; s.assistant = assistantTurn('', [picture(1024)]); } });
  assert.equal(await load(p).window.__chatgptDraw(PROMPT, 1), 'READY | chat=https://chatgpt.com/c/abc');
});

test('a thumbnail-sized image in the answer is not a picture; the wait ends WAITING, and resume sends nothing', async () => {
  const p = page({ streaming: true, onSend: s => { s.users = 1; s.assistant = assistantTurn('', [picture(40)]); } });
  const { window } = load(p);
  assert.match(await window.__chatgptDraw(PROMPT, 1), /^WAITING/);
  p.state.sent = false;
  assert.match(await window.__chatgptResume(), /^(WAITING|NOT DRAWN)/);
  assert.ok(!p.state.sent);
});

test('resume refuses when nothing was sent from this page', async () => {
  assert.match(await load(page()).window.__chatgptResume(), /^REFUSED/);
});

test('an answer in words and no picture ends as TEXT with the first 200 characters', async () => {
  const words = 'I cannot make that picture. ' + 'x'.repeat(300);
  const p = page({ onSend: s => { s.users = 1; s.assistant = assistantTurn(words); } });
  const { window } = load(p);
  let answer = await window.__chatgptDraw(PROMPT, 1);
  for (let i = 0; i < 6 && !answer.startsWith('TEXT'); i++) answer = await window.__chatgptResume();
  assert.ok(answer.startsWith('TEXT: I cannot make that picture.'));
  assert.equal(answer.length, 'TEXT: '.length + 200);
});

test('grab fetches the newest picture as a blob, starts a download and returns mime and bytes', async () => {
  const bytes = new Uint8Array(1234);
  const p = page({ assistant: assistantTurn('', [picture(1024, 'https://chatgpt.com/img/real')]) });
  let fetched;
  const fetchStub = async (url, options) => { fetched = { url, options }; return { ok: true, blob: async () => new Blob([bytes], { type: 'image/png' }) }; };
  const { window } = load(p, { fetch: fetchStub });
  assert.equal(await window.__chatgptGrab(), 'image/png 1234');
  assert.equal(fetched.url, 'https://chatgpt.com/img/real');
  assert.equal(fetched.options.credentials, 'include');
  assert.match(p.state.downloaded.name, /^chatgpt-\d+\.png$/);
});

test('grab with no picture says MISSING', async () => {
  assert.match(await load(page({ assistant: assistantTurn('words') })).window.__chatgptGrab(), /^MISSING/);
});

test('account reads the profile button; switch clicks the other account row and answers the account now shown (Slice 535)', async () => {
  const p = page();
  const { window } = load(p);
  assert.equal(window.__chatgptAccount(), 'Alpha');
  assert.equal(await window.__chatgptSwitchAccount('Alpha'), 'ACCOUNT Alpha');
  assert.equal(p.state.menuOpen, false);
  assert.equal(await window.__chatgptSwitchAccount('beta'), 'ACCOUNT Beta');
  assert.equal(window.__chatgptAccount(), 'Beta');
  assert.ok(!p.state.sent, 'a switch never sends');
});

test('switch to an account the menu does not list says MISSING', async () => {
  assert.match(await load(page()).window.__chatgptSwitchAccount('nobody'), /^MISSING: account row nobody/);
});

test('limit text: health answers LIMIT with the reset time but a banner never stops a send (Slice 614); an answer in words with the limit text is LIMIT', async () => {
  const text = "You're out of images. Try again tomorrow at 9:41 PM.";
  const blocked = page({ notices: [{ text }] });
  assert.match(load(blocked).window.__chatgptHealth(), /^OK \| NOTICE: .*out of images.*9:41 PM\.?$/);
  const draw = await load(blocked).window.__chatgptDraw(PROMPT, 1);
  assert.ok(blocked.state.sent, 'the prompt was sent although a banner showed');
  assert.doesNotMatch(draw, /^LIMIT: (?!.*out of images)/);
  const answered = page({ onSend: s => { s.users = 1; s.assistant = assistantTurn(text); } });
  assert.match(await load(answered).window.__chatgptDraw(PROMPT, 1), /^LIMIT: You're out of images/);
});

test('limit words only in the page text or the sidebar are not a limit (finding 5)', async () => {
  const text = "You're out of images. Try again tomorrow at 9:41 PM.";
  assert.equal(load(page({ text })).window.__chatgptHealth(), 'OK');
  assert.equal(load(page({ notices: [{ text, sidebar: true }] })).window.__chatgptHealth(), 'OK');
});

test('READY needs a finished image that has stopped changing; a still-loading or still-streaming image is not READY (finding 2)', async () => {
  const loading = page({ onSend: s => { s.users = 1; s.assistant = assistantTurn('', [picture(1024, 'https://chatgpt.com/img/1', false)]); } });
  assert.match(await load(loading).window.__chatgptDraw(PROMPT, 1), /^WAITING/);
  const streaming = page({ streaming: true, onSend: s => { s.users = 1; s.assistant = assistantTurn('', [picture(1024)]); } });
  assert.match(await load(streaming).window.__chatgptDraw(PROMPT, 1), /^WAITING/);
});

test('READY comes only after the answer has held still for the settle time', async () => {
  const p = page({ onSend: s => { s.users = 1; s.assistant = assistantTurn('', [picture(1024)]); } });
  const { window, clock } = load(p);
  assert.match(await window.__chatgptDraw(PROMPT, 1), /^READY/);
  assert.ok(clock.now - 1000000 >= 3000, 'READY came before the settle time');
});

test('words while an image is still loading or streaming are not TEXT before the total time (finding 2)', async () => {
  const p = page({ streaming: true, onSend: s => { s.users = 1; s.assistant = assistantTurn('Creating image', []); } });
  const { window } = load(p);
  let answer = await window.__chatgptDraw(PROMPT, 1);
  for (let i = 0; i < 2; i++) answer = await window.__chatgptResume();   // 3 calls = 114 s, under DRAW_TOTAL_MS (150 s)
  assert.match(answer, /^WAITING/);
});

test('grab names the download from the blob type: jpeg -> .jpg (finding 7)', async () => {
  const p = page({ assistant: assistantTurn('', [picture(1024)]) });
  const fetchStub = async () => ({ ok: true, blob: async () => new Blob([new Uint8Array(10)], { type: 'image/jpeg' }) });
  const { window } = load(p, { fetch: fetchStub });
  assert.equal(await window.__chatgptGrab(), 'image/jpeg 10');
  assert.match(p.state.downloaded.name, /^chatgpt-\d+\.jpg$/);
});

test('grab re-draws a WebP to a PNG and names it .png; an unreadable type fails (finding 7)', async () => {
  const webp = async () => ({ ok: true, blob: async () => new Blob([new Uint8Array(10)], { type: 'image/webp' }) });
  const extra = {
    fetch: webp,
    createImageBitmap: async () => ({ width: 4, height: 4 }),
    OffscreenCanvas: class { getContext() { return { drawImage() { } }; } async convertToBlob(options) { return new Blob([new Uint8Array(77)], { type: options.type }); } },
  };
  const p = page({ assistant: assistantTurn('', [picture(1024)]) });
  assert.equal(await load(p, extra).window.__chatgptGrab(), 'image/png 77');
  assert.match(p.state.downloaded.name, /^chatgpt-\d+\.png$/);
  const broken = page({ assistant: assistantTurn('', [picture(1024)]) });
  const failing = { fetch: webp, createImageBitmap: async () => { throw new Error('no decoder'); } };
  assert.equal(await load(broken, failing).window.__chatgptGrab(), 'FAILED: unsupported picture type');
  assert.equal(broken.state.downloaded, undefined);
});

test('a long limit answer keeps the reset time in health and draw (findings 1 and 12)', async () => {
  const text = "You're out of images for now. " + 'Free accounts can make a few pictures each day, and you have used them all. '.repeat(4) + 'Try again tomorrow at 3:15 PM. Upgrade for more.';
  assert.match(load(page({ notices: [{ text }] })).window.__chatgptHealth(), /^OK \| NOTICE: .*3:15 PM\.$/);
  const answered = page({ onSend: s => { s.users = 1; s.assistant = assistantTurn(text); } });
  const answer = await load(answered).window.__chatgptDraw(PROMPT, 1);
  assert.ok(answer.length > 200 && answer.includes('3:15 PM'), answer);
  assert.ok(!answer.includes('Upgrade'));
});

test('a generic usage-limit dialog is not an image limit (finding 5)', () => {
  const notices = [{ text: 'You have reached the usage limit for GPT-5. Too many requests, try later.' }];
  assert.equal(load(page({ notices })).window.__chatgptHealth(), 'OK');
});

test('with the stop button showing, a slow draw is never TEXT or NOT DRAWN; it stays WAITING until the button is gone (finding 4)', async () => {
  const p = page({ streaming: true, onSend: s => { s.users = 1; s.assistant = assistantTurn('Creating image', []); } });
  const { window } = load(p);
  let answer = await window.__chatgptDraw(PROMPT, 1);
  for (let i = 0; i < 6; i++) { assert.match(answer, /^WAITING/); answer = await window.__chatgptResume(); }
  assert.match(answer, /^WAITING/);
  p.state.streaming = false;
  answer = await window.__chatgptResume();
  assert.match(answer, /^TEXT: Creating image/);
  const silent = page({ streaming: true, onSend: s => { s.users = 1; s.assistant = assistantTurn('', []); } });
  const quiet = load(silent).window;
  let reply = await quiet.__chatgptDraw(PROMPT, 1);
  for (let i = 0; i < 6; i++) reply = await quiet.__chatgptResume();
  assert.match(reply, /^WAITING/);
  silent.state.streaming = false;
  assert.match(await quiet.__chatgptResume(), /^NOT DRAWN/);
});

test('grab takes the largest picture in the newest answer, not the last (finding 9)', async () => {
  const echo = { ...picture(300, 'https://chatgpt.com/img/echo'), naturalHeight: 300 };
  const drawing = { ...picture(1024, 'https://chatgpt.com/img/drawing'), naturalHeight: 1536 };
  const p = page({ assistant: assistantTurn('', [drawing, echo]) });
  let fetched;
  const fetchStub = async url => { fetched = url; return { ok: true, blob: async () => new Blob([new Uint8Array(5)], { type: 'image/png' }) }; };
  await load(p, { fetch: fetchStub }).window.__chatgptGrab();
  assert.equal(fetched, 'https://chatgpt.com/img/drawing');
});

test('the bitmap of a re-drawn picture is closed, also when the draw fails (finding 10)', async () => {
  const webp = async () => ({ ok: true, blob: async () => new Blob([new Uint8Array(10)], { type: 'image/webp' }) });
  let closed = 0;
  const bitmap = { width: 4, height: 4, close: () => { closed++; } };
  const ok = { fetch: webp, createImageBitmap: async () => bitmap, OffscreenCanvas: class { getContext() { return { drawImage() { } }; } async convertToBlob(o) { return new Blob([new Uint8Array(7)], { type: o.type }); } } };
  await load(page({ assistant: assistantTurn('', [picture(1024)]) }), ok).window.__chatgptGrab();
  assert.equal(closed, 1);
  const bad = { ...ok, OffscreenCanvas: class { getContext() { throw new Error('no 2d'); } } };
  await load(page({ assistant: assistantTurn('', [picture(1024)]) }), bad).window.__chatgptGrab();
  assert.equal(closed, 2);
});

test('switching back to the first account picks the submenu row with the email, never the first-level "<name> / Free" row', async () => {
  const p = page({ account: 'Beta' });
  const { window } = load(p);
  assert.equal(await window.__chatgptSwitchAccount('Alpha'), 'ACCOUNT Alpha');
});

test('account skips the "Loading profile" and initials lines the live button shows before the name (measured 2026-12-10)', () => {
  const live = page({ profileText: 'Loading profile\nZQ\nzed q\nFree' });
  assert.equal(load(live).window.__chatgptAccount(), 'zed q');
  assert.equal(load(page({ profileText: 'ZQ\nzed q\nFree' })).window.__chatgptAccount(), 'zed q');
});

const THREE = ['Alpha One', 'Beta', 'Gamma'];
// The row key the mock page gives a row: its text, lower case, spaces removed.
const key = name => { const s = name.toLowerCase().replace(/\s/g, ''); return s + '/' + s + '@mail.com'; };

test('accounts works with the live button text; the row key is the row text without spaces (Slice 597)', async () => {
  const p = page({ profileText: 'Loading profile\nZQ\nzed q\nFree', account: 'zed q', accounts: ['zed q', 'zedquick'] });
  assert.equal(await load(p).window.__chatgptAccounts(), `ACCOUNTS *zed q [${key('zed q')}] | zedquick [${key('zedquick')}]`);
  const q = page({ account: 'zed q', accounts: ['zed q', 'zedquick'] });
  assert.equal(await load(q).window.__chatgptSwitchNext([key('ZedQ').toUpperCase()]), `ACCOUNT zedquick [${key('zedquick')}]`);
});

test('accounts lists every submenu row, marks the current one, closes the menu by pressing the profile button, never switches (Slice 597)', async () => {
  const p = page({ account: 'Alpha One', accounts: THREE });
  assert.equal(await load(p).window.__chatgptAccounts(), `ACCOUNTS *Alpha One [${key('Alpha One')}] | Beta [${key('Beta')}] | Gamma [${key('Gamma')}]`);
  assert.equal(p.state.menuOpen, 0);
  assert.equal(p.state.account, 'Alpha One');
  assert.equal(p.state.closedByProfile, 1);
  assert.ok(!p.state.sent);
});

test('switchNext picks the first listed row whose key is not tried (Slice 597)', async () => {
  const p = page({ account: 'Alpha One', accounts: THREE });
  assert.equal(await load(p).window.__chatgptSwitchNext([key('Alpha One')]), `ACCOUNT Beta [${key('Beta')}]`);
  assert.equal(p.state.account, 'Beta');
  const q = page({ account: 'Alpha One', accounts: THREE });
  assert.equal(await load(q).window.__chatgptSwitchNext([key('Alpha One'), key('Beta')]), `ACCOUNT Gamma [${key('Gamma')}]`);
  assert.ok(!q.state.sent);
});

test('switchNext with every listed row tried says NONE LEFT with the names and closes the menu (Slice 597)', async () => {
  const p = page({ account: 'Alpha One', accounts: THREE });
  assert.equal(await load(p).window.__chatgptSwitchNext(THREE.map(key)), 'NONE LEFT: Alpha One | Beta | Gamma');
  assert.equal(p.state.menuOpen, 0);
  assert.equal(p.state.account, 'Alpha One');
});

test('check #2: the button spells the account unlike its row ("Elinsoft" vs "Elinsoft Ltd"): the tried row is still recognised, no ping-pong', async () => {
  const alias = { 'Elinsoft Ltd': 'Elinsoft' };
  const p = page({ account: 'Beta', accounts: ['Elinsoft Ltd', 'Beta'], buttonAlias: alias, mark: true });
  assert.equal(await load(p).window.__chatgptSwitchNext([key('Elinsoft Ltd')]), 'NONE LEFT: Elinsoft Ltd | Beta');
  assert.equal(p.state.account, 'Beta');
  const q = page({ account: 'Elinsoft Ltd', accounts: ['Elinsoft Ltd', 'Beta'], buttonAlias: alias, mark: true, triggerName: 'Elinsoft' });
  assert.equal(await load(q).window.__chatgptSwitchNext([key('Beta')]), 'NONE LEFT: Elinsoft Ltd | Beta');
  assert.equal(q.state.account, 'Elinsoft Ltd');
});

test('check #3: a correct switch is done when the raw button text changed and held still, whatever name it spells', async () => {
  const p = page({ account: 'Alpha One', accounts: ['Alpha One', 'Beta Corp'], buttonAlias: { 'Beta Corp': 'B. Corp' }, mark: true });
  assert.equal(await load(p).window.__chatgptSwitchNext([]), `ACCOUNT Beta Corp [${key('Beta Corp')}]`);
  assert.equal(p.state.account, 'Beta Corp');
});

test('a switch is not done while the button shows "Loading profile": it waits for the text to settle (check #1)', async () => {
  const p = page({ account: 'Alpha One', accounts: ['Alpha One', 'Beta'], mark: true, loadingReads: 12 });
  const { window, clock } = load(p);
  const started = clock.now;
  assert.equal(await window.__chatgptSwitchNext([]), `ACCOUNT Beta [${key('Beta')}]`);
  assert.ok(clock.now - started >= 1000);
  assert.ok(!/Loading/.test(p.document.querySelectorAll('Open profile menu')[1].innerText));
});

test('the current row is the one the menu marks; with none marked and none named like the button it is unknown: MISSING, never a guess (Slice 597)', async () => {
  const marked = page({ account: 'Alpha One', accounts: THREE, mark: true, buttonAlias: { 'Alpha One': 'Totally Other' }, triggerName: 'Totally Other' });
  assert.match(await load(marked).window.__chatgptAccounts(), /^ACCOUNTS \*Alpha One \[/);
  const unknown = page({ account: 'Alpha One', accounts: THREE, buttonAlias: { 'Alpha One': 'Totally Other' }, triggerName: 'Totally Other' });
  assert.equal(await load(unknown).window.__chatgptSwitchNext([]), 'MISSING: current account');
  assert.equal(unknown.state.account, 'Alpha One');
  assert.equal(unknown.state.menuOpen, 0);
  assert.equal(await load(unknown).window.__chatgptAccounts(), `ACCOUNTS Alpha One [${key('Alpha One')}] | Beta [${key('Beta')}] | Gamma [${key('Gamma')}]`);
});

test('accounts and switchNext say MISSING when the profile button has no submenu rows (Slice 597)', async () => {
  const p = page({ accounts: [] });
  assert.match(await load(p).window.__chatgptAccounts(), /^MISSING: account rows/);
  assert.match(await load(page({ accounts: [] })).window.__chatgptSwitchNext([]), /^MISSING: account rows/);
});

test('names match whole, never as a substring: "ashkan s" is not "Ashkan Sirous", both directions (review 2 #1)', async () => {
  const both = ['Ashkan Sirous', 'ashkan s'];
  const p = page({ account: 'Ashkan Sirous', accounts: both });
  assert.equal(await load(p).window.__chatgptSwitchAccount('ashkan s'), 'ACCOUNT ashkan s');
  assert.equal(p.state.account, 'ashkan s');
  const q = page({ account: 'ashkan s', accounts: both });
  assert.equal(await load(q).window.__chatgptSwitchAccount('Ashkan Sirous'), 'ACCOUNT Ashkan Sirous');
  const r = page({ account: 'ashkan s', accounts: ['Beta', 'Ashkan Sirous', 'ashkan s'] });
  assert.equal(await load(r).window.__chatgptSwitchAccount('ashkans'), 'ACCOUNT ashkan s');
});

test('switchNext waits for the real change: the button still shows the old name for a few reads (review 2 #1, #9)', async () => {
  const p = page({ account: 'Ashkan Sirous', accounts: ['Ashkan Sirous', 'ashkan s'], delayReads: 6 });
  assert.equal(await load(p).window.__chatgptSwitchNext([key('Ashkan Sirous')]), `ACCOUNT ashkan s [${key('ashkan s')}]`);
  assert.equal(p.state.account, 'ashkan s');
});

test('with an unreadable button name the account submenu is not found: MISSING, nothing pressed, menu closed (check #5)', async () => {
  const p = page({ profileText: '', account: 'Alpha One', accounts: ['Alpha One', 'Beta'] });
  assert.match(await load(p).window.__chatgptAccounts(), /^MISSING: account submenu/);
  assert.equal(p.state.account, 'Alpha One');
  assert.equal(p.state.menuOpen, 0);
});

test('a menu that will not close before the call answers MISSING: menu would not close (check #6)', async () => {
  const p = page({ account: 'Alpha One', accounts: THREE, menuOpen: 1, stuckMenu: true, stickyBody: true });
  assert.match(await load(p).window.__chatgptAccounts(), /^MISSING: menu would not close/);
});

const otherRow = (text, haspopup) => ({ innerText: text, offsetWidth: 10, getAttribute: a => (a === 'aria-haspopup' && haspopup ? 'menu' : null), dispatchEvent: () => { }, click: () => { } });

test('the first-level row reading "<name>" newline "Free" or "AS / <name>" without a plan is read by the same parser as the button (review 3 #1, #3)', async () => {
  const nl = page({ account: 'zed q', accounts: ['zed q', 'Beta'], triggerText: 'zed q\nFree' });
  assert.equal(await load(nl).window.__chatgptSwitchNext([]), `ACCOUNT Beta [${key('Beta')}]`);
  const noPlan = page({ profileText: 'AS / zed q', account: 'zed q', accounts: ['zed q', 'Beta'], triggerText: 'AS / zed q' });
  assert.equal(load(noPlan).window.__chatgptAccount(), 'zed q');
  assert.match(await load(noPlan).window.__chatgptAccounts(), /^ACCOUNTS \*zed q \[/);
});

test('with no readable button name the level-1 row is never guessed from the other rows: MISSING (review 3 #2, check #5)', async () => {
  const p = page({ profileText: '', account: 'Alpha', accounts: ['Alpha', 'Beta'], rowsBefore: [otherRow('Workspace / Team', true)] });
  assert.match(await load(p).window.__chatgptAccounts(), /^MISSING: account submenu/);
  assert.equal(p.state.account, 'Alpha');
  const help = page({ profileText: '', account: 'Alpha', accounts: ['Alpha', 'Beta'], rowsBefore: [otherRow('Help', true)] });
  assert.match(await load(help).window.__chatgptAccounts(), /^MISSING: account submenu/);
});

test('a string for tried is one key, not its letters (review 3 #4)', async () => {
  const p = page({ account: 'Beta', accounts: ['Alpha One', 'Beta', 'Gamma'] });
  assert.equal(await load(p).window.__chatgptSwitchNext(key('Alpha One')), `ACCOUNT Gamma [${key('Gamma')}]`);
});

test('an unrelated open menu is not the profile menu: nothing is pressed to close it (review 3 #7)', async () => {
  const p = page({ account: 'Alpha', accounts: ['Alpha', 'Beta'], foreignMenu: [otherRow('Copy link', false)] });
  assert.match(await load(p).window.__chatgptAccounts(), /^ACCOUNTS \*Alpha \[/);
  assert.equal(p.state.closedByProfile, 1);
});

test('a menu that will not close with the profile press is closed by one press on the page body (review 2 #5)', async () => {
  const p = page({ account: 'Alpha One', accounts: THREE, stuckMenu: true });
  assert.match(await load(p).window.__chatgptAccounts(), /^ACCOUNTS \*Alpha One \[/);
  assert.equal(p.state.menuOpen, 0);
  assert.equal(p.state.bodyPressed, 1);
});

test('a row press that switches nothing answers FAILED and leaves the menu closed (review 2 #6)', async () => {
  const p = page({ account: 'Alpha One', accounts: THREE, rowNoop: true });
  assert.match(await load(p).window.__chatgptSwitchNext([key('Beta')]), /^FAILED: still showing Alpha One$/);
  assert.equal(p.state.menuOpen, 0);
  const q = page({ account: 'Alpha One', accounts: THREE, rowNoop: true });
  assert.match(await load(q).window.__chatgptSwitchAccount('Beta'), /^FAILED: still showing/);
  assert.equal(q.state.menuOpen, 0);
});

test('a button that shows only "Loading profile" and the initials has no name yet (review 2 #7)', () => {
  assert.equal(load(page({ profileText: 'Loading profile\nAS' })).window.__chatgptAccount(), '');
});

test('check #1: a half-rendered button never answers "Loading profile" as the account, whatever fallback reads it', () => {
  assert.equal(load(page({ profileText: 'Loading profile' })).window.__chatgptAccount(), '');
  assert.equal(load(page({ profileText: 'Loading profile', profileLabel: 'Loading profile' })).window.__chatgptAccount(), '');
  const children = [{ textContent: 'Loading profile' }, { textContent: 'AS' }];
  assert.equal(load(page({ profileText: '', profileChildren: children })).window.__chatgptAccount(), 'AS');
  assert.equal(load(page({ profileText: '', profileChildren: [{ textContent: 'Loading profile' }] })).window.__chatgptAccount(), '');
});

test('check #4: the plan word is dropped only from the last line; a plan-like or all-caps name stays a name', () => {
  assert.equal(load(page({ profileText: 'Go\nFree' })).window.__chatgptAccount(), 'Go');
  assert.equal(load(page({ profileText: 'Pro' })).window.__chatgptAccount(), 'Pro');
  assert.equal(load(page({ profileText: 'I\nIBM\nFree' })).window.__chatgptAccount(), 'IBM');
});

test('a picture the user attached, rendered beside the bubble in the turn, is not the drawing; the real drawing then is (check3 #1)', async () => {
  const lineup = picture(1024, 'https://chatgpt.com/attached/0');
  const only = page({ onSend: s => { s.users = 1; s.assistant = assistantTurn('', [lineup]); } });
  assert.match(await load(only).window.__chatgptDraw(PROMPT, 1), /^WAITING/);
  const both = page({ onSend: s => { s.users = 1; s.assistant = assistantTurn('', [lineup, picture(1024, 'https://chatgpt.com/img/drawing')]); } });
  assert.match(await load(both).window.__chatgptDraw(PROMPT, 1), /^READY/);
});

test('pictures are taken from the [data-response-body] inside the turn when it exists (check3 #1)', async () => {
  const body = { querySelectorAll: sel => (sel === 'img' ? [picture(1024, 'https://chatgpt.com/img/drawing')] : []) };
  const turn = { innerText: '', closest: () => null, querySelectorAll: sel => (/data-response-body/.test(sel) ? [body] : (sel === 'img' ? [picture(1024, 'https://chatgpt.com/img/other')] : [])) };
  const fetched = [];
  const fetchStub = async url => { fetched.push(url); return { ok: true, blob: async () => new Blob([new Uint8Array(5)], { type: 'image/png' }) }; };
  await load(page({ assistant: turn }), { fetch: fetchStub }).window.__chatgptGrab();
  assert.deepEqual(fetched, ['https://chatgpt.com/img/drawing']);
});

test('account falls back to the aria-label; with no readable name it is empty, never a made-up one (check3 #2)', () => {
  assert.equal(load(page({ profileText: '', profileLabel: 'Alpha' })).window.__chatgptAccount(), 'Alpha');
  assert.equal(load(page({ profileText: '', profileLabel: 'Open profile menu' })).window.__chatgptAccount(), '');
  assert.equal(load(page({ profileText: '' })).window.__chatgptAccount(), '');
});

test('pictures inside the user message (the attached line-up) are not the drawing', async () => {
  const attached = { ...picture(1024, 'https://chatgpt.com/img/lineup'), closest: sel => (/user-message-bubble/.test(sel) ? {} : null) };
  const p = page({ onSend: s => { s.users = 1; s.assistant = assistantTurn('', [attached]); } });
  assert.match(await load(p).window.__chatgptDraw(PROMPT, 1), /^(WAITING|NOT DRAWN|TEXT)/);
});

const grabbed = async (p, extra = {}) => {
  const fetched = [];
  const fetchStub = async url => { fetched.push(url); return { ok: true, blob: async () => new Blob([new Uint8Array(5)], { type: 'image/png' }) }; };
  const answer = await load(p, { fetch: fetchStub, ...extra }).window.__chatgptGrab();
  return { fetched, answer };
};

test('a second draw: the new answer starts from no pictures, a chat whose answer did not change is not READY (check4 #1, #5)', async () => {
  const oldTurn = assistantTurn('', [picture(1024, 'https://chatgpt.com/img/old')]);
  const fresh = page({ assistants: [oldTurn], onSend: s => { s.users = 1; s.assistants = [oldTurn, assistantTurn('', [picture(1024, 'https://chatgpt.com/img/new')])]; } });
  assert.match(await load(fresh).window.__chatgptDraw(PROMPT, 1), /^READY/);
  const unchanged = page({ assistants: [oldTurn], onSend: s => { s.users = 1; } });
  const { window } = load(unchanged);
  assert.match(await window.__chatgptDraw(PROMPT, 1), /^(WAITING|UNCONFIRMED)/);
  assert.ok(!/^READY/.test(await window.__chatgptResume()));
});

test('a [data-response-body] with no picture falls back to the pictures of the whole turn (check4 #2, #5)', async () => {
  const body = { querySelectorAll: () => [] };
  const turn = { innerText: '', closest: () => null, querySelectorAll: sel => (/data-response-body/.test(sel) ? [body] : (sel === 'img' ? [picture(1024, 'https://chatgpt.com/img/outside')] : [])) };
  assert.deepEqual((await grabbed(page({ assistant: turn }))).fetched, ['https://chatgpt.com/img/outside']);
});

test('only a picture after the newest user message counts; one before it is not the drawing (check4 #3, #5)', async () => {
  const before = { ...picture(1024, 'https://chatgpt.com/img/before'), after: false };
  const after = { ...picture(1024, 'https://chatgpt.com/img/after'), after: true };
  const userNodes = [{ compareDocumentPosition: img => (img.after ? 4 : 2) }];
  assert.deepEqual((await grabbed(page({ userNodes, assistant: assistantTurn('', [before, after]) }))).fetched, ['https://chatgpt.com/img/after']);
  assert.match((await grabbed(page({ userNodes, assistant: assistantTurn('', [before]) }))).answer, /^MISSING/);
});

test('the attached pictures are remembered in sessionStorage: a reloaded page still ignores the line-up (check4 #3, #5)', async () => {
  const store = {};
  const session = { getItem: k => (k in store ? store[k] : null), setItem: (k, v) => { store[k] = v; } };
  const lineup = picture(1024, 'https://chatgpt.com/attached/0');
  const sent = page({ onSend: s => { s.users = 1; s.assistant = assistantTurn('', [lineup]); } });
  assert.match(await load(sent, { session }).window.__chatgptDraw(PROMPT, 1), /^WAITING/);
  assert.match((await grabbed(page({ assistant: assistantTurn('', [lineup]) }), { session })).answer, /^MISSING/);
  assert.match((await grabbed(page({ assistant: assistantTurn('', [lineup]) }))).answer, /^image\/png/);
});

test('account falls back to the title, then to the first child text; child texts never run together (check4 #4, #5)', () => {
  assert.equal(load(page({ profileText: '', profileTitle: 'Alpha' })).window.__chatgptAccount(), 'Alpha');
  const children = [{ textContent: 'Alpha' }, { textContent: 'Free' }];
  assert.equal(load(page({ profileText: '', profileChildren: children })).window.__chatgptAccount(), 'Alpha');
});

// Slice 610: a same chat (one book, up to 4 pictures) takes a follow-up prompt and grabs only the picture after the newest user message.
const SAME = 'same';
const newestUser = { compareDocumentPosition: img => (img.isNew ? 4 : 2) };   // 4 = the picture follows the node, 2 = it precedes it
const sameChatPage = (answer, extra = {}) => page({
  users: 1, userNodes: [{}], thumbnails: 0,
  onSend: s => { s.userNodes = [{}, newestUser]; s.users = 2; s.assistant = answer(); }, ...extra,
});
const oldPicture = { ...picture(1024, 'https://chatgpt.com/img/first'), naturalHeight: 1536, isNew: false };
const newPicture = { ...picture(1024, 'https://chatgpt.com/img/second'), naturalHeight: 1536, isNew: true };

test('same chat: a follow-up prompt is sent in a chat that already has a message; a new chat still refuses it (Slice 610)', async () => {
  const same = sameChatPage(() => assistantTurn('', [oldPicture, newPicture]));
  assert.equal(await load(same).window.__chatgptDraw(PROMPT, 0, SAME), 'READY | chat=https://chatgpt.com/c/abc');
  assert.ok(same.state.sent);
  const fresh = sameChatPage(() => assistantTurn('', [newPicture]));
  assert.match(await load(fresh).window.__chatgptDraw(PROMPT, 0), /^REFUSED: this chat already has a message/);
  assert.ok(!fresh.state.sent);
});

test('same chat with no message yet is refused: it is not the chat that holds the first picture (Slice 610)', async () => {
  const p = page({ thumbnails: 0 });
  assert.match(await load(p).window.__chatgptDraw(PROMPT, 0, SAME), /^REFUSED: same chat has no message/);
  assert.ok(!p.state.sent);
});

test('same chat still refuses a composer not ready and too few attached pictures (Slice 610)', async () => {
  const closed = sameChatPage(() => null, { composerEnabled: false });
  assert.match(await load(closed).window.__chatgptDraw(PROMPT, 0, SAME), /composer not ready/);
  const short = sameChatPage(() => null);
  assert.match(await load(short).window.__chatgptDraw(PROMPT, 1, SAME), /0 picture\(s\) attached, expected 1/);
  assert.ok(!closed.state.sent && !short.state.sent);
});

test('same chat: the earlier picture alone is never the new one, so the wait is not READY (Slice 610)', async () => {
  const p = sameChatPage(() => assistantTurn('', [oldPicture]));
  assert.match(await load(p).window.__chatgptDraw(PROMPT, 0, SAME), /^WAITING/);
});

test('same chat: grab takes only the newest picture, never an earlier one in the chat, even a bigger one (Slice 610)', async () => {
  const biggerOld = { ...oldPicture, naturalHeight: 4000 };
  const p = sameChatPage(() => assistantTurn('', [biggerOld, newPicture]));
  let fetched;
  const fetchStub = async url => { fetched = url; return { ok: true, blob: async () => new Blob([new Uint8Array(5)], { type: 'image/png' }) }; };
  const { window } = load(p, { fetch: fetchStub });
  await window.__chatgptDraw(PROMPT, 0, SAME);
  await window.__chatgptGrab();
  assert.equal(fetched, 'https://chatgpt.com/img/second');
});

test('same chat: the previous answer text is never the new answer while no newer answer exists (review #2)', async () => {
  const old = assistantTurn('Here is the picture of the first page.', [oldPicture]);
  const p = page({ users: 1, userNodes: [{}], thumbnails: 0, assistants: [old], onSend: s => { s.userNodes = [{}, newestUser]; s.users = 2; } });
  const result = await load(p).window.__chatgptDraw(PROMPT, 0, SAME);
  assert.doesNotMatch(result, /^TEXT/);
  assert.doesNotMatch(result, /first page/);
});

test('same chat: the messages of an opened chat may load after the composer, so it waits before refusing (review #4)', async () => {
  const p = sameChatPage(() => assistantTurn('', [oldPicture, newPicture]));
  const real = p.document.querySelectorAll;
  let userReads = 0;
  p.document.querySelectorAll = sel => (/author-role="user"/.test(sel) && !p.state.sent && ++userReads < 5 ? [] : real(sel));
  assert.equal(await load(p).window.__chatgptDraw(PROMPT, 0, SAME), 'READY | chat=https://chatgpt.com/c/abc');
});

// Slice 612: the real HTTP answer of ChatGPT's own upload calls.
const FILES_URL = 'https://chatgpt.com/backend-api/files/upload_reservations/file-1/claim_and_finish';
const TOAST = "We're having trouble processing uploads right now. Please try again later";
const withToast = (p, text) => {
  const real = p.document.querySelectorAll;
  p.document.querySelectorAll = sel => (/role="alert"/.test(sel) ? (text ? [{ innerText: text }] : []) : real(sel));
};
const loadWithFetch = (answers, text = TOAST) => {
  const original = async input => { const url = typeof input === 'object' ? input.url : input; return { status: answers[url] ?? 200, url }; };
  const p = page();
  withToast(p, text);
  const loaded = load(p, { window: { location: { href: 'https://chatgpt.com/c/abc' }, fetch: original } });
  return { ...loaded, original };
};
const tick = () => new Promise(resolve => setImmediate(resolve));

test('upload status: a 429 on claim_and_finish is recorded and reported with the toast text', async () => {
  const { window } = loadWithFetch({ [FILES_URL]: 429 });
  assert.equal(window.__chatgptUploadStatus(), 'OK');
  await window.fetch(FILES_URL, { method: 'POST' });
  await tick();
  assert.equal(window.__chatgptUploadStatus(), `UPLOAD FAILED 429 claim_and_finish: ${TOAST}`);
});

const POST = { method: 'POST' };
const CREATE_URL = 'https://chatgpt.com/backend-api/files';

test('upload status: the upload-creation call without a trailing slash is recorded (a POST), a GET of an old picture is not', async () => {
  const { window } = loadWithFetch({ [CREATE_URL + '?x=1']: 429, 'https://chatgpt.com/backend-api/files/download/file-9': 403 });
  await window.fetch('https://chatgpt.com/backend-api/files/download/file-9');
  await window.fetch({ url: 'https://chatgpt.com/backend-api/files/download/file-9', method: 'GET' });
  await tick();
  assert.equal(window.__chatgptUploadStatus(), 'OK');
  await window.fetch(CREATE_URL + '?x=1', POST);
  await tick();
  assert.match(window.__chatgptUploadStatus(), /^UPLOAD FAILED \d+ files:/);
});

test('upload status: the wrapper never throws into the page and never changes the answer, whatever the request looks like', async () => {
  const seen = [];
  const original = async (...args) => { seen.push(args); return { status: 200 }; };
  const p = page();
  const { window } = load(p, { window: { location: { href: 'https://chatgpt.com/c/abc' }, fetch: original } });
  const hostile = { get url() { throw new Error('no url'); }, get method() { throw new Error('no method'); } };
  assert.deepEqual(await window.fetch(hostile), { status: 200 });
  assert.deepEqual(await window.fetch(Symbol.iterator, { get method() { throw new Error('boom'); } }), { status: 200 });
  assert.equal(seen.length, 2);
  // A rejecting original rejects as before, and a throwing original throws as before.
  const failing = load(page(), { window: { location: { href: 'x' }, fetch: async () => { throw new Error('net'); } } }).window;
  await assert.rejects(failing.fetch(CREATE_URL, POST), /net/);
  const sync = load(page(), { window: { location: { href: 'x' }, fetch: () => { throw new Error('sync'); } } }).window;
  assert.throws(() => sync.fetch(CREATE_URL, POST), /sync/);
  // A response without a status does not break the recording.
  const bare = load(page(), { window: { location: { href: 'x' }, fetch: async () => undefined } }).window;
  assert.equal(await bare.fetch(CREATE_URL, POST), undefined);
  await tick();
  assert.equal(bare.__chatgptUploadStatus(), 'OK');
});

test('upload status: the toast must mention the upload; the text is kept when the answer arrives and a later success of the same call clears the record', async () => {
  const answers = { [FILES_URL]: 429 };
  const original = async url => ({ status: answers[url] ?? 200 });
  const p = page();
  const alerts = [{ innerText: 'Your plan renews soon' }, { innerText: TOAST }];
  const real = p.document.querySelectorAll;
  p.document.querySelectorAll = sel => (/role="alert"/.test(sel) ? alerts : real(sel));
  const { window } = load(p, { window: { location: { href: 'https://chatgpt.com/c/abc' }, fetch: original } });
  await window.fetch(FILES_URL, POST);
  await tick();
  alerts.length = 0;   // the toast vanished before the status is asked
  assert.equal(window.__chatgptUploadStatus(), `UPLOAD FAILED 429 claim_and_finish: ${TOAST}`);
  answers[FILES_URL] = 200;   // ChatGPT retried the same call and it worked
  await window.fetch(FILES_URL, POST);
  await tick();
  assert.equal(window.__chatgptUploadStatus(), 'OK');
  // An unrelated alert alone is never the evidence.
  answers[FILES_URL] = 500;
  alerts.push({ innerText: 'Your plan renews soon' });
  await window.fetch(FILES_URL, POST);
  await tick();
  assert.equal(window.__chatgptUploadStatus(), 'UPLOAD FAILED 500 claim_and_finish: no message');
});

test('draw: a late upload failure after the count matched is answered as UPLOAD FAILED, never as a count', async () => {
  const original = async () => ({ status: 429 });
  const p = page({ thumbnails: 1 });
  const { window } = load(p, { window: { location: { href: 'https://chatgpt.com/c/abc' }, fetch: original } });
  assert.equal(window.__chatgptAttached(), 1);
  await window.fetch(FILES_URL, POST);
  await tick();
  assert.match(await window.__chatgptDraw(PROMPT, 1), /^REFUSED: UPLOAD FAILED 429 claim_and_finish: /);
  assert.ok(!p.state.sent);
  window.__chatgptAttachStart();
  assert.ok(!(await window.__chatgptDraw(PROMPT, 0)).startsWith('REFUSED: UPLOAD'));
});

test('upload status: a failure without a toast says "no message"; a 200 and non-files URLs are not failures', async () => {
  const none = loadWithFetch({ [FILES_URL]: 500 }, '');
  await none.window.fetch(FILES_URL, { method: 'POST' });
  await tick();
  assert.equal(none.window.__chatgptUploadStatus(), 'UPLOAD FAILED 500 claim_and_finish: no message');
  const fine = loadWithFetch({ 'https://chatgpt.com/backend-api/files/x/ok': 200, 'https://chatgpt.com/backend-api/conversation': 429 });
  await fine.window.fetch('https://chatgpt.com/backend-api/files/x/ok');
  await fine.window.fetch('https://chatgpt.com/backend-api/conversation');
  await tick();
  assert.equal(fine.window.__chatgptUploadStatus(), 'OK');
});

test('upload status: the wrapped fetch returns the original response untouched', async () => {
  const { window, original } = loadWithFetch({ [FILES_URL]: 429 });
  const response = await window.fetch(FILES_URL);
  assert.deepEqual(response, { status: 429, url: FILES_URL });
  assert.notEqual(window.fetch, original);
  assert.equal(window.fetch.chatgptWrapped, true);
});

test('upload status: __chatgptAttachStart clears the record', async () => {
  const { window } = loadWithFetch({ [FILES_URL]: 429 });
  await window.fetch(FILES_URL, { method: 'POST' });
  await tick();
  assert.match(window.__chatgptUploadStatus(), /^UPLOAD FAILED 429/);
  assert.equal(window.__chatgptAttachStart(), 'OK');
  assert.equal(window.__chatgptUploadStatus(), 'OK');
});

// A tiny element tree: node(text, children, own) with parentElement, querySelectorAll('img'|'button'), contains and innerText (own text plus the children's).
const node = (kind, text = '', children = [], extra = {}) => {
  const el = { kind, own: text, children, parentElement: null, ...extra };
  children.forEach(child => { child.parentElement = el; });
  const walk = () => children.flatMap(child => [child, ...child.walk()]);
  el.walk = walk;
  el.querySelectorAll = sel => walk().filter(n => n.kind === sel);
  el.contains = other => other === el || walk().includes(other);
  Object.defineProperty(el, 'innerText', { get: () => [el.own, ...children.map(child => child.innerText)].filter(Boolean).join(' ') });
  return el;
};
const picNode = src => node('img', '', [], { src, naturalWidth: 40, complete: true });
const goodTile = n => node('div', `photo${n}.png`, [picNode(`https://chatgpt.com/attached/${n}`), node('button', 'Remove')]);
const failedTile = (n, withImage = true) => node('div', `photo${n}.png Upload failed`, [...(withImage ? [picNode(`https://chatgpt.com/attached/${n}`)] : []), node('button', 'Retry'), node('button', 'Remove')]);
const attachedIn = (tiles, typed = '') => {
  const p = page();
  Object.assign(p.box, { kind: 'box', own: typed, children: [], walk: () => [], innerText: typed });
  const form = node('form', '', [node('section', '', [node('div', '', tiles), p.box])]);   // the prompt box shares a wrapper with the tiles
  p.box.closest = sel => (sel === 'form' ? form : null);
  return load(p).window.__chatgptAttached();
};

test('attached never counts a tile that says "Upload failed"', () => {
  assert.equal(attachedIn([goodTile(0), failedTile(1)]), 1);
  assert.equal(attachedIn([goodTile(0)]), 1);
});

test('attached: a failed tile with no picture does not make the good tile count as failed', () => {
  assert.equal(attachedIn([failedTile(0, false), goodTile(1)]), 1);
  assert.equal(attachedIn([goodTile(0), failedTile(1, false)]), 1);
});

test('attached: the text typed in the prompt box never counts, even "upload failed"', () => {
  assert.equal(attachedIn([goodTile(0)], 'Draw a sign that says Upload failed'), 1);
});
