// Run: node --test "tools/dino/*.test.mjs" (Slice 480 C2: the Microsoft Store trailer). No real call: fetch, bucket and zip are fakes.
import test from "node:test";
import assert from "node:assert/strict";
import { existsSync } from "node:fs";
import path from "node:path";

import { sha256Hex } from "./content/layout.mjs";
import { DINO_APP_ID, THUMBNAIL_PATH, VIDEO_PATH, buildTrailer, describeValue, diffPaths, parseArgs, readSpec, scrub, sendTrailer, stage, zipFiles } from "./partner-center-trailer.mjs";

const ENV = { AZURE_AD_TENANT_ID: "tenant", AZURE_AD_APPLICATION_CLIENT_ID: "cid", AZURE_AD_APPLICATION_SECRET: "sec", STORE_APP_ID: DINO_APP_ID };
const APP_URL = `https://manage.devcenter.microsoft.com/v1.0/my/applications/${DINO_APP_ID}`;
const NEW_ID = "222";
const NEW_URL = `${APP_URL}/submissions/${NEW_ID}`;
const SIGNATURE = "SeCrEt+SiG";
const UPLOAD_URL = `https://bin.blob.core.windows.net/ingestion/x?sv=2014&sig=${SIGNATURE}&sp=rwl`;
const PUBLISHED_ID = "111";
const PUBLISHED_URL = `${APP_URL}/submissions/${PUBLISHED_ID}`;
const READ_PUBLISHED = `GET app/submissions/${PUBLISHED_ID}`;

function png(width, height) {
  const bytes = Buffer.alloc(40);
  Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]).copy(bytes);
  bytes.writeUInt32BE(width, 16);
  bytes.writeUInt32BE(height, 20);
  return bytes;
}

const VIDEO = Buffer.from("a video");
const THUMBNAIL = png(1920, 1080);
const describe = (bytes) => ({ sha256: sha256Hex(bytes), size: bytes.length });
const specOf = (video, thumbnail) => ({ title: "Trailer title", video: describe(video), thumbnail: describe(thumbnail) });

const listing = (types) => ({ baseListing: { description: "Books", images: types.map((imageType) => ({ imageType, fileName: "a.png" })) } });
const cloneBody = () => ({
  id: NEW_ID,
  visibility: "Public",
  pricing: { priceId: "Free" },
  listings: { "en-us": listing(["Screenshot", "PromotionalArt16x9"]), "en-gb": listing(["Screenshot"]), "sv-se": listing(["Screenshot"]) },
  applicationPackages: [{ fileName: "a.msix", id: "9" }],
  status: "PendingCommit",
  statusDetails: { errors: [] },
  fileUploadUrl: UPLOAD_URL,
  trailers: [],
});
/** The published submission: the same listings, pricing and packages; its other fields are its own. */
const publishedBody = (over = {}) => ({ ...cloneBody(), id: PUBLISHED_ID, friendlyName: "Submission 8", status: "Published", ...over });
const published = (body) => ({ [`GET ${PUBLISHED_URL}`]: () => answer(200, body) });

const answer = (status, body) => ({ ok: status < 300, status, headers: new Headers(), text: async () => (typeof body === "string" ? body : JSON.stringify(body)), json: async () => body });

/** A small Partner Center. `replies` overrides an answer by "METHOD url" (a function, called with the state). */
function store({ app = {}, replies = {}, statuses = ["CommitStarted", "PreProcessing"] } = {}) {
  const state = { calls: [], submission: null, app: { hasAdvancedListingPermission: true, lastPublishedApplicationSubmission: { id: "111" }, ...app } };
  const normal = {
    [`GET ${APP_URL}`]: () => answer(200, { ...state.app, ...(state.submission ? { pendingApplicationSubmission: { id: NEW_ID } } : {}) }),
    [`POST ${APP_URL}/submissions`]: () => answer(201, (state.submission = cloneBody())),
    [`PUT ${NEW_URL}`]: (body) => answer(200, (state.submission = { ...JSON.parse(body), trailers: JSON.parse(body).trailers.map((t) => ({ ...t, id: "77", videoFileId: "78" })) })),
    [`GET ${NEW_URL}`]: () => answer(200, state.submission),
    [`GET ${PUBLISHED_URL}`]: () => answer(200, publishedBody()),
    [`POST ${NEW_URL}/commit`]: () => answer(202, { status: "CommitStarted" }),
    [`GET ${NEW_URL}/status`]: () => answer(200, { status: statuses.length > 1 ? statuses.shift() : statuses[0], statusDetails: { errors: [{ code: "MissingFiles", details: `see ${UPLOAD_URL}` }] } }),
    [`DELETE ${NEW_URL}`]: () => ((state.submission = null), answer(204, "")),
  };
  const fetchFn = async (url, init) => {
    if (url.includes("/oauth2/token")) return answer(200, { access_token: "tok" });
    if (url.includes(".blob.core.windows.net")) {
      state.calls.push("UPLOAD");
      state.upload = { url, init };
      return (replies.UPLOAD ?? (() => answer(201, "")))(state);
    }
    const name = `${init.method} ${url}`;
    state.calls.push(name.replace(APP_URL, "app"));
    return replies[name] ? replies[name](state, init.body) : normal[name](init.body);
  };
  return { state, fetchFn };
}

const count = (state, call) => state.calls.filter((c) => c === call).length;
const CREATE = "POST app/submissions";
const COMMIT = `POST app/submissions/${NEW_ID}/commit`;
const DELETE = `DELETE app/submissions/${NEW_ID}`;

/** Runs the tool against the fake store; whatever happens, no line and no error may hold the signature. */
async function run(fake, { apply = false, env = ENV, thumbnail = THUMBNAIL, spec = specOf(VIDEO, thumbnail), files = [VIDEO, thumbnail], deps = {} } = {}) {
  const lines = [];
  const masked = [];
  const zips = [];
  const bucket = { get: async (key) => (key.endsWith(".mp4") ? files[0] : files[1]) };
  const zip = (entries) => (zips.push(entries), Buffer.from("zip bytes"));
  const all = { fetchFn: fake.fetchFn, bucket, zip, log: (l) => lines.push(l), mask: (s) => masked.push(s), sleep: async () => {}, spec, ...deps };
  const error = await sendTrailer(env, { apply }, all).then(() => null, (e) => e);
  const text = [...lines, error?.message ?? ""].join("\n");
  assert.doesNotMatch(text, /SeCrEt|sig=[^[]/, "a signed URL reached the public log");
  return { error, lines, text, masked, zips, state: fake.state };
}

test("a dry run puts the trailer in, checks it, never commits and deletes its submission", async () => {
  const { error, text, zips, masked, state } = await run(store());
  assert.equal(error, null);
  assert.deepEqual(state.calls, ["GET app", CREATE, `GET app/submissions/${NEW_ID}`, `PUT app/submissions/${NEW_ID}`, "UPLOAD", `GET app/submissions/${NEW_ID}`, READ_PUBLISHED, DELETE, "GET app"]);
  assert.equal(state.submission, null);
  assert.deepEqual(Object.keys(zips[0]), [VIDEO_PATH, THUMBNAIL_PATH]);
  assert.match(text, /trailers: none[\s\S]*trailers: 1[\s\S]*image types: Screenshot, PromotionalArt16x9/);
  assert.match(text, /dry run: nothing was committed/);
  assert.ok(masked.includes(UPLOAD_URL));
});

test("the upload is a block blob and a plus in the signature is sent as %2B", async () => {
  const { state } = await run(store());
  assert.equal(state.upload.url, UPLOAD_URL.replace("+", "%2B"));
  assert.equal(state.upload.init.method, "PUT");
  assert.equal(state.upload.init.headers["x-ms-blob-type"], "BlockBlob");
});

test("only trailers change in what is sent, and only the English listings get one", async () => {
  let sent;
  const fake = store();
  const fetchFn = (url, init) => { if (init?.method === "PUT" && url === NEW_URL) sent = JSON.parse(init.body); return fake.fetchFn(url, init); };
  await run({ ...fake, fetchFn });
  assert.deepEqual(diffPaths({ ...cloneBody(), trailers: 0 }, { ...sent, trailers: 0 }), []);
  assert.deepEqual(sent.trailers, [buildTrailer(cloneBody(), "Trailer title")]);
  assert.deepEqual(Object.keys(sent.trailers[0].trailerAssets), ["en-us", "en-gb"]);
});

test("apply commits once and does not delete", async () => {
  const { error, text, state } = await run(store(), { apply: true });
  assert.equal(error, null);
  assert.equal(count(state, COMMIT), 1);
  assert.equal(count(state, DELETE), 0);
  assert.equal(state.calls[state.calls.indexOf(COMMIT) - 1], READ_PUBLISHED);
  assert.match(text, /listings, pricing and packages are as published/);
  assert.match(text, /submission 222 is committed; status PreProcessing/);
});

test("a pending submission is refused and left alone", async () => {
  const { error, state } = await run(store({ app: { pendingApplicationSubmission: { id: "999" } } }), { apply: true });
  assert.match(error.message, /already pending \(id 999\)/);
  assert.deepEqual(state.calls, ["GET app"]);
});

for (const value of [false, undefined, "true"]) {
  test(`hasAdvancedListingPermission ${JSON.stringify(value)} is refused before anything is created`, async () => {
    const { error, state } = await run(store({ app: { hasAdvancedListingPermission: value } }));
    assert.match(error.message, /hasAdvancedListingPermission/);
    assert.deepEqual(state.calls, ["GET app"]);
  });
}

test("a file of the wrong size, content or picture size is refused before anything is created", async () => {
  const small = png(1280, 720);
  const cases = [
    [{ files: [Buffer.from("a vide"), THUMBNAIL] }, /video has 6 bytes, expected 7/],
    [{ files: [Buffer.from("b video"), THUMBNAIL] }, /video does not hash/],
    [{ thumbnail: small }, /thumbnail is 1280x720/],
    [{ thumbnail: Buffer.from("no picture") }, /not a PNG/],
    [{ deps: { bucket: { get: async () => { throw new Error("NoSuchKey"); } } } }, /cannot read the video .*NoSuchKey/],
  ];
  for (const [options, message] of cases) {
    const { error, state } = await run(store(), { apply: true, ...options });
    assert.match(error.message, message);
    assert.deepEqual(state.calls, ["GET app"]);
  }
});

test("another app's id is refused before any call", async () => {
  const { error, state } = await run(store(), { env: { ...ENV, STORE_APP_ID: "9OTHER" } });
  assert.match(error.message, /refused/);
  assert.deepEqual(state.calls, []);
});

test("a failure half way deletes the submission, also with apply", async () => {
  const signed = `<Error>${UPLOAD_URL} sig=${SIGNATURE}</Error>`;
  const cases = [
    [{ replies: { [`PUT ${NEW_URL}`]: () => answer(400, `bad: ${signed}`) } }, {}, /HTTP 400/],
    [{ replies: { UPLOAD: () => answer(403, signed) } }, {}, /ZIP upload failed: HTTP 403/],
    [{ replies: { UPLOAD: () => { throw new Error(`cannot reach ${UPLOAD_URL}`); } } }, {}, /cannot reach/],
    [{}, { deps: { zip: () => { throw new Error("zip is not installed"); } } }, /zip is not installed/],
    [{ replies: { [`GET ${NEW_URL}`]: (state) => answer(200, { ...state.submission, trailers: [] }) } }, {}, /0 trailers, expected 1/],
  ];
  for (const [fakeOptions, options, message] of cases) {
    const { error, state } = await run(store(fakeOptions), { apply: true, ...options });
    assert.match(error.message, message);
    assert.equal(count(state, COMMIT), 0);
    assert.equal(count(state, DELETE), 1);
    assert.equal(state.submission, null);
  }
});

test("a submission without an English listing is deleted again", async () => {
  const replies = { [`POST ${APP_URL}/submissions`]: (state) => answer(201, (state.submission = { ...cloneBody(), listings: { "sv-se": listing([]) } })) };
  const { error, state } = await run(store({ replies }), { apply: true });
  assert.match(error.message, /no English listing/);
  assert.equal(count(state, DELETE), 1);
});

const PUT = `PUT app/submissions/${NEW_ID}`;
/** The first read answers with `first` over the created submission, every read after the PUT with `later` over the saved one. */
const reads = (first, later = {}) => ({ [`GET ${NEW_URL}`]: (state) => answer(200, { ...state.submission, ...(state.calls.includes(PUT) ? later : first) }) });

test("a change in any other field refuses the commit, prints old and new and deletes", async () => {
  const { error, lines, state } = await run(store({ replies: reads({}, { pricing: { priceId: "Tier2" } }) }), { apply: true });
  assert.match(error.message, /1 other field\(s\) changed/);
  assert.ok(lines.includes('  differs: pricing.priceId: old "Free" -> new "Tier2"'));
  assert.equal(count(state, COMMIT), 0);
  assert.equal(count(state, DELETE), 1);
});

test("a zh-hans title that changes after the PUT refuses the commit", async () => {
  const titled = (title) => ({ listings: { ...cloneBody().listings, "zh-hans": { baseListing: { title } } } });
  const { error, lines, state } = await run(store({ replies: reads(titled("one"), titled("two")) }), { apply: true });
  assert.match(error.message, /1 other field\(s\) changed/);
  assert.ok(lines.includes('  differs: listings.zh-hans.baseListing.title: old "one" -> new "two"'));
  assert.equal(count(state, COMMIT), 0);
  assert.equal(count(state, DELETE), 1);
});

test("the first read, not the create answer, is what is sent and compared; their differences are printed", async () => {
  const first = { friendlyName: "Submission 9", pricing: { priceId: "Free", isAdvancedPricingModel: true }, applicationPackages: [{ fileName: "a.msix" }] };
  let sent;
  const fake = store({ replies: { ...reads(first), ...published(publishedBody({ pricing: first.pricing, applicationPackages: first.applicationPackages })) } });
  const fetchFn = (url, init) => { if (init?.method === "PUT" && url === NEW_URL) sent = JSON.parse(init.body); return fake.fetchFn(url, init); };
  const { error, lines, state } = await run({ ...fake, fetchFn }, { apply: true });
  assert.equal(error, null);
  assert.deepEqual({ ...sent, trailers: [] }, { ...cloneBody(), ...first });
  assert.equal(count(state, COMMIT), 1);
  assert.deepEqual(lines.filter((l) => /differ/.test(l)), [
    "create answer against the first read: 3 field(s) differ",
    "  differs: pricing.isAdvancedPricingModel: old (missing) -> new true",
    '  differs: applicationPackages.0.id: old "9" -> new (missing)',
    '  differs: friendlyName: old (missing) -> new "Submission 9"',
    "nothing but the trailer differs from the submission as it was read before the change",
  ]);
});

test("a first read that fails or is not our submission deletes it before anything is sent", async () => {
  const cases = [
    [() => answer(500, `oops ${UPLOAD_URL}`), /HTTP 500/],
    [() => answer(200, ""), /could not be read back/],
    [() => answer(200, { ...cloneBody(), id: "333" }), /could not be read back/],
  ];
  for (const [reply, message] of cases) {
    const { error, state } = await run(store({ replies: { [`GET ${NEW_URL}`]: reply } }), { apply: true });
    assert.match(error.message, message);
    assert.equal(count(state, PUT), 0);
    assert.equal(count(state, DELETE), 1);
  }
});

test("the ZIP goes to the create answer's address, whatever the first read holds, and every address is masked", async () => {
  const other = "https://bin.blob.core.windows.net/ingestion/y?sig=SeCrEtOther";
  for (const fileUploadUrl of [undefined, null, other]) {
    const { error, masked, state } = await run(store({ replies: reads({ fileUploadUrl }) }));
    assert.equal(error, null);
    assert.equal(state.upload.url, UPLOAD_URL.replace("+", "%2B"));
    assert.ok(masked.includes(UPLOAD_URL));
    assert.equal(masked.includes(other), fileUploadUrl === other);
  }
});

test("a signed address in a differing field is not printed, at any depth and in both comparisons", async () => {
  // run() itself fails when the signature reaches a line.
  const signed = { note: UPLOAD_URL, list: [`see ${UPLOAD_URL} here`, { fileUploadUrl: "SeCrEt" }], [UPLOAD_URL]: 1, plain: "kept" };
  const { error, text } = await run(store({ replies: reads({ a: signed, b: UPLOAD_URL, c: { fileUploadUrl: "SeCrEt" } }, { a: 1, b: `x ${UPLOAD_URL}`, c: { fileUploadUrl: "SeCrEt2" } }) }), { apply: true });
  assert.match(error.message, /3 other field\(s\) changed/);
  assert.match(text, /differs: a: old \(missing\) -> new \{ "note"/);
  assert.match(text, /differs: a: old \{ "note".* -> new 1/);
  assert.match(text, /"plain": "kept"/);
  assert.match(text, /differs: c\.fileUploadUrl: old \[removed\] -> new \[removed\] \(they differ only/);
});

test("a value is one capped line, tells a text from a number, and is never a workflow command", () => {
  assert.equal(describeValue("1"), '"1"');
  assert.equal(describeValue(1), "1");
  assert.equal(describeValue(null), "null");
  assert.equal(describeValue(undefined), "(missing)");
  assert.equal(describeValue(["a", { b: false }]), '[ "a", { "b": false } ]');
  assert.doesNotMatch(describeValue("a\n::error::x ##[group]"), /\n|::|##\[/);
  assert.ok(describeValue({ long: "x".repeat(5000) }).length <= 400);
});

test("both comparisons stop at 50 lines and still name the whole count", async () => {
  const many = (value) => ({ extra: Object.fromEntries(Array.from({ length: 60 }, (_, i) => [`f${i}`, value])) });
  const created = { [`POST ${APP_URL}/submissions`]: (state) => answer(201, (state.submission = { ...cloneBody(), ...many(1) })) };
  const { error, lines } = await run(store({ replies: { ...created, ...reads(many(2), many(3)) } }));
  assert.match(error.message, /60 other field\(s\) changed/);
  assert.ok(lines.includes("create answer against the first read: 60 field(s) differ"));
  assert.equal(lines.filter((l) => l.endsWith("old 1 -> new 2")).length, 50);
  assert.equal(lines.filter((l) => l.endsWith("old 2 -> new 3")).length, 50);
});

const onPublished = (state) => state.calls.filter((c) => c.endsWith(`/submissions/${PUBLISHED_ID}`) || c.includes(`/submissions/${PUBLISHED_ID}/`));
const assertRefused = (state) => {
  assert.equal(count(state, COMMIT), 0);
  assert.equal(count(state, DELETE), 1);
  assert.equal(state.submission, null);
};

for (const apply of [false, true]) {
  test(`a first read that is not as published refuses, apply ${apply}; the published submission is only read`, async () => {
    const live = publishedBody({ pricing: { priceId: "Tier2" }, applicationPackages: [{ fileName: "b.msix", id: "9" }], listings: { ...cloneBody().listings, "zh-hans": { baseListing: { title: "live" } } } });
    const { error, lines, state } = await run(store({ replies: published(live) }), { apply });
    assert.equal(error.message, "3 field(s) of the first read are not as published, so this is not committed");
    assert.ok(lines.includes(`published submission ${PUBLISHED_ID} (old) against the first read (new):`));
    assert.ok(lines.includes('  differs: pricing.priceId: old "Tier2" -> new "Free"'));
    assert.ok(lines.includes('  differs: applicationPackages.0.fileName: old "b.msix" -> new "a.msix"'));
    assert.ok(lines.includes('  differs: listings.zh-hans: old { "baseListing": { "title": "live" } } -> new (missing)'));
    assert.deepEqual(onPublished(state), [READ_PUBLISHED]);
    assertRefused(state);
  });
}

test("one run prints both comparisons and names both in the refusal", async () => {
  const replies = { ...reads({}, { visibility: "Private" }), ...published(publishedBody({ pricing: { priceId: "Tier2" } })) };
  const { error, lines, state } = await run(store({ replies }), { apply: true });
  assert.equal(error.message, "1 other field(s) changed; 1 field(s) of the first read are not as published, so this is not committed");
  assert.ok(lines.includes('  differs: visibility: old "Public" -> new "Private"'));
  assert.ok(lines.includes('  differs: pricing.priceId: old "Tier2" -> new "Free"'));
  assertRefused(state);
});

// C3's second dry run: what the draft's GET shows after every PUT although the published submission comes out right.
const ZH_TITLE = "Dino: \u513f\u7ae5\u7ed8\u672c\u4e0e\u6545\u4e8b";
const OLD_NAME = "Dino Book Reader";
const zhListings = (title) => ({ ...cloneBody().listings, "zh-hans": { baseListing: { title } } });
const packages = (...targets) => targets.map((targetPlatform, i) => ({ fileName: `${i}.msix`, ...(targetPlatform && { targetPlatform }) }));
const SENT = { friendlyName: "Submission 196", pricing: { priceId: "Free", isAdvancedPricingModel: true }, listings: zhListings(ZH_TITLE), applicationPackages: packages("Windows10", "Windows10") };
const ECHO = { friendlyName: undefined, pricing: { priceId: "Free", isAdvancedPricingModel: false }, listings: zhListings(OLD_NAME), applicationPackages: packages(undefined, undefined) };
const ACCEPTED_LINES = [
  "  accepted: pricing.isAdvancedPricingModel: old true -> new false",
  `  accepted: listings.zh-hans.baseListing.title: old "${ZH_TITLE}" -> new "${OLD_NAME}"`,
  '  accepted: applicationPackages.0.targetPlatform: old "Windows10" -> new (missing)',
  '  accepted: applicationPackages.1.targetPlatform: old "Windows10" -> new (missing)',
  '  accepted: friendlyName: old "Submission 196" -> new (missing)',
];
/** A run whose first read is `first` (also what is published, unless `live` says otherwise) and whose read after the PUT is `later`. */
const echoRun = ({ first = SENT, later = ECHO, live = {}, apply = true } = {}) => run(store({ replies: { ...reads(first, later), ...published(publishedBody({ ...first, ...live })) } }), { apply });

for (const apply of [false, true]) {
  test(`the known draft echoes are printed as accepted and do not refuse, apply ${apply}`, async () => {
    const { error, lines, state } = await echoRun({ apply });
    assert.equal(error, null);
    assert.deepEqual(lines.filter((l) => l.startsWith("  accepted: ")).sort(), [...ACCEPTED_LINES].sort());
    assert.ok(lines.includes("nothing but the trailer and 5 accepted field(s) differs from the submission as it was read before the change"));
    assert.equal(count(state, COMMIT), apply ? 1 : 0);
    assert.equal(count(state, DELETE), apply ? 0 : 1);
  });

  test(`a real change next to the known echoes still refuses, apply ${apply}`, async () => {
    const { error, lines, state } = await echoRun({ apply, later: { ...ECHO, pricing: { priceId: "Tier2", isAdvancedPricingModel: false } } });
    assert.equal(error.message, "1 other field(s) changed, so this is not committed");
    assert.ok(lines.includes('  differs: pricing.priceId: old "Free" -> new "Tier2"'));
    assert.equal(lines.filter((l) => l.startsWith("  accepted: ")).length, 5);
    assertRefused(state);
  });
}

test("a near miss of a known echo is refused", async () => {
  const pricing = (isAdvancedPricingModel) => ({ pricing: { priceId: "Free", ...(isAdvancedPricingModel !== undefined && { isAdvancedPricingModel }) } });
  const other = (field, value) => ({ listings: { ...cloneBody().listings, "zh-hans": { baseListing: { title: ZH_TITLE, [field]: value } } } });
  const cases = [
    ["pricing.isAdvancedPricingModel", pricing(false), pricing(true)],
    ["pricing.isAdvancedPricingModel", pricing(true), pricing(undefined)],
    ["pricing.isAdvancedPricingModel", pricing(undefined), pricing(false)],
    ["pricing", pricing(true), { pricing: undefined }],
    ["friendlyName", { friendlyName: "Submission 196" }, { friendlyName: "Submission 197" }],
    ["friendlyName", { friendlyName: "Submission 196" }, { friendlyName: null }],
    ["friendlyName", {}, { friendlyName: "Submission 196" }],
    ["applicationPackages.0.targetPlatform", { applicationPackages: packages("Windows10") }, { applicationPackages: packages("Windows8") }],
    ["applicationPackages.0.targetPlatform", { applicationPackages: packages(undefined) }, { applicationPackages: packages("Windows10") }],
    ["applicationPackages.1", { applicationPackages: packages("Windows10", "Windows10") }, { applicationPackages: packages("Windows10") }],
    ["listings.zh-hans.baseListing.title", { listings: zhListings(ZH_TITLE) }, { listings: zhListings("Another name") }],
    ["listings.zh-hans.baseListing.title", { listings: zhListings(ZH_TITLE) }, { listings: zhListings(undefined) }],
    ["listings.zh-hans.baseListing.title", { listings: zhListings(OLD_NAME) }, { listings: zhListings(ZH_TITLE) }],
    ["listings.zh-hans.baseListing.title", { listings: zhListings(null) }, { listings: zhListings(OLD_NAME) }],
    ["listings.zh-hans.baseListing.shortTitle", { listings: other("shortTitle", "Dino").listings }, { listings: other("shortTitle", OLD_NAME).listings }],
  ];
  for (const [field, first, later] of cases) {
    const { error, lines, state } = await echoRun({ first, later });
    assert.equal(error?.message, "1 other field(s) changed, so this is not committed", field);
    assert.ok(lines.some((l) => l.startsWith(`  differs: ${field}: `)), field);
    assert.ok(!lines.some((l) => l.startsWith("  accepted: ")), field);
    assertRefused(state);
  }
});

test("a title that was not sent as published is refused in both comparisons", async () => {
  for (const title of [OLD_NAME, "Another name", undefined]) {
    const { error, lines, state } = await echoRun({ live: { listings: zhListings(title) } });
    assert.equal(error.message, "1 other field(s) changed; 1 field(s) of the first read are not as published, so this is not committed");
    assert.ok(lines.includes(`  differs: listings.zh-hans.baseListing.title: old "${ZH_TITLE}" -> new "${OLD_NAME}"`));
    assertRefused(state);
  }
});

test("the published comparison accepts none of the known echoes", async () => {
  const { error, lines, state } = await echoRun({ first: { ...ECHO, friendlyName: "Submission 196" }, later: {}, live: SENT });
  assert.equal(error.message, "4 field(s) of the first read are not as published, so this is not committed");
  assert.ok(!lines.some((l) => l.startsWith("  accepted: ")));
  assertRefused(state);
});

test("a published submission that cannot be read refuses after the changed fields are printed, and proves no title", async () => {
  const replies = { ...reads(SENT, ECHO), [`GET ${PUBLISHED_URL}`]: () => answer(500, "oops") };
  const { error, lines, state } = await run(store({ replies }), { apply: true });
  assert.match(error.message, /HTTP 500/);
  assert.ok(lines.includes(`  differs: listings.zh-hans.baseListing.title: old "${ZH_TITLE}" -> new "${OLD_NAME}"`));
  assertRefused(state);
});

test("an app that names no published submission refuses", async () => {
  for (const lastPublishedApplicationSubmission of [undefined, {}, { id: "../x" }]) {
    const { error, state } = await run(store({ app: { lastPublishedApplicationSubmission } }), { apply: true });
    assert.match(error.message, /names no published submission/);
    assert.equal(state.calls.filter((c) => c.startsWith("GET app/submissions/") && !c.endsWith(NEW_ID)).length, 0);
    assertRefused(state);
  }
});

test("a published submission that cannot be read, or is another one, refuses", async () => {
  const cases = [
    [() => answer(500, `oops ${UPLOAD_URL}`), /HTTP 500/],
    [() => { throw new Error("socket closed"); }, /socket closed/],
    [() => answer(200, ""), /published submission 111 could not be read/],
    [() => answer(200, publishedBody({ id: "333" })), /published submission 111 could not be read/],
  ];
  for (const [reply, message] of cases) {
    const { error, state } = await run(store({ replies: { [`GET ${PUBLISHED_URL}`]: reply } }), { apply: true });
    assert.match(error.message, message);
    assert.deepEqual(onPublished(state), [READ_PUBLISHED]);
    assertRefused(state);
  }
});

test("the published read's upload address is masked and never logged, and signed or secret values stay hidden", async () => {
  // run() itself fails when a signature reaches a line.
  const fileUploadUrl = "https://bin.blob.core.windows.net/ingestion/p?sig=SeCrEtPublished";
  const live = publishedBody({ fileUploadUrl, pricing: { priceId: "Free", note: fileUploadUrl, notesForCertification: "password: hunter2" } });
  const { error, text, masked } = await run(store({ replies: published(live) }), { apply: true });
  assert.match(error.message, /2 field\(s\) of the first read are not as published/);
  assert.ok(masked.includes(fileUploadUrl));
  assert.doesNotMatch(text, /ingestion\/p\?sig=S|fileUploadUrl|hunter2/);
  assert.match(text, /differs: pricing\.notesForCertification: old \[removed\] -> new \(missing\)/);
});

test("the published comparison stops at 50 lines and names the whole count", async () => {
  const many = Object.fromEntries(Array.from({ length: 60 }, (_, i) => [`f${i}`, 1]));
  const { error, lines } = await run(store({ replies: published(publishedBody({ pricing: { priceId: "Free", ...many } })) }));
  assert.match(error.message, /60 field\(s\) of the first read are not as published/);
  assert.equal(lines.filter((l) => l.endsWith("old 1 -> new (missing)")).length, 50);
});

test("notesForCertification is never shown: as a path, as a nested key, in a whole listing or the root", () => {
  const notes = "user: t@example.com password: hunter2";
  assert.equal(describeValue(notes, "notesForCertification"), "[removed]");
  assert.equal(describeValue(notes, "x.notesForCertification.0"), "[removed]");
  assert.equal(describeValue({ notesForCertification: notes }, "(root)"), '{ "notesForCertification": "[removed]" }');
  assert.equal(describeValue({ "en-us": [{ notesForCertification: notes }] }, "listings"), '{ "en-us": [ { "notesForCertification": "[removed]" } ] }');
});

test("a differing notesForCertification refuses the commit and neither value is printed", async () => {
  const replies = reads({ notesForCertification: "password: hunter1" }, { notesForCertification: "password: hunter2" });
  const { error, text, lines, state } = await run(store({ replies }), { apply: true });
  assert.match(error.message, /1 other field\(s\) changed/);
  assert.ok(lines.includes("  differs: notesForCertification: old (missing) -> new [removed]"));
  assert.ok(lines.includes("  differs: notesForCertification: old [removed] -> new [removed] (they differ only in white space, after the cut or in a removed part)"));
  assert.doesNotMatch(text, /hunter/);
  assertRefused(state);
});

test("a failed commit prints its errors and deletes the submission", async () => {
  const { error, text, state } = await run(store({ statuses: ["CommitStarted", "CommitFailed"] }), { apply: true });
  assert.match(error.message, /the commit failed/);
  assert.match(text, /errors: MissingFiles/);
  assert.equal(count(state, DELETE), 1);
});

test("a commit in an unknown state is reported with id and status and never deleted", async () => {
  const cases = [
    [{ replies: { [`POST ${NEW_URL}/commit`]: () => { throw new Error("socket closed"); } }, statuses: ["PendingCommit"] }, /222: the commit request failed \(socket closed\).*status PendingCommit/],
    [{ replies: { [`POST ${NEW_URL}/commit`]: () => answer(500, "oops") } }, /222.*HTTP 500/],
    [{ replies: { [`POST ${NEW_URL}/commit`]: () => answer(409, "busy") }, statuses: ["CommitStarted"] }, /222.*status CommitStarted/],
    [{ statuses: ["CommitStarted"] }, /222.*last status CommitStarted/],
    [{ statuses: ["PreProcessingFailed"] }, /222 was committed and is now PreProcessingFailed/],
  ];
  for (const [options, message] of cases) {
    const { error, state } = await run(store(options), { apply: true });
    assert.match(error.message, message);
    assert.equal(count(state, COMMIT), 1);
    assert.equal(count(state, DELETE), 0);
  }
});

test("a commit the API plainly refused is deleted", async () => {
  const replies = { [`POST ${NEW_URL}/commit`]: () => answer(409, "cannot be committed") };
  const { error, state } = await run(store({ replies, statuses: ["PendingCommit"] }), { apply: true });
  assert.match(error.message, /HTTP 409/);
  assert.equal(count(state, DELETE), 1);
});

test("a delete that does not work is tried again, then reported loudly with the id", async () => {
  const { error, state } = await run(store({ replies: { [`DELETE ${NEW_URL}`]: () => answer(500, "no") } }));
  assert.match(error.message, /^SUBMISSION 222 WAS NOT DELETED/);
  assert.equal(count(state, DELETE), 3);
});

test("a create that failed but left a submission names it and deletes nothing", async () => {
  const replies = { [`POST ${APP_URL}/submissions`]: (state) => ((state.submission = cloneBody()), answer(504, "x".repeat(900))) };
  const { error, state } = await run(store({ replies }));
  assert.match(scrub(error.message), /SUBMISSION 222 IS NOW PENDING/);
  assert.equal(count(state, DELETE), 0);
});

test("a cancelled run still deletes its submission", async () => {
  const controller = new AbortController();
  const fake = store();
  const fetchFn = async (url, init) => {
    init.signal.throwIfAborted();
    if (url.includes(".blob.")) controller.abort(new Error("the run was cancelled"));
    return fake.fetchFn(url, init);
  };
  const { error, state } = await run({ ...fake, fetchFn }, { apply: true, deps: { cancel: controller.signal } });
  assert.match(error.message, /cancelled/);
  assert.equal(count(state, COMMIT), 0);
  assert.equal(count(state, DELETE), 1);
});

test("stage checks both files before it uploads, never replaces, and uses keys outside sha256/", async () => {
  const objects = new Map();
  const puts = [];
  const bucket = {
    put: async (key, body, options) => { puts.push([key, options]); if (objects.has(key)) return "exists"; objects.set(key, body); return "created"; },
    get: async (key) => objects.get(key),
  };
  const spec = specOf(VIDEO, THUMBNAIL);
  await assert.rejects(stage(bucket, spec, { video: VIDEO, thumbnail: png(10, 10) }, () => {}), /does not hash/);
  assert.equal(puts.length, 0);
  const lines = [];
  for (let i = 0; i < 2; i++) await stage(bucket, spec, { video: VIDEO, thumbnail: THUMBNAIL }, (l) => lines.push(l));
  assert.deepEqual(puts.slice(0, 2), [[`marketing/trailer/${spec.video.sha256}.mp4`, { ifNoneMatch: "*" }], [`marketing/trailer/${spec.thumbnail.sha256}.png`, { ifNoneMatch: "*" }]]);
  assert.match(lines[0], /^video: uploaded/);
  assert.match(lines[2], /^video: already there/);
});

test("the committed description names a title and two files", () => {
  const spec = readSpec();
  assert.equal(spec.title, "Dino: Kids Books & Stories - trailer");
  for (const file of [spec.video, spec.thumbnail]) {
    assert.match(file.sha256, /^[0-9a-f]{64}$/);
    assert.ok(Number.isInteger(file.size) && file.size > 0);
  }
});

test("only an exact --apply commits; anything else unknown is refused", () => {
  assert.deepEqual(parseArgs([]), { command: "send", apply: false });
  assert.deepEqual(parseArgs(["--apply"]), { command: "send", apply: true });
  assert.deepEqual(parseArgs(["stage", "--video", "v", "--thumbnail", "t"]), { command: "stage", video: "v", thumbnail: "t" });
  for (const argv of [["--Apply"], ["--apply", "x"], ["stage"], ["stage", "--video", "v"]]) assert.throws(() => parseArgs(argv), /usage/);
});

test("the ZIP is made of both paths in a folder that is removed", () => {
  let folder;
  const run = (program, args, { cwd }) => {
    folder = cwd;
    assert.equal(program, "zip");
    assert.deepEqual(args.slice(-2), [VIDEO_PATH, THUMBNAIL_PATH]);
    for (const name of args.slice(-2)) assert.ok(existsSync(path.join(cwd, name)));
    throw new Error("stop here");
  };
  assert.throws(() => zipFiles({ [VIDEO_PATH]: VIDEO, [THUMBNAIL_PATH]: THUMBNAIL }, run), /stop here/);
  assert.equal(existsSync(folder), false);
});
