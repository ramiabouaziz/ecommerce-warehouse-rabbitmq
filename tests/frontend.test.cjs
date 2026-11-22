// No npm dependencies: exercise the shipped progressive-enhancement handlers.
const { test } = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const source = fs.readFileSync(path.join(__dirname, '../src/Client.Web/wwwroot/js/site.js'), 'utf8');

function element() {
  const classes = new Set();
  return {
    dataset: {}, attributes: {}, handlers: {}, children: [], hidden: false, value: '',
    classList: { contains: x => classes.has(x), remove: x => classes.delete(x),
      toggle(x, force = !classes.has(x)) { if (force) classes.add(x); else classes.delete(x); return force; } },
    setAttribute(name, value) { this.attributes[name] = value; },
    getAttribute(name) { return this.attributes[name] ?? null; },
    removeAttribute(name) { delete this.attributes[name]; },
    addEventListener(name, fn) { this.handlers[name] = fn; },
    append(...items) { this.children.push(...items); },
    replaceChildren() { this.children = []; },
    querySelectorAll() { return this.children.filter(x => x.attributes.role === 'option'); },
    focus() { this.focused = true; },
    closest() { return null; }
  };
}
function setup(nodes = {}, groups = {}, fetchImpl) {
  const handlers = {}, timers = new Map(); let sequence = 0;
  const document = { documentElement: { dataset: {} },
    querySelector: selector => nodes[selector] || null,
    querySelectorAll: selector => groups[selector] || [],
    createElement: () => element(),
    addEventListener(name, fn) { (handlers[name] ||= []).push(fn); } };
  const sandbox = { document, window: { addEventListener() {} }, location: { pathname: '/', search: '', origin: 'https://localhost:7243' },
    localStorage: { setItem() {} }, matchMedia: () => ({ matches: false }),
    URL, Headers, AbortController, Intl, HTMLFormElement: class {},
    setTimeout(fn) { timers.set(++sequence, fn); return sequence; }, clearTimeout(id) { timers.delete(id); },
    fetch: fetchImpl };
  vm.runInNewContext(source, sandbox);
  return { document, handlers, timers, fire(name, event) { handlers[name].forEach(fn => fn(event)); } };
}
test('disabled checkout link prevents mouse and keyboard-generated click activation', () => {
  const fixture = setup(); let prevented = false;
  fixture.fire('click', { target: { closest: selector => selector === 'a[aria-disabled=true]' ? {} : null }, preventDefault() { prevented = true; } });
  assert.equal(prevented, true);
});
test('gallery changes image, alt text and exactly one pressed state', () => {
  const main = element(), first = element(), second = element();
  second.dataset = { galleryImage: '/photo-detail.webp', galleryAlt: 'Product detail crop' };
  const fixture = setup({ '#main-product-image': main }, { '.thumbnail': [first, second] });
  fixture.fire('click', { target: { closest: selector => selector === '[data-gallery-image]' ? second : null } });
  assert.equal(main.src, '/photo-detail.webp'); assert.equal(main.alt, 'Product detail crop');
  assert.equal(first.attributes['aria-pressed'], 'false'); assert.equal(second.attributes['aria-pressed'], 'true');
});
test('theme toggle updates its accessible state', () => {
  const button = element(); const fixture = setup({ '.theme-toggle': button });
  assert.equal(button.attributes['aria-pressed'], 'false');
  button.handlers.click(); assert.equal(fixture.document.documentElement.dataset.theme, 'dark');
  assert.equal(button.attributes['aria-pressed'], 'true');
  button.handlers.click(); assert.equal(button.attributes['aria-pressed'], 'false');
});
test('Escape closes mobile navigation and returns focus to its trigger', () => {
  const nav = element(), toggle = element(); nav.classList.toggle('open', true);
  const fixture = setup({ '#main-nav': nav, '.mobile-menu-toggle': toggle });
  fixture.fire('keydown', { key: 'Escape', target: { tagName: 'BUTTON' } });
  assert.equal(nav.classList.contains('open'), false); assert.equal(toggle.focused, true);
  assert.equal(toggle.attributes['aria-expanded'], 'false');
});
test('first ArrowUp selects the final suggestion, then Escape closes the list', async () => {
  const search = element(), results = element(), status = element(); search.value = 'headphones';
  const fixture = setup({ '#site-search': search, '#search-suggestions': results, '#search-status': status }, {}, async () => ({
    status: 200, ok: true, json: async () => [0, 1, 2].map(i => ({ name: `Headphones ${i}`, url: `/products/item-${i}`, price: 12, imageUrl: '/photo.webp' }))
  }));
  search.handlers.input(); await [...fixture.timers.values()][0]();
  search.handlers.keydown({ key: 'ArrowUp', preventDefault() {} });
  assert.equal(search.attributes['aria-activedescendant'], 'search-option-2');
  assert.equal(results.children[2].attributes['aria-selected'], 'true');
  search.handlers.keydown({ key: 'Escape' });
  assert.equal(results.hidden, true); assert.equal(search.attributes['aria-expanded'], 'false');
});
test('Escape cancels a pending suggestion request before it can reopen the list', () => {
  const search = element(), results = element(); search.value = 'headphones';
  const fixture = setup({ '#site-search': search, '#search-suggestions': results });
  search.handlers.input(); assert.equal(fixture.timers.size, 1);
  search.handlers.keydown({ key: 'Escape' }); assert.equal(fixture.timers.size, 0);
});

const realtimeSource = fs.readFileSync(path.join(__dirname, '../src/Client.Web/wwwroot/js/realtime.js'), 'utf8');
const settle = () => new Promise(resolve => setImmediate(resolve));
function realtimeFixture({ authenticated = true, failRefresh = false } = {}) {
  const calls = [], intervals = new Map(), labels = [{ textContent: '' }], windowEvents = {};
  const target = { dataset: { orderId: 'qa-order' }, innerHTML: '' };
  const Nova = { toast() {}, async request(url) {
    calls.push(url);
    if (url.includes('/negotiate')) return { json: async () => ({ availableTransports: [] }) };
    if (failRefresh) throw new Error('Offline');
    return { text: async () => '<section>Order accepted</section>' };
  } };
  const context = { Nova, window: { Nova, addEventListener(name, fn) { windowEvents[name] = fn; } },
    document: { body: { dataset: { authenticated: String(authenticated) } }, hidden: false,
      querySelectorAll: () => labels, getElementById: () => target, addEventListener() {} },
    location: { origin: 'https://localhost:7243', protocol: 'https:' }, URL,
    setInterval(fn, delay) { intervals.set(delay, fn); return delay; }, clearInterval(id) { intervals.delete(id); },
    setTimeout() { return 1; }, clearTimeout() {} };
  vm.runInNewContext(realtimeSource, context);
  return { calls, intervals, labels, target, windowEvents };
}
test('unavailable WebSockets fall back to the owner-authorized polling endpoint', async () => {
  const fixture = realtimeFixture(); await settle();
  assert.equal(fixture.labels[0].textContent, 'Checking for updates periodically');
  fixture.intervals.get(10000)(); await settle();
  assert.ok(fixture.calls.includes('/Orders/Live/qa-order'));
  assert.equal(fixture.target.innerHTML, '<section>Order accepted</section>');
  fixture.windowEvents.pagehide(); assert.equal(fixture.intervals.size, 0);
});
test('a failed order refresh gives a visible retry state', async () => {
  const fixture = realtimeFixture({ failRefresh: true }); await settle();
  fixture.intervals.get(10000)(); await settle();
  assert.equal(fixture.labels[0].textContent, 'Updates delayed. Trying again…');
});
test('anonymous pages do not connect or poll for order data', () => {
  const fixture = realtimeFixture({ authenticated: false });
  assert.equal(fixture.calls.length, 0); assert.equal(fixture.intervals.size, 0);
});
