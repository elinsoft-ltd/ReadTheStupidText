// Which paid books a call shows as open (Slice 559: moved out of worker/sonos.ts, unchanged).

import { SonosAction } from "../sonos-soap.ts";
import { homeKeyOf, paidBooksOff, subscriptionActive } from "../sonos-link.ts";
import type { Home, SonosLinks } from "../sonos-link.ts";
import type { Track } from "./catalogue.ts";

/**
 * Slice 439: a linked home whose subscription is active sees its paid books as plain books (`unlocked`); a linked home without one sees them as paid but playable (`subscribePrompt`: a press plays the spoken
 * message, review 1 finding 9); an anonymous browse (no home) sees them as paid and not playable.
 */
export function unlockPaid(tracks: readonly Track[], subscribed: boolean, linked: boolean): readonly Track[] {
  if (!linked) return tracks;
  return tracks.map((track) => {
    if (!track.paid) return track;
    return subscribed ? { ...track, paid: false, unlocked: true } : { ...track, subscribePrompt: true };
  });
}

/**
 * Whether the home's subscription is active, as the call needs it. Only the calls that show a book's state ask the store (its answer is cached by the subscription source, and a store error keeps the last answer):
 * getMediaURI needs none (the media route asks at play time) and the poll for a changed catalogue (getLastUpdate) reads only the paid-books switch, so a poll never reaches the store (review 1, finding 10; Slice 466).
 */
export async function isSubscribed(action: string, home: Home | null, links: SonosLinks | undefined): Promise<boolean> {
  if (home === null || links === undefined || action === SonosAction.GetMediaURI) return false;
  return action === SonosAction.GetLastUpdate ? paidBooksOff(links, homeKeyOf(home)) : subscriptionActive(home, links, homeKeyOf(home)); // Slice 466: the poll token is the catalogue, the language and the switch, never a per-home answer
}
