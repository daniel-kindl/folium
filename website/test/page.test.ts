import assert from 'node:assert/strict';
import type { Server } from 'node:http';
import { after, before, test } from 'node:test';
import { chromium, type Browser, type BrowserContextOptions, type Page } from 'playwright';
import { serve } from './site.ts';

// Each side of the breakpoint, the narrowest phone and a wide screen.
const WIDTHS = [320, 390, 640, 800, 801, 1024, 1280, 1440, 1920, 2560];

let browser: Browser;
let server: Server;
let url: string;

before(async () => {
  ({ server, url } = await serve());
  // CI uses the Chrome of the runner image. Without CHROME, Playwright uses its own Chromium.
  const chrome = process.env['CHROME'];
  browser = await chromium.launch(chrome === undefined ? {} : { executablePath: chrome });
});

after(async () => {
  await browser.close();
  server.close();
});

async function open(
  width: number,
  height = 900,
  options: BrowserContextOptions = {},
): Promise<Page> {
  const page = await browser.newPage({
    viewport: { width, height },
    reducedMotion: 'reduce',
    ...options,
  });
  await page.goto(url, { waitUntil: 'load' });
  if (options.javaScriptEnabled !== false) await page.evaluate(() => document.fonts.ready);
  return page;
}

const states = (page: Page): Promise<(string | undefined)[]> =>
  page
    .locator('[data-spine]')
    .evaluateAll((spines) => spines.map((spine) => (spine as HTMLElement).dataset['state']));

/** Waits until the page has drawn the current scroll position. */
const settle = (page: Page): Promise<void> =>
  page.evaluate(
    () =>
      new Promise<void>((resolve) => {
        requestAnimationFrame(() => {
          requestAnimationFrame(() => {
            resolve();
          });
        });
      }),
  );

void test('the page loads each file, and only from its own host', async () => {
  const page = await browser.newPage();
  const problems: string[] = [];
  page.on('request', (request) => {
    if (!request.url().startsWith(url)) problems.push(`other host: ${request.url()}`);
  });
  page.on('response', (response) => {
    if (!response.ok()) problems.push(`${String(response.status())}: ${response.url()}`);
  });
  page.on('pageerror', (error) => problems.push(error.message));
  await page.goto(url);
  for (const image of await page.locator('img').all()) {
    await image.scrollIntoViewIfNeeded();
    await image.evaluate((element: HTMLImageElement) => element.decode());
  }
  assert.deepEqual(problems, []);
  await page.close();
});

void test('no text is cut off or under the first phone at any width', async () => {
  for (const width of WIDTHS) {
    const page = await open(width);
    const problems = await page.evaluate(() => {
      const found: string[] = [];
      const limit = document.documentElement.clientWidth;
      if (document.documentElement.scrollWidth > limit) found.push('the page scrolls sideways');
      const phone = document.querySelector('header [data-phone]')?.getBoundingClientRect();
      if (phone === undefined) return ['no phone'];
      for (const element of document.querySelectorAll('h1, h2, h3, p, li, a, [data-text]')) {
        const name = element.textContent.trim().slice(0, 30);
        const panel = element.closest('[data-panel], [data-spine]')?.getBoundingClientRect();
        const range = document.createRange();
        range.selectNodeContents(element);
        for (const box of range.getClientRects()) {
          const left = panel?.left ?? 0;
          const right = panel?.right ?? limit;
          if (box.left < left || box.right > right) found.push(`cut off: ${name}`);
          const apart =
            box.right <= phone.left ||
            box.left >= phone.right ||
            box.bottom <= phone.top ||
            box.top >= phone.bottom;
          if (!apart && element.closest('header') !== null) found.push(`under the phone: ${name}`);
        }
      }
      return [...new Set(found)];
    });
    assert.deepEqual(problems, [], `at ${String(width)} px`);
    await page.close();
  }
});

void test('the first screen shows the headline, the download and the title of each section', async () => {
  for (const [width, height] of [
    [390, 844],
    [360, 740],
    [1440, 900],
    [1280, 720],
  ] as const) {
    const page = await open(width, height);
    const hidden = await page.evaluate(() =>
      [...document.querySelectorAll('h1, header [data-download], [data-spine] a')]
        .filter((element) => {
          const box = element.getBoundingClientRect();
          return [box.top + 3, box.bottom - 3].some((y) => {
            const top = document.elementFromPoint(box.left + box.width / 4, y);
            return top === null || !(element.contains(top) || top.contains(element));
          });
        })
        .map((element) => element.textContent.trim()),
    );
    assert.deepEqual(hidden, [], `at ${String(width)} x ${String(height)}`);
    assert.deepEqual(new Set(await states(page)), new Set(['unread']));
    await page.close();
  }
});

void test('a spine opens its section, and the spines before it are finished', async () => {
  for (const [width, height] of [
    [390, 844],
    [1440, 900],
  ] as const) {
    const page = await open(width, height);
    const spines = await page.locator('[data-spine] a').all();
    assert.equal(spines.length, 6);
    for (const [index, spine] of spines.entries()) {
      await spine.click();
      await settle(page);
      const now = await states(page);
      assert.ok(
        now.slice(0, index).every((state) => state === 'finished'),
        `${String(index)}: ${now.join()}`,
      );
      assert.notEqual(now[index], 'unread');
      const gap = await spine.evaluate((link) => {
        const target = document.querySelector(link.getAttribute('href') ?? '');
        const heading = link.getBoundingClientRect();
        return target === null ? NaN : target.getBoundingClientRect().top - heading.bottom;
      });
      assert.ok(Math.abs(gap) <= 10, `section ${String(index)} starts ${String(gap)} px off`);
    }
    await page.evaluate(() => {
      scrollTo(0, document.documentElement.scrollHeight);
    });
    await settle(page);
    assert.deepEqual(new Set(await states(page)), new Set(['finished']));
    await page.close();
  }
});

void test('a link that gets the focus is not under a spine', async () => {
  for (const [width, height] of [
    [390, 844],
    [1440, 900],
  ] as const) {
    const page = await open(width, height);
    const count = await page.locator('a').count();
    for (const key of ['Tab', 'Shift+Tab']) {
      for (let step = 0; step < count; step++) {
        await page.keyboard.press(key);
        await settle(page);
        const covered = await page.evaluate(() => {
          const link = document.activeElement;
          if (!(link instanceof HTMLAnchorElement)) return undefined;
          const box = link.getBoundingClientRect();
          const top = document.elementFromPoint(box.left + 24, box.top + box.height / 2);
          return link.contains(top) ? undefined : link.textContent.trim();
        });
        assert.equal(covered, undefined, `${key} at ${String(width)} px`);
      }
    }
    await page.close();
  }
});

void test('the page is readable without scripts and on a very low screen', async () => {
  const plain = await open(390, 844, { javaScriptEnabled: false });
  const low = await open(844, 390);
  for (const page of [plain, low]) {
    const heading = page.locator('[data-spine]').last();
    const before = await heading.boundingBox();
    assert.ok(before !== null && before.y > 844, 'a spine covers the first screen');
    await page.close();
  }
});

void test('nothing moves when the visitor asks for reduced motion', async () => {
  const behavior = (page: Page): Promise<string> =>
    page.evaluate(() => getComputedStyle(document.documentElement).scrollBehavior);
  const moving = await open(1440, 900, { reducedMotion: 'no-preference' });
  assert.equal(await behavior(moving), 'smooth');
  await moving.close();
  const still = await open(1440);
  assert.equal(await behavior(still), 'auto');
  assert.equal(await still.evaluate(() => document.getAnimations().length), 0);
  await still.close();
});

void test('text has enough contrast in both themes and in each state of a spine', async () => {
  for (const colorScheme of ['light', 'dark'] as const) {
    const page = await open(1440, 900, { colorScheme });
    const problems = await page.evaluate(async () => {
      const parse = (color: string): number[] => (color.match(/[\d.]+/g) ?? []).map(Number);
      const luminance = (color: string): number => {
        const [red = 0, green = 0, blue = 0] = parse(color).map((part) => {
          const value = part / 255;
          return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
        });
        return 0.2126 * red + 0.7152 * green + 0.0722 * blue;
      };
      const contrast = (one: string, two: string): number => {
        const [high = 0, low = 0] = [luminance(one), luminance(two)].sort((a, b) => b - a);
        return (high + 0.05) / (low + 0.05);
      };
      const found = new Set<string>();
      const step = innerHeight / 3;
      for (let y = 0; y <= document.documentElement.scrollHeight; y += step) {
        scrollTo(0, y);
        await new Promise(requestAnimationFrame);
        await new Promise(requestAnimationFrame);
        for (const element of document.querySelectorAll('h1, h3, p, li, a, footer span')) {
          const style = getComputedStyle(element);
          let behind: Element | null = element;
          let fills: string[] = [];
          while (behind !== null && fills.length === 0) {
            const back = getComputedStyle(behind);
            const layers = `${back.backgroundImage} ${back.backgroundColor}`;
            fills = (layers.match(/rgba?\([^)]*\)/g) ?? []).filter(
              (color) => parse(color)[3] !== 0,
            );
            behind = behind.parentElement;
          }
          // The narrow edge of an unread spine has no text on it.
          const spine = element.closest<HTMLElement>('[data-spine]');
          if (spine?.dataset['state'] === 'unread') fills = fills.slice(-1);
          for (const fill of fills) {
            const ratio = contrast(style.color, fill);
            if (ratio < 4.5) {
              found.add(`${element.textContent.trim().slice(0, 30)}: ${ratio.toFixed(2)}`);
            }
          }
        }
      }
      return [...found];
    });
    assert.deepEqual(problems, [], colorScheme);
    await page.close();
  }
});
