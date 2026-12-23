# Stack redesign, reading progress and stats

- Related area/domain: whole app UI, search, library storage, backup
- Complexity: High (new look on every screen and a new storage version)
- Specification version: 1.3
- Status: APPROVED
- Author: Claude (Opus 5.6) for Daniel Kindl
- Revision date: 2026-12-23
- Approval reference: Daniel Kindl, 2026-12-22, in the design conversation, for commit 806ae8c. The R-020 change in 1.1, R-062 in 1.2 and the changes in 1.3: Daniel Kindl, 2026-12-23
- Independent review: Antigravity (Gemini 4 Neon) on 0.2, commit 50e3584: READY FOR OWNER APPROVAL
- Approved snapshot: 806ae8c. This version differs in the approval metadata, R-001, R-003, R-004, R-010, R-014, R-015, R-020 and R-062
- Supersedes: none. When approved, it replaces the Open Leaf visual decisions in `docs/design/README.md`.
- Revision reason: the owner asked for a clear hierarchy on every screen

## 1. Problem statement

Folium 0.3.0 works, but it looks like a database and hides the book a person is
reading. Observed on a Samsung A14 (384 x 856 units) with 16 sample books:

- The library is one A-Z list. Neither of the two books in progress is on the first screen.
- A book without a saved cover is a dark tile with a letter. Covers are kept only after a checkbox on each import.
- Search shows two results per screen and no covers. A new book needs a work, an edition, a preview and a review step.
- The first editions listed for The Hobbit are Sardinian and Slovenian.
- Restoring into an empty library says that it replaces "the 16 books and 3 shelves on this device". Those are the backup's counts.
- Folium stores no page, start date, finish date or page count, so it cannot show progress or stats ([issue 44](https://github.com/daniel-kindl/folium/issues/44)).

## 2. Goal and intended outcome

- The first screen shows what the person is reading and how far they are.
- The library looks finished when no book has a cover.
- One field finds saved books and new books. A new book is saved from a search result in two taps when the suggested edition is right.
- The person sees how many books they finished in a year, by month, against an optional goal.
- No saved book, shelf, status or cover is lost in the upgrade.

## 3. Use cases

- UC-1: Open Folium, see the current book, open it, enter the page.
- UC-2: Search a title, author or ISBN, pick a result, save it.
- UC-3: Finish a book today, or record that it was finished in an earlier year.
- UC-4: Look at this year's stats and set a goal.
- UC-5: Upgrade from 0.3.0, or restore a version 1 or 2 backup, and keep the library.
- UC-6: Use the library offline. Search explains that it is offline.

## 4. Scope and boundaries

In scope: every existing screen, the visual system in light and dark, single
search, reading progress, start and finish dates, page counts, yearly stats and
goal, the cover setting, storage version 4 and backup version 3.

Out of scope: barcode scanning ([issue 45](https://github.com/daniel-kindl/folium/issues/45)),
reading a book more than once, a reading log per day, reminders, sharing, text
search inside a status or shelf filter (R-020), a tablet layout, translation of the app, a new app icon.

Owner decisions, all from the design conversation on 2026-12-22:

- D-001: Replace the Open Leaf identity.
- D-002: Use the Stack direction with one search for saved and online books.
- D-003: The library screen shows current reading first, then the library.
- D-004: Load covers in search results. Ask one time whether to keep covers, in place of the checkbox on each import.
- D-005: Progress is a page number, or a percentage when the book has no page count.
- D-006: The page count comes from Open Library when it is available. The person can edit it.
- D-007: The finish date is optional and a year is enough. A book without a date is in no yearly stat.

Assumptions. A-001 to A-006 are design proposals. Approval of this revision approves them:

- A-001: The stack replaces both the list and the cover grid. The grid button and its saved choice are removed.
- A-002: Folium suggests one edition for each result, in the phone's language. The person can change it.
- A-003: The goal belongs to one calendar year. A new year starts without a goal.
- A-004: The library sort stays title A-Z by default, with the same four choices.
- A-005: The heading and body fonts are Bricolage Grotesque and Atkinson Hyperlegible Next, bundled as static files.
- A-006: The status on a spine is an icon with an accessible name, not a text label. Filled, part-filled and outlined spines carry the same meaning.
- A-007: Open Library accepts the search parameters in section "Research evidence". Verified by request on 2026-12-22. They are not guaranteed to stay.

Open questions: none
Blockers: none

## 5. Requirements and constraints

The screens are in [stack-redesign/screens.html](stack-redesign/screens.html).
The text of this specification wins when it differs from a screen. Covers, page
counts and dates in the screens are samples.

### Look and layout

- R-001: The app uses the Stack visual system from the screens in light and dark: seven spine colours, a cool neutral ground, ink actions, corners of 4 to 12 units. AC-001: `docs/design/tokens.json` holds each value, the app resources equal it in a test, and the contrast check passes. Text on a spine has at least 4.5:1 on the filled and on the unfilled part. Trace: R-001 -> AC-001 -> token tests.
- R-002: A saved book has the same spine colour after a restart, an edit, and a backup and restore. AC-002: a test compares the colour of one book before and after each of these. Trace: R-002 -> AC-002 -> unit tests.
- R-003: A spine shows the status. To read is outlined with a colour edge. Reading is filled in proportion to progress. The large card and the list below it show the progress as a bar or a percentage in place of the fill. Finished is filled. Each, also the large card of the current book, has the status icon and an accessible name with title, author, status and, for Reading, the progress. AC-003: a headless view test reads the names for the three statuses. Trace: R-003 -> AC-003 -> view tests.
- R-004: Every spine has the full width of the row. AC-004: a view test compares the widths of books with different page counts. Trace: R-004 -> AC-004 -> view tests.
- R-005: Every screen works at text scale 200% on a 360-unit wide phone. No text is cut except a spine title at scales below 150%, which can end in an ellipsis. AC-005: layout tests at 100%, 150% and 200%, and A14 captures at 200%. Trace: R-005 -> AC-005 -> view tests, device captures.

### Library

- R-010: With no filter, the Reading book that was started last is at the top as a large card with its progress and a button to update it. Without a start date, the first one in the chosen sort order takes that place. The other Reading books are in a list below it, in the chosen sort order. All other books are below under "Library". A Reading book is not repeated below. With no Reading book, the screen starts with "Library". AC-010: view model tests for zero, one and three Reading books, with and without start dates. Trace: R-010 -> AC-010 -> unit tests.
- R-011: One control opens status, shelf and sort. The control shows the active filter, or the sort when no filter is active. With a filter active, all matches are in one list. Filters reset on restart, as today. AC-011: tests combine a status, a shelf and a sort, and check the count on the confirm button. Trace: R-011 -> AC-011 -> unit and view tests.
- R-012: The status icon on every spine opens the three statuses, with the same results as R-033, R-034 and R-035. AC-012: view tests change the status from a large and from a normal spine, and reach the finish question and Undo. Trace: R-012 -> AC-012 -> view tests.
- R-013: An empty library offers Find a book, Add by hand and Restore a backup. A filter without matches says so and offers to clear it. AC-013: view tests for both states. Trace: R-013 -> AC-013 -> view tests.
- R-014: The bottom bar has Library, "Find or add" and Stats, with the same width and shape. AC-014: the widths are equal, each target is at least 48 x 48 units, has an accessible name, and works at text scale 200%. Trace: R-014 -> AC-014 -> view tests.
- R-015: Each screen has one main thing. Related values and actions share a card, and cards on a screen have the same width and spacing. On Stats, two small cards share that width. A screen or an open sheet has at most one filled button. A selected choice and an update offer do not count. AC-015: a view test counts the filled buttons on each screen. Trace: R-015 -> AC-015 -> view tests.

### Search and add

- R-020: Typing in "Find or add" searches all saved books by title and author with the current folding rules, without a network request. Each word of the text must be in the title or the author. It ignores the status and shelf filter of the library screen. This drops one 0.3.0 function: text search inside a status or shelf filter. AC-020: a fake client records zero requests while the person types, and a match outside the active filter shows. "piranesi clarke" finds Piranesi by Susanna Clarke, and "piranesi le guin" does not. Trace: R-020 -> AC-020 -> view model and query tests.
- R-021: An Open Library request starts only when the person submits the field or chooses the search action. It is `search.json` with the text in `q` and the phone's language in `lang`. An ISBN uses the same request. AC-021: tests check one request for each submit, and the encoded text and language. Trace: R-021 -> AC-021 -> client tests.
- R-022: Each result shows title, author, year, language when known, and the suggested edition's cover. Show more adds the next page under the current results. AC-022: tests parse a stored response with and without a suggested edition, cover and author. Trace: R-022 -> AC-022 -> parser tests.
- R-023: Covers load for visible results only, after the results. A request that the person starts goes before waiting covers. Leaving the search cancels waiting covers. A missing or failed cover shows the placeholder and no error. AC-023: tests with a fake clock and client check the order, the cancel and the one request per second limit. Trace: R-023 -> AC-023 -> client tests.
- R-024: Choosing a result opens "Add book" with the suggested edition, page count, status To read and no shelf. The person can change the edition, the details, the page count, the status and the shelves, then save. Without a suggested edition, "Choose edition" opens first. "Choose edition" lists the work's editions, with Show more for the next page. Its language choices filter the editions loaded so far. AC-024: view tests save a book from a result with two taps after the results show, and filter editions by language. Trace: R-024 -> AC-024 -> view tests.
- R-025: The page count is the edition's value, else the work's median from the search, else empty. AC-025: tests cover the three cases. Trace: R-025 -> AC-025 -> unit tests.
- R-026: Offline, timeout and server errors keep the query and the saved matches, and offer Try again and Add by hand. A failure to load the edition offers the same, and Add by hand then has the title and author filled in. AC-026: tests for each failure at both steps. Trace: R-026 -> AC-026 -> view model tests.
- R-027: The first time a person saves a book whose edition has a cover, Folium asks whether to keep covers on the device. The answer applies to later adds and can be changed in Settings. Back from the question returns to Add book and saves nothing. While not asked, the Settings switch is off, and using it counts as the answer. A change does not delete or hide covers that are already saved. With "Don't keep", no cover bytes are written. AC-027: tests for not asked, keep, don't keep, Back, an answer in Settings first, a changed answer, and a restart. Trace: R-027 -> AC-027 -> unit and view tests.
- R-028: If the cover cannot be loaded at save time, the book is saved without it. AC-028: a test with a failing cover request. Trace: R-028 -> AC-028 -> view model tests.
- R-029: The same edition can be added again as a separate book, as today. AC-029: the existing test stays green. Trace: R-029 -> AC-029 -> unit tests.

### Progress and dates

- R-030: A book has an optional page count from 1 to 99,999. AC-030: tests accept 1 and 99,999 and reject 0, 100,000 and text. Trace: R-030 -> AC-030 -> unit tests.
- R-031: A Reading book has progress: a page from 0 to its page count, or a whole percentage from 0 to 100 when it has no page count. The shown percentage is rounded down. Reaching the last page or 100% does not finish the book. The sheet then offers Finish. AC-031: tests for the bounds, the rounding and the last page. Trace: R-031 -> AC-031 -> unit tests.
- R-032: Changing the page count keeps the progress valid. Adding a count turns the percentage into the nearest page. Removing it turns the page into a percentage. A count below the current page sets the page to the count. AC-032: tests for the three changes. Trace: R-032 -> AC-032 -> unit tests.
- R-033: Status changes set the dates by these rules. AC-033: a test for each row. Trace: R-033 -> AC-033 -> unit tests.

| Change | Start date | Finish date | Progress |
| --- | --- | --- | --- |
| To read to Reading | today, when empty | empty | 0 |
| To read to Finished | unchanged | asked | none |
| Reading to Finished | unchanged | asked | none |
| Finished to Reading | unchanged | removed | 0 |
| Any to To read | removed | removed | none |
| Added as Reading | today | empty | 0 |
| Added as Finished | empty | asked | none |
| Added as To read | empty | empty | none |

- R-034: A status change that removes a date, or progress above 0, shows a message with Undo. A change that removes neither shows no Undo. Undo restores the exact previous status, dates and progress. It is available until the person dismisses it, goes to another screen, or changes the library again. It has no time limit. AC-034: a test for each removing change in R-033, for a change that removes nothing, and for each way that Undo ends. Trace: R-034 -> AC-034 -> view model tests.
- R-035: The finish question offers today, yesterday, a date, only a year, and unknown. R-036 checks the answer before it is saved. Cancel keeps the old status. For a book that is added as Finished, the question appears on save, and Cancel returns to Add book and saves nothing. AC-035: view model tests for the five answers, for yesterday when the book started today, and for Cancel in both cases. Trace: R-035 -> AC-035 -> view model tests.
- R-036: A date that a person enters is a full date or a year. It is not in the future and not before 1900. When both dates are full, the finish is not before the start. With a year on either side, the finish year is not before the start year. An invalid date shows a message and is not saved. AC-036: tests for each rule. Trace: R-036 -> AC-036 -> unit tests.
- R-037: The person can edit or clear the start date of a Reading book, and both dates of a Finished book. A To read book has no dates and shows none. AC-037: view tests edit and clear each allowed date. Trace: R-037 -> AC-037 -> view tests.

### Stats

- R-040: Stats shows one calendar year. The choices are the current year, each year with a finished book and each year with a goal. It uses the phone's local date. AC-040: tests with a fixed clock on 31 December and 1 January, and a past year that has only a goal. Trace: R-040 -> AC-040 -> unit tests.
- R-041: The year shows the number of Finished books with a finish date in it, and a chart by month for full dates. Books with only a year are counted in the total and named in a line under the chart. AC-041: the months plus the year-only count equal the total in each test. Trace: R-041 -> AC-041 -> unit tests.
- R-042: The year shows the sum of the page counts of its finished books, and the longest book. For equal lengths, the first in title order shows. When no book has a page count, neither shows. When some have none, a line gives their number. AC-042: tests with all, some and no page counts, and a tie. Trace: R-042 -> AC-042 -> unit tests.
- R-043: The person can set, change and remove a goal from 1 to 999 books for the shown year. Without a goal, no progress bar shows. Past the goal, the bar is full and the text says how many more than the goal. AC-043: tests for none, below, equal and above. Trace: R-043 -> AC-043 -> unit tests.
- R-044: Stats gives the number of finished books without a date and opens a list to add dates. AC-044: a view test adds a year to one book and the counts change. Trace: R-044 -> AC-044 -> view tests.
- R-045: The chart has a text equivalent for a screen reader. AC-045: a view test reads the accessible name with each month and its count. Trace: R-045 -> AC-045 -> view tests.

### Storage, upgrade and backup

- R-050: Live storage version 4 adds page count, progress, start date, finish date and yearly goals. Versions 1, 2 and 3 open. The first successful save migrates them and keeps an exact copy, for version 3 at `library.json.v3.bak`. Cover cleanup keeps every cover that a rollback copy uses, for version 3 as for 1 and 2. When a rollback copy cannot be read, cleanup deletes no cover. AC-050: a test opens a stored file of each version, saves, and compares every old field and the copy byte for byte. Tests then delete a book with a cover, check that the version 3 copy still opens with that cover, and check the unreadable copy case. Trace: R-050 -> AC-050 -> storage tests.
- R-051: After migration, a Finished book has no finish date and a Reading book has progress 0 and no start date. Folium invents no value. AC-051: a migration test checks the new fields. Trace: R-051 -> AC-051 -> storage tests.
- R-052: Backup version 3 holds the new fields, the goals and the export time. Versions 1 and 2 still restore. AC-052: export and restore gives an equal library, and stored version 1 and 2 files restore. Trace: R-052 -> AC-052 -> backup tests.
- R-053: A library file or backup that breaks a stored rule below is rejected as a whole and the saved library stays unchanged. A date after the phone's current date is not an error in a file, so a wrong clock never locks the library. AC-053: a test for each rule, an unknown version, and a file with a date after today that opens and restores. Trace: R-053 -> AC-053 -> storage and backup tests.

  Stored rules for version 4 and backup version 3:

  - A page count is from 1 to 99,999, or absent.
  - Only a Reading book has progress. It is a page from 0 to the page count when there is a page count, else a percentage from 0 to 100. A Reading book always has progress.
  - A To read book has no dates. A Reading book has no finish date.
  - A date is a valid calendar date or a year, not before 1900. The finish is not before the start, compared as in R-036.
  - A goal is from 1 to 999, with one goal at most for a year, and the year is not before 1900.

- R-054: The restore question gives the counts of the library on the phone and, apart from them, the counts of the backup. For an empty library it says that no saved book is replaced. For a library that cannot be opened it says that the unreadable library on this phone is replaced, and gives no count for it. AC-054: view model tests with 0 books, 13 books and an unreadable library. Trace: R-054 -> AC-054 -> view model tests.
- R-055: The cover answer is an app setting. It is not in the library or the backup. AC-055: a backup test finds no such field. Trace: R-055 -> AC-055 -> backup tests.

### Settings and existing functions

- R-060: Settings is one screen with the goal, shelves, covers, backup and updates. AC-060: view tests reach each one. Trace: R-060 -> AC-060 -> view tests.
- R-061: Update checks, download, install, export, restore, shelves, edit, delete, cover removal and the damaged library recovery keep their 0.3.0 behavior unless a requirement here changes it. AC-061: the existing behavior tests pass. A test changes only where this specification changes what it asserts, and the pull request lists each one. Trace: R-061 -> AC-061 -> test suite.
- R-062: When Check now finds no update to offer, the settings screen says whether Folium is up to date, the newest version was skipped, or the check failed. The daily check shows no such message. AC-062: view tests show each message, and a failed check never says that Folium is up to date. Trace: R-062 -> AC-062 -> view and view model tests.

### Constraints

- C-001: No Android type in `src/Folium`. FluentTheme stays the control base and Lucide the icon set.
- C-002: Fonts are bundled static OFL files with licence, version and hash. Czech text renders in both. Text in a script that they lack, such as Cyrillic, falls back without missing glyphs.
- C-003: Requests stay at one per second at most, with `Retry-After` honoured. No telemetry and no account.
- C-004: Folium sends the query and the phone's two-letter language to Open Library. The README says so.
- C-005: The README cover text changes with R-027. Folium still does not decide image rights.
- C-006: All quality gates pass with no lower threshold.
- C-007: Colour is never the only sign of a state. Touch targets are at least 48 x 48 units, with 8 units between targets, except stacked spines, which are 48 units or higher with 3 units between them.

## 6. High-level architecture and codebase context

- `Books/`: `Book` gets the new optional values. The date, progress and status rules belong here, without UI types.
- `Storage/`: `FileBookStore` and `LibraryBackup` get one new version each. The atomic save and cover files do not change.
- `Search/`: `OpenLibrary` gets the new query and fields, and an order for waiting requests. Today one gate handles metadata and covers in arrival order.
- `ViewModels/`: search, stats and settings are separate from `LibraryViewModel`, which already holds most screens.
- `Views/`: `MainView.axaml` has 1,124 lines for all screens. Each new screen gets its own view.
- `docs/design/`: `tokens.json` stays the contract. Its schema gets the spine colours and a new version.

## 7. High-level implementation sequence

1. Critical path: Stack library, book screen with page progress, finish with a date, and the year count, on storage version 4 with migration.
2. Single search and Add book, with suggested editions, covers and the cover setting.
3. The rest of stats: months, pages, goal and missing dates.
4. The remaining screens in the new look: settings, shelves, restore, errors, updates.
5. Device check on the A14: upgrade from 0.3.0, TalkBack, 200% text, light, dark, offline.

No release goes out until all five are done, so that a person never sees a half-changed app.

## 8. Evidence-based definition of done

- AC-001 to AC-061 pass in CI or have a recorded device result.
- On the A14, an install over 0.3.0 with 16 or more books keeps every title, author, status, shelf and cover, and a backup exported from 0.3.0 restores.
- On the A14, UC-1 to UC-6 work, with captures in light, dark and at text scale 200%.
- TalkBack reads the library, the book screen, the update sheet and stats in a sensible order.
- README, CONTEXT, CHANGELOG and `docs/design/README.md` match the app.

## Terminology changes

New terms for `CONTEXT.md`: page count, reading progress, start date, finish
date, yearly goal, suggested edition. "Reading status" no longer lists
"progress" as a word to avoid, because progress is now a separate term. "Find
online" is replaced by one search that covers saved books and Open Library.

## Research evidence and references

Checked on 2026-12-22 with live requests to `https://openlibrary.org/search.json`:

- With `fields=...,editions,editions.*` and `lang=en`, each of four works for "the hobbit" returned one English edition with a cover.
- `q=hobit&lang=cs` returned the Czech edition "Hobit" (Argo, 2012) for the same work. `title=the+hobbit&lang=cs` returned an English edition.
- `q=le+guin+darkness` found the book from author and title words.
- `number_of_pages_median` was present on the works. `editions.number_of_pages` was not returned, so the edition's own count needs its `/books/` record.
- In the first 50 editions of The Hobbit, 25 had a page count and 31 had a cover. For OL66554W, 22 and 23.

Limits: a small sample on one day. The response shape is not a documented promise.

## Revision history

| Version | Status | Author/date | Changed IDs/reason | Snapshot | Independent review | Owner approval |
| --- | --- | --- | --- | --- | --- | --- |
| 0.1 | DRAFT | Claude, 2026-12-22 | First draft | none | none | none |
| 0.2 | REVIEWED - AWAITING OWNER APPROVAL | Claude, 2026-12-22 | R-003, R-004, R-012, R-020, R-021, R-024, R-027, R-033 to R-037, R-040, R-042, R-050, R-053, R-054 | none | Antigravity on 0.1 (3e3a721): REQUEST CHANGES. On 0.2 (50e3584): READY FOR OWNER APPROVAL. After it, only list layout and status text changed | none |
| 1.0 | APPROVED | Claude, 2026-12-22 | Approval metadata only | 806ae8c | Antigravity on 0.2 (50e3584): READY FOR OWNER APPROVAL | Daniel Kindl, 2026-12-22 |
| 1.1 | APPROVED | Claude, 2026-12-23 | R-020, AC-020: each word matches the title or the author | none | with the pull request | Daniel Kindl, 2026-12-23 |
| 1.2 | APPROVED | Claude, 2026-12-23 | R-062, AC-062: Check now says what it found | none | with the pull request | Daniel Kindl, 2026-12-23 |
| 1.3 | APPROVED | Claude, 2026-12-23 | R-001, R-003, R-004, R-010, R-014, R-015 and their criteria: equal tabs, one main thing on each screen, cards, full width spines | none | with the pull request | Daniel Kindl, 2026-12-23, from mockups |
