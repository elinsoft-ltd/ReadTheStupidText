/**
 * Slice 793: the books that have their own product in the stores. Every other book, paid or free, has no `productId`: a paid one is opened by Dino Plus only.
 * CLOSED LIST: these are the 23 books that were on the live list with a product on 2026-12-31. Never add a book (owner, 2026-12-31: "all the new books will only be available on subscription account"),
 * and never take one out: people own these products.
 */
const SOLD_ONE_BY_ONE = [
    'ali-baba', 'ali-cogia', 'billy-goats-gruff', 'bremen-town-musicians', 'destination-seagull-island', 'elves-and-shoemaker', 'fisherman-and-jinni', 'freddy-and-the-slipper',
    'gingerbread-man', 'gol-baghali-cat', 'goldilocks', 'good-enough', 'happy-birthday-seagull', 'jack-and-the-beanstalk', 'lion-and-mouse', 'little-red-hen',
    'love-from-seagull-island', 'red-riding-hood', 'three-little-pigs', 'tortoise-and-hare', 'town-mouse-country-mouse', 'ugly-duckling', 'x-marks-the-treasure',
];

const normalStem = (stem) => stem.replaceAll('-', '_');
const SOLD = new Set(SOLD_ONE_BY_ONE.map(normalStem));

/** Pure: whether the book in this content folder has its own store product; `ali_baba` and `ali-baba` are the same name. */
export function isSoldOneByOne(stem) {
    return SOLD.has(normalStem(stem));
}

/** Pure: the listed folder names, for the test that pins them. */
export function booksSoldOneByOne() {
    return [...SOLD_ONE_BY_ONE];
}
