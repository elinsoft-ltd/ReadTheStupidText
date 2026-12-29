// Slice 759: the two calls Sonos makes about a linked account: getUserInfo (who is this account) and reportAccountAction (the account was added).
// Neither reads the catalogue or the store. Shapes: https://docs.sonos.com/docs/getuserinfo and https://docs.sonos.com/docs/reportaccountaction.

import type { Home } from "../sonos-link.ts";
import { userInfoXml } from "../sonos-link.ts";
import type { SonosActionName } from "../sonos-soap.ts";
import { FaultCode, FaultMessage, SoapFault, SonosAction, resultResponse } from "../sonos-soap.ts";

const ACCOUNT_ACTIONS: readonly string[] = [SonosAction.GetUserInfo, SonosAction.ReportAccountAction] satisfies readonly SonosActionName[];
const EMPTY_RESULT = "";

export function isAccountAction(action: string): boolean {
  return ACCOUNT_ACTIONS.includes(action);
}

/** Answers for a linked home only (requireHome ran first); the anonymous service has no accounts, so it keeps the unsupported fault. */
export async function answerAccountAction(action: string, home: Home | null): Promise<Response> {
  if (home === null) throw new SoapFault(FaultCode.Unknown, FaultMessage.Unsupported);
  if (action === SonosAction.GetUserInfo) return resultResponse(SonosAction.GetUserInfo, await userInfoXml(home.homeHash));
  return resultResponse(SonosAction.ReportAccountAction, EMPTY_RESULT);
}
