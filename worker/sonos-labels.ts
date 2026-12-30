// Slice 437: every word the Sonos browse tree shows a parent, in the 22 app languages. English and Farsi are the mock's words
// (docs/design/sonos/, EN-* and FA-*); the rest are translated from them. Numbers are written with ASCII digits here and turned
// into Eastern Arabic-Persian (fa) or Eastern Arabic (ar) digits when a line is built (`localDigits`).
// A count with a grammatical plural that differs from "N things" has its own one-form (`storiesOne`); the rest read "N <noun>" or
// "<noun>: N", so no language needs a plural rule.
// Slice 771 D1: no word says Free or "In the Dino app" any more: with Dino Plus every book plays the same way on Sonos.

import type { Track } from "./sonos.ts";

const FALLBACK_LANGUAGE = "en";
const PART_SEPARATOR = " · ";
const DIGIT_SETS: Readonly<Record<string, string>> = { fa: "۰۱۲۳۴۵۶۷۸۹", ar: "٠١٢٣٤٥٦٧٨٩" };

interface Labels {
  readonly bedtime: string;
  readonly shortestFirst: string;
  readonly playAll: string;
  readonly newStories: string;
  /** "Ages {a}–{b}" */
  readonly ages: string;
  readonly all: string;
  readonly others: string;
  /** "{n} languages" */
  readonly languages: string;
  /** "{n} stories" */
  readonly stories: string;
  readonly storiesOne?: string;
  /** "{n} min" */
  readonly minutes: string;
}

const LABELS: Readonly<Record<string, Labels>> = {
  en: { bedtime: "Bedtime: 10 minutes or less", shortestFirst: "shortest first", playAll: "press play for all", newStories: "New stories", ages: "Ages {a}–{b}", all: "All stories, A–Z", others: "Other languages", languages: "{n} languages", stories: "{n} stories", storiesOne: "1 story", minutes: "{n} min" },
  fa: { bedtime: "قصه‌های شب: 10 دقیقه یا کمتر", shortestFirst: "کوتاه‌ترها اول", playAll: "پخش همه", newStories: "داستان‌های تازه", ages: "{a} تا {b} سال", all: "همه‌ی داستان‌ها، الفبایی", others: "زبان‌های دیگر", languages: "{n} زبان", stories: "{n} داستان", minutes: "{n} دقیقه" },
  ar: { bedtime: "وقت النوم: 10 دقائق أو أقل", shortestFirst: "الأقصر أولاً", playAll: "اضغط تشغيل للكل", newStories: "قصص جديدة", ages: "من {a} إلى {b} سنوات", all: "كل القصص، أبجدياً", others: "لغات أخرى", languages: "اللغات: {n}", stories: "القصص: {n}", minutes: "{n} د" },
  da: { bedtime: "Godnat: 10 minutter eller mindre", shortestFirst: "korteste først", playAll: "tryk afspil for alle", newStories: "Nye historier", ages: "{a}–{b} år", all: "Alle historier, A–Å", others: "Andre sprog", languages: "{n} sprog", stories: "{n} historier", storiesOne: "1 historie", minutes: "{n} min." },
  de: { bedtime: "Schlafenszeit: 10 Minuten oder weniger", shortestFirst: "kürzeste zuerst", playAll: "Wiedergabe für alle", newStories: "Neue Geschichten", ages: "{a}–{b} Jahre", all: "Alle Geschichten, A–Z", others: "Andere Sprachen", languages: "{n} Sprachen", stories: "{n} Geschichten", storiesOne: "1 Geschichte", minutes: "{n} Min." },
  es: { bedtime: "Hora de dormir: 10 minutos o menos", shortestFirst: "las más cortas primero", playAll: "pulsa reproducir para todas", newStories: "Cuentos nuevos", ages: "{a}–{b} años", all: "Todos los cuentos, A–Z", others: "Otros idiomas", languages: "{n} idiomas", stories: "{n} cuentos", storiesOne: "1 cuento", minutes: "{n} min" },
  fi: { bedtime: "Nukkumaanmeno: enintään 10 minuuttia", shortestFirst: "lyhimmät ensin", playAll: "paina toista kaikille", newStories: "Uudet tarinat", ages: "{a}–{b}-vuotiaille", all: "Kaikki tarinat, A–Ö", others: "Muut kielet", languages: "{n} kieltä", stories: "{n} tarinaa", storiesOne: "1 tarina", minutes: "{n} min" },
  fr: { bedtime: "Au dodo : 10 minutes ou moins", shortestFirst: "les plus courtes d'abord", playAll: "lecture pour toutes", newStories: "Histoires nouvelles", ages: "{a}–{b} ans", all: "Toutes les histoires, A–Z", others: "Autres langues", languages: "{n} langues", stories: "{n} histoires", storiesOne: "1 histoire", minutes: "{n} min" },
  it: { bedtime: "Ora della nanna: 10 minuti o meno", shortestFirst: "prima le più brevi", playAll: "premi riproduci per tutte", newStories: "Storie nuove", ages: "{a}–{b} anni", all: "Tutte le storie, A–Z", others: "Altre lingue", languages: "{n} lingue", stories: "{n} storie", storiesOne: "1 storia", minutes: "{n} min" },
  ja: { bedtime: "おやすみ前に：10分以内", shortestFirst: "短い順", playAll: "再生で全部", newStories: "新しいお話", ages: "{a}〜{b}歳", all: "すべてのお話（五十音順）", others: "ほかの言語", languages: "{n}言語", stories: "{n}話", minutes: "{n}分" },
  nb: { bedtime: "Leggetid: 10 minutter eller mindre", shortestFirst: "korteste først", playAll: "trykk spill av for alle", newStories: "Nye historier", ages: "{a}–{b} år", all: "Alle historier, A–Å", others: "Andre språk", languages: "{n} språk", stories: "{n} historier", storiesOne: "1 historie", minutes: "{n} min" },
  nl: { bedtime: "Bedtijd: 10 minuten of minder", shortestFirst: "kortste eerst", playAll: "druk op afspelen voor alles", newStories: "Nieuwe verhalen", ages: "{a}–{b} jaar", all: "Alle verhalen, A–Z", others: "Andere talen", languages: "{n} talen", stories: "{n} verhalen", storiesOne: "1 verhaal", minutes: "{n} min" },
  pl: { bedtime: "Pora spać: 10 minut lub mniej", shortestFirst: "najkrótsze na początku", playAll: "naciśnij odtwarzanie, aby posłuchać wszystkich", newStories: "Nowe bajki", ages: "{a}–{b} lat", all: "Wszystkie bajki, A–Z", others: "Inne języki", languages: "języki: {n}", stories: "bajki: {n}", storiesOne: "1 bajka", minutes: "{n} min" },
  pt: { bedtime: "Hora de dormir: 10 minutos ou menos", shortestFirst: "as mais curtas primeiro", playAll: "toque em reproduzir para todas", newStories: "Histórias novas", ages: "{a}–{b} anos", all: "Todas as histórias, A–Z", others: "Outros idiomas", languages: "{n} idiomas", stories: "{n} histórias", storiesOne: "1 história", minutes: "{n} min" },
  ro: { bedtime: "Ora de culcare: 10 minute sau mai puțin", shortestFirst: "cele mai scurte întâi", playAll: "apasă redare pentru toate", newStories: "Povești noi", ages: "{a}–{b} ani", all: "Toate poveștile, A–Z", others: "Alte limbi", languages: "{n} limbi", stories: "{n} povești", storiesOne: "1 poveste", minutes: "{n} min" },
  ru: { bedtime: "На ночь: 10 минут или меньше", shortestFirst: "сначала короткие", playAll: "«Играть» — все", newStories: "Новые истории", ages: "{a}–{b} лет", all: "Все истории, А–Я", others: "Другие языки", languages: "Языков: {n}", stories: "Историй: {n}", minutes: "{n} мин" },
  uk: { bedtime: "Час спати: 10 хвилин або менше", shortestFirst: "найкоротші спочатку", playAll: "натисніть «відтворити», щоб слухати всі", newStories: "Нові історії", ages: "{a}–{b} років", all: "Усі історії, А–Я", others: "Інші мови", languages: "мов: {n}", stories: "історій: {n}", storiesOne: "1 історія", minutes: "{n} хв" },
  ko: { bedtime: "잠자리: 10분 이내", shortestFirst: "짧은 것부터", playAll: "재생을 누르면 모두 듣기", newStories: "새 이야기", ages: "{a}–{b}세", all: "모든 이야기, 가나다순", others: "다른 언어", languages: "{n}개 언어", stories: "이야기 {n}개", storiesOne: "이야기 1개", minutes: "{n}분" },
  hi: { bedtime: "सोने का समय: 10 मिनट या कम", shortestFirst: "सबसे छोटी पहले", playAll: "सभी सुनने के लिए चलाएँ दबाएँ", newStories: "नई कहानियाँ", ages: "{a}–{b} साल", all: "सभी कहानियाँ, वर्णक्रम में", others: "दूसरी भाषाएँ", languages: "{n} भाषाएँ", stories: "{n} कहानियाँ", storiesOne: "1 कहानी", minutes: "{n} मिनट" },
  sv: { bedtime: "Läggdags: 10 minuter eller mindre", shortestFirst: "kortast först", playAll: "tryck spela för alla", newStories: "Nya berättelser", ages: "{a}–{b} år", all: "Alla berättelser, A–Ö", others: "Andra språk", languages: "{n} språk", stories: "{n} berättelser", storiesOne: "1 berättelse", minutes: "{n} min" },
  tr: { bedtime: "Uyku vakti: 10 dakika veya daha kısa", shortestFirst: "önce kısalar", playAll: "hepsi için oynat'a basın", newStories: "Yeni masallar", ages: "{a}–{b} yaş", all: "Tüm masallar, A–Z", others: "Diğer diller", languages: "{n} dil", stories: "{n} masal", storiesOne: "1 masal", minutes: "{n} dk" },
  zh: { bedtime: "睡前故事：10分钟以内", shortestFirst: "最短的在前", playAll: "点播放可播全部", newStories: "新故事", ages: "{a}–{b}岁", all: "所有故事（按拼音）", others: "其他语言", languages: "{n} 种语言", stories: "{n} 个故事", minutes: "{n}分钟" },
};

/** The languages that have a label set; a test keeps it equal to the language tiles' list (`TILE_LANGUAGES`). */
export const LABEL_LANGUAGES: readonly string[] = Object.keys(LABELS).sort();

/**
 * The folders of a language's shelves, in the order a parent sees them (Slice 437).
 * `Free` (Slice 771 D1) is no longer listed: it stays only so an id saved earlier (a Sonos favourite `lang:<code>/free`) still opens; it shows every book, under the title of `All`.
 */
export const Shelf = { Bedtime: "bedtime", New: "new", Ages35: "age-3-5", Ages69: "age-6-9", Free: "free", All: "all", Others: "others" } as const;
export type ShelfName = (typeof Shelf)[keyof typeof Shelf];

function labelsFor(language: string): Labels {
  return LABELS[language] ?? (LABELS[FALLBACK_LANGUAGE] as Labels);
}

/** Digits in the language's own numerals (fa, ar), every other language unchanged. */
export function localDigits(text: string, language: string): string {
  const set = DIGIT_SETS[language];
  return set === undefined ? text : text.replace(/[0-9]/g, (digit) => set[Number(digit)] as string);
}

function fill(template: string, values: Readonly<Record<string, string | number>>): string {
  return template.replace(/\{(\w+)\}/g, (_, key: string) => String(values[key] ?? ""));
}

function storiesText(labels: Labels, count: number): string {
  return fill(count === 1 && labels.storiesOne !== undefined ? labels.storiesOne : labels.stories, { n: count });
}

/** "6 stories" in the language, with its digits. */
export function storiesLabel(language: string, count: number): string {
  return localDigits(storiesText(labelsFor(language), count), language);
}

export function shelfTitle(language: string, shelf: ShelfName): string {
  const labels = labelsFor(language);
  const ages = (a: number, b: number): string => fill(labels.ages, { a, b });
  const text = {
    [Shelf.Bedtime]: labels.bedtime,
    [Shelf.New]: labels.newStories,
    [Shelf.Ages35]: ages(1, 5), // Slice 504: the shelf is "Ages 1–5"; its id (age-3-5) and constant stay so saved Sonos favourites keep working
    [Shelf.Ages69]: ages(6, 9),
    [Shelf.Free]: labels.all, // Slice 771 D1: an old Free favourite opens the whole list
    [Shelf.All]: labels.all,
    [Shelf.Others]: labels.others,
  }[shelf];
  return localDigits(text, language);
}

/** The line under a shelf: the story count (Bedtime adds how it is ordered and that Play queues it all; Other languages counts languages). */
export function shelfSubtitle(language: string, shelf: ShelfName, count: number): string {
  const labels = labelsFor(language);
  if (shelf === Shelf.Others) return localDigits(fill(labels.languages, { n: count }), language);
  const parts = shelf === Shelf.Bedtime ? [storiesText(labels, count), labels.shortestFirst, labels.playAll] : [storiesText(labels, count)];
  return localDigits(parts.join(PART_SEPARATOR), language);
}

/** "Ages 3–5 · 6 min" (the book's own range, not the shelf's: shelf "Ages 1–5" is a wider band on purpose): the age part only when the book has an age range. Every book reads the same way, free or paid (Slice 771 D1). */
export function bookSubtitle(track: Track, language: string): string {
  const labels = labelsFor(language);
  const minutes = Math.max(1, Math.round(track.seconds / 60));
  const parts = [
    track.ageMin !== null && track.ageMax !== null ? fill(labels.ages, { a: track.ageMin, b: track.ageMax }) : null,
    fill(labels.minutes, { n: minutes }),
  ].filter((part): part is string => part !== null);
  return localDigits(parts.join(PART_SEPARATOR), language);
}

/**
 * What a speaker says in place of a book when the home has no active Dino Plus (Slice 771 D3), in the 22 story languages: Dino Plus is needed, and it comes from the Dino app.
 * True for a home that never had Plus and one whose Plus ended, for a free book as well as a paid one. These are the texts the clips at
 * `dinoreader/sonos/subscribe-<language>.m4a` are rendered from (with the apps' narrator voices); the Worker serves the clips, never these words.
 * Farsi and Arabic write the names the way a speech voice says them (داینو, سونوس).
 */
export const SUBSCRIBE_MESSAGES: Readonly<Record<string, string>> = {
  en: "You need Dino Plus to hear this story on Sonos. You can get Dino Plus in the Dino app.",
  fa: "برای شنیدن این قصه در سونوس، به داینو پلاس نیاز دارید. داینو پلاس را می‌توانید در برنامه‌ی داینو بگیرید.",
  ar: "تحتاج إلى داينو بلس لتسمع هذه القصة على سونوس. يمكنك الحصول على داينو بلس من تطبيق داينو.",
  da: "Du skal have Dino Plus for at høre denne historie på Sonos. Du kan få Dino Plus i Dino-appen.",
  de: "Du brauchst Dino Plus, um diese Geschichte auf Sonos zu hören. Dino Plus bekommst du in der Dino-App.",
  es: "Necesitas Dino Plus para escuchar este cuento en Sonos. Puedes conseguir Dino Plus en la app de Dino.",
  fi: "Tarvitset Dino Plussan kuunnellaksesi tämän tarinan Sonosilla. Dino Plussan saat Dino-sovelluksesta.",
  fr: "Il faut Dino Plus pour écouter cette histoire sur Sonos. Vous pouvez avoir Dino Plus dans l'appli Dino.",
  it: "Ti serve Dino Plus per ascoltare questa storia su Sonos. Puoi avere Dino Plus nell'app Dino.",
  ja: "このお話をSonosで聞くには、Dino Plusが必要です。Dino Plusは、Dinoアプリで手に入ります。",
  nb: "Du trenger Dino Plus for å høre denne historien på Sonos. Du kan få Dino Plus i Dino-appen.",
  nl: "Je hebt Dino Plus nodig om dit verhaal op Sonos te horen. Dino Plus kun je in de Dino-app krijgen.",
  pl: "Potrzebujesz Dino Plus, aby posłuchać tej bajki na Sonos. Dino Plus możesz mieć w aplikacji Dino.",
  pt: "Você precisa do Dino Plus para ouvir esta história no Sonos. Você pode ter o Dino Plus no app Dino.",
  ro: "Ai nevoie de Dino Plus ca să asculți această poveste pe Sonos. Poți lua Dino Plus în aplicația Dino.",
  ru: "Чтобы слушать эту историю на Sonos, нужен Dino Plus. Dino Plus можно получить в приложении Dino.",
  uk: "Щоб слухати цю історію на Sonos, потрібен Dino Plus. Dino Plus можна отримати в застосунку Dino.",
  ko: "Sonos에서 이 이야기를 들으려면 Dino Plus가 필요해요. Dino Plus는 Dino 앱에서 받을 수 있어요.",
  hi: "Sonos पर यह कहानी सुनने के लिए Dino Plus चाहिए। Dino Plus आपको Dino ऐप में मिल जाएगा।",
  sv: "Du behöver Dino Plus för att höra den här berättelsen på Sonos. Du kan skaffa Dino Plus i Dino-appen.",
  tr: "Bu masalı Sonos'ta dinlemek için Dino Plus gerekir. Dino Plus'ı Dino uygulamasından edinebilirsiniz.",
  zh: "要在 Sonos 上收听这个故事，需要 Dino Plus。你可以在 Dino 应用中获得 Dino Plus。",
};

/** A language's name in `inLanguage` ("German" for de in en), by the platform's own language data. */
export function languageNameIn(code: string, inLanguage: string): string {
  try {
    return new Intl.DisplayNames([inLanguage], { type: "language" }).of(code) ?? code.toUpperCase();
  } catch {
    // no-fallback: a code the platform does not know shows in capitals, as languageName does
    return code.toUpperCase();
  }
}

/** The parent-language row under a language: "German · 8 stories". */
export function languageSubtitle(code: string, parentLanguage: string, count: number): string {
  return `${languageNameIn(code, parentLanguage)}${PART_SEPARATOR}${storiesLabel(parentLanguage, count)}`;
}
