// Dino Reader's anonymous usage counts (Slice 133, Decisions 140-142). The app batches a session's counts into one
//   POST /api/events    { "schemaVersion": 1, "device"?: { osMajor, formFactor, arch, cores, ram }, "events": [ { name, book, language, source, hasRecording, version, platform, day, sampleRate, detail?, session?, seq? } ] }
// and this writes each valid one to the Workers Analytics Engine dataset bound as DINO_USAGE (`dino_usage`). Nothing about the
// caller is stored or written except the country (Slice 166: the two-letter code Cloudflare derives from the connection, `request.cf.country`;
// never the IP, never sent by the app) and the optional `device` object's coarse closed values: no user agent, and no id except (Slice 250) the random per-launch session id below, which is new at every cold start and tied to no install, device or person; the only fields kept are the ones named below, each checked
// against a closed list or a strict pattern, so a changed or hostile client can add no free text. When the remote config
// (Slice 132) has telemetry off or missing, the request is answered like a success and nothing is written. Likewise (Slice 179) an android or ios event whose device.arch is x64 or x86 is dropped with the same 204: real phones are ARM, so it is a robot or emulator. Only Dino Reader's
// host and its /dino/ prefix on workers.dev route here (index.ts), which also supplies the telemetry check (it reads the
// config object). Like appconfig.ts this file imports values only from download-keys.mjs so worker/events.test.mjs can run it
// under node's type stripping: keep it free of enums and parameter properties.
//
// Slice 559: the code is one file per part under worker/events/ (lists, device, dino, batch, rtst); this file only re-exports it, so index.ts and the tests import it as before.

export {
  BETA_EVENTS_PATH, codeOf, handleEvents, isEventsPath, isTestPurchase, readCappedText, reply, requestCountry, runTee, toDataPoint,
} from "./events/batch.ts";
export type { EventsEnv, TelemetryCheck, WrittenCount, WrittenTee } from "./events/batch.ts";
export { NO_CONTEXT, coreBound, countryOf, isRobotCount, parseDevice, ramBound } from "./events/device.ts";
export type { BatchContext, DeviceContext } from "./events/device.ts";
export { LANGUAGE_PATTERN, NO_EXTRA_FIELDS, TEST_BUILD_VERSION, VERSION_PATTERN, isStoreCount, isUnstampedVersion, parseEvent } from "./events/dino.ts";
export type { UsageEvent } from "./events/dino.ts";
export {
  CONTROLS, EVENTS_PATH, EVENTS_SCHEMA_VERSION, FALLBACK_AREAS, FALLBACK_REASONS, INSTALL_AGES, LAUNCH_NUMBERS, LISTEN_NUMBERS, MAX_EVENTS_PER_REQUEST, MAX_SECONDS, MAX_SINCE_LAUNCH,
  NO_CODE, NO_CONTEXT_FIELD, NO_COUNT, NO_SCREEN, NO_SEQ, NO_SESSION, OLD_INSTALL_AGES, OLD_LAUNCH_NUMBERS, PLAN_MONTHLY_SOURCE, PLAN_STATES, PLAN_YEARLY_SOURCE, READING_MODES, READ_ORIGINS,
  SCREENS, SCREEN_ACTIONS, SESSION_PATTERN, SETTINGS, SETTING_SWITCH, SHELF_SOURCE, SPEED_BUCKETS, STORE_BOOK_KINDS, STORE_BOOK_OFFER, STORE_OFFERS, STORE_PLATFORMS, STORE_SUBSCRIPTION_KINDS,
  isRecord, matches, oneOf,
} from "./events/lists.ts";
export { RTST_FIELDS, handleRtstEvents, parseRtstEvent, toRtstDataPoint } from "./events/rtst.ts";
export type { RtstEvent, RtstEventsEnv } from "./events/rtst.ts";

// The RTST timing lists stay here, not in events/rtst.ts: events.test.mjs reads this file's text to check no fallback area or reason equals one of them (events/rtst.ts imports them).
export const RTST_STAGES = ["model_download", "translate", "first_audio"] as const;
export const RTST_OUTCOMES = ["done", "cancelled", "failed"] as const;
