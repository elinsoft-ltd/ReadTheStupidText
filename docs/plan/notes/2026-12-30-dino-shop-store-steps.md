# Dino shop, Dino Plus and free books: what changes outside the app (2026-12-30)

Owner, 2026-12-30: "STORES: don't change any price, product, trial or listing in a store. List what I need to change in each one and wait for my go."

Nothing here is sent or changed until the owner asks for it in a message of that turn. The session doing it reads the live state first. Links: [Google Play](https://play.google.com/console/u/0/developers/5892509739539100062/app/4974567301865424326/publishing), [App Store Connect](https://appstoreconnect.apple.com/apps/6825053435/distribution). The Microsoft page link is given with the live read.

## Prices of Dino Plus (Slice 777)

The repo's setup (`.github/scripts/store-products.mjs`) says £1.99 a month and £14.99 a year with a 7-day trial. That is the setup, not a live read.

- **Google Play:** both plans to $3.99 a month and $29.99 a year, with local prices for the other countries. Choose whether current subscribers keep the old price.
- **App Store:** the same two prices, and the same choice for current subscribers.
- **Microsoft Store:** the same two prices, by hand in Partner Center (its API has no call for subscriptions, Slice 454).
- **Trial:** 7 days on both plans in all three. It should already be so; check it. Microsoft does not let a trial be changed or removed once the plan is published.

## Prices of single books (Slice 775)

- The boards show $1.99 a book. The last recorded read of Microsoft's live price was $0.99 (Slice 647, 2026-12-18). Say which price you want; the app shows whatever the stores say.
- Offers: a temporary lower price on the books you choose, per store. In the EU the crossed-out price must be the lowest of the 30 days before the offer.

## The free books (Slice 773)

In this order, each step only after the one before is checked live:

1. The release with Slice 773 parts A and B is out on Google Play, the App Store and the Microsoft Store.
2. The minimum app version is raised to it, so no old app locks the 4 books. This is the owner's step (`dinoreader/config.json`).
3. The Gingerbread Man, The Three Little Pigs, The Lion and the Mouse and X Marks the Treasure! have a product on sale in all three stores. A book without one shows as Plus only.
4. On the owner's go: the list changes. These 4 become paid; The Little Red Hen and The Tortoise and the Hare become free. Their existing products can stay, since the app no longer offers them for sale. People who bought them keep them.
