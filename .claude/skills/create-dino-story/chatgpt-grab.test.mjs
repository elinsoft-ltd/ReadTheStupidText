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
    onSend: null, typed: null, blockInsert: false, account: 'Elinsoft', menuOpen: false, notices: [], ...overrides,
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
    disabled: false, get innerText() { return state.profileText !== undefined ? state.profileText : state.account + '\nFree'; }, offsetWidth: 10, offsetHeight: 10,
    getAttribute: a => (a === 'aria-label' ? state.profileLabel || null : (a === 'title' ? state.profileTitle || null : null)),
    get childNodes() { return state.profileChildren || []; }, get textContent() { return (state.profileChildren || []).map(n => n.textContent).join(''); },
    dispatchEvent: () => { }, click: () => { state.menuOpen = 1; },
  };
  const trigger = () => ({ get innerText() { return state.account + ' / Free'; }, offsetWidth: 10, getAttribute: a => (a === 'aria-haspopup' ? 'menu' : null), dispatchEvent: () => { }, click: () => { state.menuOpen = 2; } });
  const row = name => ({ innerText: name + ' / ' + name.toLowerCase() + '@mail.com', offsetWidth: 10, getAttribute: () => null, dispatchEvent: () => { }, click: () => { state.account = name; state.menuOpen = 0; } });
  const document = {
    body: { get innerText() { return state.text; }, appendChild: () => { }, },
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
      if (/role="menu"/.test(sel)) return state.menuOpen === 2 ? ['Elinsoft', 'ashkansirous'].map(row) : (state.menuOpen === 1 ? [trigger()] : []);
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
  const window = { location: { href: 'https://chatgpt.com/c/abc' } };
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
  assert.equal(entry.run_at, 'document_idle');
  assert.ok(!entry.all_frames);
  assert.ok(manifest.content_scripts.some(s => s.js.includes('gemini-grab.js') && s.matches.includes('https://gemini.google.com/*')));
});

test('no key events anywhere in the helper', () => {
  assert.ok(!/KeyboardEvent|keydown|keyup|keypress|dispatchKey|sendKeys|\.type\(/i.test(source));
});

test('health: OK, LOADING, SIGNED OUT, LIMIT', () => {
  assert.equal(load(page()).window.__chatgptHealth(), 'OK');
  assert.equal(load(page({ composerEnabled: false })).window.__chatgptHealth(), 'LOADING');
  assert.equal(load(page({ login: true })).window.__chatgptHealth(), 'SIGNED OUT');
  assert.match(load(page({ notices: [{ text: 'Image generation limit reached, try later' }] })).window.__chatgptHealth(), /^LIMIT: Image generation limit/);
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
  assert.equal(window.__chatgptAccount(), 'Elinsoft');
  assert.equal(await window.__chatgptSwitchAccount('Elinsoft'), 'ACCOUNT Elinsoft');
  assert.equal(p.state.menuOpen, false);
  assert.equal(await window.__chatgptSwitchAccount('ashkansirous'), 'ACCOUNT ashkansirous');
  assert.equal(window.__chatgptAccount(), 'ashkansirous');
  assert.ok(!p.state.sent, 'a switch never sends');
});

test('switch to an account the menu does not list says MISSING', async () => {
  assert.match(await load(page()).window.__chatgptSwitchAccount('nobody'), /^MISSING: account row nobody/);
});

test('limit text: health and draw answer LIMIT with the reset time, nothing is sent; an answer in words with the limit text is LIMIT too', async () => {
  const text = "You're out of images. Try again tomorrow at 9:41 PM.";
  const blocked = page({ notices: [{ text }] });
  assert.match(load(blocked).window.__chatgptHealth(), /^LIMIT: .*out of images.*9:41 PM\.?$/);
  assert.match(await load(blocked).window.__chatgptDraw(PROMPT, 1), /^LIMIT: /);
  assert.ok(!blocked.state.sent);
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
  assert.match(load(page({ notices: [{ text }] })).window.__chatgptHealth(), /^LIMIT: .*3:15 PM\.$/);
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
  const p = page({ account: 'ashkansirous' });
  const { window } = load(p);
  assert.equal(await window.__chatgptSwitchAccount('Elinsoft'), 'ACCOUNT Elinsoft');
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
  assert.equal(load(page({ profileText: '', profileLabel: 'Elinsoft' })).window.__chatgptAccount(), 'Elinsoft');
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
  assert.equal(load(page({ profileText: '', profileTitle: 'Elinsoft' })).window.__chatgptAccount(), 'Elinsoft');
  const children = [{ textContent: 'Elinsoft' }, { textContent: 'Free' }];
  assert.equal(load(page({ profileText: '', profileChildren: children })).window.__chatgptAccount(), 'Elinsoft');
});
