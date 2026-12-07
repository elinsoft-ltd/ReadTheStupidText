// Is this purchase a store test purchase? (Slice 502.) Google Play's billing client has no test marker, so after a buy the app sends the purchase's proof (`X-Purchase-Proof`, a book's or a plan's) and the
// Worker asks Play: `purchases.subscriptionsv2` `testPurchase` for a plan, `purchases.products` `purchaseType` 0 for a book (both in google.ts). The answer is `{ test }`; the app counts a test buy in the beta dataset.
// Same switch (`paidBooks.enabled`), per-client store-call limit and error codes as the subscription route: 404 off, 402 no proof, 403 a proof that is not an Android one, 503 a store that cannot be asked, 429 over the limit.
// Never cached (one call per buy) and nothing about the buyer is stored or logged.
import { isSubscriptionProduct } from "../products.ts";
import { CHECKERS } from "./gate.ts";
import type { GateOptions } from "./gate.ts";
import { parseProof } from "./proof.ts";
import { Store, SubscriptionState, Verdict } from "./types.ts";
import type { SubscriptionStatus } from "./types.ts";

export const TestAnswerKind = { Off: "off", NoProof: "no-proof", BadProof: "bad-proof", CannotVerify: "cannot-verify", RateLimited: "rate-limited", Answer: "answer" } as const;
export type TestAnswerKindName = (typeof TestAnswerKind)[keyof typeof TestAnswerKind];

export interface TestAnswer {
  readonly kind: TestAnswerKindName;
  readonly test?: boolean;
}

/** Asked per request: the header value (or null) and the client key (only the rate limiter's key, never stored). */
export type TestSource = (proofHeader: string | null, clientKey: string) => Promise<TestAnswer>;

async function isOn(enabled: () => Promise<boolean>): Promise<boolean> {
  try {
    return await enabled();
  } catch {
    return false; // no-fallback: unreadable switch = off, as in the paid gate
  }
}

// A plan Play knows nothing about (NO_SUBSCRIPTION: expired with no end date) says nothing about whether it was a test buy.
function isUnknownPlan(status: SubscriptionStatus): boolean {
  return status.state === SubscriptionState.Expired && status.expiresAt === null;
}

export function createTestSource(options: GateOptions): TestSource {
  const checkers = options.checkers ?? CHECKERS;
  return async (proofHeader, clientKey) => {
    if (!(await isOn(options.enabled))) return { kind: TestAnswerKind.Off };
    if (proofHeader === null || proofHeader.trim() === "") return { kind: TestAnswerKind.NoProof };
    const proof = parseProof(proofHeader.trim());
    if (proof === null || proof.store !== Store.Android) return { kind: TestAnswerKind.BadProof };
    if (options.limit !== undefined && !(await options.limit(clientKey))) return { kind: TestAnswerKind.RateLimited };
    const checker = checkers[proof.store];
    if (isSubscriptionProduct(proof.productId) && checker.subscription !== undefined) {
      const plan = await checker.subscription(proof, options.env, options.fetcher);
      return plan.verdict === Verdict.Checked && plan.status !== null && !isUnknownPlan(plan.status) ? { kind: TestAnswerKind.Answer, test: plan.status.test === true } : { kind: TestAnswerKind.CannotVerify };
    }
    const result = await checker.check(proof, options.env, options.fetcher);
    return result.verdict === Verdict.Checked && result.owned.length > 0 ? { kind: TestAnswerKind.Answer, test: result.test === true } : { kind: TestAnswerKind.CannotVerify }; // a token Play says owns nothing (not found, not yet propagated) is unknown, never "not a test"
  };
}
