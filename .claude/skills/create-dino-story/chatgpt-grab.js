// ChatGPT picture helper for create-dino-story (Slice 541). The "Dino picture helper" extension (manifest.json in this folder) loads this whole file into every chatgpt.com tab; nobody injects it.
// (After an edit the owner presses Reload on the extension and reloads the ChatGPT tabs.) NO KEY EVENTS anywhere: typing with Chrome key events froze chatgpt.com twice (2026-12-08),
// so all input is DOM (`execCommand`, `element.click()`). The page needs about 35 s after load before its composer works: `await __chatgptReady()` waits for it.
// Every call returns within about 40 s (Chrome cuts a call at about 45 s) with ONE line:
//   `__chatgptHealth()` OK | LOADING | SIGNED OUT | LIMIT: <text>      `__chatgptReady(maxMs=38000)` READY | LOADING <s> (call again, up to 120 s in all)
//   `__chatgptAttachStart()` OK (clears the upload record)  `__chatgptUploadStatus()` OK | UPLOAD FAILED <status> <path part>: <toast text> (Slice 612: a 400+ answer of a non-GET /backend-api/files call; __chatgptDraw answers REFUSED: UPLOAD FAILED ... too)
//   `__chatgptAttached()` <n pictures in the composer, never an "Upload failed" tile>                `__chatgptDraw(prompt, pictures, 'same'?)` ('same' = a follow-up in a chat that already has messages, grabs only the picture after the newest message; Slice 610) READY | chat=<url>, WAITING, TEXT: <200 chars>, REFUSED: ..., UNCONFIRMED: ..., MISSING: ...
//   `__chatgptAccount()` the account shown on the profile button        `__chatgptSwitchAccount(name)` ACCOUNT <name> | MISSING | FAILED (Slice 535; never sends; the page may reload: check again)
//   `__chatgptAccounts()` ACCOUNTS <name> [<row key>] | ... (current marked *) | MISSING     `__chatgptSwitchNext(tried = row keys)` ACCOUNT <row name> [<row key>] | NONE LEFT: <names> | MISSING | FAILED (Slice 597: an account is its switcher row key, never a name)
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
const ACCOUNT_STABLE_MS = 1000;     // after an account switch the button text must hold still this long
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
// A tile that says "Upload failed" holds no attached picture (Slice 612). The tile is the climb from the image through its ancestors that hold only this one
// image, never the prompt box (so typed text never counts), and that add no button of another tile: once the first ancestor with a button (the tile's own
// remove or Retry button) is reached, a parent that holds more buttons is a container of several tiles and ends the climb.
const UPLOAD_FAILED_TEXT = /upload failed/i;
const buttonCount = el => all(el, 'button').length;
const tileEnds = (up, box, form, buttons) => !up || up === form || !up.querySelectorAll || !!(box && up.contains && up.contains(box)) || all(up, 'img').length > 1
  || (buttons > 0 && buttonCount(up) > buttons);
const failedTile = (img, form, box) => {
  let tile = img;
  let buttons = 0;
  for (let up = img.parentElement; !tileEnds(up, box, form, buttons); up = up.parentElement) {
    tile = up;
    buttons = Math.max(buttons, buttonCount(up));
  }
  return UPLOAD_FAILED_TEXT.test(String(tile.innerText || tile.textContent || ''));
};
const composerImages = () => {
  const box = composer();
  const form = box && (box.closest ? box.closest('form') : null);
  return form ? all(form, 'img').filter(img => !failedTile(img, form, box)) : [];
};
// Slice 612: the real HTTP answer of ChatGPT's own upload calls. A status of 400 or more on a NON-GET call of /backend-api/files (with or without a path
// after it) is an upload failure (the owner saw 429 on .../claim_and_finish while the tile said "Upload failed"). A later success of the same call (same file
// id and path part) removes that failure again. The page's fetch is wrapped once, at the earliest point (the extension runs this file at document_start);
// its behaviour and result are untouched, and every line of recording sits in a try, so the wrapper never throws into the page.
const FILES_PATH = /\/backend-api\/files(?:[/?#]|$)/;
const TOAST_SELECTOR = '[role="alert"], [data-sonner-toast], [data-testid*="toast"]';
const UPLOAD_WORD = /upload/i;
const NO_MESSAGE = 'no message';
let uploadFailures = [];
const pathSegments = url => String(url).split(/[?#]/)[0].split('/').filter(Boolean);
const lastPathPart = url => pathSegments(url).pop();
const fileId = url => pathSegments(url).find(part => /^file[-_]/i.test(part)) || '';
// Only an alert that talks about the upload: an unrelated banner is never the evidence.
const toastText = () => {
  for (const el of all(document, TOAST_SELECTOR)) { const text = normal(el.innerText); if (text && UPLOAD_WORD.test(text)) return text.slice(0, 200); }
  return NO_MESSAGE;
};
const noteUpload = (call, status) => {
  const key = `${fileId(call.url)}|${lastPathPart(call.url)}`;
  uploadFailures = uploadFailures.filter(f => f.key !== key);
  if (status >= 400) uploadFailures.push({ key, status, part: lastPathPart(call.url), toast: toastText(), at: Date.now() });
};
const requestCall = (input, init) => {
  const url = String(input && typeof input === 'object' && 'url' in input ? input.url : input);
  const method = String((init && init.method) || (input && typeof input === 'object' && input.method) || 'GET').toUpperCase();
  return FILES_PATH.test(url) && method !== 'GET' && method !== 'HEAD' ? { url, method } : null;
};
const watchUpload = (result, input, init) => {
  try {
    const call = requestCall(input, init);
    if (!call || !result || typeof result.then !== 'function') return;
    result.then(response => { try { noteUpload(call, response && response.status); } catch (e) { } }, () => { });
  } catch (e) { }
};
const wrapFetch = () => {
  const original = window.fetch;
  if (typeof original !== 'function' || original.chatgptWrapped) return;
  const wrapped = function (input, init) {
    const result = original.apply(this, arguments);
    watchUpload(result, input, init);
    return result;
  };
  wrapped.chatgptWrapped = true;
  window.fetch = wrapped;
};
wrapFetch();
// The newest recorded failure as one line; a toast that had not shown yet when the answer came is read again now.
const uploadStatusLine = () => {
  const failure = uploadFailures[uploadFailures.length - 1];
  if (!failure) return 'OK';
  if (failure.toast === NO_MESSAGE) failure.toast = toastText();
  return `UPLOAD FAILED ${failure.status} ${failure.part}: ${failure.toast}`;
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
const limitIn = text => { const found = text.match(LIMIT_PATTERN); return found ? limitSentence(text, found.index) : ''; };
// Slice 614: a limit is read only from ChatGPT's reply to our own prompt, never from a banner.
const replyLimitText = turn => (turn ? limitIn(normal(turn.innerText)) : '');
// A banner or dialog outside the sidebar that talks about a limit: informational only (health reports it as a NOTICE, nothing stops on it).
const noticeLimitText = () => {
  for (const el of all(document, SELECTOR.notice).filter(e => !inSidebar(e))) { const found = limitIn(normal(el.innerText)); if (found) return found; }
  return '';
};

const health = () => {
  if (document.querySelector(SELECTOR.login)) return 'SIGNED OUT';
  const notice = noticeLimitText();
  return (composerReady() ? 'OK' : 'LOADING') + (notice ? ' | NOTICE: ' + notice : '');
};

window.__chatgptHealth = () => health();

// The account now shown on the profile button (Slice 535: one session for every Chrome tab; an account may be Free or paid, Slice 612).
// The page has two "Open profile menu" buttons (a hidden, empty one and the sidebar one that shows the name and plan): the shown one with text is the account.
const shown = el => !!(el.offsetWidth || el.offsetHeight);
const GENERIC_LABEL = /^open profile menu$/i;   // the button's own label, not an account name
const labelName = b => [b.getAttribute && b.getAttribute('aria-label'), b.getAttribute && b.getAttribute('title')].map(normal).find(t => t && !GENERIC_LABEL.test(t)) || '';
// The child texts are joined with a newline, so a name and "Free" in two elements never run together.
const childLines = b => (b.childNodes && b.childNodes.length ? Array.from(b.childNodes).map(n => n.textContent || '').join('\n') : String(b.textContent || ''));
// Measured live 2026-12-10: the button text is "Loading profile / AS / <name> / Free": a loading line and the initials come before the name, the plan after it.
const NOT_A_NAME = /^(loading profile|open profile menu)$/i;
const PLAN_WORD = /^(free|plus|pro|team|go|business|enterprise)$/i;
const INITIALS = /^[A-Z]{1,3}$/;
// One parser for the button and the menu's first-level row: lines split on newlines and " / ", the loading line, the plan word and the initials dropped; the first line left is the name.
const nameLine = text => {
  const raw = String(text || '').split('\n').flatMap(line => line.split(' / ')).map(normal).filter(Boolean);
  // The plan word is only ever the last line ("Go" or "Pro" as an account name stays a name).
  const lines = raw.filter((line, i) => !NOT_A_NAME.test(line) && !(raw.length > 1 && i === raw.length - 1 && PLAN_WORD.test(line)));
  // Half-rendered button ("Loading profile / AS"): only the initials are there, no name yet.
  if (raw.some(line => NOT_A_NAME.test(line)) && lines.length && lines.every(line => INITIALS.test(line))) return '';
  const named = lines.filter(line => !INITIALS.test(line));
  return named.length ? named[0] : (lines[lines.length - 1] || '');
};
const LOADING_TEXT = /loading profile/i;
const firstRealLine = text => normal(String(text || '').split('\n').find(line => normal(line) && !NOT_A_NAME.test(normal(line))) || '');
// Never "Loading profile": a button that is still loading has no name yet.
const buttonName = b => nameLine(b.innerText) || (LOADING_TEXT.test(String(b.innerText || '')) ? '' : (labelName(b) || firstRealLine(childLines(b))));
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
window.__chatgptAttachStart = () => { uploadFailures = []; return 'OK'; };
window.__chatgptUploadStatus = () => uploadStatusLine();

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

// Slice 610: the third argument of __chatgptDraw is SAME_CHAT for a follow-up prompt in a chat that already holds messages (one book, up to 4 pictures);
// anything else is a new chat and keeps the one-prompt-per-chat refusal.
const SAME_CHAT = 'same';
const refusal = (prompt, pictures, mode) => {
  if (mode === SAME_CHAT && userCount() === 0) return 'REFUSED: same chat has no message yet, open the chat that holds the first picture';
  if (mode !== SAME_CHAT && userCount() > 0) return 'REFUSED: this chat already has a message, one prompt per chat';
  if (!composerReady()) return 'REFUSED: composer not ready';
  // A late upload failure (after the tile count matched) is answered as itself, never as a count: the caller maps it to LIMIT attachments.
  const uploadLine = uploadStatusLine();
  if (pictures > 0 && uploadLine !== 'OK') return 'REFUSED: ' + uploadLine;
  const attached = attachedCount();
  if (attached < pictures) return `REFUSED: ${attached} picture(s) attached, expected ${pictures}`;
  return '';
};

// An existing chat loads its messages after the composer is ready: a same chat waits up to 10 s for the first one before it is refused.
const waitChatMessages = async () => {
  for (let waited = 0; waited < 10000 && userCount() === 0; waited += POLL_MS) await pause(POLL_MS);
};

let drawStartedAt = 0;
let drawBefore = 0;       // pictures already in the newest answer when the prompt was sent
let answersBefore = 0;    // answers on the page when the prompt was sent
// The answer to the prompt just sent: none until the page holds a newer answer than at send time (a same chat still shows the previous picture's text).
const newAnswer = () => (assistantTurns().length > answersBefore ? lastAssistant() : null);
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
    const turn = newAnswer();
    const words = turn ? normal(turn.innerText) : '';
    const streaming = !!document.querySelector(SELECTOR.stop);
    const unchangedMs = answerState(words, pictures, streaming);
    // Slice 614: a limit is read only from the reply turn to this send (never a banner, never without a reply); it counts even while the stop button still shows.
    const limit = replyLimitText(turn);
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

window.__chatgptDraw = async (prompt, pictures, mode) => {
  // Slice 614: a banner on the page never stops a send; a limit is only ever read from the reply after the send.
  if (mode === SAME_CHAT) await waitChatMessages();
  const refused = refusal(prompt, pictures, mode);
  if (refused) return refused;
  if (!putPrompt(prompt)) return 'REFUSED: prompt differs';
  const button = await findSend();
  if (!button) return 'MISSING: send button';
  const before = userCount();
  const attachedNow = composerImages().map(img => img.src).filter(Boolean);
  // A same chat keeps the earlier messages' attached pictures on the list; the grab takes only pictures after the newest user message anyway (afterNewestUser).
  attachedSrcs = mode === SAME_CHAT ? attachedSrcs.concat(attachedNow) : attachedNow;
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
// Slice 597: account names are never written in the skill; they are whatever the submenu lists. Names compare case-insensitively with spaces removed ("Ashkan Sirous" = "ashkansirous").
const squash = text => normal(text).replace(/\s+/g, '').toLowerCase();
const sameName = (a, b) => !!squash(a) && squash(a) === squash(b);
// Whole names only (never a substring: "ashkan s" is not "Ashkan Sirous").
// Only the profile menu counts (its rows carry an "@" or open a submenu); any other open menu is not ours to close.
const profileMenuRow = row => normal(row.innerText).includes('@') || row.getAttribute('aria-haspopup') === 'menu';
const menuShown = () => all(document, SELECTOR.menuRows).some(row => shown(row) && profileMenuRow(row));
const accountRows = () => all(document, SELECTOR.menuRows).filter(row => shown(row) && normal(row.innerText).includes('@'));
// A row reads "<name> / <email>": the name is what comes before " / ".
const rowName = row => normal(normal(row.innerText).split(' / ')[0].split(' ').filter(word => !word.includes('@')).join(' '));
// An account's identity is its switcher row key: the row's text, lower case, spaces removed. `tried` holds only row keys; the button's name is never compared with it.
const rowKey = row => squash(row.innerText);
const menuRowFor = name => accountRows().find(row => sameName(rowName(row), name)) || null;
// A row the menu itself marks as the current one (aria-checked / aria-current / aria-selected / data-state=checked / a check icon).
const markedRow = row => {
  const on = a => { const v = row.getAttribute(a); return !!v && v !== 'false'; };
  return on('aria-checked') || on('aria-current') || on('aria-selected') || row.getAttribute('data-state') === 'checked' || !!(row.querySelector && row.querySelector('[data-testid*="check"], svg[class*="check"]'));
};
// The current row: the one row the menu marks, else the one row whose name part equals the parsed button name, else null (unknown: callers answer MISSING, never guess).
const currentRow = rows => {
  const marked = rows.filter(markedRow);
  if (marked.length === 1) return marked[0];
  const name = accountName();
  const named = name ? rows.filter(row => sameName(rowName(row), name)) : [];
  return named.length === 1 ? named[0] : null;
};
// The account row (level 1, aria-haspopup="menu", no email) that opens the submenu: its text is the button's text; none or several: null (MISSING).
const accountSubmenuTrigger = () => {
  const name = accountName();
  const list = all(document, SELECTOR.menuRows).filter(row => shown(row) && row.getAttribute('aria-haspopup') === 'menu' && !normal(row.innerText).includes('@') && name && sameName(nameLine(row.innerText), name));
  return list.length === 1 ? list[0] : null;
};

// Opens the profile menu and its account submenu; null when open, else a MISSING line. The submenu stays open for the caller.
const openAccountSubmenu = async () => {
  if (menuShown() && !(await closeMenu())) return 'MISSING: menu would not close';
  const profile = profileButton();
  if (!enabled(profile)) return 'MISSING: profile button';
  press(profile);
  let trigger = null;
  for (let waited = 0; waited < 8000 && !trigger; waited += POLL_MS) { await pause(POLL_MS); trigger = accountSubmenuTrigger(); }
  if (!trigger) return 'MISSING: account submenu';
  press(trigger);
  for (let waited = 0; waited < 8000 && !accountRows().length; waited += POLL_MS) await pause(POLL_MS);
  return accountRows().length ? null : 'MISSING: account rows';
};
// DOM only: a pointer press on the profile button again closes the menu (never an Escape key event).
// Waits up to 2 s for the rows to go; if the menu is still open, one pointer press on the page body (an outside click). True when closed.
const closeMenu = async () => {
  for (const target of [profileButton, () => document.body]) {
    if (!menuShown()) return true;
    const el = target();
    if (!el) continue;
    press(el);
    for (let waited = 0; waited < 2000 && menuShown(); waited += POLL_MS) await pause(POLL_MS);
  }
  return !menuShown();
};
// Every answer leaves the menu closed; when it will not close the answer says so.
const finish = async answer => ((await closeMenu()) ? answer : answer + ' (menu still open)');

// A row as the agent reads it: `<name> [<row key>]`; the key is what goes into `tried`.
const describeRow = row => rowName(row) + ' [' + rowKey(row) + ']';

// Answers `ACCOUNTS <name> [<key>] | ...` with `*` before the current one (only when it is known) or `MISSING: ...`. Never switches, never sends.
window.__chatgptAccounts = async () => {
  const missing = await openAccountSubmenu();
  if (missing) return finish(missing);
  const rows = accountRows();
  const current = currentRow(rows);
  return finish('ACCOUNTS ' + rows.map(row => (row === current ? '*' : '') + describeRow(row)).join(' | '));
};

// The button's raw text: a switch is done when it differs from before the press, holds no "Loading profile" and stays the same for 1 s. No name is compared.
const rawButtonText = () => { const b = profileButton(); return b ? String(b.innerText || '') : ''; };
const waitForAccount = async (before, answer) => {
  let seen = null;
  let since = 0;
  for (let waited = 0; waited < 25000; waited += POLL_MS) {
    const now = rawButtonText();
    if (now === before || LOADING_TEXT.test(now)) seen = null;
    else if (now !== seen) { seen = now; since = Date.now(); }
    else if (Date.now() - since >= ACCOUNT_STABLE_MS && composerReady()) return finish(answer);
    await pause(POLL_MS);
  }
  return finish('FAILED: still showing ' + accountName());
};

const pressRow = async row => {
  try { press(row); return null; } catch (error) { return finish('FAILED: ' + error.message); }
};

// Opens the profile menu and clicks the row of the other account, then waits until the profile button shows it. ChatGPT may reload the page
// on a switch (the call then dies with the page): the agent re-runs the helper check, __chatgptReady and __chatgptAccount. Never sends a prompt.
window.__chatgptSwitchAccount = async name => {
  const before = accountName();
  if (sameName(before, String(name))) return 'ACCOUNT ' + before;
  const beforeText = rawButtonText();
  const missing = await openAccountSubmenu();
  if (missing) return finish(missing);
  const row = menuRowFor(String(name));
  if (!row) return finish('MISSING: account row ' + name);
  const answer = 'ACCOUNT ' + rowName(row);
  const failed = await pressRow(row);
  return failed || waitForAccount(beforeText, answer);
};

// `tried` = row keys (the text inside [...] of __chatgptAccounts) of accounts already out of images. The current row is always counted in.
// Switches to the first listed row whose key is not in it. Answers `ACCOUNT <row name> [<row key>]`, `NONE LEFT: <listed names>`,
// `MISSING: current account` (the menu marks no row and no row is named like the button), `MISSING: ...` or `FAILED: ...`. Never sends a prompt.
window.__chatgptSwitchNext = async tried => {
  const beforeText = rawButtonText();
  const missing = await openAccountSubmenu();
  if (missing) return finish(missing);
  const rows = accountRows();
  const current = currentRow(rows);
  if (!current) return finish('MISSING: current account');
  const out = [...[].concat(tried == null ? [] : tried).map(squash), rowKey(current)];
  const next = rows.find(row => !out.includes(rowKey(row)));
  if (!next) return finish('NONE LEFT: ' + rows.map(rowName).join(' | '));
  const failed = await pressRow(next);
  return failed || waitForAccount(beforeText, 'ACCOUNT ' + describeRow(next));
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
