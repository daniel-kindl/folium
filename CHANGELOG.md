# Changelog

Notable changes are recorded here. Versions follow [Semantic Versioning](https://semver.org/).

## Unreleased

- Show the library as a stack of book spines, with the book you started last on a large card at the top. The cover grid and its saved choice are removed.
- New app icon: an open book whose pages are two leaves.
- Track reading progress by page or percentage, record start and finish dates, and undo a status change.
- Edit the page count, dates, and shelves from the book page.
- Add a Stats tab with the books finished in a year: the number, a chart by month, the pages, the longest book and a yearly goal. A list adds missing finish dates.
- Group each screen in cards of one width, with at most one filled button.
- Give the three items of the bottom bar the same width and shape. The area behind Android's navigation buttons keeps the color of the bar when the phone changes between light and dark.
- Combine the status filter, shelf filter, and sort in one sheet.
- Find saved books and search Open Library by title, author or ISBN in one field. The search sends the phone's language. Text search inside a status or shelf filter is removed.
- Add a suggested edition in two taps, or change its edition, page count, status, shelves, and details first.
- Filter the editions of a book by language.
- Show covers in the search results, in the edition list and while you add a book.
- Ask one time whether to keep covers on the device, in place of a checkbox for each book. Settings has a switch for it.
- Put the goal, shelves, covers, backup, and updates on one Settings screen. The library menu, the backup screen, and the shelf sheet are removed.
- Before a restore, show what is replaced on the phone apart from what is in the backup, with the export day.
- Fix **Delete book** on the book page, which closed the menu and did not ask or delete.
- Fix the screen for a library that cannot be opened. In 0.3.0, empty shelf sheets cover its restore button.
- Give Android's accessibility services the role of each control, the selected tab or choice, and the status or sort on the buttons that change them.
- Show the language of a book by name on its page.
- Find a saved book by words from its title and its author together.
- Show the result of **Check now** when there is no update to offer.
- Fix **Later** and **Skip this version**, which did nothing when an offer appeared on an open screen.
- Store page counts, progress, start and finish dates, and yearly goals in live storage version 4 and version 3 backups. The first save after the update keeps an exact copy of a version 3 library at `library.json.v3.bak`.
- Build with .NET 11 and Avalonia 12.2. The app now targets Android 17 and still runs on Android 12 or later.

## 0.3.0

- Add shelves, books on multiple shelves, shelf filtering, live storage version 3, and version 2 backups.

### Features

- add shelves ([#54](https://github.com/daniel-kindl/folium/pull/54))
- polish screens and add quick status ([#57](https://github.com/daniel-kindl/folium/pull/57))

### Other changes

- bump actions/setup-java from 6.2.0 to 6.3.0 ([#55](https://github.com/daniel-kindl/folium/pull/55))

## 0.2.0

- Stop the version tests from pinning FoliumVersion to 0.1.0, so a later release can pass the test suite.
- Start a signed release from main with one workflow run. The workflow works out the next version, writes the CHANGELOG, signs the APK, and publishes the GitHub release after signing succeeds.
- Check GitHub for stable releases and install signed APK updates through the Android package installer.

### Features

- apply Open Leaf visual design ([#49](https://github.com/daniel-kindl/folium/pull/49))
- add update checks and installation ([#51](https://github.com/daniel-kindl/folium/pull/51))

### Fixes

- drop hard-coded version asserts ([#53](https://github.com/daniel-kindl/folium/pull/53))

### Other changes

- rewrite README in ocho style ([#43](https://github.com/daniel-kindl/folium/pull/43))
- one-click release from main ([#48](https://github.com/daniel-kindl/folium/pull/48))

## 0.1.0

- Build a signed release APK and publish it to a GitHub release as `folium-X.Y.Z.apk`. The Android version code is derived from one SemVer value.
- Search saved books by title or author, and sort the library offline. The default order is title A-Z, with the local book ID as the tie-break.
- Apply the approved Folium visual design with light and dark themes, bundled Noto Sans and Lucide icons, and system text scaling on Android.
- Review and import Open Library editions with editable offline metadata and optional covers.
- Search Open Library by title and preview edition metadata and covers.
- Add, edit, and remove books in an offline personal library.
- Establish the Android application foundation and development workflow.
