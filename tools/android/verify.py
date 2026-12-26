#!/usr/bin/env python3
"""Drive the real Folium app on a phone through Android accessibility.

The check uses its own application ID and its own library, so it never touches an installed Folium.
Each flow starts with empty app data and runs alone. See docs/device-verification.md.
"""
import argparse
import base64
import hashlib
import json
import re
import shlex
import shutil
import signal
import subprocess
import sys
import time
import xml.etree.ElementTree as ET
from datetime import date
from os import environ
from pathlib import Path
from zipfile import ZipFile

sys.dont_write_bytecode = True
import screen_names as ui  # noqa: E402

PACKAGE = 'dev.danielkindl.folium.verify'
HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
APK = ROOT / f'src/Folium.Android/bin/Verification/net11.0-android/{PACKAGE}-Signed.apk'
LIBRARY = 'files/verification-library.json'
DUNE = 'Dune, Frank Herbert, Reading, 25%*'
ROLES = {'button': 'Button', 'field': 'EditText', 'switch': 'Switch'}
COVER = HERE.joinpath('fixtures/cover.png').read_bytes()
MONTHS = ('January', 'February', 'March', 'April', 'May', 'June',
          'July', 'August', 'September', 'October', 'November', 'December')
SCANNER = 'com.google.android.gms'
PICKERS = ('com.google.android.documentsui', 'com.android.documentsui')
NOT_RUN = 3
FLOW_LIMIT = 900


class CheckFailed(AssertionError):
    """The app did not do what the check expects."""


class PhoneNotReady(RuntimeError):
    """The phone cannot run the check. This says nothing about the app."""


def day(value):
    return f'{value.day} {MONTHS[value.month - 1]} {value.year}'


def expect(actual, expected, what):
    if actual != expected:
        raise CheckFailed(f'{what}: expected {expected!r}, got {actual!r}.')


def bounds(node):
    return tuple(map(int, re.findall(r'\d+', node.get('bounds'))))


class Phone:
    def __init__(self, serial, output):
        self.serial = serial
        self.root = output
        self.output = output
        self.passed = []
        self.unnamed = set()
        self.pid = None
        self.started = None

    # Android

    def adb(self, *args, text=None, binary=False, check=True):
        result = subprocess.run(['adb', '-s', self.serial, *args], capture_output=True, timeout=60,
                                input=text.encode() if isinstance(text, str) else text)
        if check and result.returncode != 0:
            raise RuntimeError(f'adb {" ".join(args)}: {(result.stderr or result.stdout).decode().strip()}')
        return result.stdout if binary else result.stdout.decode().strip()

    def shell(self, *args, **options):
        return self.adb('shell', shlex.join(args), **options)

    def app_shell(self, script, **options):
        return self.shell('run-as', PACKAGE, 'sh', '-c', script, **options)

    def require_ready(self):
        if 'mWakefulness=Awake' not in self.shell('dumpsys', 'power'):
            raise PhoneNotReady('The screen is off. Wake and unlock the phone.')
        if re.search(r'^\s*(mIsShowing|showing)=true', self.shell('dumpsys', 'window', 'policy'), re.MULTILINE):
            raise PhoneNotReady('The phone is locked. Unlock it.')
        self.dump()

    def dump(self):
        """The accessibility tree, or None while the screen moves."""
        text = self.adb('exec-out', 'uiautomator dump /dev/tty 2>&1', check=False)
        end = text.rfind('</hierarchy>')
        if end >= 0:
            try:
                return ET.fromstring(text[text.index('<?xml'):end + len('</hierarchy>')])
            except (ET.ParseError, ValueError):
                return None
        if 'Killed' in text and 'already registered' in self.shell('logcat', '-d', '-t', '300', 'AndroidRuntime:E', '*:S'):
            holders = re.findall(r'ActiveInstrumentation\{\S+ \{([^/}]+)', self.shell('dumpsys', 'activity', 'processes'))
            raise PhoneNotReady('Another UI automation client holds the phone: '
                                f'{", ".join(sorted(set(holders))) or "unknown"}. Close its session and run again.')
        return None

    # Screen

    def nodes(self, tree, packages=(PACKAGE,)):
        return [] if tree is None else [node for node in tree.iter('node') if node.get('package') in packages]

    def match(self, tree, name, kind=None, packages=(PACKAGE,)):
        """The nodes with an accessible name. A sheet comes after the screen that it covers, so the last one is on top."""
        def named(node):
            texts = (node.get('text'), node.get('content-desc'))
            return any(text.startswith(name[:-1]) for text in texts) if name.endswith('*') else name in texts

        def of_kind(node):
            role = node.get('class').split('.')[-1]
            return kind is None or role == ROLES[kind]

        nodes = self.nodes(tree, packages)
        found = [node for node in nodes if of_kind(node) and named(node)]
        if not found and kind == 'field':
            # Android gives some fields only their value. The label is then the last text before the field.
            labels = [index for index, node in enumerate(nodes) if named(node)]
            after = nodes[labels[-1] + 1:] if labels else []
            found = [node for node in after if of_kind(node)][:1]
            if found:
                self.unnamed.add(name)
        return found

    def visible(self, tree, node):
        """The part of a node inside its scroll areas. Android also reports what is behind the bottom bar."""
        parents = {child: parent for parent in tree.iter() for child in parent}
        left, top, right, bottom = bounds(node)
        while (node := parents.get(node)) is not None and node.tag == 'node':
            if node.get('class').endswith('ScrollView'):
                x1, y1, x2, y2 = bounds(node)
                left, top, right, bottom = max(left, x1), max(top, y1), min(right, x2), min(bottom, y2)
        return left, top, right, bottom

    def wait(self, name, kind=None, timeout=20, packages=(PACKAGE,)):
        """Waits for a control and returns its node."""
        end = time.monotonic() + timeout
        while True:
            tree = self.dump()
            found = self.match(tree, name, kind, packages)
            if found:
                return found[-1]
            self.require_alive()
            if time.monotonic() > end:
                raise CheckFailed(f'The screen does not show {name!r} ({kind or "any control"}) after {timeout} s.')

    def wait_without(self, name, beside, timeout=20):
        """Waits for a screen that shows one control. The same screen must not show the other one."""
        end = time.monotonic() + timeout
        while not self.match(tree := self.dump(), beside):
            self.require_alive()
            if time.monotonic() > end:
                raise CheckFailed(f'The screen does not show {beside!r} after {timeout} s.')
        expect(len(self.match(tree, name)), 0, f'Controls with the name {name!r}')

    def reach(self, name, kind=None, patience=6):
        """Waits until the middle of a control is on the screen. Then scrolls down and up to find it."""
        end = time.monotonic() + patience
        moves, before = [1] * 8 + [-1] * 12, None
        while moves:
            tree = self.dump()
            found = self.match(tree, name, kind)
            for node in reversed(found):
                left, top, right, bottom = self.visible(tree, node)
                if right - left > 40 and bottom - top > 40:
                    return node, ((left + right) // 2, (top + bottom) // 2)
            self.require_alive()
            if found or time.monotonic() > end:
                now = [(node.get('text'), node.get('bounds')) for node in self.nodes(tree)]
                if now == before:  # The end of the scroll area. Turn around, or stop.
                    moves = [move for move in moves if move != direction]
                if moves:
                    before, direction = now, moves.pop(0)
                    self.scroll(tree, direction)
        raise CheckFailed(f'The screen does not show {name!r} ({kind or "any control"}), also not after scrolling.')

    def scroll(self, tree, direction):
        areas = [area for area in map(bounds, (node for node in self.nodes(tree) if node.get('class').endswith('ScrollView')))
                 if area[3] - area[1] > 400 and area[2] - area[0] > 400]
        if areas:
            left, top, right, bottom = areas[-1]
            step = bottom - top
            # Up goes in smaller steps, so that it stops at places that down passed.
            start, stop = (bottom - step // 5, top + step // 5) if direction > 0 else (top + step * 2 // 5, top + step * 7 // 10)
            self.shell('input', 'swipe', str((left + right) // 2), str(start), str((left + right) // 2), str(stop), '700')

    def tap(self, name, kind='button'):
        node, (x, y) = self.reach(name, kind)
        if node.get('enabled') != 'true':
            raise CheckFailed(f'{name!r} is disabled.')
        self.shell('input', 'tap', str(x), str(y))

    def type(self, name, text, enter=False):
        self.tap(name, 'field')
        self.shell('input', 'keycombination', '113', '29')
        self.shell('input', 'keyevent', '67')
        if text:
            self.shell('input', 'text', text.replace(' ', '%s'))
        if enter:
            self.shell('input', 'keyevent', '66')

    def back(self):
        self.shell('input', 'keyevent', '4')

    # Barcode scanner

    def open_scanner(self):
        """Opens the Google scanner. A phone without it downloads it on the first scan."""
        end = time.monotonic() + 120
        while time.monotonic() < end:
            self.tap(ui.SCAN)
            if self.scanner_opened():
                return
            time.sleep(5)
        raise PhoneNotReady('Google Play services did not download the scanner in 2 minutes.')

    def scanner_opened(self):
        """False when Folium says that the scanner is downloading."""
        end = time.monotonic() + 15
        while time.monotonic() < end:
            if re.search(rf'mCurrentFocus=.*{re.escape(SCANNER)}/', self.shell('dumpsys', 'window')):
                return True
            if self.match(self.dump(), ui.SCAN_DOWNLOADING):
                return False
            self.require_alive()
        raise CheckFailed('The Google scanner did not open after 15 s.')

    # Document picker

    def picker(self, find, what):
        """Waits for a control of the Android document picker."""
        end = time.monotonic() + 20
        while time.monotonic() < end:
            found = [node for node in self.nodes(self.dump(), PICKERS) if find(node)]
            if found:
                left, top, right, bottom = bounds(found[0])
                self.shell('input', 'tap', str((left + right) // 2), str((top + bottom) // 2))
                return
        raise CheckFailed(f'The document picker does not show {what}.')

    def save_document(self, name):
        self.picker(lambda node: node.get('resource-id') == 'android:id/title' and node.get('class').endswith('EditText'), 'the file name')
        self.shell('input', 'keycombination', '113', '29')
        self.shell('input', 'keyevent', '67')
        self.shell('input', 'text', name)
        self.picker(lambda node: node.get('resource-id') == 'android:id/button1', 'the save button')

    def open_document(self, name):
        self.picker(lambda node: node.get('text') == name, name)

    def remove_documents(self, name):
        for path in self.documents(name):
            self.shell('rm', path)

    def documents(self, name):
        return self.shell('find', '/sdcard/', '-name', name, '-not', '-path', '*/Android/*', check=False).splitlines()

    def remember_look(self):
        """Returns a function that restores the theme and the text size of the phone."""
        night = self.shell('cmd', 'uimode', 'night').split()[-1]
        scale = self.shell('settings', 'get', 'system', 'font_scale')

        def restore():
            try:
                self.shell('cmd', 'uimode', 'night', night)
            finally:
                if scale == 'null':
                    self.shell('settings', 'delete', 'system', 'font_scale')
                else:
                    self.shell('settings', 'put', 'system', 'font_scale', scale)

        return restore

    def look(self, theme, text_scale):
        """Sets the theme and the text size of the phone."""
        if theme:
            self.shell('cmd', 'uimode', 'night', 'yes' if theme == 'dark' else 'no')
        if text_scale:
            self.shell('settings', 'put', 'system', 'font_scale', str(text_scale))

    # App data

    def reset(self):
        self.pid = None
        self.shell('pm', 'clear', PACKAGE)

    def write(self, path, data):
        self.app_shell(f'mkdir -p {shlex.quote(str(Path(path).parent))} && cat > {shlex.quote(path)}', text=data)

    def provider(self, mode):
        """The answer of the fixture provider: '' for a normal answer, 'offline' for no connection."""
        self.write('files/verification-mode', mode)

    def read(self, path):
        return self.adb('exec-out', f'run-as {PACKAGE} cat {shlex.quote(path)}', binary=True)

    def library(self):
        return json.loads(self.read(LIBRARY))

    def book(self, title):
        found = [book for book in self.library()['books'] if book['title'] == title]
        expect(len(found), 1, f'Saved books with the title {title!r}')
        return found[0]

    def expect_book(self, title, timeout=5, **values):
        """Waits until the saved book has the values. A value of None means that the field is not saved."""
        end = time.monotonic() + timeout
        while True:
            book = self.book(title)
            actual = {key: book.get(key) for key in values}
            if actual == values:
                return book
            if time.monotonic() > end:
                expect(actual, values, f'The saved book {title!r}')
            time.sleep(.3)

    def titles(self):
        return [book['title'] for book in self.library()['books']]

    def saved_cover(self, book):
        reference = book.get('coverFile')
        if reference is None:
            return None
        data = self.read(f'{LIBRARY}.covers/{reference}')
        expect(hashlib.sha256(data).hexdigest(), reference, 'The hash of the saved cover file')
        return data

    def has(self, name):
        return name in self.app_shell('ls files').split()

    def wait_saved(self, title):
        """Waits until the library file exists. Folium writes it when the person saves the first book."""
        self.wait(f'{title} is saved in your library.')
        expect(self.has(Path(LIBRARY).name), True, 'A saved library')

    def wait_switch(self, name, on):
        end = time.monotonic() + 10
        while (state := self.wait(name, 'switch').get('checked')) != str(on).lower():
            if time.monotonic() > end:
                expect(state, str(on).lower(), f'The switch {name!r}')

    def today(self):
        return date.fromisoformat(self.shell('date', '+%F'))

    # App

    def start(self, ready=ui.LIBRARY):
        """Starts the app again in a new process. It is ready when the bottom bar shows."""
        self.require_no_crash()
        self.pid = None
        self.shell('am', 'force-stop', PACKAGE)
        self.launch()
        self.wait(ready, timeout=40)
        self.pid = self.shell('pidof', PACKAGE, check=False)

    def launch(self):
        self.shell('monkey', '-p', PACKAGE, '-c', 'android.intent.category.LAUNCHER', '1')

    def require_alive(self):
        if self.pid and self.shell('pidof', PACKAGE, check=False) != self.pid:
            raise CheckFailed('The Folium process stopped.')

    def app_log(self):
        uid = re.search(r'uid:(\d+)', self.shell('pm', 'list', 'packages', '-U', PACKAGE))
        since = ['-T', self.started] if self.started else []
        return self.shell('logcat', '-d', *since, f'--uid={uid.group(1)}', check=False) if uid else ''

    def require_no_crash(self):
        if self.started and (crash := re.search(r'.*(FATAL EXCEPTION|Fatal signal|FATAL UNHANDLED).*', self.app_log())):
            raise CheckFailed(f'The app log has a crash: {crash.group(0).strip()}')

    # Evidence

    def capture(self, name):
        focus = self.shell('dumpsys', 'window')
        if not re.search(r'mCurrentFocus=.*' + re.escape(PACKAGE), focus):
            return  # Never keep a picture of another app.
        self.output.joinpath(name + '.png').write_bytes(self.adb('exec-out', 'screencap -p', binary=True))

    def done(self, step):
        self.passed.append(step)
        self.capture(f'{len(self.passed):02}-' + re.sub(r'\W+', '-', step.lower())[:50])
        print('PASS:', step, flush=True)

    def report_failure(self, flow, error, command):
        try:
            tree = self.dump()
            texts = dict.fromkeys(node.get('text') for node in self.nodes(tree) if node.get('text'))
            self.capture('failure')
            if texts:
                self.output.joinpath('failure.xml').write_text(ET.tostring(tree, encoding='unicode'))
            self.output.joinpath('app.log').write_text(self.app_log())
        except (RuntimeError, subprocess.TimeoutExpired) as problem:
            texts = [f'unknown: {problem}']
        print(f'FAIL: {flow}, after step {self.passed[-1] if self.passed else "none"!r}\n  {error}\n'
              f'  On the screen: {" | ".join(texts) or "Folium is not on the screen"}\n'
              f'  Screenshot, tree and app log: {self.output}\n  Reproduce: {command}', file=sys.stderr)


# Flows

def add(phone):
    """Find a book, add it with its cover, start it, update the page."""
    phone.start()
    phone.wait(ui.EMPTY)
    phone.done('Open an empty library')

    phone.tap(ui.FIND_OR_ADD)
    phone.type(ui.FIND_FIELD, 'dune', enter=True)
    phone.tap('Dune, Frank Herbert*')
    phone.wait(ui.EDITION)
    expect(phone.has(Path(LIBRARY).name), False, 'A saved library before the save')
    phone.tap(ui.ADD)
    phone.tap(ui.KEEP_COVERS)
    phone.wait_saved('Dune')
    book = phone.expect_book('Dune', author='Frank Herbert', readingStatus='to-read', pageCount=412, startedOn=None)
    expect(phone.saved_cover(book), COVER, 'The saved cover')
    phone.done('Find a book and add it with its cover')

    phone.start()
    phone.tap('Dune, Frank Herbert, To read')
    phone.wait(ui.SAVED_COVER)
    today = phone.today()
    phone.tap(ui.START_READING)
    phone.wait('page 0 of 412')
    phone.expect_book('Dune', readingStatus='reading', startedOn=today.isoformat(), progress=0)
    phone.done('Start the book')

    phone.tap(ui.UPDATE_PAGE)
    phone.type(ui.PAGE_FIELD, '103')
    phone.tap(ui.SAVE_PAGE)
    phone.wait('page 103 of 412')
    phone.wait('25%')
    phone.expect_book('Dune', progress=103)
    phone.done('Update the page')


def no_cover(phone):
    """Go back from the form, change the publisher, add a book without its cover, edit it offline."""
    phone.start()
    phone.tap(ui.FIND_OR_ADD)
    phone.type(ui.FIND_FIELD, 'dune', enter=True)
    phone.tap('Dune, Frank Herbert*')
    phone.wait(ui.EDITION)
    phone.back()
    phone.wait(ui.ONLINE_RESULTS)
    expect(phone.has(Path(LIBRARY).name), False, 'A saved library after Back')
    phone.done('Go back from the form to the results')
    phone.tap('Dune, Frank Herbert*')
    phone.tap(ui.EDIT_DETAILS)
    phone.type(ui.PUBLISHER, 'Device publisher')
    phone.tap(ui.ADD)
    phone.tap(ui.KEEP_NO_COVERS)
    phone.wait_saved('Dune')
    book = phone.expect_book('Dune', coverFile=None)
    expect(book['metadata']['publisher'], 'Device publisher', 'The saved publisher')
    phone.done('Change the publisher and add the book without its cover')

    phone.provider('offline')
    phone.start()
    phone.tap('Dune, Frank Herbert, To read')
    phone.wait_without(ui.SAVED_COVER, beside=ui.START_READING)
    phone.tap(ui.EDIT_BOOK)
    phone.type(ui.AUTHOR, 'Offline author')
    phone.tap(ui.SAVE_BOOK)
    phone.wait(ui.START_READING)
    phone.expect_book('Dune', author='Offline author', readingStatus='to-read', pageCount=412, coverFile=None)
    phone.done('Edit the book offline')


def finish(phone):
    """Finish a book with a date, see it in the stats, set a goal."""
    today = phone.today()
    sample_library(phone, started=today.isoformat(), goals=())
    phone.start()
    phone.tap(DUNE)
    phone.tap(ui.FINISH)
    phone.tap(ui.YESTERDAY)
    phone.tap(ui.FINISH_BOOK)
    phone.wait(ui.BEFORE_START)
    phone.tap(ui.TODAY)
    phone.tap(ui.FINISH_BOOK)
    phone.wait(f'Finished {day(today)}')
    phone.expect_book('Dune', readingStatus='finished', startedOn=today.isoformat(), finishedOn=today.isoformat(), progress=None)
    phone.done('Finish the book with a date')

    phone.start()
    phone.tap(ui.STATS)
    phone.wait('books finished')
    finished = [int(month == today.month) + int(month == 1) for month in range(1, 13)]
    phone.wait(ui.MONTHS + ', '.join(f'{name} {count}' for name, count in zip(MONTHS, finished)))
    phone.wait('684')
    phone.tap(ui.SET_GOAL)
    phone.type(ui.GOAL_FIELD, '12')
    phone.tap(ui.SAVE_GOAL)
    phone.wait('10 more to reach your goal of 12')
    expect(phone.library()['goals'], [{'year': today.year, 'books': 12}], 'The saved goals')
    phone.done('See the stats and set a goal')


def offline(phone):
    """Use the saved library without a connection, search again with one, edit a book offline."""
    sample_library(phone)
    phone.provider('offline')
    phone.start()
    phone.wait(DUNE)
    phone.tap(ui.FIND_OR_ADD)
    phone.type(ui.FIND_FIELD, 'herbert dune', enter=True)
    phone.wait(ui.OFFLINE)
    phone.wait(ui.SAVED_MATCHES)
    phone.wait(DUNE)
    phone.done('Restart offline, find the saved book, see the offline message')
    phone.provider('')
    phone.tap(ui.TRY_AGAIN)
    phone.reach('Dune, Frank Herbert, 1965*')
    phone.done('Try the search again online')

    phone.provider('offline')
    phone.start()
    phone.tap(DUNE)
    phone.reach('English, Ace, 1990*')
    phone.tap(ui.EDIT_BOOK)
    phone.type(ui.AUTHOR, 'Offline author')
    phone.tap(ui.SAVE_BOOK)
    phone.reach('English, Ace, 1990*')
    book = phone.expect_book('Dune', author='Offline author', readingStatus='reading', progress=103, pageCount=412)
    expect(book['metadata']['publisher'], 'Ace', 'The publisher after the edit')
    expect(phone.saved_cover(book), COVER, 'The cover after the edit')
    phone.done('Edit a book offline and keep its cover, progress and details')


def settings(phone):
    """Change a setting and keep it after a restart."""
    sample_library(phone)
    phone.start()
    phone.tap(ui.SETTINGS)
    phone.reach(f'Goal, 12 books in {phone.today().year}')
    phone.wait_switch(ui.KEEP_COVERS_SETTING, on=False)
    phone.tap(ui.KEEP_COVERS_SETTING, 'switch')
    phone.wait_switch(ui.KEEP_COVERS_SETTING, on=True)
    phone.start()
    phone.tap(ui.SETTINGS)
    phone.wait_switch(ui.KEEP_COVERS_SETTING, on=True)
    phone.done('Change the cover setting and keep it after a restart')


def backup(phone):
    """Export a backup, change a book, restore the backup through the Android document picker."""
    sample_library(phone)
    before = phone.library()
    name = f'folium-verify-{int(time.time())}.json'
    try:
        phone.start()
        phone.tap(ui.SETTINGS)
        phone.tap(ui.EXPORT)
        phone.save_document(name)
        phone.wait(ui.EXPORT)
        expect(len(phone.documents(name)), 1, f'Backup files with the name {name}')
        phone.done('Export a backup')

        phone.start()
        phone.tap('Middlemarch, George Eliot, To read')
        phone.tap(ui.START_READING)
        phone.expect_book('Middlemarch', readingStatus='reading')
        phone.start()
        phone.tap(ui.SETTINGS)
        phone.tap(ui.RESTORE)
        phone.open_document(name)
        phone.reach('Dune')
        phone.tap(ui.REPLACE)
        phone.wait('Middlemarch, George Eliot, To read', timeout=30)
        expect_same_library(phone.library(), before)
        expect(phone.saved_cover(phone.book('Dune')), COVER, 'The cover after the restore')
        phone.done('Change a book and restore the library from the backup')
    finally:
        phone.remove_documents(name)


def expect_same_library(actual, before):
    """Compares the books, shelves and goals. An empty field and a missing field are the same."""
    def filled(value):
        if isinstance(value, dict):
            return {key: kept for key, item in value.items() if (kept := filled(item)) not in (None, '', [], {})}
        return [filled(item) for item in value] if isinstance(value, list) else value

    actual, before = filled(actual), filled(before)
    expect([book['title'] for book in actual['books']], [book['title'] for book in before['books']], 'The restored titles')
    for new, old in zip(actual['books'], before['books']):
        for field in old.keys() | new.keys():
            expect(new.get(field), old.get(field), f'{field} of {old["title"]!r} after the restore')
    for part in ('shelves', 'goals'):
        expect(actual.get(part), before.get(part), f'The {part} after the restore')


def by_hand(phone):
    """Add a book by hand, edit it, discard a draft."""
    phone.start()
    phone.tap(ui.ADD_BY_HAND)
    phone.tap(ui.ADD)
    phone.wait(ui.NO_TITLE_OR_AUTHOR)
    phone.type(ui.TITLE, 'Device test')
    phone.type(ui.AUTHOR, 'Fixture author')
    phone.tap(ui.ADD)
    phone.wait_saved('Device test')
    phone.expect_book('Device test', author='Fixture author', readingStatus='to-read')
    phone.done('Add a book by hand')

    phone.start()
    phone.tap('Device test, Fixture author, To read')
    phone.tap(ui.EDIT_BOOK)
    phone.type(ui.TITLE, 'Edited device test')
    phone.tap(ui.SAVE_BOOK)
    phone.wait(ui.START_READING)
    phone.expect_book('Edited device test', author='Fixture author')
    phone.done('Edit the book')

    phone.start()
    phone.tap(ui.FIND_OR_ADD)
    phone.tap(ui.ADD_BY_HAND)
    phone.type(ui.TITLE, 'Discarded draft')
    phone.tap(ui.BACK)
    phone.tap(ui.BACK)
    phone.wait('Edited device test, Fixture author, To read')
    expect(phone.titles(), ['Edited device test'], 'The books after a discarded draft')
    phone.done('Discard a draft')


def delete(phone):
    """Delete a book, after Keep book and Back kept it."""
    sample_library(phone)
    phone.start()
    phone.tap(DUNE)
    ask_to_delete(phone)
    phone.tap(ui.KEEP_BOOK)
    ask_to_delete(phone)
    phone.back()
    phone.wait(ui.UPDATE_PAGE)
    expect(phone.titles(), ['Dune', 'Piranesi', 'Middlemarch'], 'The books after Keep book and Back')
    phone.done('Keep the book')
    ask_to_delete(phone)
    phone.tap(ui.DELETE_BOOK)
    phone.wait('Middlemarch*')
    expect(phone.titles(), ['Piranesi', 'Middlemarch'], 'The books after the deletion')
    expect(phone.app_shell(f'ls {LIBRARY}.covers').split(), [], 'The cover files after the deletion')
    phone.done('Delete the book')


def ask_to_delete(phone):
    phone.tap(ui.MORE_OPTIONS)
    phone.tap(ui.DELETE_BOOK)
    phone.wait(ui.DELETE_QUESTION)


def editions(phone):
    """Show more results and editions, refuse an edition without an author."""
    phone.start()
    phone.tap(ui.FIND_OR_ADD)
    phone.type(ui.FIND_FIELD, 'fixture', enter=True)
    phone.tap(ui.SHOW_MORE)
    phone.reach('Last fixture work')
    phone.done('Show more results')

    phone.start()
    phone.tap(ui.FIND_OR_ADD)
    phone.type(ui.FIND_FIELD, 'fixture', enter=True)
    phone.tap('Fixture work 2')
    phone.tap(ui.SHOW_MORE)
    phone.reach('Last fixture edition*')
    phone.tap('Missing fields*')
    phone.tap(ui.ADD)
    phone.wait(ui.NO_AUTHOR)
    expect(phone.has(Path(LIBRARY).name), False, 'A saved library after a save without an author')
    phone.done('Show more editions and refuse one without an author')


def damaged_cover(phone):
    """Choose another edition whose cover is not a picture."""
    phone.start()
    phone.tap(ui.FIND_OR_ADD)
    phone.type(ui.FIND_FIELD, 'dune', enter=True)
    phone.tap('Dune, Frank Herbert*')
    phone.tap(ui.EDITION)
    phone.tap('Invalid cover*')
    phone.tap(ui.ADD)
    phone.tap(ui.KEEP_COVERS)
    phone.wait(ui.STATS, 'button')
    phone.start()
    phone.tap('Invalid cover, Frank Herbert, To read')
    phone.wait(ui.NO_COVER)
    phone.done('Show a message in place of a damaged cover')


def lifecycle(phone):
    """Resume from the Home screen, then rotate the phone."""
    sample_library(phone)
    phone.start()
    phone.tap(DUNE)
    phone.wait(ui.UPDATE_PAGE)
    phone.shell('input', 'keyevent', '3')
    phone.launch()
    phone.wait(ui.UPDATE_PAGE)
    phone.done('Resume on the same screen')
    rotation = phone.shell('wm', 'user-rotation').split()
    try:
        for turn, name in ('1', 'landscape'), ('0', 'portrait'):
            phone.shell('wm', 'user-rotation', 'lock', turn)
            time.sleep(1)
            phone.reach(ui.UPDATE_PAGE)
            phone.reach(ui.STATUS)
            phone.done(f'Show the book in {name}')
    finally:
        phone.shell('wm', 'user-rotation', *rotation)


def storage(phone):
    """Open a version 1 library, keep its rollback copy, and recover from a missing cover file."""
    metadata = {'workKey': '/works/OL1W', 'editionKey': '/books/OL1M', 'publisher': 'Fixture publisher',
                'publicationDate': '2001', 'isbn': '123', 'edition': 'First', 'language': 'eng',
                'description': 'Storage fixture description', 'coverId': 1, 'cover': base64.b64encode(COVER).decode()}
    book = {'id': '528922e1-3829-46bd-bbc3-dda7cae8d77c', 'title': 'Storage fixture', 'author': 'Fixture author',
            'readingStatus': 'to-read', 'metadata': metadata}
    legacy = json.dumps({'version': 1, 'books': [book]})
    phone.write(LIBRARY, legacy)
    phone.provider('offline')
    phone.start()
    phone.tap('Storage fixture, Fixture author, To read')
    phone.wait(ui.SAVED_COVER)
    phone.reach('Storage fixture description')
    phone.tap(ui.START_READING)
    saved = phone.expect_book('Storage fixture', readingStatus='reading', id=book['id'])
    expect(saved['metadata'].get('cover') or '', '', 'The cover bytes in the library file')
    expect(phone.saved_cover(saved), COVER, 'The saved cover')
    expect(phone.library()['version'], 4, 'The version of the upgraded library')
    expect_details(saved, metadata)
    expect(phone.read(LIBRARY + '.v1.bak').decode(), legacy, 'The rollback copy')
    phone.done('Upgrade a version 1 library and keep the old file')

    phone.start()
    phone.tap('Storage fixture, Fixture author, Reading*')
    phone.wait(ui.SAVED_COVER)
    phone.reach('English, Fixture publisher, 2001*')
    phone.expect_book('Storage fixture', readingStatus='reading', id=book['id'])
    phone.tap(ui.FINISH)
    phone.tap(ui.TODAY)
    phone.tap(ui.FINISH_BOOK)
    phone.expect_book('Storage fixture', readingStatus='finished')
    phone.start()
    phone.tap('Storage fixture, Fixture author, Finished')
    phone.wait(ui.SAVED_COVER)
    saved = phone.expect_book('Storage fixture', readingStatus='finished', id=book['id'])
    expect_details(saved, metadata)
    expect(phone.saved_cover(saved), COVER, 'The cover after two restarts')
    phone.done('Keep the cover, the details and each status after two offline restarts')

    name = f'folium-verify-{int(time.time())}.json'
    backup = json.dumps({'kind': 'personal-library-backup', 'version': 1, 'books': [book]})
    try:
        phone.shell('sh', '-c', f'cat > /sdcard/Download/{name}', text=backup)
        phone.app_shell(f'rm {LIBRARY}.covers/{saved["coverFile"]}')
        damaged = phone.read(LIBRARY)
        phone.start(ready=ui.LOAD_ERROR)
        expect(phone.read(LIBRARY), damaged, 'The library file that Folium cannot open')
        phone.done('Report a missing cover file and change nothing')
        phone.tap(ui.CHOOSE_BACKUP)
        phone.open_document(name)
        phone.tap(ui.REPLACE)
        phone.tap('Storage fixture, Fixture author, To read')
        phone.wait(ui.SAVED_COVER)
        expect(phone.saved_cover(phone.book('Storage fixture')), COVER, 'The recovered cover')
        phone.done('Recover the library from a backup')
    finally:
        phone.remove_documents(name)


def expect_details(book, metadata):
    """Compares the Open Library details. The cover is in its own file."""
    for field in metadata.keys() - {'cover'}:
        expect(book['metadata'].get(field), metadata[field], f'{field} of {book["title"]!r}')


def sample_library(phone, started=None, goals=(12,)):
    """Writes three books, one for each status. The first one has a cover."""
    year = phone.today().year
    cover = hashlib.sha256(COVER).hexdigest()
    phone.write(f'{LIBRARY}.covers/{cover}', COVER)
    phone.write(LIBRARY, json.dumps({'version': 4, 'shelves': [], 'goals': [{'year': year, 'books': goal} for goal in goals], 'books': [
        {'id': '00000000-0000-0000-0000-000000000001', 'title': 'Dune', 'author': 'Frank Herbert',
         'readingStatus': 'reading', 'pageCount': 412, 'progress': 103, 'startedOn': started or str(year), 'coverFile': cover,
         'metadata': {'workKey': '/works/OL45804W', 'editionKey': '/books/OL1M', 'publisher': 'Ace', 'publicationDate': '1990',
                      'isbn': '9780441172719', 'edition': 'Paperback', 'language': 'eng', 'description': 'A desert planet.', 'coverId': 123}},
        {'id': '00000000-0000-0000-0000-000000000002', 'title': 'Piranesi', 'author': 'Susanna Clarke',
         'readingStatus': 'finished', 'pageCount': 272, 'finishedOn': f'{year}-01-01'},
        {'id': '00000000-0000-0000-0000-000000000003', 'title': 'Middlemarch', 'author': 'George Eliot', 'readingStatus': 'to-read'},
    ]}))


def start(phone):
    """Open the app with sample books."""
    sample_library(phone)
    phone.start()
    phone.wait(DUNE)
    phone.done('Open the app with sample books')


def scan(phone):
    """Find a saved book by its other ISBN, open the Google scanner, cancel it."""
    sample_library(phone)
    phone.start()
    phone.tap(ui.FIND_OR_ADD)
    phone.type(ui.FIND_FIELD, '0441172717')
    phone.wait(ui.SAVED_MATCHES)
    phone.wait(DUNE)
    phone.done('Find a saved book by its ISBN-10')

    phone.open_scanner()
    phone.back()
    phone.wait(DUNE)
    expect(phone.wait(ui.FIND_FIELD, 'field').get('text'), '0441172717', 'The text after a canceled scan')
    phone.done('Open the scanner and cancel it')


FLOWS = {flow.__name__: flow for flow in (add, no_cover, finish, offline, settings, backup, by_hand, delete, editions, damaged_cover, lifecycle, storage, scan)}


def package_of(apk):
    roots = [environ.get('ANDROID_HOME'), environ.get('ANDROID_SDK_ROOT'), Path.home() / 'Android/Sdk']
    tools = [tool for root in roots if root for tool in sorted(Path(root).glob('build-tools/*/aapt2'), reverse=True)]
    tool = shutil.which('aapt2') or (tools[0] if tools else None)
    if tool is None:
        raise PhoneNotReady('aapt2 is missing. Set ANDROID_HOME to an Android SDK with build-tools.')
    return subprocess.run([tool, 'dump', 'packagename', apk], check=True, capture_output=True, text=True).stdout.strip()


def require_verification_apk(apk):
    if not apk.is_file():
        raise PhoneNotReady(f'{apk} does not exist. Build it first, see docs/device-verification.md.')
    with ZipFile(apk) as archive:
        if 'assets/folium-verification.txt' not in archive.namelist():
            raise PhoneNotReady(f'{apk} is not a verification build.')
    if (package := package_of(apk)) != PACKAGE:
        raise PhoneNotReady(f'{apk} has the application ID {package}, not {PACKAGE}. Installing it could replace another app.')


def run(phone, name, flow):
    phone.passed = []
    phone.output = phone.root / name
    shutil.rmtree(phone.output, ignore_errors=True)
    phone.output.mkdir(parents=True)
    phone.reset()
    phone.started = phone.shell('date', '+%m-%d %H:%M:%S.000')
    began = time.monotonic()

    def stop(*_):
        raise CheckFailed(f'The flow took more than {FLOW_LIMIT} s.')

    signal.signal(signal.SIGALRM, stop)
    signal.alarm(FLOW_LIMIT)
    try:
        flow(phone)
        phone.require_no_crash()
    finally:
        signal.alarm(0)
    print(f'PASS: {name} ({time.monotonic() - began:.0f} s)', flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('--serial', required=True, help='The serial from "adb devices".')
    parser.add_argument('--flow', choices=['all', 'start', *FLOWS], nargs='+', default=['all'],
                        help='The flows to run. "start" opens the app with sample books and leaves it on the phone.')
    parser.add_argument('--apk', type=Path, default=APK)
    parser.add_argument('--theme', choices=['dark', 'light'], help='The theme of the phone during the run.')
    parser.add_argument('--text-scale', type=float, help='The text size of the phone during the run, for example 2.0.')
    args = parser.parse_args()
    phone = Phone(args.serial, ROOT / 'TestResults/android')
    flows = FLOWS if 'all' in args.flow else {name: FLOWS.get(name, start) for name in args.flow}
    settings_given = [f'--{name.replace("_", "-")} {shlex.quote(str(value))}' for name, value in vars(args).items()
                      if name != 'flow' and value not in (None, APK)]
    failed = []
    restore = None
    # A time limit of the caller sends SIGTERM and a closed terminal sends SIGHUP. The phone must get its settings back.
    for ending in signal.SIGTERM, signal.SIGHUP:
        if signal.getsignal(ending) != signal.SIG_IGN:  # nohup ignores SIGHUP on purpose.
            signal.signal(ending, lambda number, _: sys.exit(128 + number))
    try:
        require_verification_apk(args.apk)
        phone.require_ready()
        restore = phone.remember_look()
        phone.adb('install', '-r', str(args.apk))
        phone.look(args.theme, args.text_scale)
        for name, flow in flows.items():
            try:
                run(phone, name, flow)
            except (CheckFailed, RuntimeError, ValueError, LookupError, subprocess.SubprocessError) as error:
                if isinstance(error, PhoneNotReady):
                    raise
                failed.append(name)
                phone.report_failure(name, error, ' '.join(['python3 tools/android/verify.py', *settings_given, '--flow', name]))
    except (RuntimeError, subprocess.SubprocessError) as error:
        print(f'NOT RUN: {error}', file=sys.stderr)
        if failed:
            print(f'Failed before that: {", ".join(failed)}', file=sys.stderr)
        return 1 if failed else NOT_RUN
    finally:
        if restore:
            try:
                restore()
            finally:
                if 'start' not in flows:
                    phone.adb('uninstall', PACKAGE, check=False)
    if phone.unnamed:
        print(f'NOTE: Android gives no accessible name for these fields, found by the text before them: {", ".join(sorted(phone.unnamed))}')
    print(f'{len(flows) - len(failed)} of {len(flows)} flows passed.' + (f' Failed: {", ".join(failed)}' if failed else ''))
    return 1 if failed else 0


if __name__ == '__main__':
    sys.exit(main())
