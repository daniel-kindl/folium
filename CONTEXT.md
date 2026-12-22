# Folium

Folium is a personal library of books that stays on one device.

## Language

**Personal library**:
The books a person saves on one device, with reading status and shelves.
_Avoid_: Catalog, collection

**Book**:
A saved book with its own local identifier. Two books can share a title and an author. Each book remains distinct.
_Avoid_: Entry, record, item, document

**Title**:
The name of a book. A book requires a title.
_Avoid_: Name

**Author**:
The writer named on a book. A book requires one author.
_Avoid_: Writer, creator

**Reading status**:
The place of a saved book in the person's reading. The values are to read, reading, and finished.
_Avoid_: State

**Page count**:
The number of pages in a saved book, from 1 to 99,999. It can be unknown.

**Reading progress**:
How far the person is in a book with the status Reading. It is a page, or a
percentage when the book has no page count. Other books have no progress.
_Avoid_: Reading status

**Start date**, **finish date**:
When the person started or finished a book. Each is a full date or only a year,
and each can be unknown.

**Yearly goal**:
The number of books, from 1 to 999, that the person wants to finish in one
calendar year.

**Shelf**:
A group of books that the reader names. A book can be on zero, one, or many shelves. A shelf can have no books. A shelf does not replace reading status.

**Shelf name**:
The name of a shelf. It has 1 to 40 characters after trimming and is unique after case and accent folding.

**Find or add**:
The one search for saved books and Open Library. Saved books match while the person types.
Open Library gets the text only when the person submits it.

**Provider work**:
An Open Library grouping of editions. A search result is not a saved book.

**Suggested edition**:
The edition of a provider work that Open Library suggests for the phone's language.
A work can have none.

**Edition**:
A specific publication of a provider work. ISBN, publisher, publication date and
cover belong to that edition.

**New book**:
A book on the Add book screen, from an edition or by hand. It is not in the personal library
until the person adds it.

**Source identifiers**:
The original Open Library work path, edition path, and cover identifier retained
with a book from an edition. Local metadata edits do not change these identifiers.

**Saved cover**:
A private image copy on the device. Folium saves one with a new book only when the person
chose to keep covers. A book does not require a saved cover.

**Cover answer**:
Whether Folium keeps the covers of new books on the device. Folium asks one time, and the
person can change it in Settings. It is an app setting, not a part of the personal library or its backup.

**Personal library backup**:
A file of the saved books, shelves, and goals from one device, with reading
status, page count, progress, dates, metadata, source identifiers, saved covers,
and shelf memberships.
Versions 1 to 3 use the kind `personal-library-backup`. Version 1 has no shelves.
Versions 1 and 2 have no goals, page counts, progress, or dates.
The file is separate from the private library file.
Folium reads versions 1 to 3 up to 32 MiB and does not upload the file.
Restore replaces the saved books, shelves, and goals after confirmation.
_Avoid_: Library file, sync, cloud backup
