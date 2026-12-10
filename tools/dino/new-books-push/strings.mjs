// Slice 470 P6: the notification text, one entry per app language (the 15 codes of DinoReader.Core RuleSets.Codes).
// The brand name stays "Dino" except in Persian and Arabic, as in the app's own strings.
export const DEFAULT_LANGUAGE = "en";

export const MESSAGES = {
  en: { title: "New books in Dino!", body: "New stories are waiting for you. Tap to see them." },
  ar: { title: "كتب جديدة في داينو!", body: "قصص جديدة تنتظرك. اضغط لتراها." },
  es: { title: "¡Libros nuevos en Dino!", body: "Hay cuentos nuevos esperándote. Toca para verlos." },
  fa: { title: "کتاب‌های تازه در داینو!", body: "قصه‌های تازه منتظر شما هستند. بزنید تا ببینید." },
  fr: { title: "De nouveaux livres dans Dino !", body: "De nouvelles histoires vous attendent. Touchez pour les voir." },
  ja: { title: "Dinoに新しい本が届きました!", body: "新しいおはなしが待っています。タップして見てみよう。" },
  da: { title: "Nye bøger i Dino!", body: "Der venter nye historier. Tryk for at se dem." },
  fi: { title: "Uusia kirjoja Dinossa!", body: "Uusia tarinoita odottaa sinua. Napauta nähdäksesi ne." },
  sv: { title: "Nya böcker i Dino!", body: "Nya sagor väntar på dig. Tryck för att se dem." },
  nb: { title: "Nye bøker i Dino!", body: "Nye historier venter på deg. Trykk for å se dem." },
  nl: { title: "Nieuwe boeken in Dino!", body: "Er staan nieuwe verhalen voor je klaar. Tik om ze te bekijken." },
  de: { title: "Neue Bücher in Dino!", body: "Neue Geschichten warten auf dich. Tippe, um sie zu sehen." },
  pt: { title: "Livros novos no Dino!", body: "Há histórias novas à sua espera. Toque para ver." },
  ru: { title: "Новые книги в Dino!", body: "Вас ждут новые истории. Нажмите, чтобы посмотреть." },
  zh: { title: "Dino有新书啦!", body: "新故事在等你。点一下就能看到。" },
};

export const LANGUAGES = Object.keys(MESSAGES);
