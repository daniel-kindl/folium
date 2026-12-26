---
name: Folium website
description: The page is a stack of books. Each section is a spine that the visitor opens and finishes.
# Each value comes from src/styles/global.css. The colors are those of ../docs/design/tokens.json.
colors:
  ground: '#ECEFF2'
  ground-dark: '#11151C'
  plum: '#55306B'
  rust: '#A83A1E'
  ochre: '#E3A72F'
  green: '#12584F'
  slate: '#3B4A5E'
  blue: '#2A4BB5'
typography:
  display:
    fontFamily: 'Bricolage Grotesque, sans-serif'
    fontWeight: 700
  body:
    fontFamily: 'Atkinson Hyperlegible Next, sans-serif'
    fontSize: 18px
---

# Design of the website

The website uses the fonts, the icons and the spine colors of the app, from its [design tokens](../docs/design/README.md).

## The stack

- Each section title is a spine with one of the app's colors, and the section below it has the dark shade of that color.
- A spine follows the rules of the app. Unread: only a colored edge. Reading: the fill grows with the scroll. Finished: a filled spine. The icon changes too, so color is never the only sign.
- The first screen shows the whole pile. The pile closes while the visitor scrolls. Finished spines collect at the top and unread spines wait at the bottom.
- Without scripts, or on a screen lower than 640 pixels, the spines do not pile up.

## Text

- A headline or a spine title stands alone, with no supporting sentence.
- Plain facts are only in the lists: what works offline, what goes online, the features and the install steps.
- The "Goes online" list names each service that Folium or its scanner uses. Keep it complete.

## Screens

- Show real screens of the latest release, with demo data and without book covers. Never draw a screen.
- The page follows the light or dark setting of the visitor. The screens are always dark.

## Decision log

- 2026-12-26, approved: the page is a stack.
- 2026-12-26, rejected: a shelf of upright spines that open to a feature.
- 2026-12-26, rejected: one book from start to finish.
