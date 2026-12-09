// ---- Read The Stupid Text's phone counts (Slice 137, Decisions 143-145; Slice 559: moved out of worker/events.ts, unchanged) ----
// The same pipe as Dino's, its own dataset (`rtst_usage`, binding RTST_USAGE) and its own closed event set. A count is a name
// plus closed-list fields; no free text, no id, nothing finer than the day. Each event names the fields it requires and the
// ones it may carry; any other field, or a value outside its list or pattern, drops the whole count.

import { handleBatch, isBetaPath } from "./batch.ts";
import type { TelemetryCheck } from "./batch.ts";
import { NO_CONTEXT, coreBound, ramBound } from "./device.ts";
import type { BatchContext, DeviceContext } from "./device.ts";
import { LANGUAGE_PATTERN, VERSION_PATTERN, isRealDay, isUnstampedVersion } from "./dino.ts";
// RTST_STAGES and RTST_OUTCOMES live in worker/events.ts: events.test.mjs reads that file's text to check no fallback value equals one of them. They are only read when a count is
// checked (inside the validators), never while this module loads, so the import cycle with the entry file is harmless.
import { RTST_OUTCOMES, RTST_STAGES } from "../events.ts";
import { FALLBACK_AREAS, FALLBACK_REASONS, MAX_COUNT, MIN_SAMPLE_RATE, NO_COUNT, PLATFORMS, RTST_DURATION_BUCKETS, WAIT_STAGES, isRecord, matches, oneOf } from "./lists.ts";

/** The Analytics Engine binding for the phone's counts (`rtst_usage`, declared in both wrangler configs). */
export interface RtstEventsEnv {
  readonly RTST_USAGE?: AnalyticsEngineDataset;
}

const YES = "yes";
const NO = "no";
const RTST_MODES = ["original", "translation"] as const;
const RTST_ENGINES = ["phone", "supertonic", "piper", "melo", "kokoro", "windows"] as const;
const RTST_SOURCES = ["selection", "clipboard", "hotkey", "panel"] as const;
const RTST_LENGTH_BUCKETS = ["<200", "200-1000", "1000-5000", ">5000"] as const;
const OS_MAJOR_FIELD = "osMajor";
const MIN_OS_MAJOR = 1;
const MAX_OS_MAJOR = 99;

/** The blob order of a count after its envelope; a field a count does not carry is an empty blob. New fields are only ever appended (Slice 140 added `source`, Slice 139 `early`, Slice 148 `waitStage`). */
export const RTST_FIELDS = ["language", "sourceLanguage", "mode", "engine", "voiceDefault", "lengthBucket", "osMajor", "stage", "outcome", "durationBucket", "source", "early", "waitStage"] as const;
// Slice 273: the fallback count's fields. The dataset has 20 blobs and RTST uses all of them, so these have no blob of their own: `fallbackArea` is stored in the `stage` blob and `fallbackReason` in the `outcome` blob (a fallback count carries neither), and `count` in double4.
const RTST_FALLBACK_FIELDS = ["fallbackArea", "fallbackReason", "count"] as const;
const RTST_ALL_FIELDS = [...RTST_FIELDS, ...RTST_FALLBACK_FIELDS] as const;
type RtstField = (typeof RTST_ALL_FIELDS)[number];
type FieldValue = string | number | boolean;

const isOsMajor = (value: unknown): boolean => Number.isInteger(value) && (value as number) >= MIN_OS_MAJOR && (value as number) <= MAX_OS_MAJOR;

const RTST_VALIDATORS: Readonly<Record<RtstField, (value: unknown) => boolean>> = {
  language: (value) => matches(LANGUAGE_PATTERN, value),
  sourceLanguage: (value) => matches(LANGUAGE_PATTERN, value),
  mode: (value) => oneOf(RTST_MODES, value),
  engine: (value) => oneOf(RTST_ENGINES, value),
  voiceDefault: (value) => typeof value === "boolean",
  lengthBucket: (value) => oneOf(RTST_LENGTH_BUCKETS, value),
  osMajor: isOsMajor,
  stage: (value) => oneOf(RTST_STAGES, value),
  outcome: (value) => oneOf(RTST_OUTCOMES, value),
  durationBucket: (value) => oneOf(RTST_DURATION_BUCKETS, value),
  source: (value) => oneOf(RTST_SOURCES, value),
  early: (value) => typeof value === "boolean",
  waitStage: (value) => oneOf(WAIT_STAGES, value),
  fallbackArea: (value) => oneOf(FALLBACK_AREAS, value),
  fallbackReason: (value) => oneOf(FALLBACK_REASONS, value),
  count: (value) => Number.isInteger(value) && (value as number) >= 0 && (value as number) <= MAX_COUNT,
};

interface RtstRule {
  readonly required: readonly RtstField[];
  readonly optional: readonly RtstField[];
}

const RTST_EVENT_RULES: Readonly<Record<string, RtstRule>> = {
  app_opened: { required: ["language", "osMajor"], optional: [] },
  read_started: { required: ["language", "mode", "engine", "voiceDefault", "lengthBucket"], optional: ["sourceLanguage", "source"] },
  translate_offered: { required: ["sourceLanguage", "language"], optional: [] },
  translate_chosen: { required: ["language"], optional: ["sourceLanguage"] },
  voice_changed: { required: ["language", "engine"], optional: [] },
  timing: { required: ["stage", "outcome", "durationBucket"], optional: ["sourceLanguage", "language", "early"] },
  wait_shown: { required: ["waitStage", "durationBucket"], optional: [] },
  wait_cancelled: { required: ["waitStage", "durationBucket"], optional: [] },
  fallback: { required: ["fallbackArea", "fallbackReason"], optional: ["language", "count"] },
};

/** A phone count that passed every check: the envelope plus the closed fields its event allows. */
export interface RtstEvent {
  readonly name: string;
  readonly version: string;
  readonly platform: string;
  readonly day: string;
  readonly sampleRate: number;
  readonly fields: Readonly<Partial<Record<RtstField, FieldValue>>>;
}

function rtstRuleFor(name: unknown): RtstRule | null {
  return typeof name === "string" && Object.hasOwn(RTST_EVENT_RULES, name) ? RTST_EVENT_RULES[name]! : null;
}

function hasValidEnvelope(raw: Record<string, unknown>): boolean {
  const { version, platform, day, sampleRate } = raw;
  return (
    matches(VERSION_PATTERN, version) &&
    !isUnstampedVersion(version as string) &&
    oneOf(PLATFORMS, platform) &&
    isRealDay(day) &&
    typeof sampleRate === "number" &&
    sampleRate >= MIN_SAMPLE_RATE &&
    sampleRate <= 1
  );
}

// The event's fields, or null when one is missing, invalid or not allowed for this event.
function rtstFieldsOf(raw: Record<string, unknown>, rule: RtstRule): RtstEvent["fields"] | null {
  const allowed: readonly RtstField[] = [...rule.required, ...rule.optional];
  const present = RTST_ALL_FIELDS.filter((field) => raw[field] !== undefined);
  if (present.some((field) => !allowed.includes(field))) return null;
  if (rule.required.some((field) => raw[field] === undefined)) return null;
  if (present.some((field) => !RTST_VALIDATORS[field](raw[field]))) return null;
  return Object.fromEntries(present.map((field) => [field, raw[field] as FieldValue]));
}

/** The checked phone count in `raw`, or null when anything about it is outside the closed lists. */
export function parseRtstEvent(raw: unknown): RtstEvent | null {
  if (!isRecord(raw)) return null;
  const rule = rtstRuleFor(raw["name"]);
  if (rule === null || !hasValidEnvelope(raw)) return null;
  const fields = rtstFieldsOf(raw, rule);
  if (fields === null) return null;
  return { name: raw["name"] as string, version: raw["version"] as string, platform: raw["platform"] as string, day: raw["day"] as string, sampleRate: raw["sampleRate"] as number, fields };
}

function rtstBlob(value: FieldValue | undefined): string {
  if (value === undefined) return "";
  if (typeof value === "boolean") return value ? YES : NO;
  return String(value);
}

// A fallback count has no stage or outcome: its area and reason are stored in those two blobs (Slice 273).
function fallbackFieldFor(event: RtstEvent, field: RtstField): FieldValue | undefined {
  if (field === "stage") return event.fields.fallbackArea;
  return field === "outcome" ? event.fields.fallbackReason : undefined;
}

// The device's OS version fills the count's osMajor blob on every event (Slice 166); an old build sends it only on app_opened, as the event's own field.
function rtstFieldBlob(event: RtstEvent, device: DeviceContext, field: RtstField): string {
  const own = rtstBlob(event.fields[field] ?? fallbackFieldFor(event, field));
  return field === OS_MAJOR_FIELD && own === "" ? device.osMajor : own;
}

/**
 * The data point of a phone count: the name is the sampling index, the envelope and fields are blobs (blob5-blob17), then the batch's country,
 * form factor and architecture (blob18-blob20, Slice 166). The doubles are the count's weight (1 / sampleRate), the core bucket's lower bound
 * (1, 5, 9) and the RAM bucket's lower bound in GB (0, 3, 4, 6, 8); -1 when the build sent none; double4 (Slice 273) is a fallback count's `count` (-1 for none).
 */
export function toRtstDataPoint(event: RtstEvent, context: BatchContext = NO_CONTEXT): AnalyticsEngineDataPoint {
  const { country, device } = context;
  return {
    indexes: [event.name],
    blobs: [event.name, event.version, event.platform, event.day, ...RTST_FIELDS.map((field) => rtstFieldBlob(event, device, field)), country, device.formFactor, device.arch],
    doubles: [1 / event.sampleRate, coreBound(device.cores), ramBound(device.ram), Number(event.fields.count ?? NO_COUNT)],
  };
}

/** Answers POST /api/events on Read The Stupid Text's host: the phone's closed event set into the RTST_USAGE dataset. */
export function handleRtstEvents(request: Request, env: RtstEventsEnv, telemetryEnabled: TelemetryCheck): Promise<Response> {
  if (isBetaPath(new URL(request.url).pathname)) return Promise.resolve(new Response(null, { status: 404 })); // RTST has no beta route
  return handleBatch(request, env.RTST_USAGE, telemetryEnabled, (raw, context) => {
    const event = parseRtstEvent(raw);
    return event === null ? null : toRtstDataPoint(event, context);
  });
}
