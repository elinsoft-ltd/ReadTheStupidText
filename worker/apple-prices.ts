// Slice 775 part B3: the iPhone's offers for one store country. `GET /api/stories/apple-prices?country=GBR` is public and read-only: the app sends StoreKit's
// three-letter country, this turns it into the two letters `product_prices` holds and answers that country's offers only (rows of the daily job, Slice 786 part E).
// The answer carries what the app needs for its three-way check: product id, currency, offer price and dates, and the normal price in force. The app checks the
// dates again itself, because a cached answer can be minutes old. An unknown or badly formed country is an empty list; a failed database read is a 500 that is never cached.

import type { BookSyncEnv } from "./book-sync.ts";

export const APPLE_PRICES_PATH = "/api/stories/apple-prices";
const HTTP_METHOD_NOT_ALLOWED = 405;
const HTTP_FAILED = 500;
const HTTP_UNAVAILABLE = 503;
const CACHE_SECONDS = 300;
const ALPHA3 = /^[A-Za-z]{3}$/;
const BARE_DATE = /^\d{4}-\d{2}-\d{2}$/;
const STORE = "apple";

/** ISO 3166-1 alpha-3 to alpha-2: StoreKit's `countryCode` to the two letters of `store_countries`. */
const ALPHA3_TO_ALPHA2: Readonly<Record<string, string>> = {
  ABW: "AW", AFG: "AF", AGO: "AO", AIA: "AI", ALA: "AX", ALB: "AL", AND: "AD", ARE: "AE", ARG: "AR", ARM: "AM", ASM: "AS", ATA: "AQ", ATF: "TF", ATG: "AG",
  AUS: "AU", AUT: "AT", AZE: "AZ", BDI: "BI", BEL: "BE", BEN: "BJ", BES: "BQ", BFA: "BF", BGD: "BD", BGR: "BG", BHR: "BH", BHS: "BS", BIH: "BA", BLM: "BL",
  BLR: "BY", BLZ: "BZ", BMU: "BM", BOL: "BO", BRA: "BR", BRB: "BB", BRN: "BN", BTN: "BT", BVT: "BV", BWA: "BW", CAF: "CF", CAN: "CA", CCK: "CC", CHE: "CH",
  CHL: "CL", CHN: "CN", CIV: "CI", CMR: "CM", COD: "CD", COG: "CG", COK: "CK", COL: "CO", COM: "KM", CPV: "CV", CRI: "CR", CUB: "CU", CUW: "CW", CXR: "CX",
  CYM: "KY", CYP: "CY", CZE: "CZ", DEU: "DE", DJI: "DJ", DMA: "DM", DNK: "DK", DOM: "DO", DZA: "DZ", ECU: "EC", EGY: "EG", ERI: "ER", ESH: "EH", ESP: "ES",
  EST: "EE", ETH: "ET", FIN: "FI", FJI: "FJ", FLK: "FK", FRA: "FR", FRO: "FO", FSM: "FM", GAB: "GA", GBR: "GB", GEO: "GE", GGY: "GG", GHA: "GH", GIB: "GI",
  GIN: "GN", GLP: "GP", GMB: "GM", GNB: "GW", GNQ: "GQ", GRC: "GR", GRD: "GD", GRL: "GL", GTM: "GT", GUF: "GF", GUM: "GU", GUY: "GY", HKG: "HK", HMD: "HM",
  HND: "HN", HRV: "HR", HTI: "HT", HUN: "HU", IDN: "ID", IMN: "IM", IND: "IN", IOT: "IO", IRL: "IE", IRN: "IR", IRQ: "IQ", ISL: "IS", ISR: "IL", ITA: "IT",
  JAM: "JM", JEY: "JE", JOR: "JO", JPN: "JP", KAZ: "KZ", KEN: "KE", KGZ: "KG", KHM: "KH", KIR: "KI", KNA: "KN", KOR: "KR", KWT: "KW", LAO: "LA", LBN: "LB",
  LBR: "LR", LBY: "LY", LCA: "LC", LIE: "LI", LKA: "LK", LSO: "LS", LTU: "LT", LUX: "LU", LVA: "LV", MAC: "MO", MAF: "MF", MAR: "MA", MCO: "MC", MDA: "MD",
  MDG: "MG", MDV: "MV", MEX: "MX", MHL: "MH", MKD: "MK", MLI: "ML", MLT: "MT", MMR: "MM", MNE: "ME", MNG: "MN", MNP: "MP", MOZ: "MZ", MRT: "MR", MSR: "MS",
  MTQ: "MQ", MUS: "MU", MWI: "MW", MYS: "MY", MYT: "YT", NAM: "NA", NCL: "NC", NER: "NE", NFK: "NF", NGA: "NG", NIC: "NI", NIU: "NU", NLD: "NL", NOR: "NO",
  NPL: "NP", NRU: "NR", NZL: "NZ", OMN: "OM", PAK: "PK", PAN: "PA", PCN: "PN", PER: "PE", PHL: "PH", PLW: "PW", PNG: "PG", POL: "PL", PRI: "PR", PRK: "KP",
  PRT: "PT", PRY: "PY", PSE: "PS", PYF: "PF", QAT: "QA", REU: "RE", ROU: "RO", RUS: "RU", RWA: "RW", SAU: "SA", SDN: "SD", SEN: "SN", SGP: "SG", SGS: "GS",
  SHN: "SH", SJM: "SJ", SLB: "SB", SLE: "SL", SLV: "SV", SMR: "SM", SOM: "SO", SPM: "PM", SRB: "RS", SSD: "SS", STP: "ST", SUR: "SR", SVK: "SK", SVN: "SI",
  SWE: "SE", SWZ: "SZ", SXM: "SX", SYC: "SC", SYR: "SY", TCA: "TC", TCD: "TD", TGO: "TG", THA: "TH", TJK: "TJ", TKL: "TK", TKM: "TM", TLS: "TL", TON: "TO",
  TTO: "TT", TUN: "TN", TUR: "TR", TUV: "TV", TWN: "TW", TZA: "TZ", UGA: "UG", UKR: "UA", UMI: "UM", URY: "UY", USA: "US", UZB: "UZ", VAT: "VA", VCT: "VC",
  VEN: "VE", VGB: "VG", VIR: "VI", VNM: "VN", VUT: "VU", WLF: "WF", WSM: "WS", XKS: "XK", XKX: "XK", YEM: "YE", ZAF: "ZA", ZMB: "ZM", ZWE: "ZW",
};

interface PriceRow {
  readonly product_id: string;
  readonly price_type: string;
  readonly valid_from: string;
  readonly valid_to: string | null;
  readonly amount_micros: number;
}
interface CurrencyRow {
  readonly currency_code: string;
}

/** One book's offer for the answer; dates are full UTC times, `validTo` is exclusive and null means no end. */
export interface AppleOffer {
  readonly productId: string;
  readonly currency: string;
  readonly offerMicros: number;
  readonly validFrom: string;
  readonly validTo: string | null;
  readonly normalMicros: number;
}

/** The two-letter country of StoreKit's three letters, or null when missing, malformed or unknown. */
export function countryOf(alpha3: string | null): string | null {
  if (alpha3 === null || !ALPHA3.test(alpha3)) return null;
  return ALPHA3_TO_ALPHA2[alpha3.toUpperCase()] ?? null;
}

/** A stored date (`YYYY-MM-DD` or a full UTC time) as milliseconds, read in UTC; NaN when it is not a date. */
export function whenMs(stored: string): number {
  return Date.parse(BARE_DATE.test(stored) ? `${stored}T00:00:00Z` : stored);
}

const isoOf = (stored: string): string => new Date(whenMs(stored)).toISOString();
/** True when the row has begun at `now` and has not ended (`valid_from` is inclusive, `valid_to` exclusive). */
const runningAt = (row: PriceRow, now: number): boolean => whenMs(row.valid_from) <= now && (row.valid_to === null || whenMs(row.valid_to) > now);
const notEndedAt = (row: PriceRow, now: number): boolean => row.valid_to === null || whenMs(row.valid_to) > now;

function offerFor(rows: readonly PriceRow[], currency: string, now: number): AppleOffer | null {
  const normal = rows.filter((row) => row.price_type === "normal" && runningAt(row, now)).sort((a, b) => whenMs(b.valid_from) - whenMs(a.valid_from))[0];
  const offer = rows.filter((row) => row.price_type === "offer" && notEndedAt(row, now)).sort((a, b) => whenMs(a.valid_from) - whenMs(b.valid_from))[0];
  if (normal === undefined || offer === undefined || offer.amount_micros >= normal.amount_micros) return null;
  if (Number.isNaN(whenMs(offer.valid_from)) || (offer.valid_to !== null && Number.isNaN(whenMs(offer.valid_to)))) return null; // a stored date that is no calendar date: no offer, never a thrown RangeError
  return { productId: offer.product_id, currency, offerMicros: offer.amount_micros, validFrom: isoOf(offer.valid_from), validTo: offer.valid_to === null ? null : isoOf(offer.valid_to), normalMicros: normal.amount_micros };
}

/** The offers of one country at `now`: a book is listed only with an offer that has not ended and a higher normal price in force. Pure, so tests reach it with no database. */
export function offersOf(rows: readonly PriceRow[], currency: string, now: number): AppleOffer[] {
  const byProduct = new Map<string, PriceRow[]>();
  for (const row of rows) byProduct.set(row.product_id, [...(byProduct.get(row.product_id) ?? []), row]);
  return [...byProduct.values()].map((list) => offerFor(list, currency, now)).filter((offer): offer is AppleOffer => offer !== null).sort((a, b) => a.productId.localeCompare(b.productId));
}

const json = (body: unknown, status: number, cache: string): Response => new Response(JSON.stringify(body), { status, headers: { "Content-Type": "application/json", "Cache-Control": cache } });

async function readCountry(db: D1Database, country: string): Promise<{ rows: PriceRow[]; currency: string | null }> {
  const [currencies, prices] = await db.batch<Record<string, unknown>>([
    db.prepare("SELECT currency_code FROM store_countries WHERE store_code = ? AND country_code = ?").bind(STORE, country),
    db.prepare("SELECT product_id, price_type, valid_from, valid_to, amount_micros FROM product_prices WHERE store_code = ? AND country_code = ?").bind(STORE, country),
  ]);
  const currency = (currencies?.results?.[0] as CurrencyRow | undefined)?.currency_code ?? null;
  return { rows: (prices?.results ?? []) as unknown as PriceRow[], currency };
}

/** `/api/stories/apple-prices`: GET only, no key. 405 for another method, 503 without the database, 500 (never cached) when the database refuses; an unknown country is an empty list. */
export async function handleApplePrices(request: Request, env: BookSyncEnv, now: number = Date.now()): Promise<Response> {
  if (request.method !== "GET") return new Response(null, { status: HTTP_METHOD_NOT_ALLOWED, headers: { Allow: "GET" } });
  if (env.STATS === undefined) return new Response(null, { status: HTTP_UNAVAILABLE });
  const country = countryOf(new URL(request.url).searchParams.get("country"));
  const cacheable = `public, max-age=${CACHE_SECONDS}`;
  if (country === null) return json({ offers: [] }, 200, cacheable);
  try {
    const { rows, currency } = await readCountry(env.STATS, country);
    return json({ offers: currency === null ? [] : offersOf(rows, currency, now) }, 200, cacheable);
  } catch (error) {
    console.warn(`apple prices: the database refused the call (${error instanceof Error ? error.name : "error"})`);
    return new Response(null, { status: HTTP_FAILED, headers: { "Cache-Control": "no-store" } });
  }
}
