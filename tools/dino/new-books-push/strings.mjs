// Slice 470 P6: the notification text, one entry per app language (the codes of AppLanguage.cs; send.test.mjs fails when one is missing).
// The brand name stays "Dino" except in Persian and Arabic, as in the app's own strings.
// Slice 701: `one` is a week with one new book, `several` a week with more; {0} is the newest book's title in that language, {1} how many others there are,
// worded so any number reads right. The notifications page shows `title` and `one` as its example card (NewBooksPush_AskApp and NewBooksPush_AskCard in
// the app's NewBooksPush*.resx): change both together (NewBooksPushTextTests fails when they differ).
export const DEFAULT_LANGUAGE = "en";

export const MESSAGES = {
  en: { title: "Dino", one: "New this week: {0}", several: "New this week: {0} and {1} more" },
  ar: { title: "داينو", one: "جديد هذا الأسبوع: {0}", several: "جديد هذا الأسبوع: {0} و{1} غيره" },
  es: { title: "Dino", one: "Nuevo esta semana: {0}", several: "Nuevo esta semana: {0} y {1} más" },
  fa: { title: "داینو", one: "تازه‌ی این هفته: {0}", several: "تازه‌ی این هفته: {0} و {1} کتاب دیگر" },
  fr: { title: "Dino", one: "Nouveau cette semaine : {0}", several: "Nouveau cette semaine : {0} et {1} de plus" },
  ja: { title: "Dino", one: "今週の新しい本：「{0}」", several: "今週の新しい本：「{0}」ほか{1}冊" },
  da: { title: "Dino", one: "Nyt i denne uge: {0}", several: "Nyt i denne uge: {0} og {1} til" },
  fi: { title: "Dino", one: "Uutta tällä viikolla: {0}", several: "Uutta tällä viikolla: {0} ja {1} lisää" },
  sv: { title: "Dino", one: "Nytt den här veckan: {0}", several: "Nytt den här veckan: {0} och {1} till" },
  nb: { title: "Dino", one: "Nytt denne uken: {0}", several: "Nytt denne uken: {0} og {1} til" },
  nl: { title: "Dino", one: "Nieuw deze week: {0}", several: "Nieuw deze week: {0} en nog {1}" },
  de: { title: "Dino", one: "Neu diese Woche: {0}", several: "Neu diese Woche: {0} und {1} mehr" },
  pt: { title: "Dino", one: "Novo esta semana: {0}", several: "Novo esta semana: {0} e mais {1}" },
  ru: { title: "Dino", one: "Новое на этой неделе: «{0}»", several: "Новое на этой неделе: «{0}» и ещё {1}" },
  zh: { title: "Dino", one: "本周新书：《{0}》", several: "本周新书：《{0}》，还有{1}本" },
  it: { title: "Dino", one: "Novità della settimana: {0}", several: "Novità della settimana: {0} e {1} in più" },
  pl: { title: "Dino", one: "Nowe w tym tygodniu: {0}", several: "Nowe w tym tygodniu: {0} i jeszcze {1}" },
  uk: { title: "Dino", one: "Нове цього тижня: «{0}»", several: "Нове цього тижня: «{0}» і ще {1}" },
  ko: { title: "Dino", one: "이번 주 새 책: {0}", several: "이번 주 새 책: {0} 외 {1}권" },
  ro: { title: "Dino", one: "Nou săptămâna aceasta: {0}", several: "Nou săptămâna aceasta: {0} și încă {1}" },
  tr: { title: "Dino", one: "Bu hafta yeni: {0}", several: "Bu hafta yeni: {0} ve {1} kitap daha" },
  hi: { title: "Dino", one: "इस हफ़्ते नया: {0}", several: "इस हफ़्ते नया: {0} और {1} अन्य" },
};

export const LANGUAGES = Object.keys(MESSAGES);
