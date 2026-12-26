// Gives each spine its state, as in the app: unread, reading with a progress, or finished.
const root = document.documentElement;
const spines = [...document.querySelectorAll<HTMLElement>('[data-spine]')];
/** The visible edge of a spine that lies under another one in the pile of unread spines. */
const EDGE = 10;
let spread = 0;
let planned = false;

const size = (name: string): number =>
  parseFloat(getComputedStyle(root).getPropertyValue(name)) || 0;

function update(): void {
  planned = false;
  const y = scrollY;
  const view = innerHeight;
  const height = size('--h');
  const top = size('--top');
  // The unread pile is spread out on the first screen and closes while the visitor scrolls away.
  const peek = spread + (EDGE - spread) * Math.min(1, y / (view * 0.45));
  root.style.setProperty('--peek', `${String(peek)}px`);

  const last = spines.length - 1;
  // Where each spine is in the page when it does not stick.
  const places = spines.map(
    (spine) => (spine.nextElementSibling?.getBoundingClientRect().top ?? 0) + y - height,
  );
  spines.forEach((spine, index) => {
    const start = (places[index] ?? 0) - (view - height - (last - index) * peek);
    const next = places[index + 1];
    const end = next === undefined ? root.scrollHeight - view : next - (index + 1) * top;
    const progress = Math.min(1, Math.max(0, (y - start) / (end - start)));
    spine.dataset['state'] = progress === 0 ? 'unread' : progress > 0.995 ? 'finished' : 'reading';
    spine.style.setProperty('--p', String(progress));
  });
}

function measure(): void {
  root.style.removeProperty('--peek');
  spread = size('--peek');
  update();
}

addEventListener(
  'scroll',
  () => {
    if (planned) return;
    planned = true;
    requestAnimationFrame(update);
  },
  { passive: true },
);
addEventListener('resize', measure);
measure();
