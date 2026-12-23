# Visual quality gates

This document defines verification for the look of Folium. The
[Stack specification](../specs/stack-redesign.md) sets the approved direction.
The gates come from the earlier research in [visual-identity.md](visual-identity.md).
Do not report a gate as passed until it has been tested.

## Active now: required CI

- Run `python3 -B -m unittest discover -s docs/design -p 'test_*.py'`.
  This checks token constraints and rejection of invalid palettes and low contrast.

- Run `python3 docs/research/check_contrast.py` on every PR. This checks the
  [canonical token file](../design/tokens.json) light/dark opaque semantic foreground pairs against background,
  surface, and raised tokens (WCAG 2.2 AA: 4.5:1 text, 3:1 relevant non-text).
- Assert known reference ratios (black/white 21:1, identical colors 1:1) so a
  broken formula fails before palette verification.
- Run `python3 tools/design/build_lucide.py --check` to confirm that generated
  Lucide resources match the pinned SVG sources.
- Existing CI continues to restore, audit, format, build, and test the app.

These checks do **not** prove rendered contrast, screen-reader accessibility,
or how a screen looks. `ThemeResourceTests` checks that the app uses the tokens.

## Required with the theme implementation

The theme is in the app. The tests in `tests/Folium.Tests` cover these gates in part:

| Gate | Covered | Not covered |
| --- | --- | --- |
| 1. Semantic resources | `ThemeResourceTests`: token values in both themes, no color literal in four views | Color literals in the other views |
| 2. Controls and interaction | The screen tests and `ScreenReaderTests`: navigation, focus, roles and names | A check of every control in both themes |
| 3. Accessibility contrast | Token pairs, and the line around a book in the stats chart | The effective colors of every control state |
| 4. Fonts and icons | `DesignAssetTests`: hashes, licenses, Czech glyphs, font fallback | APK size |
| 5. Layout | The screen tests: 360 units wide, text at 100%, 150% and 200%, touch targets, and the library actions in landscape | The other screens in landscape. The `lifecycle` flow of the [device check](../device-verification.md) rotates the phone |
| 6. Visual regressions | Nothing | Golden screenshots |

The full requirements:

1. **Semantic resources.** Resolve every required light/dark theme resource;
   assert expected semantic brush values. Require `DynamicResource` for
   theme-changing brushes. Reject new ad-hoc color literals in view files
   through a narrowly scoped AXAML validator with explicit allowlisted
   exceptions (e.g. custom illustrations). Do not flag resource dictionaries
   that define the approved colors.
2. **Controls and interaction.** Headless tests load real AXAML in light and
   dark modes; exercise navigation, bindings, enabled/disabled state, keyboard
   focus, and theme switching. Verify accessible names for icon-only actions
   and labels for form fields.
3. **Accessibility contrast.** Evaluate *actual effective* foreground/background
   combinations across default, focus, pressed, selected, validation, and
   disabled states where WCAG requires contrast. Alpha/composited colors must
   be calculated after blending; token contrast alone is insufficient.
4. **Fonts and icons.** Check that selected files are bundled, licenses and
   upstream revisions/hashes are recorded, and no runtime download occurs.
   Inspect Noto Sans glyph availability for Czech; test fallback for Greek,
   Cyrillic, Arabic and CJK metadata. Measure APK-size delta.
5. **Layout.** Headless view tests at narrow phone width, landscape, and
   100%/150%/200% text scaling. Assert critical elements remain reachable
   without clipping. Check navigation and action touch target dimensions.
6. **Visual regressions.** Capture approved golden screenshots for library
   (empty/populated), search (results/loading/error), and book details
   (short/long text), light and dark. Pin fonts, scale, operating system,
   renderer, and viewport in screenshot CI. Separate snapshots for
   materially different layouts. Review and explicitly approve baseline
   updates; avoid unbounded pixel tolerances or automatically refreshing
   expected images.

Do not mark screenshot comparison or runtime resource validation as active
until tests and baselines are committed and run in CI. Use Avalonia.Headless
for deterministic UI/interaction checks; confirm the screenshot capture
backend supports the actual render target before relying on image diffs.

## Required manual Android release verification

On a real Android phone or representative emulator, record evidence for
TalkBack reading order/labels, system Back, touch bounds (48dp target),
light/dark and system preference, 200% font scaling, landscape, reduced motion,
cover rendering, performance while scrolling, and APK-size change. Validate
color contrast where Android rendering differs from headless screenshots.

These manual gates are blocking for the first visual-system implementation
release. Each gate needs an owner, recorded result and a link to evidence; failures become issues rather than unverified
claims.
