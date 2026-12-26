# Device verification

`tools/android/verify.py` drives the real app on a phone through Android accessibility.
It finds each control by its accessible name, reads the saved library file and checks both.
It needs Python 3, `adb`, and `aapt2` from the Android SDK (`ANDROID_HOME`).

The verification build has its own application ID, `dev.danielkindl.folium.verify`, its own library file and a fake Open Library.
An installed Folium and its library stay unchanged.

## Run it

Connect a phone with USB debugging on. Wake and unlock it. The phone language must be English.

```sh
dotnet build src/Folium.Android --configuration Verification --no-restore -p:FoliumVerification=true \
  -p:ApplicationId=dev.danielkindl.folium.verify -p:DebugSymbols=true
adb devices
python3 tools/android/verify.py --serial SERIAL
```

`--configuration Verification` gives this build its own output folder, so no manifest of another build is in the APK.

| Flow | What it proves | Time on a Galaxy A14 |
| --- | --- | --- |
| `add` | Find a book, add it with its cover, start it, update the page | 65 s |
| `no_cover` | Back from the form, change the publisher, add a book without its cover, edit it offline | 1 min |
| `finish` | Finish with a date, refuse a date before the start, stats, goal | 1 min |
| `offline` | Library and saved search without a connection, then Try again, then an offline edit of a book with a cover | 1 min |
| `settings` | The cover setting stays after a restart | 35 s |
| `backup` | Export and restore through the Android document picker | 1 min |
| `by_hand` | Add by hand, edit, discard a draft | 80 s |
| `delete` | Keep book, Back, Delete book | 50 s |
| `editions` | More results, more editions, an edition without an author | 2 min 15 s |
| `damaged_cover` | A cover that is not a picture | 45 s |
| `lifecycle` | Resume from the Home screen, landscape, portrait | 35 s |
| `storage` | Upgrade a version 1 library, finish the book, recover from a missing cover file | 1 min 20 s |
| `scan` | Find a saved book by its other ISBN, open the Google scanner, cancel it | 30 s |

- Run one or more flows: `--flow add finish`. Each flow starts with empty app data and runs alone.
- Look at a screen in another state: `--theme light`, `--text-scale 2.0`. The script restores the values of the phone.
- Start the app with sample books and leave it open: `--flow start`. Stop: `adb -s SERIAL uninstall dev.danielkindl.folium.verify`.

Exit code 0: all flows passed. 1: a flow failed. 3: the check did not run, and the message gives the reason.

## When it fails

The output gives the step, the expected and the observed value, the text on the screen and the command that repeats the flow.
`TestResults/android/<flow>/` has a screenshot of each step, and for a failure also `failure.png`, `failure.xml` (the accessibility tree) and `app.log`.

- A screen changed a name: change it in `tools/android/screen_names.py`, the one place for the names.
- "Another UI automation client holds the phone": Android allows one client at a time. Close the session of the other tool, for example `agent-device close` in each agent that has the phone open.
- A `NOTE` line names the fields that have no accessible name on Android. The script finds them by the text before them.
- The app says that it is offline, but the flow did not ask for that: look for `FoliumFixture` in `app.log`. The app asked for a path that `tools/android/VerificationHttpHandler.cs` does not have.

The check does not cover the real Open Library, the update installation, a real barcode in front of the camera, TalkBack speech or the look of a screen. A person checks those.

## Test beside an installed release

To install a normal debug build beside a release, build with another identity:
`-p:ApplicationId=dev.danielkindl.folium.test`. Delete `src/Folium.Android/obj/Debug`
and `src/Folium.Android/bin/Debug` when the identity changes. The build keeps the old
manifest, so the APK has the new file name with the old identity, and `adb` updates the
wrong app without an error. Check the identity with `aapt2 dump packagename APK`.
