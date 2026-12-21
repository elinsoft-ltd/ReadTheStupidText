### Slice 698 — The shop shows book titles, texts and previews in the story language
**Product:** Dino

*Planned.*

*2026-12-21 plan-cleanup check: keep open, nothing built, no outside waits. Read on origin/main b41d3e09d: StorePage.xaml.cs:81 and :90, Store/StorePage.BookPage.cs:161 and Store/StorePage.AllBooks.cs:99 still read `LanguageChoice.Current()`; `StoryLanguages.SetPick` is called only from GalleryPage.xaml.cs:161 and StoryLanguageChoice.cs:168, never from the preview (ReadingPage.Preview.cs:216-217 sets the session only; `src/Dino/DinoReader.App/CLAUDE.md` line 100 says so on purpose, Slice 693). No `ShopStoryLanguage*` test exists. Owner's words (user-says, 2026-12-21T09:56) match Decisions 1-4. Two cache keys also read the app language and need the story language with item 1: `Store/StorePage.Home.cs:66` and `Store/StorePage.Filter.cs:72`. Item 4 also reverses the CLAUDE.md line "A language switch inside a preview is never remembered" and the "Grown-up screens, the store ... never `StoryLanguages.Pick()`" line (Decision 168 to 178): update both in the same change. Other app-language title readers (`NewBooks/NewBooksPage.cs:131`, `OnboardingNotifyPage.cs:200`) are outside this slice and left as they are. The Claude Design mock is not in `docs/design` yet (no shop-language file listed).*

**Touches:** `src/Dino/DinoReader.App/StorePage.xaml`, `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/Store/*.cs`, `src/Dino/DinoReader.App/StoryLanguageButton.cs`, `src/Dino/DinoReader.App/StoryLanguages.cs`, `src/Dino/DinoReader.App/ShippedTitles.cs`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs`, `src/Dino/DinoReader.Core/FreePreview.cs`, `tests/Dino/DinoReader.Tests/ShopStoryLanguageTests.cs` (new), `tests/Dino/DinoReader.Tests/FreePreviewTests.cs`

**Why.** Owner, 2026-12-21: "I selected the app language to be english, but then I am in the store. I see the language selector on top so I change the content language to farsi. Sure, I dont expect the app language to change, but I expect to see the content in farsi. that is basically the book text, preview audio and titles of the books and I should be able to change the content language while I am on app preview pages."

Today (read from origin/main 2026-12-21): the flag at the top is the shelf's story-language button (`GalleryPage.xaml.cs:98`, `StoryLanguages.SetPick`). The shop never reads it. Titles (`StorePage.xaml.cs:81`, `ShippedTitles.ShownInStore(item, LanguageChoice.Current())`), credits (`StorePage.xaml.cs:90`) and the "about this book" text (`Store/StorePage.BookPage.cs:161`) follow the app language, and the All books cache is keyed on it (`Store/StorePage.AllBooks.cs:99`). Only the preview reads the pick (`Store/StorePage.Preview.cs:43`, `FreePreview.cs:143`, Slice 693). Its own switch (`ReadingPage.Preview.cs:212-218`) never saves the choice. So a Farsi preview sits among English titles. The catalogue already carries every language (`StoreItem.Titles`, `CreditsByLanguage`, blurbs, `previewAudioIn`).

**Decisions** (RefineScope answers, owner 2026-12-21: "1- ok. but not change the app text, like settings and alike. they stay the language of the app ... 2- agreed 3- ok. 4- it should always have it in all languages"):
1. There is one story language for the whole app. Changing it in the shop also changes the shelf and the language owned books open in.
2. App text always stays in the app language: settings, menus, buttons, prices and subscription screens. "as a parent I want to see what my child is going to read in farsi, but I use the settings and options in english."
3. In the shop these follow the story language: book titles, the "about this book" text, credits, and the preview's text and sound.
4. A language button sits at the top of every shop page (shop home, All books, a book's page, the preview pages). Changing it anywhere redraws every page, and the choice is remembered.
5. Every book ships in all languages, so there is no fallback design. A missing string still falls back to English quietly (the existing `ShownInStore` behaviour), never with a label.
6. This replaces Decision 168's "the store stays in the main language" for book content (Decision 178).
7. The owner is drawing this in Claude Design to confirm 1 and 2. When that mock arrives it wins on layout and wording (`import-claude-design`, then `design-to-plan` rewrites this slice).

Shared MAUI code: every item applies to Android and iOS alike, Windows head included.

- [ ] **1.** Shop home and All books cards show titles in the story language (`StoryLanguages.Pick()` in place of `LanguageChoice.Current()` for book content only). The All books cache is keyed on the story language, so a switch never shows stale titles.
- [ ] **2.** A book's page shows its title, "about this book" text, credits and languages line in the story language. Buttons, prices and labels stay in the app language.
- [ ] **3.** The story-language button (the shelf's `StoryLanguageButton`, same look and same 2-or-more-languages rule) sits at the top of the shop home, All books and a book's page. Picking a language calls `StoryLanguages.SetPick` and redraws the open shop page and the pages under it.
- [ ] **4.** The preview's language switch saves the choice through `StoryLanguages.SetPick`. Back in the shop, the titles show that language. The preview opens in the saved language (Slice 693's sound rule stays).
- [ ] **5.** Tests in `ShopStoryLanguageTests.cs` and `FreePreviewTests.cs`: with the app language English and the story language Farsi, titles, the "about this book" text and credits come out Farsi and the button and price labels English. A switch on the preview carries back to the shop and the shelf. The cache refreshes on a switch.

**Verification.**
- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj` green.
- Device, scripted, 10 minutes, on the S21 (Android) and an iOS simulator run: app language English, story languages English and Farsi. Switch to Farsi on the shop home, so the titles turn Farsi and the tab names, buttons and prices stay English. Open a book, which shows the Farsi title, text and credits. Open the preview, which shows Farsi text and plays Farsi sound. Switch to English on the preview page, go back, and the shop shows English titles. The shelf shows the last choice.
