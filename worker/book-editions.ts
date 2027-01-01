// Slice 806 part A: the editions of a book and which one each reader schema gets. An edition is one published state of a book's text (with its pictures), sounds and preview
// (`edition-<UTC time>.json` in the book's folder, written by the publisher before meta.json, never deleted). The book update (book-sync.ts) stores the good ones in `book_editions`;
// the list for an app that sends `?schema=N` is the book as its newest edition that schema can read (decisions 8, 9 and 13 of docs/plan/slices/806-dino-book-copies-per-reader-schema.md).
// Everything here is pure except `readReaderPlan`. Nothing in this file may make a list worse than today's: a book with no usable edition is left exactly as its meta.json says.
// Only types come from stories.ts (stories.ts imports this file).

import { APP_CONFIG_KEY, PLATFORMS, parseAppConfig } from "./appconfig.ts";
import type { AudioPackInfo } from "./stories.ts";

/** `edition-20270101T211330Z.json`: sorts by time as text. */
export const EDITION_FILE = /^edition-(\d{8}T\d{6}Z)\.json$/;
export const EDITION_FORMAT = 1;
/** The live file the release job writes once a release is out: `{ "<schema>": "<first app version>" }`. Outside `dinoreader/stories/`, so no folder listing reads it as a book. */
export const FIRST_APPS_KEY = "dinoreader/reader-schemas/first-apps.json";
/** What the two were when part A was made; written to the live file once (A5), never read as a fallback: a missing file means "unknown" (decision 13). */
export const KNOWN_FIRST_APPS: Readonly<Record<number, string>> = { 1: "1.139.7", 2: "1.149.11", 3: "1.152.0", 4: "1.152.6" };
/** The newest reader schema an app of a released version sends no `schema` for but names in its label (1.152.6); older apps send nothing. Apps after it send `schema`. */
export const LAST_UNSENT_SCHEMA = 4;
export const LABEL_SCHEMA_GROUP_MAX = 3;
export const MAX_SCHEMA = 99;
const SCHEMA_PATTERN = /^[1-9]\d?$/;
const VERSION_PATTERN = /^(\d{1,6})\.(\d{1,6})\.(\d{1,6})$/;
const MAX_EDITIONS = 200;
const MAX_LISTED_READERS = 10;
const READ_PLAN_MS = 60_000;

export const Latest = "latest";

/** One edition: what belongs together. `audio` has the same fields as meta.json's (`Schema-version`, `Compatibility-Schema-Versions`). */
export interface Edition {
  readonly id: string;
  readonly version: number;
  readonly formatVersion: number;
  readonly bytes: number | null;
  readonly hdBytes: number | null;
  readonly quickBytes: number | null;
  /** The free preview of a paid book: its package version and, per language, the version of its sound. Null when the edition has none. */
  readonly preview: { readonly version: number; readonly audio: Readonly<Record<string, number>> } | null;
  readonly audio: Readonly<Record<string, AudioPackInfo>>;
}

/** The files a book's folder holds, as the folder listing shows them. */
export interface HeldFiles {
  readonly packages: readonly number[];
  readonly hd: readonly number[];
  readonly quick: readonly number[];
  readonly audio: Readonly<Record<string, readonly number[]>>;
  readonly preview: readonly number[];
  readonly previewAudio: Readonly<Record<string, readonly number[]>>;
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

function whole(value: unknown): number | null {
  return typeof value === "number" && Number.isInteger(value) && value > 0 && value <= 999_999_999 ? value : null;
}

function packOf(raw: unknown): AudioPackInfo | null {
  if (!isRecord(raw)) return null;
  const version = whole(raw["version"]);
  if (version === null) return null;
  const seconds = whole(raw["listenSeconds"]);
  const take = whole(raw["listenTake"]);
  const own = whole(raw["Schema-version"]);
  const listed = Array.isArray(raw["Compatibility-Schema-Versions"]) ? raw["Compatibility-Schema-Versions"] : [];
  const older = listed.map(whole).filter((reader): reader is number => reader !== null).slice(0, MAX_LISTED_READERS);
  return {
    version, bytes: whole(raw["bytes"]),
    ...(seconds === null ? {} : { listenSeconds: seconds, ...(take === null ? {} : { listenTake: take }) }),
    ...(own === null ? {} : { "Schema-version": own, "Compatibility-Schema-Versions": older }),
  };
}

function previewOf(raw: unknown): Edition["preview"] | "broken" {
  if (raw === null || raw === undefined) return null;
  if (!isRecord(raw) || !isRecord(raw["audio"])) return "broken";
  const version = whole(raw["version"]);
  if (version === null) return "broken";
  const sounds = Object.entries(raw["audio"]).map(([language, sound]) => [language, whole(sound)] as const);
  return sounds.some(([, sound]) => sound === null) ? "broken" : { version, audio: Object.fromEntries(sounds as [string, number][]) };
}

/** The edition a file's parsed JSON holds, or null when it is not a usable one (never throws). `fileName` gives the id. */
export function parseEdition(fileName: string, raw: unknown): Edition | null {
  const id = EDITION_FILE.exec(fileName)?.[1];
  if (id === undefined || !isRecord(raw) || raw["editionFormat"] !== EDITION_FORMAT || !isRecord(raw["audio"])) return null;
  const version = whole(raw["version"]);
  const formatVersion = whole(raw["formatVersion"]);
  const preview = previewOf(raw["preview"]);
  if (version === null || formatVersion === null || preview === "broken") return null;
  const packs = Object.entries(raw["audio"]).map(([language, pack]) => [language, packOf(pack)] as const);
  if (packs.some(([, pack]) => pack === null)) return null;
  return { id, version, formatVersion, bytes: whole(raw["bytes"]), hdBytes: whole(raw["hdBytes"]), quickBytes: whole(raw["quickBytes"]), preview, audio: Object.fromEntries(packs as [string, AudioPackInfo][]) };
}

/** The edition as the JSON text the table keeps (`parseEdition` reads it back; the id is the row's `edition_id`). */
export function editionBody(edition: Edition): string {
  const { id: _id, ...fields } = edition;
  return JSON.stringify({ editionFormat: EDITION_FORMAT, ...fields });
}

function has(list: readonly number[] | undefined, version: number): boolean {
  return list?.includes(version) === true;
}

/** True when every file the edition needs to serve a book is in the folder: its package, each sound pack and, when it names a preview, the preview package and each preview sound. */
export function isHeld(edition: Edition, held: HeldFiles): boolean {
  if (!has(held.packages, edition.version)) return false;
  if (!Object.entries(edition.audio).every(([language, pack]) => has(held.audio[language], pack.version))) return false;
  const { preview } = edition;
  return preview === null || (has(held.preview, preview.version) && Object.entries(preview.audio).every(([language, sound]) => has(held.previewAudio[language], sound)));
}

/** The edition as it is kept: the high-res and quick packages only when the folder holds them (a missing one is simply not offered). */
export function asHeld(edition: Edition, held: HeldFiles): Edition {
  return { ...edition, hdBytes: has(held.hd, edition.version) ? edition.hdBytes : null, quickBytes: has(held.quick, edition.version) ? edition.quickBytes : null };
}

/** The good editions of a folder, newest first. `read(name)` gives a file's parsed JSON (or throws). A broken or incomplete one is skipped and named in `skipped`. */
export async function readEditions(names: readonly string[], held: HeldFiles, read: (name: string) => Promise<unknown>, skipped: string[] = []): Promise<Edition[]> {
  const files = names.filter((name) => EDITION_FILE.test(name)).sort().reverse().slice(0, MAX_EDITIONS);
  const editions: Edition[] = [];
  for (const name of files) {
    let edition: Edition | null = null;
    try {
      edition = parseEdition(name, await read(name));
    } catch {
      edition = null; // no-fallback: an unreadable edition file is the same as none; it is named in `skipped`
    }
    if (edition === null || !isHeld(edition, held)) skipped.push(name);
    else editions.push(asHeld(edition, held));
  }
  return editions;
}

// ---- which reader reads what ----

/** The reader `schema` reads a pack: its own number, or one listed. A pack with no fields is a reader-1 pack (BookSchema.Original). */
export function canRead(pack: AudioPackInfo, schema: number): boolean {
  return (pack["Schema-version"] ?? 1) === schema || (pack["Compatibility-Schema-Versions"] ?? []).includes(schema);
}

function readable(pack: AudioPackInfo, readers: readonly number[]): boolean {
  return readers.every((schema) => canRead(pack, schema));
}

function readableLanguages(edition: Edition, readers: readonly number[]): Set<string> {
  return new Set(Object.entries(edition.audio).filter(([, pack]) => readable(pack, readers)).map(([language]) => language));
}

/**
 * Decision 9: the newest edition that every reader in `readers` reads in at least one language and that loses no language: an edition loses a language when an older
 * edition had a sound those readers can read in it and this one does not. `editions` are newest first. Null when no edition is readable at all.
 */
export function chooseEdition(editions: readonly Edition[], readers: readonly number[]): Edition | null {
  const reads = editions.map((edition) => readableLanguages(edition, readers));
  for (let index = 0; index < editions.length; index += 1) {
    const own = reads[index] as Set<string>;
    if (own.size === 0) continue;
    const older = reads.slice(index + 1);
    if (older.every((languages) => [...languages].every((language) => own.has(language)))) return editions[index] as Edition;
  }
  return null; // the oldest readable edition always passes the test above (nothing older is readable), so reaching here means no edition is readable
}

/** What a request's reader set gets for one book. */
export const Pick = { Edition: "edition", AsIs: "as-is", NeedsNewerApp: "needs-newer-app" } as const;
export type PickKind = (typeof Pick)[keyof typeof Pick];
export type BookPick = { readonly kind: typeof Pick.Edition; readonly edition: Edition } | { readonly kind: typeof Pick.AsIs } | { readonly kind: typeof Pick.NeedsNewerApp };

/**
 * `readers` is one schema, or the schemas of the group that sends none (all must read it). No editions: the book is left as it is. An edition every reader reads: that one.
 * Some reader reads an edition but not all of them together: the book is left as it is (today's list; nobody is shut out). No reader reads any: it needs a newer app.
 */
export function pickFor(editions: readonly Edition[] | undefined, readers: readonly number[]): BookPick {
  if (editions === undefined || editions.length === 0) return { kind: Pick.AsIs };
  if (editions.every((edition) => Object.keys(edition.audio).length === 0)) return { kind: Pick.AsIs }; // a book with no sound anywhere has nothing an app could fail to read
  const chosen = chooseEdition(editions, readers);
  if (chosen !== null) return { kind: Pick.Edition, edition: chosen };
  const someone = readers.some((reader) => chooseEdition(editions, [reader]) !== null);
  return { kind: someone ? Pick.AsIs : Pick.NeedsNewerApp };
}

// ---- which schemas are needed (decisions 5 and 13) ----

/** `x.y.z` as numbers, or null. */
export function versionParts(text: unknown): readonly [number, number, number] | null {
  const found = typeof text === "string" ? VERSION_PATTERN.exec(text) : null;
  return found === null ? null : [Number(found[1]), Number(found[2]), Number(found[3])];
}

function versionBelow(a: readonly number[], b: readonly number[]): boolean {
  return a[0]! !== b[0]! ? a[0]! < b[0]! : a[1]! !== b[1]! ? a[1]! < b[1]! : a[2]! < b[2]!;
}

/** What the Worker knows about apps: the first app version of each schema (missing entries are unknown) and the minimum version of every platform (empty: unknown). */
export interface ReaderPlan {
  readonly firstApps: Readonly<Record<number, readonly [number, number, number]>>;
  readonly minimums: readonly (readonly [number, number, number])[];
  readonly newest: number;
}

export const UNKNOWN_PLAN: ReaderPlan = { firstApps: {}, minimums: [], newest: LAST_UNSENT_SCHEMA };

export function planOf(firstAppsRaw: unknown, minimumTexts: readonly unknown[], seenSchema = 1): ReaderPlan {
  const firstApps: Record<number, readonly [number, number, number]> = {};
  const listed = isRecord(firstAppsRaw) ? Object.entries(firstAppsRaw) : [];
  for (const [key, text] of listed) {
    const schema = SCHEMA_PATTERN.test(key) ? Number(key) : null;
    const parts = versionParts(text);
    if (schema !== null && parts !== null) firstApps[schema] = parts;
  }
  const minimums = minimumTexts.map(versionParts).filter((parts): parts is [number, number, number] => parts !== null);
  const newest = Math.max(LAST_UNSENT_SCHEMA, seenSchema, ...Object.keys(firstApps).map(Number));
  return { firstApps, minimums: minimums.length === minimumTexts.length ? minimums : [], newest };
}

/**
 * Decision 5: a schema is needed while the minimum of any platform is below the first app of the next schema. Decision 13: when that is not known (no file, no entry, no
 * readable minimum), the schema and every older one count as needed. The newest schema is always needed.
 */
export function neededSchemas(plan: ReaderPlan): number[] {
  const needed: number[] = [];
  for (let schema = 1; schema <= plan.newest; schema += 1) if (isNeeded(plan, schema)) needed.push(schema);
  return needed;
}

function isNeeded(plan: ReaderPlan, schema: number): boolean {
  if (schema >= plan.newest || plan.minimums.length === 0) return true;
  for (let later = Math.max(schema, 2); later <= plan.newest; later += 1) if (plan.firstApps[later] === undefined) return true; // schema 1 has no first app to know
  const next = plan.firstApps[schema + 1] as readonly number[];
  return plan.minimums.some((minimum) => versionBelow(minimum, next));
}

/** The schemas an app with no `schema` in its request stands for: the needed ones the apps before the label (decision 2), or, when its label names a version, the schema of that version. */
export function readersWithoutSchema(plan: ReaderPlan, labelVersion: string | null): number[] {
  const parts = versionParts(labelVersion);
  if (parts !== null) {
    const known = Object.entries(plan.firstApps).filter(([, first]) => !versionBelow(parts, first)).map(([schema]) => Number(schema));
    const labelled = known.length > 0 ? Math.max(...known) : null;
    if (labelled !== null && labelled >= LAST_UNSENT_SCHEMA) return [labelled];
  }
  return neededSchemas(plan).filter((schema) => schema <= LABEL_SCHEMA_GROUP_MAX);
}

// ---- the request ----

export type SchemaRequest = { readonly kind: "none" } | { readonly kind: "latest" } | { readonly kind: "schema"; readonly schema: number } | { readonly kind: "invalid" };

/** `?schema=` of a list request: absent, `latest`, a whole number from 1 to 99, or invalid (a 400). */
export function schemaRequestOf(url: URL): SchemaRequest {
  const text = url.searchParams.get("schema");
  if (text === null) return { kind: "none" };
  if (text === Latest) return { kind: "latest" };
  return SCHEMA_PATTERN.test(text) ? { kind: "schema", schema: Number(text) } : { kind: "invalid" };
}

/** The version in an app's `platform/version/kind` label, or null. */
export function labelVersionOf(header: string | null): string | null {
  const parts = (header ?? "").split("/");
  return parts.length === 3 && versionParts(parts[1]) !== null ? (parts[1] as string) : null;
}

/** Which readers a request stands for, or null for `latest` (and for a schema newer than any known one: those read what the newest book is). */
export function readersOfRequest(request: SchemaRequest, plan: ReaderPlan, labelVersion: string | null): number[] | null {
  if (request.kind === "latest" || request.kind === "invalid") return null;
  if (request.kind === "schema") return request.schema > plan.newest ? null : [request.schema];
  return readersWithoutSchema(plan, labelVersion);
}

// ---- the book a reader set gets ----

/** The fields of a StoryEntry this module reads and changes (the whole entry is in stories.ts). */
export interface EditionCarrier {
  readonly version: number;
  readonly editions?: readonly Edition[];
}

/** The editions of a book that may be chosen: none newer than the listed version (a publish writes the edition before meta.json, so a newer one is not listed yet). */
export function choosable<T extends EditionCarrier>(entry: T): readonly Edition[] | undefined {
  const editions = entry.editions?.filter((edition) => edition.version <= entry.version);
  return editions === undefined || editions.length === 0 ? undefined : editions;
}

export function heldOfEdition(edition: Edition): { audio: Record<string, readonly number[]>; preview: readonly number[]; previewAudio: Record<string, readonly number[]> } {
  return {
    audio: Object.fromEntries(Object.entries(edition.audio).map(([language, pack]) => [language, [pack.version]])),
    preview: edition.preview === null ? [] : [edition.preview.version],
    previewAudio: Object.fromEntries(Object.entries(edition.preview?.audio ?? {}).map(([language, version]) => [language, [version]])),
  };
}

// ---- the plan, read from the bucket ----

interface BucketObject {
  json(): Promise<unknown>;
}
interface PlanBucket {
  get(key: string): Promise<BucketObject | null>;
}

const planCache = new WeakMap<object, { readonly at: number; readonly plan: ReaderPlan }>();

/** The plan from the live first-apps file and the app-config minimums; a file that is missing or unreadable makes the schemas "unknown" (all needed). Kept 60 s per bucket. Never throws. */
export async function readReaderPlan(bucket: PlanBucket, now: number = Date.now(), seenSchema = 1): Promise<ReaderPlan> {
  const kept = planCache.get(bucket);
  if (kept !== undefined && now - kept.at < READ_PLAN_MS && kept.plan.newest >= seenSchema) return kept.plan;
  const [first, config] = await Promise.all([jsonOf(bucket, FIRST_APPS_KEY), jsonOf(bucket, APP_CONFIG_KEY)]);
  const minimums = config === undefined || config === null ? [] : PLATFORMS.map((platform) => parseAppConfig(config)[platform].minVersion);
  const plan = planOf(first ?? null, minimums, seenSchema);
  planCache.set(bucket, { at: now, plan });
  return plan;
}

async function jsonOf(bucket: PlanBucket, key: string): Promise<unknown> {
  try {
    const object = await bucket.get(key);
    return object === null ? null : await object.json();
  } catch {
    return undefined; // no-fallback: an unreadable file is "unknown", which makes every schema needed (decision 13)
  }
}

/** The newest schema any of these editions names. */
export function newestSchemaIn(editions: readonly Edition[]): number {
  return Math.max(1, ...editions.flatMap((edition) => Object.values(edition.audio).map((pack) => pack["Schema-version"] ?? 1)));
}
