// Dino Reader's paid books (Slice 346): which store product unlocks which books. A paid book has one product of its own
// (`uk.sirous.dinoreader.book.<stem, hyphens as _>`, written into its meta.json as `productId` by publish-store-books.mjs), which unlocks a
// list of one. A bundle is one more row in BUNDLES below (product id to the book ids it unlocks), with no app update: the list
// route (`/api/stories`) tells the app, per book, every product that unlocks it. Keep this file free of imports and of enums so
// worker/entitlements.test.mjs can run it under node's type stripping.

/** The Android package name and iOS/Windows app id the store checks are made for. */
export const APP_PACKAGE_ID = "uk.sirous.dinoreader";

export const BOOK_PRODUCT_PREFIX = `${APP_PACKAGE_ID}.book.`;

/**
 * The subscription products (Slice 384): every one unlocks every paid book (also books added later) while the store says the subscription runs.
 * Play has one subscription (`SUBSCRIPTION_PRODUCT`) with two base plans, App Store Connect two products in one group, Microsoft two add-ons.
 */
export const SUBSCRIPTION_PRODUCT = `${APP_PACKAGE_ID}.sub`;
export const SUBSCRIPTION_MONTHLY_PRODUCT = `${SUBSCRIPTION_PRODUCT}.monthly`;
export const SUBSCRIPTION_YEARLY_PRODUCT = `${SUBSCRIPTION_PRODUCT}.yearly`;
export const SUBSCRIPTION_PRODUCTS: readonly string[] = [SUBSCRIPTION_PRODUCT, SUBSCRIPTION_MONTHLY_PRODUCT, SUBSCRIPTION_YEARLY_PRODUCT];

/** True for a subscription product id: its proof is checked for an end date, not only for ownership. */
export function isSubscriptionProduct(productId: string): boolean {
  return SUBSCRIPTION_PRODUCTS.includes(productId);
}

/** Bundle products (none yet): product id to the story ids it unlocks. Add a row here when a bundle exists in the stores. */
export const BUNDLES: Readonly<Record<string, readonly string[]>> = {};

const PRODUCT_ID_PATTERN = /^[A-Za-z0-9][A-Za-z0-9._-]{2,99}$/;

/** True for a product id the stores could carry; anything else is never sent to a store. */
export function isProductId(value: string): boolean {
  return PRODUCT_ID_PATTERN.test(value);
}

/** Slice 408: the print app (print-the-damn-book) has its own package id and its own products, one per paid book: a print product is bought for printing, a reading product for reading. */
export const PRINT_PACKAGE_ID = "uk.sirous.printthedamnbook";

export const PRINT_PRODUCT_PREFIX = `${PRINT_PACKAGE_ID}.print.`;

/** Slice 408: which purchase family a check is made for. `read` is the Dino reader (download); `print` is the print app's print-access check. */
export const ProductFamily = { Read: "read", Print: "print" } as const;
export type ProductFamilyName = (typeof ProductFamily)[keyof typeof ProductFamily];

/** Slice 408: a book's print product id, `uk.sirous.printthedamnbook.print.<stem, hyphens as _>`. */
export function printProductIdFor(stem: string): string {
  return `${PRINT_PRODUCT_PREFIX}${stem.replaceAll("-", "_")}`;
}

/** Slice 408: the print product of the book whose reading product is `bookProductId` (it ends in the same stem); null for a book with no reading product, whose stem the Worker does not know. */
export function printProductOf(bookProductId: string | null): string | null {
  return bookProductId !== null && bookProductId.startsWith(BOOK_PRODUCT_PREFIX) ? printProductIdFor(bookProductId.slice(BOOK_PRODUCT_PREFIX.length)) : null;
}

/**
 * Every product that unlocks the paid book. `read` (Slice 346): its own product (when it has one), each bundle that lists it, then the subscription products (Slice 384; last, so a bought book's own product is the proof the app sends first).
 * `print` (Slice 408): only the book's print product; no bundle, subscription or reading product ever unlocks printing.
 */
export function productsUnlocking(bookId: string, bookProductId: string | null, bundles: Readonly<Record<string, readonly string[]>> = BUNDLES, family: ProductFamilyName = ProductFamily.Read): string[] {
  if (family === ProductFamily.Print) return [printProductOf(bookProductId)].filter((productId): productId is string => productId !== null);
  const own = bookProductId === null ? [] : [bookProductId];
  const bundled = Object.entries(bundles).filter(([, books]) => books.includes(bookId)).map(([productId]) => productId);
  return [...own, ...bundled, ...SUBSCRIPTION_PRODUCTS];
}

/** Whether any owned product unlocks the book. The download (`read`) also accepts the book's print product (Slice 408), so the print app can fetch a book it bought printing for; `print` accepts only the print product. */
export function unlocksBook(owned: readonly string[], bookId: string, bookProductId: string | null, bundles: Readonly<Record<string, readonly string[]>> = BUNDLES, family: ProductFamilyName = ProductFamily.Read): boolean {
  const printing = productsUnlocking(bookId, bookProductId, bundles, ProductFamily.Print);
  const unlocking = family === ProductFamily.Print ? printing : [...productsUnlocking(bookId, bookProductId, bundles), ...printing];
  return owned.some((productId) => unlocking.includes(productId));
}
