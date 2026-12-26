# Website

`website/` is the public page at <https://daniel-kindl.github.io/folium/>, a static Astro site. It is separate from the app and from `tools/gate.sh`. The [website design](../website/DESIGN.md) gives its look.

## Change it

The Node.js version is in [.node-version](../.node-version).

```sh
cd website
npm ci
npx playwright install chromium-headless-shell
npm run check
```

`npm run check` runs the type check, the lint, the format check, the build and the tests (about 30 s). The tests open the built page in Chromium, or in the browser that `CHROME` names. `npm run dev` serves the page while you change it.

## Update it for a release

The page describes the latest release. When a release changes a screen or a feature on the page, update the text and take the screens again:

1. Build the verification app and connect a phone, as in [device verification](device-verification.md). The phone must be 1080 pixels wide.
2. Run `python3 website/tools/capture.py --serial SERIAL`. It fills a demo library, writes `website/src/assets/screens/` and removes the verification app.
3. Look at each screen, and correct the `alt` texts in `website/src/pages/index.astro`.

## Deploy

The [website workflow](../.github/workflows/website.yml) checks each pull request that changes the website. A merge to `main` deploys it to GitHub Pages. To deploy `main` again, start the workflow by hand. To roll back, merge a revert. The repository setting Pages, Source must be GitHub Actions.

Use `chore(website)` for the title of a website change. A `feat` title raises the version of the app at the next release.
