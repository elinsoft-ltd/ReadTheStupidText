// Google Play: purchases.products.get (androidpublisher v3) with a service account. A purchase counts only in state PURCHASED (0).
// A subscription proof (Slice 384) is read with purchases.subscriptionsv2.get instead, which carries the state and each line item's expiryTime.
import { APP_PACKAGE_ID, isSubscriptionProduct } from "../products.ts";
import { signJwt } from "./jwt.ts";
import { playTrialOf } from "./offers.ts";
import type { PlayLineItem } from "./offers.ts";
import { CANNOT_VERIFY, CANNOT_VERIFY_SUBSCRIPTION, NO_SUBSCRIPTION, SubscriptionState, checked, checkedSubscription } from "./types.ts";
import type { CheckResult, EntitlementEnv, Fetcher, Proof, StoreChecker, SubscriptionCheck, SubscriptionStatus } from "./types.ts";

const TOKEN_URL = "https://oauth2.googleapis.com/token";
const PRODUCTS_URL = `https://androidpublisher.googleapis.com/androidpublisher/v3/applications/${APP_PACKAGE_ID}/purchases/products`;
const SUBSCRIPTIONS_URL = `https://androidpublisher.googleapis.com/androidpublisher/v3/applications/${APP_PACKAGE_ID}/purchases/subscriptionsv2/tokens`;
const SCOPE = "https://www.googleapis.com/auth/androidpublisher";
const JWT_BEARER = "urn:ietf:params:oauth:grant-type:jwt-bearer";
const PURCHASED = 0;
const GONE = 410;
// Slice 502 (context7 /websites/developers_google_android-publisher): purchases.products `purchaseType` 0 is a purchase from a license-testing account (it is set only when the buy was not a standard one);
// purchases.subscriptionsv2 `testPurchase` is an object present only for a test purchase (null or absent otherwise).
const TEST_PURCHASE_TYPE = 0;

/** Slice 502: the result carrying `test: true` when the store says the purchase is a test one; a real purchase keeps the result as it was. */
function withTest<T extends { readonly test?: boolean }>(result: T, test: boolean): T {
  return test ? { ...result, test: true } : result;
}

function isTestSubscription(body: SubscriptionBody): boolean {
  return typeof body.testPurchase === "object" && body.testPurchase !== null;
}
const ASSERTION_LIFETIME_S = 3600;
const TOKEN_REUSE_MS = 50 * 60_000;

interface ServiceAccount {
  readonly client_email: string;
  readonly private_key: string;
}

let cachedToken: { readonly value: string; readonly at: number; readonly account: string } | null = null;

/** Slice 603: the step at which a Play check could not be asked; it goes to the log (never the key, token or proof), so a broken secret shows as a reason, not only as a 503. */
export const NO_SERVICE_ACCOUNT = "no service account";
export const SERVICE_ACCOUNT_NOT_JSON = "service account not JSON";

/** Slice 603: one warning naming the failed step, then the unchanged "could not ask" answer. */
function cannotVerifyAt<T>(step: string, answer: T): T {
  console.warn(`google check: cannot verify (${step})`);
  return answer;
}

function serviceAccountOf(env: EntitlementEnv): ServiceAccount | string {
  if (env.PLAY_SERVICE_ACCOUNT_JSON === undefined || env.PLAY_SERVICE_ACCOUNT_JSON === "") return NO_SERVICE_ACCOUNT;
  try {
    const parsed = JSON.parse(env.PLAY_SERVICE_ACCOUNT_JSON) as Partial<ServiceAccount> | null;
    return typeof parsed?.client_email === "string" && typeof parsed.private_key === "string" ? { client_email: parsed.client_email, private_key: parsed.private_key } : SERVICE_ACCOUNT_NOT_JSON;
  } catch {
    return SERVICE_ACCOUNT_NOT_JSON;
  }
}

/** The access token, or the failed step (`token refused <status>`). */
async function accessToken(account: ServiceAccount, fetcher: Fetcher): Promise<string | { readonly failed: string }> {
  if (cachedToken !== null && cachedToken.account === account.client_email && Date.now() - cachedToken.at < TOKEN_REUSE_MS) return cachedToken.value;
  const now = Math.floor(Date.now() / 1000);
  const assertion = await signJwt("RS256", {}, { iss: account.client_email, scope: SCOPE, aud: TOKEN_URL, iat: now, exp: now + ASSERTION_LIFETIME_S }, account.private_key);
  const body = new URLSearchParams({ grant_type: JWT_BEARER, assertion }).toString();
  const response = await fetcher(TOKEN_URL, { method: "POST", headers: { "Content-Type": "application/x-www-form-urlencoded" }, body });
  if (!response.ok) return { failed: `token refused ${response.status}` };
  const json = (await response.json()) as { access_token?: unknown };
  if (typeof json.access_token !== "string") return { failed: "token reply without access_token" };
  cachedToken = { value: json.access_token, at: Date.now(), account: account.client_email };
  return json.access_token;
}

// 400/404/410 is Google saying this token is not a purchase of this product; anything else unexpected means we could not ask.
function resultOf(status: number, body: { purchaseState?: unknown; purchaseType?: unknown }, productId: string): CheckResult {
  if (status === 200) return withTest(checked(body.purchaseState === PURCHASED ? [productId] : []), body.purchaseType === TEST_PURCHASE_TYPE);
  return status === 400 || status === 404 || status === 410 ? checked([]) : cannotVerifyAt(`purchases api ${status}`, CANNOT_VERIFY);
}

/** Slice 384: a subscription counts while Play says it is active, cancelled-but-not-expired or in its grace period, and its line item for our product has not expired. */
const SUBSCRIPTION_ENTITLED_STATES: readonly string[] = ["SUBSCRIPTION_STATE_ACTIVE", "SUBSCRIPTION_STATE_CANCELED", "SUBSCRIPTION_STATE_IN_GRACE_PERIOD"];

interface SubscriptionBody {
  readonly subscriptionState?: unknown;
  readonly lineItems?: unknown;
  readonly testPurchase?: unknown;
}

const GRACE_STATE = "SUBSCRIPTION_STATE_IN_GRACE_PERIOD";

// Google (purchases.subscriptionsv2, SubscriptionState; checked with context7 /websites/developers_google_android-publisher): IN_GRACE_PERIOD means the renewal payment was declined but the user keeps access, and
// lineItems.expiryTime is still the missed renewal date, so a grace subscription is decided by its state, not by that date. ON_HOLD (suspended) and PAUSED do not keep access; ACTIVE and CANCELED are
// entitled only while the line item has not expired.
function subscriptionOwns(body: SubscriptionBody, productId: string, now: number): boolean {
  if (typeof body.subscriptionState !== "string" || !SUBSCRIPTION_ENTITLED_STATES.includes(body.subscriptionState)) return false;
  const items = Array.isArray(body.lineItems) ? (body.lineItems as { productId?: unknown; expiryTime?: unknown }[]) : [];
  const ours = items.filter((item) => item.productId === productId);
  if (body.subscriptionState === GRACE_STATE) return ours.length > 0;
  return ours.some((item) => typeof item.expiryTime === "string" && Date.parse(item.expiryTime) > now);
}

const ACTIVE_STATE = "SUBSCRIPTION_STATE_ACTIVE";
const CANCELED_STATE = "SUBSCRIPTION_STATE_CANCELED";

/** Slice 777 part B: CANCELED is "canceled but not expired yet" with auto-renewal off, ACTIVE renews; a flag Play did not give is left out. */
function runningFlags(state: unknown, item: PlayLineItem): Pick<SubscriptionStatus, "trial" | "autoRenew"> {
  const trial = playTrialOf(item);
  const renewal = state === ACTIVE_STATE ? { autoRenew: true } : state === CANCELED_STATE ? { autoRenew: false } : {};
  return { ...(trial === undefined ? {} : { trial }), ...renewal };
}

/** Slice 384 (finding 2): the state and end date the app shows. A running (active or cancelled) or grace subscription whose line item has not expired keeps its end date; anything else is expired. */
function subscriptionStatusOf(body: SubscriptionBody, productId: string, now: number): SubscriptionStatus {
  const items = Array.isArray(body.lineItems) ? (body.lineItems as { productId?: unknown; expiryTime?: unknown; offerPhase?: unknown }[]) : [];
  const ours = items.find((item) => item.productId === productId && typeof item.expiryTime === "string");
  const expiry = ours?.expiryTime as string | undefined;
  if (subscriptionOwns(body, productId, now) && body.subscriptionState === GRACE_STATE && (expiry === undefined || Number.isNaN(Date.parse(expiry)))) {
    return { state: SubscriptionState.Grace, expiresAt: new Date(now).toISOString() }; // the gate serves a grace line item with no usable expiryTime, so the status route agrees: still in grace now
  }
  if (expiry === undefined || Number.isNaN(Date.parse(expiry))) return NO_SUBSCRIPTION;
  if (!subscriptionOwns(body, productId, now)) return { state: SubscriptionState.Expired, expiresAt: expiry };
  if (body.subscriptionState === GRACE_STATE) return { state: SubscriptionState.Grace, expiresAt: Date.parse(expiry) > now ? expiry : new Date(now).toISOString() }; // Play gives no grace end (InGracePeriodStateContext has only the reason), so a past expiry reads as "still in grace now"
  return { state: SubscriptionState.Active, expiresAt: expiry, ...runningFlags(body.subscriptionState, ours) };
}

async function askSubscriptionStatus(proof: Proof, token: string, fetcher: Fetcher): Promise<SubscriptionCheck> {
  const url = `${SUBSCRIPTIONS_URL}/${encodeURIComponent(proof.token)}`;
  const response = await fetcher(url, { headers: { Authorization: `Bearer ${token}`, Accept: "application/json" } });
  if (response.status !== 200) return response.status === GONE ? checkedSubscription(NO_SUBSCRIPTION) : cannotVerifyAt(`purchases api ${response.status}`, CANNOT_VERIFY_SUBSCRIPTION); // only 410 is "expired"; a 400 or 404 (not yet propagated, a bad token) keeps the app's record
  const body = (await response.json()) as SubscriptionBody;
  return checkedSubscription(withTest(subscriptionStatusOf(body, proof.productId, Date.now()), isTestSubscription(body)));
}

async function askSubscription(proof: Proof, token: string, fetcher: Fetcher): Promise<CheckResult> {
  const url = `${SUBSCRIPTIONS_URL}/${encodeURIComponent(proof.token)}`;
  const response = await fetcher(url, { headers: { Authorization: `Bearer ${token}`, Accept: "application/json" } });
  if (response.status !== 200) return response.status === 400 || response.status === 404 || response.status === 410 ? checked([]) : cannotVerifyAt(`purchases api ${response.status}`, CANNOT_VERIFY);
  const body = (await response.json()) as SubscriptionBody;
  return withTest(checked(subscriptionOwns(body, proof.productId, Date.now()) ? [proof.productId] : []), isTestSubscription(body));
}

async function ask(proof: Proof, token: string, fetcher: Fetcher): Promise<CheckResult> {
  if (isSubscriptionProduct(proof.productId)) return askSubscription(proof, token, fetcher);
  const url = `${PRODUCTS_URL}/${encodeURIComponent(proof.productId)}/tokens/${encodeURIComponent(proof.token)}`;
  const response = await fetcher(url, { headers: { Authorization: `Bearer ${token}`, Accept: "application/json" } });
  const body = response.status === 200 ? ((await response.json()) as { purchaseState?: unknown; purchaseType?: unknown }) : {};
  return resultOf(response.status, body, proof.productId);
}

export const googleChecker: StoreChecker = {
  async check(proof, env, fetcher) {
    const account = serviceAccountOf(env);
    if (typeof account === "string") return cannotVerifyAt(account, CANNOT_VERIFY);
    try {
      const token = await accessToken(account, fetcher);
      return typeof token === "string" ? await ask(proof, token, fetcher) : cannotVerifyAt(token.failed, CANNOT_VERIFY);
    } catch (error) {
      return cannotVerifyAt(`threw ${errorName(error)}`, CANNOT_VERIFY); // network or signing failure: we could not ask, which is never "owned"
    }
  },
  async subscription(proof, env, fetcher) {
    const account = serviceAccountOf(env);
    if (typeof account === "string") return cannotVerifyAt(account, CANNOT_VERIFY_SUBSCRIPTION);
    try {
      const token = await accessToken(account, fetcher);
      return typeof token === "string" ? await askSubscriptionStatus(proof, token, fetcher) : cannotVerifyAt(token.failed, CANNOT_VERIFY_SUBSCRIPTION);
    } catch (error) {
      return cannotVerifyAt(`threw ${errorName(error)}`, CANNOT_VERIFY_SUBSCRIPTION); // no-fallback: we could not ask, which the app reads as "keep what you hold", never as expired
    }
  },
};

function errorName(error: unknown): string {
  return error instanceof Error ? error.name : "non-error";
}

/** Test seam: forgets the cached access token. */
export function resetGoogleTokenCache(): void {
  cachedToken = null;
}
