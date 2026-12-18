# Dino Reader icons (design copies)

The old "4b - Book hug" icon files (iOS dark, tinted and legacy sizes, Android launcher and Play Store 512, Windows MSIX assets,
tray icons) were removed from the repo as outdated on 2026-12-18 by the owner's order (Slice 685). The Dino Windows app has no tray.

`ios/AppIcon-1024-light.png` stays because the design pages load it by that path; it is now a copy of the current icon
(`src/Dino/Branding/dino-icon-full.png`, the app's `AppIcon-1024-light.png`). The same holds for `../dino_reader_icons/ios/AppIcon-1024-light.png`
and `../../rtst-phone/dino_reader_icons/ios/AppIcon-1024-light.png`. Every other copy of the icon is made by `tools/dino/icon/make-icons.mjs`.
`DinoIconFilesTests` fails if any picture in the repo has a hash listed in `tools/dino/icon/old-icon-hashes.txt`.
`grownups-lock.svg` is a UI glyph, not an icon.
