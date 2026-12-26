# Folium

Folium is an offline-first Android app for a personal book library. A person can add, browse, edit, and remove books on the device, and can mark a book as to read, reading, or finished. A person can also search Open Library by title, author or ISBN and add an edition as a book.

Built with .NET 11 and Avalonia.

[![CI](https://github.com/daniel-kindl/folium/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/daniel-kindl/folium/actions/workflows/ci.yml)
[![Release](https://github.com/daniel-kindl/folium/actions/workflows/release.yml/badge.svg)](https://github.com/daniel-kindl/folium/actions/workflows/release.yml)
[![Latest release](https://img.shields.io/github/v/release/daniel-kindl/folium?label=latest)](https://github.com/daniel-kindl/folium/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)
[![API 31+](https://img.shields.io/badge/API-31%2B-brightgreen)](https://developer.android.com/)
[![.NET](https://img.shields.io/badge/.NET-11-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Avalonia](https://img.shields.io/badge/Avalonia-12.2.2-8B44AC)](https://avaloniaui.net)

Download the [latest GitHub release](https://github.com/daniel-kindl/folium/releases/latest) APK. Folium is not distributed on Google Play. The [website](https://daniel-kindl.github.io/folium/) shows what it does.

---

## Features

| Feature | Detail |
|---------|--------|
| Personal library | Add, browse, edit, and remove books on the device. |
| Reading status | Mark a book as to read, reading, or finished. |
| Shelves | Create named shelves, assign each book to several shelves, and filter the library by shelf. |
| Offline use | The library stays on the device. Saved details and covers work offline after restart. |
| Find or add | One search field for saved books and Open Library. Saved books appear while you type. |
| Scan a barcode | Scan the barcode of a book to search for it. |
| Reading progress | Update the page you are on. A book without a page count uses a percentage. |
| Reading dates | Record the day or the year you started and finished a book. |
| Stats | See the books you finished in a year by month, the pages, the longest book, and your progress to a yearly goal. |
| Library sort | The default order is title A-Z. You can also sort by title or author in either direction. |
| Add a book | Add a suggested edition, choose another edition, or enter a book by hand. |
| Covers | See covers while you search. Folium asks one time whether to keep the covers of the books you add. |
| Backup | Export and restore a personal library backup on the device. Folium does not upload the backup. |
| Updates | See when a new version is on GitHub, then download and install it in the app. |
| Appearance | Light and dark themes, bundled Atkinson Hyperlegible Next, Bricolage Grotesque and Noto Sans fonts, Lucide icons, and system text scaling on Android. |

---

## Install

Folium is distributed as a signed APK from GitHub releases.

### GitHub APK

Download the [latest GitHub release](https://github.com/daniel-kindl/folium/releases/latest).
The release has one asset named `folium-X.Y.Z.apk`. Install the APK manually. Android can require permission to install an app from an unknown source.

Folium requires Android 12 (API 31) or later.

A debug build uses a different signing key. The first release install over a debug build requires uninstalling the debug app first. Export a personal library backup before you uninstall if you want to keep the library. Later releases install over earlier release builds.

---

## Usage

### Personal library

A book has a title, an author, and a reading status. Folium stores the personal library in a private JSON file. On Android, that file is `library.json` in the app files directory. See [CONTEXT.md](CONTEXT.md) for the domain terms. A search does not save books. Choose **Add to library** to save one.

A shelf is a named group of books. A shelf can be empty, and a book can be on more than one shelf. Add, rename, or delete a shelf in **Shelves**, which opens from Settings and from the filter sheet. Assign shelves when you add or edit a book, or from its details. Deleting a shelf keeps its books and removes that shelf from them.

The Library shows each book as a spine. The book you started last is on a large card at the top, with its progress and a button to update it. Your other current books are in a list below it. Select the status icon on a spine to change its status. When you finish a book, Folium asks for the finish date, which can be a day, a year, or unknown. When a status change removes a date or progress, **Undo** restores it until you dismiss it, leave the screen or change the library again. A book page shows the page count and both dates, and you can change each one there.

**Stats** shows one calendar year: the current year, or another year with a finished book or a goal. A book counts in the year of its finish date. The chart shows the books with a full date by month. A line names the books with only a year. Folium uses the date of the phone.

A yearly goal is from 1 to 999 books. Set, change, or remove it for the year on the screen. **Add dates** lists the finished books without a finish date. Choose a year or an exact date for each one. Select a chosen year again to remove it.

**Find or add** searches all saved books by title and author while you type, whatever the status and shelf filters are. Each word of the text must be in the title or the author. A complete ISBN also finds the saved books with that ISBN, as ISBN-10 or ISBN-13, with or without hyphens. The comparison uses Unicode Form D normalization, removes combining marks, and ignores case. It sends nothing over the network until you choose **Search Open Library** or scan the barcode of a book. The status and shelf filters combine, and they stay active for the current session.

The default order is title A-Z. Sort uses the same folded text, then the original text, then the local book ID in ascending order. You can also sort by title or author in either direction. Letters that do not decompose stay distinct. Examples are ß, ø, Æ, Ł, and the ﬁ ligature. Search and sorting run on the device and do not change saved records. The filter and sort control stays hidden when the library has no books.

### Search Open Library

Choose **Find or add** and enter a title, an author or an ISBN. Saved books that match
are at the top. Press the search key, or choose **Search Open Library**, to send the text.
Each result shows the title, the author, the first publication year, and the language when
Open Library supplies them. **Show more** adds the next page.

Choose a result to add it. See [Add a book](#add-a-book).

### Scan a barcode

Choose **Scan barcode** beside the search field and point the camera at the barcode of the book.
Folium puts the ISBN in the field and sends it to Open Library at once, as a typed search does. A copy that you already have is at the top, under **In your library**.
The barcode of a book starts with 978 or 979. Folium sends nothing for another barcode, or for sheet music, which starts with 979-0.

Folium uses the [Google code scanner](https://developers.google.com/ml-kit/vision/barcode-scanning/code-scanner) in Google Play services.
Google Play services uses the camera, so Folium asks for no camera permission. It reads the image on the phone and gives Folium only the number.
Google can collect [usage and performance data](https://developers.google.com/ml-kit/terms) about its scanner. The first scan can download the scanner.
Without Google Play services, Folium shows no scan button. You can always type the ISBN.

Search requires a network connection. A new text or Back cancels a pending request. After
a failure, the text and the saved matches stay. Choose **Try again** or **Add by hand**.
Nothing in search changes the saved library.

The client uses the [Open Library APIs](https://openlibrary.org/developers/api). Requests start after
user actions, run at most once per second, and identify Folium by its repository
URL. A search sends the text that you entered, or the ISBN that you scanned, and the phone's two-letter language.
Successful responses stay in a bounded session cache. The client honors
Retry-After and does not retry automatically. Result pages contain at most 20
works or editions. No API key or backend is required.

Covers load only for the results and editions on the screen, after every other request. When you leave the
search, the waiting covers are canceled. A cover that is missing or does not load shows a placeholder.

### Updates

Folium checks GitHub for stable releases once per day by default. Turn off update checks in Settings. Folium uses HTTPS for update checks and APK downloads. It sends no account details or device identifiers. Folium does not use update telemetry. When update checks are off, Folium makes no request unless you choose **Check now**. **Check now** also says when Folium is up to date, when you skipped the newest version, and when the check fails.

When a newer version exists, Folium shows an offer with the release notes. **Update** downloads the APK and starts the installation. The first time, Android asks you to allow Folium to install apps. **Later** closes the offer until a later check. **Skip this version** hides that version. Before the installation, Folium checks that the APK is a newer Folium with the signature of the installed app. If an update fails, choose **Retry** or **Open release page**.

### Add a book

A result opens with the edition that Open Library suggests for the phone's language. The page
count comes from the edition, or is the median of the book's editions. Choose **Edition**
to see all editions and filter the loaded ones by language. Without a suggested edition,
the edition list opens first.

Choose the page count, the status and the shelves, then **Add to library**. **Edit details** opens
the title, author, publisher, publication date, ISBN, edition statement, language, and
description. Supply a title and author if either is missing. Other fields can stay empty.
For a finished book, Folium asks for the finish date before it saves. Back saves nothing.

**Add by hand** needs only a title and an author.

The first time you add a book whose edition has a cover, Folium asks whether to keep covers on the
device. The answer applies to the books you add later. Change it with **Keep covers on this device** in
Settings. A change does not remove saved covers. If a cover does not load, Folium saves the book without it.

Saved details and covers work offline after restart. Use **Edit** to change the
metadata or remove a saved cover. Local changes never trigger a remote refresh.
The original Open Library work path, edition path, and cover identifier stay with
the book. The ISBN field remains editable. Adding the same edition again creates a separate book with its own
local identifier.

### Attribution and cover rights

Metadata comes from [Open Library](https://openlibrary.org/).
Each book from a search retains its source paths. The source edition page is
`https://openlibrary.org` followed by the saved edition path.

[Open Library's licensing statement](https://openlibrary.org/developers/licensing)
does not assert new proprietary rights over database material. It also warns that
existing rights can remain. Availability through the API does not establish an
open license for each cover. Folium does not determine per-image rights. Your
answer to the question about covers, and the checkbox in **Edit** that keeps or removes a saved
cover, do not grant permission or change copyright.

Folium does not download covers in bulk. Private saved covers are not uploaded, published,
or synchronized.

### Storage and compatibility

The private `library.json` uses live storage version 4. It holds books, shelves,
shelf memberships, and yearly goals. Each book can have a page count, progress,
a start date, and a finish date. Book metadata includes SHA-256 references to optional
cover files in `library.json.covers`. The answer to the question about covers is in `covers.json`. It is
not a part of the library or a backup.
An unchanged cover file is not rewritten when you edit a title or reading status.
Identical cover bytes share one file. Intact files that cannot be decoded show **No saved cover**.

Version 1, 2, and 3 libraries remain readable. The first successful save migrates them.
Before migration, Folium keeps an exact copy at `library.json.v1.bak`,
`library.json.v2.bak`, or `library.json.v3.bak`, based on the source version.
Folium keeps the first valid copy of each version.
After migration, a finished book has no finish date. A book that you are reading
has progress 0 and no start date.
It writes and flushes covers before atomically replacing the metadata document.
An interrupted save leaves the previous document available. After that replacement,
Folium flushes the library directory and then removes unused cover files.
When that directory flush is not available, unused files stay until a later save.
Deleting or replacing a cover removes files that the committed library no longer references.
Cleanup failures also leave unused files for a later save to remove.

A missing cover file or a SHA-256 mismatch prevents opening the library.
Folium keeps the saved files unchanged and shows **Choose a backup**.
Choose a valid personal backup, review the titles, then confirm **Replace library**.
Canceling the confirmation keeps the current files unchanged.
Restoring a backup replaces the library, including any edits made after that backup.
A confirmed replace also overwrites malformed JSON, an unsupported live version,
or a legacy library that Folium cannot read. Folium creates a versioned `.bak`
file only when the current file is a valid version 1, 2, or 3 library.

Older app versions cannot read live storage version 4. Before downgrading,
export a personal backup with the current app. An older app may not support that
portable backup format either. For an exact pre-migration rollback, stop the app
and retain the whole private directory. Replace `library.json` with the matching
`library.json.v1.bak`, `library.json.v2.bak`, or `library.json.v3.bak` before
installing the older app.
This restores the pre-migration state and discards later edits from the active
library. The rollback file remains until you deliberately remove it after
verifying a newer backup. It can retain covers that you later delete from the
active library.

Migration from version 1 needs free space for the old embedded covers and the
extracted files.
Flushing files and atomically replacing metadata protects against interrupted writes.
Sudden power loss and filesystem failures can exceed these guarantees.
See [storage measurements and recovery limits](docs/performance/cover-storage.md).

### Personal library backup

In Settings, **Export** writes the saved books, shelves, and yearly goals to a file you choose.
The picker suggests `Folium backup.json`.
The live library stays in the private `library.json` file.

The backup kind is `personal-library-backup` and the version is 3.
The file holds the export time, yearly goals, shelves, shelf memberships, and
each book's reading status, page count, progress, dates, metadata, source
identifiers, and saved cover.
Folium does not upload the backup.

This app reads version 1, 2, and 3 backups of 32 MiB or less. A version 1 backup
has no shelves; Folium restores its books without shelf memberships. A version 1
or 2 backup has no goals or dates; Folium leaves them empty.
A larger library cannot be exported or restored in this version.
Folium rejects a file unless it is a version 1, 2, or 3 backup.
Folium does not accept a raw `library.json` file as a backup.

**Restore** shows the number of books and shelves on the phone and in the backup,
the day of the export, and the first five titles. A version 1 or 2 backup has no export day.
**Replace library** then replaces the books, shelves, and goals on this device.
**Keep mine** leaves the saved books and shelves in place.
A bad file, a denied permission, a cancellation, or a failed write leaves the saved books and shelves unchanged.
A failed export can leave the selected file incomplete.
The library on the device stays unchanged.

The backup contains the reading history and any saved covers.
Store the file in a place that stays private.

---

## Build from source

### Prerequisites

- [.NET SDK 11](https://dotnet.microsoft.com/download/dotnet/11.0), in the exact version of `global.json`.
- Android SDK and a supported JDK. CI uses JDK 21. Install Android Studio and its SDK components, or follow the [.NET for Android setup instructions](https://learn.microsoft.com/dotnet/android/getting-started/installation/). The Android SDK command-line tools and `adb` should be available on your path. Set `ANDROID_HOME` and `JAVA_HOME` if the tooling cannot locate them.
- An Android 12 (API 31) or later emulator or device with USB debugging enabled for deployment.

From the repository root, install the required .NET workload and restore dependencies:

```sh
dotnet workload restore
dotnet restore --locked-mode -p:Configuration=Release
```

### Build and test

```sh
dotnet format --verify-no-changes --no-restore
dotnet build Folium.slnx --configuration Release --no-restore
dotnet test Folium.slnx --configuration Release --no-build --no-restore
```

The solution build includes the Android application. `tools/gate.sh` runs these checks and the others that CI needs, except mutation testing. They include a check of all NuGet dependencies for high and critical advisories. See [docs/quality-gates.md](docs/quality-gates.md).

### Deploy to Android

Start an emulator, or connect a device and authorize USB debugging. Confirm that `adb devices` lists it, then run:

```sh
dotnet run --project src/Folium.Android
```

The development build uses a debug signing key. See [Avalonia Android deployment](https://docs.avaloniaui.net/docs/deployment/android) for device setup. See [docs/releasing.md](docs/releasing.md) for release signing, version numbers, and GitHub releases. See [docs/device-verification.md](docs/device-verification.md) for the automated check of the app on a phone.

### Structure

- `src/Folium`: shared Avalonia UI, book rules, and the private library file.
- `src/Folium.Android`: Android application host.
- `tests/Folium.Tests`: automated tests.
- `tools`: the merge checks, the phone check, and the release tools.
- `docs`: the specification, the design tokens, and the guides for quality gates and releases.

---

## Contributing

See [AGENTS.md](AGENTS.md) for development instructions. Use [Conventional Commits and short-lived branches](https://raw.githubusercontent.com/daniel-kindl/dkstack/v1/version-control/index.md). Versions follow [Semantic Versioning](https://raw.githubusercontent.com/daniel-kindl/dkstack/v1/versioning/index.md). A change in behavior requires an independent pull-request review.

---

## License

Folium is licensed under the [MIT License](LICENSE).

Copyright © 2026 Daniel Kindl.

The barcode scanner uses `Xamarin.GooglePlayServices.Code.Scanner`, a binding under the MIT License for a Google library under the [ML Kit Terms of Service](https://developers.google.com/ml-kit/terms).

The bundled fonts use the SIL Open Font License 1.1: [Atkinson Hyperlegible Next](src/Folium/Assets/Fonts/OFL-AtkinsonHyperlegibleNext.txt), [Bricolage Grotesque](src/Folium/Assets/Fonts/OFL-BricolageGrotesque.txt) and [Noto Sans](src/Folium/Assets/Fonts/OFL.txt). Lucide icons use the ISC license, plus the MIT license for inherited Feather icons. See [src/Folium/Assets/Lucide/LICENSE](src/Folium/Assets/Lucide/LICENSE).
