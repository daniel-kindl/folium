#!/usr/bin/env python3
"""Takes the app screens of the website on a connected phone, with a demo library.

Uses the verification build, so an installed Folium and its library stay unchanged.
Build it first, see docs/device-verification.md. Needs ImageMagick (magick).

    python3 website/tools/capture.py --serial SERIAL
"""
import argparse
import json
import subprocess
import sys
import time
import uuid
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SCREENS = ROOT / 'website/src/assets/screens'
sys.dont_write_bytecode = True
sys.path.insert(0, str(ROOT / 'tools/android'))
import screen_names as ui  # noqa: E402
import verify  # noqa: E402

COLORS = ('red', 'green', 'blue', 'plum', 'ochre', 'rust', 'slate')  # The order of Spine.cs.
SHELVES = {name: str(uuid.UUID(int=index)) for index, name in enumerate(('Favourites', 'Science fiction'), 1)}
YEAR = 2026
# Title, author, status, color, pages, finish date.
BOOKS = [
    ('Babel', 'R. F. Kuang', 'to-read', 'red', 545, None),
    ('Dracula', 'Bram Stoker', 'to-read', 'blue', 418, None),
    ('Emma', 'Jane Austen', 'finished', 'blue', 474, '02-14'),
    ('Frankenstein', 'Mary Shelley', 'finished', 'green', 273, '10-08'),
    ('Jane Eyre', 'Charlotte Brontë', 'finished', 'plum', 532, '07-19'),
    ('Kindred', 'Octavia E. Butler', 'finished', 'ochre', 287, '08-23'),
    ('Persuasion', 'Jane Austen', 'finished', 'slate', 249, '03-21'),
    ('Piranesi', 'Susanna Clarke', 'finished', 'blue', 272, '12-06'),
    ('Rebecca', 'Daphne du Maurier', 'finished', 'red', 410, '05-30'),
    ('The Dispossessed', 'Ursula K. Le Guin', 'finished', 'plum', 341, '07-04'),
    ('The Haunting of Hill House', 'Shirley Jackson', 'finished', 'red', 182, '10-31'),
    ('The Hobbit', 'J. R. R. Tolkien', 'finished', 'ochre', 310, '11-15'),
]


def book_id(color, taken):
    """An identifier that gives the color, by the rule of Spine.cs."""
    for number in range(1, 10_000):
        candidate = uuid.UUID(int=number)
        value = 0
        for unit in candidate.bytes_le:
            value = (value * 31 + unit) & 0xFFFFFFFF
        if candidate not in taken and COLORS[(value & 0x7FFFFFFF) % len(COLORS)] == color:
            taken.add(candidate)
            return str(candidate)
    raise RuntimeError(f'No identifier for {color}.')


def library():
    taken = set()
    books = [
        {'id': book_id('plum', taken), 'title': 'Dune', 'author': 'Frank Herbert', 'readingStatus': 'reading',
         'pageCount': 412, 'progress': 263, 'startedOn': f'{YEAR}-12-05', 'shelfIds': list(SHELVES.values())},
        {'id': book_id('green', taken), 'title': 'Middlemarch', 'author': 'George Eliot', 'readingStatus': 'reading',
         'pageCount': 880, 'progress': 212, 'startedOn': f'{YEAR}-11-02'},
    ]
    for title, author, status, color, pages, finished in BOOKS:
        book = {'id': book_id(color, taken), 'title': title, 'author': author, 'readingStatus': status, 'pageCount': pages}
        if finished:
            book['finishedOn'] = f'{YEAR}-{finished}'
        books.append(book)
    return json.dumps({'version': 4, 'shelves': [{'id': key, 'name': name} for name, key in SHELVES.items()],
                       'goals': [{'year': YEAR, 'books': 12}], 'books': books})


def save(phone, name):
    """Saves the screen without the system bars."""
    time.sleep(1.5)
    top = int(verify.re.search(r'statusBars.*?frame=\[0,0\]\[\d+,(\d+)\]', phone.shell('dumpsys', 'window')).group(1))
    bottom = int(verify.re.search(r'navigationBars.*?frame=\[0,(\d+)\]', phone.shell('dumpsys', 'window')).group(1))
    png = phone.adb('exec-out', 'screencap -p', binary=True)
    target = SCREENS / f'{name}.webp'
    subprocess.run(['magick', 'png:-', '-crop', f'x{bottom - top}+0+{top}', '+repage',
                    '-define', 'webp:lossless=true', str(target)], input=png, check=True)
    print(target.relative_to(ROOT))
    return target


def crop_stats(screen):
    """Cuts the cards out of the stats screen of a phone that is 1080 pixels wide."""
    for name, area in ('goal', '990x548+45+190'), ('chart', '990x465+45+885'), ('totals', '990x283+45+1372'):
        subprocess.run(['magick', str(screen), '-crop', area, '+repage', '-define', 'webp:lossless=true',
                        str(SCREENS / f'{name}.webp')], check=True)
    screen.unlink()


def capture(phone):
    phone.reset()
    phone.write(verify.LIBRARY, library())
    phone.start()
    phone.wait('Dune, Frank Herbert, Reading*')
    save(phone, 'library')
    phone.tap('Dune, Frank Herbert, Reading*')
    phone.wait(ui.UPDATE_PAGE)
    save(phone, 'book')
    phone.start()
    phone.tap(ui.STATS)
    phone.wait(ui.MONTHS + '*')
    crop_stats(save(phone, 'stats'))
    phone.start()
    phone.tap(ui.FIND_OR_ADD)
    phone.type(ui.FIND_FIELD, 'dune')
    phone.wait(ui.SAVED_MATCHES)
    phone.back()  # Closes the keyboard.
    save(phone, 'find')


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('--serial', required=True, help='The serial from "adb devices".')
    phone = verify.Phone(parser.parse_args().serial, ROOT / 'TestResults/website')
    verify.require_verification_apk(verify.APK)
    phone.require_ready()
    if phone.shell('date', '+%Y') != str(YEAR):
        sys.exit(f'Set YEAR to the year of the phone, not {YEAR}.')
    restore = phone.remember_look()
    try:
        phone.look('dark', 1.0)
        phone.adb('install', '-r', str(verify.APK))
        capture(phone)
    finally:
        restore()
        phone.adb('uninstall', verify.PACKAGE, check=False)


if __name__ == '__main__':
    main()
