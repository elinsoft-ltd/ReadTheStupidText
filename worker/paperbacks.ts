// Slice 775 part E: the paperback links of a book (table `paperbacks`, worker/schema/books.sql), read for the list. A bad row is dropped alone:
// it never removes the book or breaks the list. The app applies the same rule again (DinoReader.Core PaperbackLink), so a link is never trusted twice.

/** The Amazon shops a paperback link may point at (`amazon.<tld>`, with or without `www.`). Equal to the app's `PaperbackLink.AmazonTopLevels`. */
export const AMAZON_TOP_LEVELS = ["com", "co.uk", "de", "fr", "it", "es", "nl", "pl", "se", "ca", "com.au", "co.jp", "in", "com.br", "com.mx", "com.tr", "com.be", "ae", "sa", "sg", "eg"] as const;

const MAX_LINK_LENGTH = 300;
const LANGUAGE_CODE = /^[a-z]{2,3}$/;
const AMAZON_HOST = new RegExp(`^(www\\.)?amazon\\.(${AMAZON_TOP_LEVELS.map((tld) => tld.replace(".", "\\.")).join("|")})$`);

/** A row of the table, as D1 gives it (the short names of the list's query). */
export interface PaperbackRow {
  readonly b: string;
  readonly l: string;
  readonly u: string;
}

/** Whether `link` is an https address on an Amazon shop, with no credentials and no port. */
export function isAmazonLink(link: unknown): link is string {
  if (typeof link !== "string" || link.length === 0 || link.length > MAX_LINK_LENGTH) return false;
  try {
    const url = new URL(link);
    return url.protocol === "https:" && url.username === "" && url.password === "" && url.port === "" && AMAZON_HOST.test(url.hostname);
  } catch {
    return false; // no-fallback: an unreadable address is a bad row, which is dropped alone
  }
}

/** The usable links of one book (language to link), or null when it has none. */
export function paperbacksOf(rows: readonly PaperbackRow[]): Record<string, string> | null {
  const good = rows.filter((row) => LANGUAGE_CODE.test(String(row.l)) && isAmazonLink(row.u));
  return good.length > 0 ? Object.fromEntries(good.map((row) => [row.l, row.u])) : null;
}
