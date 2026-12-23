# Bundled design assets

The app bundles three font families and selected Lucide icons. It does not download them.

## Atkinson Hyperlegible Next and Bricolage Grotesque

Atkinson Hyperlegible Next, Regular and SemiBold, is the text face. Bricolage Grotesque Bold is the face for headings and figures. `assets.json` records the upstream commit, the license file and the hash of each file. Noto Sans is the fallback for characters that these fonts do not have.

## Noto Sans

The app uses the Regular, Medium and SemiBold upright faces from Noto Sans 2.015. The license file is beside the font files. `assets.json` records the upstream tag and archive hash. It also records each bundled file hash.

The regular face character map contains Czech, Greek and Cyrillic glyphs. Device rendering remains to test. Test Greek, Cyrillic, Arabic and CJK metadata on Android to check font fallback.

## Lucide

The app uses only the icon roles listed in `tokens.json`. The source SVG files are in `assets/lucide/source`. The license file has the ISC notice and the MIT notice for inherited Feather icons.

The design research proposed filled outlines. This implementation keeps Lucide strokes in Avalonia `Path` shapes. Avalonia supports stroke width, round caps and round joins. This preserves the source appearance and avoids a runtime SVG parser.

Run `python3 tools/design/build_lucide.py` to generate `src/Folium/Styles/Icons.axaml`. Add `--check` to check the generated file. The generator accepts only 24 by 24 SVGs with 2-unit strokes, round caps and round joins. It converts path, circle, line, and rounded rect elements. It stops on any other element.

`assets.json` records the upstream revision and SHA-256 hash of each selected SVG. Tests check those hashes, the bundled font files, the license files and the generated icon resources.

## Launcher

The launcher icon is an open book whose two pages are leaves. The veins grow out of the spine. The adaptive background is `#12584F`, the green of the spines. The left page is `#F4F7F2` and the right page is `#8FDCC8`. The veins are cut out of the pages, so the monochrome layer has the same paths in one color. The mark stays in the safe zone, a circle of 66 units. The vector files are in `src/Folium.Android/Resources`.
