// Slice 777 part B: what a store's purchase says about a free trial, in one place for the subscription check (google.ts, apple.ts here) and the store notifications (../store-notifications).
// Checked with context7. Play (/websites/developers_google_android-publisher): a line item's `offerPhase` holds at most one of prorationPeriod, freeTrial, introductoryPrice and basePrice;
// the phase that runs now is an (often empty) object, the others are absent or null. Apple (/apple/app-store-server-library-node): offerType 1 is an introductory offer, 3 an offer code;
// offerDiscountType "FREE_TRIAL" is a free one. Keep this file free of enums and parameter properties (see types.ts).
export const PlayPhase = { FreeTrial: "freeTrial", IntroductoryPrice: "introductoryPrice" } as const;
export type PlayPhaseName = (typeof PlayPhase)[keyof typeof PlayPhase];

export const APPLE_OFFER_CODE = 3;
const APPLE_OFFER_INTRO = 1;
const APPLE_FREE_TRIAL = "FREE_TRIAL";

/** A Play line item as read from the store: only `offerPhase` matters here. */
export type PlayLineItem = Readonly<Record<string, unknown>> | null | undefined;

function phasesOf(item: PlayLineItem): Record<string, unknown> | null {
  const phases = item?.["offerPhase"];
  return typeof phases === "object" && phases !== null && !Array.isArray(phases) ? (phases as Record<string, unknown>) : null;
}

function isSet(value: unknown): boolean {
  return value !== undefined && value !== null;
}

/** Whether the Play line item is in this phase now. */
export function inPlayPhase(item: PlayLineItem, phase: PlayPhaseName): boolean {
  return isSet(phasesOf(item)?.[phase]);
}

/** True in a free trial, false in another phase, undefined when Play named no phase. */
export function playTrialOf(item: PlayLineItem): boolean | undefined {
  const phases = phasesOf(item);
  return phases === null || !Object.values(phases).some(isSet) ? undefined : inPlayPhase(item, PlayPhase.FreeTrial);
}

/** Whether an Apple transaction's period is the introductory free trial (a free period bought with an offer code is not a trial). */
export function isAppleTrial(offerType: unknown, offerDiscountType: unknown): boolean {
  return offerType === APPLE_OFFER_INTRO && offerDiscountType === APPLE_FREE_TRIAL;
}
