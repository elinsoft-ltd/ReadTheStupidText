// ---- Device context (Slice 166; Slice 559: moved out of worker/events.ts, unchanged) ------------------------------------
// Both apps send the coarse device facts once per batch in an optional `device` object; the Worker checks each field against a closed
// list, stamps it on every point of the batch, and adds the country. A build without the object, or a field that is missing or not on
// its list, gives empty fields: it never drops a count. The country is `none` for no value, `XX`, `T1` (Tor) or anything not two capital letters.

import { isRecord, matches, oneOf } from "./lists.ts";

const NO_COUNTRY = "none";
const COUNTRY_PATTERN = /^[A-Z]{2}$/;
const UNKNOWN_COUNTRIES = ["XX", "T1"] as const;
const DEVICE_FORM_FACTORS = ["phone", "tablet", "desktop", "other"] as const;
const DEVICE_ARCHES = ["arm64", "x64", "x86", "arm", "other"] as const;
const DEVICE_CORES = ["1-4", "5-8", "9+"] as const;
const CORE_LOWER_BOUNDS = [1, 5, 9] as const;
const DEVICE_RAM = ["<3", "3-4", "4-6", "6-8", "8+"] as const;
const RAM_LOWER_BOUNDS = [0, 3, 4, 6, 8] as const;
/** The double a bucket gets when the build sent none (a real lower bound is never negative), so "no data" never reads as "<3 GB". */
const NO_BUCKET_BOUND = -1;
const NO_DEVICE_FIELD = "";
// Slice 179: real phones and tablets are ARM, so an Android or iOS batch from an Intel device is Play's pre-launch robot or an emulator (the app's own gate misses some); it is answered like a success and nothing is written.
const PHONE_PLATFORMS = ["android", "ios"] as const;
const NON_PHONE_ARCHES = ["x64", "x86"] as const;
const MIN_DEVICE_OS_MAJOR = 1;
const MAX_DEVICE_OS_MAJOR = 99;

/** The checked device facts of a batch; every field is empty when missing or invalid. */
export interface DeviceContext {
  readonly osMajor: string;
  readonly formFactor: string;
  readonly arch: string;
  readonly cores: string;
  readonly ram: string;
}

/** What a batch adds to each of its points: the country and the checked device facts. */
export interface BatchContext {
  readonly country: string;
  readonly device: DeviceContext;
}

const EMPTY_DEVICE: DeviceContext = { osMajor: NO_DEVICE_FIELD, formFactor: NO_DEVICE_FIELD, arch: NO_DEVICE_FIELD, cores: NO_DEVICE_FIELD, ram: NO_DEVICE_FIELD };

/** The context of a batch with no country and no device object. */
export const NO_CONTEXT: BatchContext = { country: NO_COUNTRY, device: EMPTY_DEVICE };

function listedOrEmpty(list: readonly string[], value: unknown): string {
  return oneOf(list, value) ? value : NO_DEVICE_FIELD;
}

function osMajorOrEmpty(value: unknown): string {
  const valid = Number.isInteger(value) && (value as number) >= MIN_DEVICE_OS_MAJOR && (value as number) <= MAX_DEVICE_OS_MAJOR;
  return valid ? String(value) : NO_DEVICE_FIELD;
}

/** The checked `device` object of a batch: each field on its list, else empty; a missing or non-object value is all empty. */
export function parseDevice(raw: unknown): DeviceContext {
  if (!isRecord(raw)) return EMPTY_DEVICE;
  return {
    osMajor: osMajorOrEmpty(raw["osMajor"]),
    formFactor: listedOrEmpty(DEVICE_FORM_FACTORS, raw["formFactor"]),
    arch: listedOrEmpty(DEVICE_ARCHES, raw["arch"]),
    cores: listedOrEmpty(DEVICE_CORES, raw["cores"]),
    ram: listedOrEmpty(DEVICE_RAM, raw["ram"]),
  };
}

/** True for a count from an Android or iOS build on an Intel (x64/x86) device: a robot or emulator, never a real phone (Slice 179). */
export function isRobotCount(raw: unknown, device: DeviceContext): boolean {
  return isRecord(raw) && oneOf(PHONE_PLATFORMS, raw["platform"]) && oneOf(NON_PHONE_ARCHES, device.arch);
}

/** The country to record: two capital letters other than the "unknown" and Tor codes, else `none`. */
export function countryOf(raw: unknown): string {
  return matches(COUNTRY_PATTERN, raw) && !oneOf(UNKNOWN_COUNTRIES, raw) ? raw : NO_COUNTRY;
}

function lowerBoundOf(list: readonly string[], bounds: readonly number[], value: string): number {
  const index = list.indexOf(value);
  return index < 0 ? NO_BUCKET_BOUND : bounds[index]!;
}

/** The lower bound (1, 5 or 9) of a core bucket, or -1 when empty. */
export const coreBound = (cores: string): number => lowerBoundOf(DEVICE_CORES, CORE_LOWER_BOUNDS, cores);

/** The lower bound in GB (0, 3, 4, 6 or 8) of a RAM bucket, or -1 when empty. */
export const ramBound = (ram: string): number => lowerBoundOf(DEVICE_RAM, RAM_LOWER_BOUNDS, ram);
