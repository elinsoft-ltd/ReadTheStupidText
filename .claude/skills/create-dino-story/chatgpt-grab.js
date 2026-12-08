// ChatGPT picture helper for create-dino-story (Slice 541). The "Dino picture helper" extension (manifest.json in this folder) loads this whole file into every chatgpt.com tab; nobody injects it.
// (After an edit the owner presses Reload on the extension and reloads the ChatGPT tabs.) NO KEY EVENTS anywhere: typing with Chrome key events froze chatgpt.com twice (2026-12-08),
// so all input is DOM (`execCommand`, `element.click()`). The page needs about 35 s after load before its composer works: `await __chatgptReady()` waits for it.
// Every call returns within about 40 s (Chrome cuts a call at about 45 s) with ONE line:
//   `__chatgptHealth()` OK | LOADING | SIGNED OUT | LIMIT: <text>      `__chatgptReady(maxMs=38000)` READY | LOADING <s> (call again, up to 120 s in all)
//   `__chatgptAttached()` <n pictures in the composer>                  `__chatgptDraw(prompt, pictures)` READY | chat=<url>, WAITING, TEXT: <200 chars>, REFUSED: ..., UNCONFIRMED: ..., MISSING: ...
//   `__chatgptAccount()` the account shown on the profile button        `__chatgptSwitchAccount(name)` ACCOUNT <name> | MISSING | FAILED (Slice 535; never sends; the page may reload: check again)
//   LIMIT: <text with the reset time> comes from health, draw and resume when ChatGPT says "out of images ... try again tomorrow at <time>".
//   `__chatgptResume()` continues the wait, never sends                 `__chatgptGrab()` <mime> <bytes> (starts a download chatgpt-<time>.png or .jpg by its type; save it with gemini-step.ps1 save -Bytes <n>)
// On every page load it stores itself in localStorage ('chatsrc' + 'chatver'); chatgpt-draw.md's helper check reads 'chatver'. Never paste or eval this file.
(function chatMain() {
// The version is a hash of this function's own source (CR removed), so a changed file can never keep an old version. chatgpt-draw.md's helper check
// names the hash; chatgpt-grab.test.mjs fails when it differs. After editing this file, copy the new hash from that test's message.
const hashOf = text => { let h = 0x811c9dc5; for (let i = 0; i < text.length; i++) { h ^= text.charCodeAt(i); h = Math.imul(h, 0x01000193) >>> 0; } return h.toString(16).padStart(8, '0'); };
const CHAT_VERSION = hashOf(chatMain.toString().replace(/\r/g, ''));

const CALL_BUDGET_MS = 38000;       // one call never runs longer (Chrome cuts at about 45 s)
const READY_TOTAL_MS = 120000;      // the page may need this long to hydrate
const DRAW_TOTAL_MS = 150000;       // no picture after this long: the answer is TEXT or NOT DRAWN
const POLL_MS = 500;
const TEXT_GRACE_MS = 15000;        // words, no picture, and the answer has not changed for this long: it answered in words
const SETTLE_MS = 3000;             // a picture is READY only when the answer has not changed for this long (no half-drawn preview)
const LIMIT_PATTERN = /(image generation (limit|unavailable)|reached the (image|daily|free) (generation )?limit|out of images|try again (tomorrow|later)? ?at [^.\n]{0,40})/i;   // images only: a generic "usage limit" in any dialog is not this
const RESET_TIME = /\d{1,2}(:\d{2})?\s*(am|pm)/i;
const SELECTOR = {
  // Measured live 2026-12-08: no #prompt-textarea on this build; the composer is the one div[contenteditable] (aria-label "Ask ChatGPT"); 4 hidden input[type=file]
  // (the last accepts any file, the others images); the send button exists only while the composer holds text (empty: "Dictate" and "Start Voice" show instead).
  // Measured live 2026-12-08: with text in the composer the send button is <button type="submit" aria-label="Send">, no id, no data-testid; the only submit button in the composer's form (measured with text in the composer; the empty composer was not checked).
  composer: '#prompt-textarea, div[contenteditable="true"]',
  fileInput: 'input[type=file]',
  send: '[data-testid="send-button"], button[aria-label="Send prompt"], button[aria-label="Send message"], button[aria-label="Send"]',
  formSubmit: 'button[type="submit"]',
  stop: '[data-testid="stop-button"]',
  login: '[data-testid="login-button"]',
  profile: '[data-testid="accounts-profile-button"], button[aria-label="Open profile menu"]',
  menuRows: '[role="menu"] [role="menuitem"], [role="menu"] button, [role="menu"] a',
  // Measured live 2026-12-08: the page no longer carries data-message-author-role (kept as a fallback); a user message is [data-user-message-bubble],
  // an assistant answer is [data-response-body], and one [data-turn-key] holds both of a pair (so the user's attached pictures sit in the same turn).
  user: '[data-user-message-bubble], [data-message-author-role="user"]',
  assistant: '[data-response-body], [data-message-author-role="assistant"]',
  responseBody: '[data-response-body]',
  turn: '[data-turn-key], article',
  userBubble: '[data-user-message-bubble], [data-message-author-role="user"]',
  notice: '[role="dialog"], [role="alert"], [data-testid*="banner"], [data-testid*="limit"]',   // a limit notice, never the sidebar or the whole page
  sidebar: 'nav, aside',
};
const MIME_EXTENSION = { 'image/png': 'png', 'image/jpeg': 'jpg' };   // any other type is re-drawn to a PNG before the download
const MIN_PICTURE_WIDTH = 256;      // a thumbnail or an icon is not the drawing

const pause = ms => new Promise(resolve => setTimeout(resolve, ms));
const all = (root, sel) => Array.from(root.querySelectorAll(sel));
const normal = text => String(text || '').replace(/\s+/g, ' ').trim();
const composer = () => document.querySelector(SELECTOR.composer);
const enabled = el => !!el && !el.disabled && el.getAttribute('aria-disabled') !== 'true';
const composerReady = () => enabled(composer()) && !!document.querySelector(SELECTOR.fileInput);
const userCount = () => all(document, SELECTOR.user).length;
const composerImages = () => {
  const box = composer();
  const form = box && (box.closest ? box.closest('form') : null);
  return form ? all(form, 'img') : [];
};
const attachedCount = () => composerImages().length;
// The pictures the user attached, noted when the prompt is sent (and kept in sessionStorage, so a reloaded page still knows them): they may sit beside
// the bubble in the turn, and are never the drawing. An extra filter only: the structure below is the main one.
const ATTACHED_KEY = 'chatattached';
const readAttached = () => { try { const list = JSON.parse(sessionStorage.getItem(ATTACHED_KEY)); return Array.isArray(list) ? list : []; } catch (e) { return []; } };
const saveAttached = list => { try { sessionStorage.setItem(ATTACHED_KEY, JSON.stringify(list)); } catch (e) { } };
let attachedSrcs = readAttached();
const assistantTurns = () => all(document, SELECTOR.assistant);
const lastAssistant = () => { const turns = assistantTurns(); return turns.length ? turns[turns.length - 1] : null; };
// A picture counts only when it follows the newest user message in the page (the answer comes after it); a page without that information passes.
const afterNewestUser = img => {
  const users = all(document, SELECTOR.userBubble);
  const last = users[users.length - 1];
  return !last || typeof last.compareDocumentPosition !== 'function' || !!(last.compareDocumentPosition(img) & 4);
};
const isAnswerPicture = img => !(img.closest && img.closest(SELECTOR.userBubble)) && !attachedSrcs.includes(img.src) && afterNewestUser(img);
// Pictures of the newest answer: those of the answer body when it holds any, else of the whole turn; never a picture inside a user message,
// before the newest user message, or one of the pictures the user attached.
const answerImages = () => {
  const turn = lastAssistant();
  const scope = turn && turn.closest && turn.closest(SELECTOR.turn) || turn;
  if (!scope) return [];
  const bodies = all(scope, SELECTOR.responseBody);
  const inBody = bodies.length ? all(bodies[bodies.length - 1], 'img').filter(isAnswerPicture) : [];
  return inBody.length ? inBody : all(scope, 'img').filter(isAnswerPicture);
};
const drawnPictures = () => answerImages().filter(img => img.complete && (img.naturalWidth || 0) >= MIN_PICTURE_WIDTH);
const loadingPictures = () => answerImages().filter(img => !img.complete).length;
const chatUrl = () => (window.location && window.location.href) || '';

// A limit notice is read only from the newest answer and from a dialog or banner outside the sidebar (a chat title or an upsell is not a limit).
const inSidebar = el => !!(el.closest && el.closest(SELECTOR.sidebar));
// From the start of the sentence holding the limit words to the end of the sentence holding the reset time (never cut at a length: the time is the point).
const limitSentence = (text, at) => {
  const start = text.slice(0, at).search(/[^.!?]*$/);
  const time = RESET_TIME.exec(text.slice(at));
  const from = time ? at + time.index + time[0].length : at;
  const stop = text.slice(from).search(/[.!?](\s|$)/);
  return normal(text.slice(start, stop < 0 ? text.length : from + stop + 1));
};
const limitText = () => {
  const turn = lastAssistant();
  const sources = all(document, SELECTOR.notice).filter(el => !inSidebar(el)).map(el => normal(el.innerText));
  if (turn) sources.push(normal(turn.innerText));
  for (const text of sources) { const found = text.match(LIMIT_PATTERN); if (found) return limitSentence(text, found.index); }
  return '';
};

const health = () => {
  if (document.querySelector(SELECTOR.login)) return 'SIGNED OUT';
  const limit = limitText();
  if (limit) return 'LIMIT: ' + limit;
  return composerReady() ? 'OK' : 'LOADING';
};

window.__chatgptHealth = () => health();

// The account now shown on the profile button (Slice 535: two Free accounts, one session for every Chrome tab).
// The page has two "Open profile menu" buttons (a hidden, empty one and the sidebar one that shows the name and plan): the shown one with text is the account.
const shown = el => !!(el.offsetWidth || el.offsetHeight);
const GENERIC_LABEL = /^open profile menu$/i;   // the button's own label, not an account name
const labelName = b => [b.getAttribute && b.getAttribute('aria-label'), b.getAttribute && b.getAttribute('title')].map(normal).find(t => t && !GENERIC_LABEL.test(t)) || '';
// The child texts are joined with a newline, so "Elinsoft" and "Free" in two elements never run together as "ElinsoftFree".
const childLines = b => (b.childNodes && b.childNodes.length ? Array.from(b.childNodes).map(n => n.textContent || '').join('\n') : String(b.textContent || ''));
const buttonName = b => normal(String(b.innerText || '').split('\n')[0]) || labelName(b) || normal(childLines(b).split('\n').find(line => normal(line)) || '');
const profileButton = () => { const list = all(document, SELECTOR.profile).filter(shown); return list.find(b => buttonName(b)) || list[0] || null; };
// '' when no name can be read (a collapsed sidebar shows an avatar only): the caller treats that as "cannot tell", never as a changed account.
const accountName = () => { const b = profileButton(); return b ? buttonName(b) : ''; };
// Radix menus open on pointer events, not on a bare click(): these are mouse pointer events, never key events.
const press = el => {
  const init = { bubbles: true, cancelable: true, button: 0, pointerType: 'mouse', isPrimary: true, view: window };
  el.dispatchEvent(new PointerEvent('pointerdown', init));
  el.dispatchEvent(new MouseEvent('mousedown', init));
  el.dispatchEvent(new PointerEvent('pointerup', init));
  el.dispatchEvent(new MouseEvent('mouseup', init));
  el.click();
};
window.__chatgptAccount = () => accountName();
window.__chatgptAttached = () => attachedCount();

let readyStartedAt = 0;
window.__chatgptReady = async (maxMs = CALL_BUDGET_MS) => {
  const callStart = Date.now();
  if (!readyStartedAt) readyStartedAt = callStart;
  const budget = Math.min(maxMs, CALL_BUDGET_MS);
  while (!composerReady() && Date.now() - callStart < budget) await pause(POLL_MS);
  if (composerReady()) { readyStartedAt = 0; return 'READY'; }
  const seconds = Math.round((Date.now() - readyStartedAt) / 1000);
  return Date.now() - readyStartedAt >= READY_TOTAL_MS ? `LOADING ${seconds} (gave up after ${READY_TOTAL_MS / 1000} s)` : `LOADING ${seconds}`;
};

const putPrompt = prompt => {
  const box = composer();
  box.focus();
  document.execCommand('selectAll', false, null);
  document.execCommand('insertText', false, prompt);
  return normal(box.innerText || box.textContent) === normal(prompt);
};

const usable = el => enabled(el) && !!el.offsetParent;
const sendLabel = el => /^(|.*send.*)$/i.test(el.getAttribute('aria-label') || '');
// The composer form's own buttons first (a labelled Send, then a submit button that is empty-labelled or says send), then the page's labelled Send buttons; the first one enabled and visible wins.
const sendCandidates = form => (form ? all(form, SELECTOR.send).concat(all(form, SELECTOR.formSubmit).filter(sendLabel)) : []).concat(all(document, SELECTOR.send));
const findSend = async () => {
  for (let waited = 0; waited < 5000; waited += POLL_MS) {
    const form = composer() && composer().closest('form');
    const button = sendCandidates(form).find(usable);
    if (button) return button;
    await pause(POLL_MS);
  }
  return null;
};

const waitNewUserMessage = async before => {
  for (let waited = 0; waited < 10000; waited += POLL_MS) {
    if (userCount() > before) return true;
    await pause(POLL_MS);
  }
  return false;
};

const refusal = (prompt, pictures) => {
  if (userCount() > 0) return 'REFUSED: this chat already has a message, one prompt per chat';
  if (!composerReady()) return 'REFUSED: composer not ready';
  const attached = attachedCount();
  if (attached < pictures) return `REFUSED: ${attached} picture(s) attached, expected ${pictures}`;
  return '';
};

let drawStartedAt = 0;
let drawBefore = 0;       // pictures already in the newest answer when the prompt was sent
let answersBefore = 0;    // answers on the page when the prompt was sent
// Once the page holds a newer answer than at send time, the newest answer is the new one and starts from no pictures.
const drawBaseline = () => (assistantTurns().length > answersBefore ? 0 : drawBefore);
let answerSignature = '';
let answerChangedAt = 0;
// What the newest answer looks like right now: when this stops changing the answer is finished (a progressive preview keeps changing it).
const answerState = (words, pictures, streaming) => {
  const last = pictures[pictures.length - 1];
  const signature = [pictures.length, last ? last.src + '|' + last.naturalWidth : '', words.length, loadingPictures(), streaming].join('/');
  if (signature !== answerSignature) { answerSignature = signature; answerChangedAt = Date.now(); }
  return Date.now() - answerChangedAt;
};
const waitForDrawing = async () => {
  const callStart = Date.now();
  while (Date.now() - callStart < CALL_BUDGET_MS) {
    const pictures = drawnPictures();
    const elapsed = Date.now() - drawStartedAt;
    const turn = lastAssistant();
    const words = turn ? normal(turn.innerText) : '';
    const streaming = !!document.querySelector(SELECTOR.stop);
    const unchangedMs = answerState(words, pictures, streaming);
    const limit = limitText();
    const baseline = drawBaseline();
    if (pictures.length > baseline && !streaming && unchangedMs >= SETTLE_MS) return `READY | chat=${chatUrl()}`;
    if (limit && pictures.length <= baseline) return 'LIMIT: ' + limit;
    const finished = loadingPictures() === 0 && unchangedMs >= TEXT_GRACE_MS && elapsed >= TEXT_GRACE_MS;
    // Never TEXT or NOT DRAWN while the stop button shows: ChatGPT is still drawing, so the call ends WAITING and the caller resumes.
    if (words && pictures.length <= baseline && !streaming && (finished || elapsed >= DRAW_TOTAL_MS)) return 'TEXT: ' + words.slice(0, 200);
    if (elapsed >= DRAW_TOTAL_MS && !streaming) return `NOT DRAWN: no picture within ${DRAW_TOTAL_MS / 1000} s | chat=${chatUrl()}`;
    await pause(POLL_MS);
  }
  return 'WAITING: still drawing (call __chatgptResume() again)';
};

window.__chatgptDraw = async (prompt, pictures) => {
  const limit = health();
  if (limit.startsWith('LIMIT')) return limit;
  const refused = refusal(prompt, pictures);
  if (refused) return refused;
  if (!putPrompt(prompt)) return 'REFUSED: prompt differs';
  const button = await findSend();
  if (!button) return 'MISSING: send button';
  const before = userCount();
  attachedSrcs = composerImages().map(img => img.src).filter(Boolean);
  saveAttached(attachedSrcs);
  answersBefore = assistantTurns().length;
  drawBefore = drawnPictures().length;
  drawStartedAt = Date.now();
  answerSignature = '';
  answerChangedAt = drawStartedAt;
  button.click();
  if (!(await waitNewUserMessage(before))) return 'UNCONFIRMED: no new message within 10 s (never send again into this chat)';
  return waitForDrawing();
};

window.__chatgptResume = async () => {
  if (!drawStartedAt) return 'REFUSED: nothing was sent from this page';
  return waitForDrawing();
};

// Measured live 2026-12-08: the profile menu's first row (current account + plan, aria-haspopup="menu") opens a submenu whose rows read
// "<name> / <email>" (and "Add account"); only those rows carry an "@", so the first-level row of the same name is never picked.
const menuRowFor = name => {
  const wanted = name.toLowerCase();
  return all(document, SELECTOR.menuRows).find(row => shown(row) && normal(row.innerText).includes('@') && normal(row.innerText).toLowerCase().includes(wanted)) || null;
};
const accountSubmenuTrigger = () => all(document, SELECTOR.menuRows).find(row => shown(row) && row.getAttribute('aria-haspopup') === 'menu' && normal(row.innerText).toLowerCase().includes(accountName().toLowerCase())) || null;

// Opens the profile menu and clicks the row of the other account, then waits until the profile button shows it. ChatGPT may reload the page
// on a switch (the call then dies with the page): the agent re-runs the helper check, __chatgptReady and __chatgptAccount. Never sends a prompt.
window.__chatgptSwitchAccount = async name => {
  if (accountName().toLowerCase().includes(String(name).toLowerCase())) return 'ACCOUNT ' + accountName();
  const profile = profileButton();
  if (!enabled(profile)) return 'MISSING: profile button';
  press(profile);
  let trigger = null;
  for (let waited = 0; waited < 8000 && !trigger; waited += POLL_MS) { await pause(POLL_MS); trigger = accountSubmenuTrigger(); }
  if (!trigger) return 'MISSING: account submenu';
  press(trigger);
  let row = null;
  for (let waited = 0; waited < 8000 && !row; waited += POLL_MS) { await pause(POLL_MS); row = menuRowFor(String(name)); }
  if (!row) return 'MISSING: account row ' + name;
  press(row);
  for (let waited = 0; waited < 25000; waited += POLL_MS) {
    if (accountName().toLowerCase().includes(String(name).toLowerCase()) && composerReady()) return 'ACCOUNT ' + accountName();
    await pause(POLL_MS);
  }
  return 'FAILED: still showing ' + accountName();
};

const download = (blob, name) => {
  const link = document.createElement('a');
  link.href = URL.createObjectURL(blob);
  link.download = name;
  document.body.appendChild(link);
  link.click();
  link.remove();
};

// The file is named from the blob's own type (png or jpeg). Any other type (WebP...) is re-drawn to a lossless PNG, which the save step can read;
// null when that fails.
const asDownloadable = async blob => {
  if (MIME_EXTENSION[blob.type]) return blob;
  let bitmap = null;
  try {
    bitmap = await createImageBitmap(blob);
    const canvas = new OffscreenCanvas(bitmap.width, bitmap.height);
    canvas.getContext('2d').drawImage(bitmap, 0, 0);
    return await canvas.convertToBlob({ type: 'image/png' });
  } catch (e) { return null; }
  finally { if (bitmap && bitmap.close) bitmap.close(); }
};

const pixels = img => (img.naturalWidth || 0) * (img.naturalHeight || img.naturalWidth || 0);   // the drawing is the biggest picture in the answer, not the last one
const largest = list => list.reduce((best, img) => (pixels(img) > pixels(best) ? img : best), list[0]);

window.__chatgptGrab = async () => {
  const pictures = drawnPictures();
  if (!pictures.length) return 'MISSING: no picture in the newest answer';
  const source = largest(pictures).src;
  const response = await fetch(source, { credentials: 'include' });
  if (!response.ok) return `FAILED: fetch ${response.status}`;
  const blob = await asDownloadable(await response.blob());
  if (!blob) return 'FAILED: unsupported picture type';
  download(blob, `chatgpt-${Date.now()}.${MIME_EXTENSION[blob.type]}`);
  return `${blob.type} ${blob.size}`;
};
try {
  localStorage.setItem('chatsrc', `(${chatMain.toString()})()`);
  localStorage.setItem('chatver', CHAT_VERSION);
} catch (e) { }
return 'ready ' + CHAT_VERSION;
})();
