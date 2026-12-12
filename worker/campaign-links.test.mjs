// Run: node --test worker/campaign-links.test.mjs (Slice 508: campaign short links on go.elinsoft.co.uk, counted in Ninjalog, never robots or test links in `campaigns`).
import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";

import {
  APPLE_PROVIDER_TOKEN,
  CAMPAIGN_HOST,
  TARGETS,
  deviceOf,
  handleCampaignLink,
  isRobot,
  parseCampaign,
  parseCampaignPath,
  redirectLocation,
} from "./campaign-links.ts";

const PHONE = "Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X) AppleWebKit/605.1.15 Mobile/15E148";
const DESKTOP = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/120.0 Safari/537.36";
const ENV_ON = { NINJALOG_ENABLED: "true", NINJALOG_TOKEN: "tok" };
const SLUG = "flyer-nursery-en-2612";

function run({ path, host = CAMPAIGN_HOST, method = "GET", agent = PHONE, env = ENV_ON, country = "GB" }) {
  const url = new URL(`https://${host}${path}`);
  const request = new Request(url, { method, headers: agent === null ? {} : { "user-agent": agent } });
  Object.defineProperty(request, "cf", { value: { country } });
  const posts = [];
  const deferred = [];
  const send = async (target, init) => {
    posts.push({ target, init, body: init.body.split("\n").map((line) => JSON.parse(line)) });
    return new Response(null, { status: 200 });
  };
  const response = handleCampaignLink(request, url, env, (work) => deferred.push(work), send);
  return { response, posts, deferred };
}

async function counted(options) {
  const result = run(options);
  await Promise.all(result.deferred);
  return { ...result, doc: result.posts[0]?.body[0] };
}

test("slug splits into channel, audience, language, month and n", () => {
  assert.deepEqual(parseCampaign("fb-persianparents-fa-2612-2"), { campaign: "fb-persianparents-fa-2612-2", channel: "fb", audience: "persianparents", lang: "fa", month: "2612", n: "2" });
  assert.equal(parseCampaign(SLUG).n, "");
  assert.equal(parseCampaign("linkedin-recruiters-en-2612").channel, "linkedin");
});

test("a slug that does not match becomes other", () => {
  for (const slug of ["", "Flyer-nursery-en-2612", "flyer-nursery-en", "flyer_nursery_en_2612", "a-b-c-26121", "a-b-c-2612-x", "a".repeat(70) + "-b-c-2612"]) {
    assert.equal(parseCampaign(slug).campaign, "other", slug);
  }
});

test("every target redirects with its campaign in the right form", () => {
  const parsed = parseCampaign(SLUG);
  const utm = "utm_source=flyer&utm_medium=link&utm_campaign=flyer-nursery-en-2612";
  assert.equal(redirectLocation("dino", parsed, "link"), `https://elinsoft.co.uk/dino?${utm}`);
  assert.equal(redirectLocation("books", parsed, "link"), `https://elinsoft.co.uk/dino?${utm}#paper-h`);
  assert.equal(redirectLocation("cv", parsed, "link"), `https://ashkan.sirous.uk/?${utm}`);
  assert.equal(redirectLocation("play", parsed, "link"), `https://play.google.com/store/apps/details?id=uk.sirous.dinoreader&referrer=${encodeURIComponent(utm)}`);
  assert.equal(redirectLocation("ios", parsed, "link"), "https://apps.apple.com/app/apple-store/id6825053435?pt=129596048&ct=flyer-nursery-en-2612&mt=8");
  assert.match(APPLE_PROVIDER_TOKEN, /^\d+$/, "Apple's provider token is digits only");
  assert.equal(redirectLocation("windows", parsed, "link"), "https://apps.microsoft.com/detail/9N9VHRLCZXN5");
  assert.equal(redirectLocation("dino", parseCampaign("nonsense"), "qr"), "https://elinsoft.co.uk/dino?utm_source=other&utm_medium=qr&utm_campaign=other");
});

test("each target says product or career", () => {
  assert.deepEqual(Object.keys(TARGETS).sort(), ["books", "cv", "dino", "ios", "play", "windows"]);
  assert.equal(TARGETS.cv.purpose, "career");
  for (const name of ["dino", "play", "ios", "windows", "books"]) assert.equal(TARGETS[name].purpose, "product");
});

test("only /<target> and /<target>/<campaign> are campaign paths", () => {
  assert.deepEqual(parseCampaignPath("/dino/x"), { target: "dino", slug: "x" });
  assert.deepEqual(parseCampaignPath("/dino/x/"), { target: "dino", slug: "x" });
  assert.deepEqual(parseCampaignPath("/play"), { target: "play", slug: "" });
  for (const path of ["/", "/nope/x", "/dino/a/b", "/constructor/x", "/__proto__/x"]) assert.equal(parseCampaignPath(path), null, path);
});

test("a real visit is a 302 and one Ninjalog document with the split fields", async () => {
  const { response, posts, doc } = await counted({ path: `/play/${SLUG}` });
  assert.equal(response.status, 302);
  assert.match(response.headers.get("location"), /^https:\/\/play\.google\.com\//);
  assert.equal(posts.length, 1);
  assert.equal(posts[0].target, "https://app.ninjalog.dev/v1/ingest/json");
  assert.equal(doc["#index"], "campaigns");
  assert.deepEqual(
    { campaign: doc.campaign, channel: doc.channel, audience: doc.audience, lang: doc.lang, month: doc.month, target: doc.target, purpose: doc.purpose, medium: doc.medium, country: doc.country, device: doc.device },
    { campaign: SLUG, channel: "flyer", audience: "nursery", lang: "en", month: "2612", target: "play", purpose: "product", medium: "link", country: "GB", device: "mobile" },
  );
  assert.equal("n" in doc, false);
  assert.deepEqual(Object.keys(doc).filter((key) => /ip|agent|cookie/i.test(key)), []);
});

test("?q=1 is a QR scan: medium qr, and q is not forwarded", async () => {
  const { response, doc } = await counted({ path: `/dino/${SLUG}?q=1` });
  assert.equal(doc.medium, "qr");
  assert.match(response.headers.get("location"), /utm_medium=qr/);
  assert.doesNotMatch(response.headers.get("location"), /[?&]q=/);
});

test("career links are counted with purpose career", async () => {
  const { doc } = await counted({ path: "/cv/linkedin-recruiters-en-2612", agent: DESKTOP });
  assert.equal(doc.purpose, "career");
  assert.equal(doc.device, "desktop");
});

test("an odd slug is redirected and counted as other", async () => {
  const { response, doc } = await counted({ path: "/dino/Whatever" });
  assert.equal(response.status, 302);
  assert.equal(doc.campaign, "other");
});

test("an other hit keeps its slug, bounded and cleaned; a matching slug has no slug field (Slice 627 item 16)", async () => {
  const odd = await counted({ path: "/dino/Chinese-Group-Post" });
  assert.equal(odd.doc.campaign, "other");
  assert.equal(odd.doc.slug, "chinese-group-post");
  const dirty = await counted({ path: "/dino/a%40b.com%20x%2Fy" });
  assert.equal(dirty.doc.slug, "a_b.com_x_y");
  const groupA = await counted({ path: "/dino/%E7%BE%A4%E7%BB%84" });
  const groupB = await counted({ path: "/dino/%E5%B9%BF%E5%91%8A" });
  assert.notEqual(groupA.doc.slug, groupB.doc.slug);
  assert.match(groupA.doc.slug, /^[a-z0-9._~-]+$/);
  const wide = await counted({ path: `/dino/${"%E7%BE%A4".repeat(60)}` });
  assert.ok(wide.doc.slug.length <= 64);
  const long = await counted({ path: `/dino/${"x".repeat(200)}` });
  assert.equal(long.doc.slug.length, 64);
  const none = await counted({ path: "/dino" });
  assert.equal(none.doc.slug, undefined);
  const known = await counted({ path: `/dino/${SLUG}` });
  assert.equal(known.doc.slug, undefined);
});

test("a test- campaign goes to campaigns_test and never to campaigns", async () => {
  const { response, posts } = await counted({ path: "/dino/test-check-en-2612" });
  assert.equal(response.status, 302);
  assert.equal(posts.length, 1);
  assert.equal(posts[0].body[0]["#index"], "campaigns_test");
  assert.equal(posts[0].body[0].campaign, "test-check-en-2612");
});

test("a test- plus a real slug is recorded as test with the split fields", async () => {
  const { posts } = await counted({ path: "/dino/test-fb-parents-en-2612" });
  const doc = posts[0].body[0];
  assert.equal(doc["#index"], "campaigns_test");
  assert.equal(doc.campaign, "test-fb-parents-en-2612");
  assert.equal(doc.channel, "fb");
  assert.equal(doc.audience, "parents");
  assert.equal(doc.lang, "en");
  assert.equal(doc.month, "2612");
});

test("a TikTok in-app browser click is a person and is counted", async () => {
  const agent = "Mozilla/5.0 (Linux; Android 13; SM-G991B) AppleWebKit/537.36 Chrome/120 Mobile Safari/537.36 musical_ly_2023 BytedanceWebview/d8a21c6";
  assert.equal(isRobot(agent), false);
  const { posts } = await counted({ path: `/dino/${SLUG}`, agent });
  assert.equal(posts.length, 1);
});

test("every preview robot is redirected and never counted", async () => {
  const robots = [
    "facebookexternalhit/1.1 (+http://www.facebook.com/externalhit_uatext.php)", "Facebot", "LinkedInBot/1.0", "Twitterbot/1.0", "Slackbot-LinkExpanding 1.0",
    "WhatsApp/2.23.20", "TelegramBot (like TwitterBot)", "Mozilla/5.0 (compatible; Discordbot/2.0)", "Mozilla/5.0 (compatible; Googlebot/2.1)",
    "Mozilla/5.0 (compatible; bingbot/2.0)", "Mozilla/5.0 (compatible; Bytespider; spider-feedback@bytedance.com)", "meta-externalagent/1.1", "SomeCrawler/2", "x Link Preview x", "AnySpider",
    "Mozilla/5.0 (Linux; Android 13) Chrome/120 Mobile bot",
  ];
  for (const agent of robots) {
    const { response, posts } = await counted({ path: `/dino/${SLUG}`, agent });
    assert.equal(response.status, 302, agent);
    assert.equal(posts.length, 0, agent);
    assert.equal(isRobot(agent), true, agent);
  }
});

test("scripts, monitors and headless browsers are robots; TikTok and Instagram previews too", async () => {
  const tools = [
    "curl/8.4.0", "Wget/1.21", "python-requests/2.31", "Go-http-client/2.0", "node", "axios/1.6", "node-fetch/1.0", "okhttp/4.12", "PostmanRuntime/7.36",
    "Mozilla/5.0 HeadlessChrome/120", "Playwright/1.40", "Puppeteer", "Chrome-Lighthouse", "Java/17.0.2", "libwww-perl/6.0",
    "Mozilla/5.0 (compatible; TikTokSpider; ttspider-feedback@tiktok.com)", "Instagram Link Preview",
  ];
  for (const agent of tools) {
    const { response, posts } = await counted({ path: `/dino/${SLUG}`, agent });
    assert.equal(response.status, 302, agent);
    assert.equal(posts.length, 0, agent);
  }
});

test("camel-case crawlers are robots", () => {
  for (const agent of ["Mozilla/5.0 (Macintosh) AppleWebKit/605 Version/17 Safari/605 (Applebot/0.1)", "Mozilla/5.0 AppleWebKit/537.36 (compatible; GPTBot/1.1)", "Mozilla/5.0 (compatible; AhrefsBot/7.0)"]) {
    assert.equal(isRobot(agent), true, agent);
  }
});

test("a Cubot phone is a person, not a robot", () => {
  assert.equal(isRobot("Mozilla/5.0 (Linux; Android 11; Cubot KingKong 5) AppleWebKit/537.36 Chrome/120 Mobile Safari/537.36"), false);
});

test("an upper-case or percent-encoded test- link is still a test link and an upper-case QR link is counted", async () => {
  for (const path of ["/dino/Test-check-en-2612", "/dino/%74est-check-en-2612", "/DINO/TEST-CHECK-EN-2612"]) {
    const { response, posts } = await counted({ path });
    assert.equal(response.status, 302, path);
    assert.equal(posts.length, 1, path);
    assert.equal(posts[0].body[0]["#index"], "campaigns_test", path);
  }
  const { doc } = await counted({ path: "/DINO/FLYER-NURSERY-EN-2612" });
  assert.equal(doc.campaign, "flyer-nursery-en-2612");
  const bad = await counted({ path: "/dino/%E0%A4%A" });
  assert.equal(bad.doc.campaign, "other");
});

test("no user agent counts as a robot; real browsers do not", () => {
  assert.equal(isRobot(null), true);
  assert.equal(isRobot(""), true);
  assert.equal(isRobot(PHONE), false);
  assert.equal(isRobot(DESKTOP), false);
  assert.equal(isRobot("Mozilla/5.0 (Linux; Android 13; Pixel 7) Chrome/120 Mobile Safari/537.36 Instagram 300.0"), false);
});

test("HEAD is redirected and not counted; other methods are 405", async () => {
  const head = await counted({ path: `/dino/${SLUG}`, method: "HEAD" });
  assert.equal(head.response.status, 302);
  assert.equal(head.posts.length, 0);
  assert.equal(run({ path: `/dino/${SLUG}`, method: "POST" }).response.status, 405);
});

test("nothing is posted when Ninjalog is off, but the redirect still happens", async () => {
  for (const env of [{}, { NINJALOG_ENABLED: "true" }, { NINJALOG_TOKEN: "tok" }, { NINJALOG_ENABLED: "false", NINJALOG_TOKEN: "tok" }]) {
    const { response, posts } = await counted({ path: `/dino/${SLUG}`, env });
    assert.equal(response.status, 302);
    assert.equal(posts.length, 0);
  }
});

test("only the production host counts (workers.dev and local never post)", async () => {
  for (const host of ["readthestupidtext.workers.dev", "localhost:8787"]) {
    const { response, posts } = await counted({ path: `/dino/${SLUG}`, host });
    assert.equal(response.status, 302);
    assert.equal(posts.length, 0, host);
  }
});

test("an unknown target is a 404 and is not counted", async () => {
  const { response, posts } = await counted({ path: "/nope/x" });
  assert.equal(response.status, 404);
  assert.equal(posts.length, 0);
});

test("a failing Ninjalog never changes the answer", async () => {
  const url = new URL(`https://${CAMPAIGN_HOST}/dino/${SLUG}`);
  const request = new Request(url, { headers: { "user-agent": PHONE } });
  const deferred = [];
  const response = handleCampaignLink(request, url, ENV_ON, (work) => deferred.push(work), async () => { throw new Error("down"); });
  assert.equal(response.status, 302);
  assert.deepEqual(await Promise.all(deferred), [false]);
});

test("device is mobile, desktop or other, nothing finer", () => {
  assert.equal(deviceOf("Mozilla/5.0 (Linux; Android 13; Pixel 7) Mobile"), "mobile");
  assert.equal(deviceOf(DESKTOP), "desktop");
  assert.equal(deviceOf("curl/8"), "other");
  assert.equal(deviceOf(null), "other");
});

test("the wrangler configs carry the campaign custom domain", () => {
  const main = readFileSync(new URL("../wrangler.jsonc", import.meta.url), "utf8");
  assert.match(main, /"pattern": "go\.elinsoft\.co\.uk", "custom_domain": true/);
});
