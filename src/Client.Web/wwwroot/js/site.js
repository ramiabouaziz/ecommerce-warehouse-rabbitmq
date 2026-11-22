'use strict';
(() => {
  const $ = (selector, root = document) => root.querySelector(selector);
  const $$ = (selector, root = document) => [...root.querySelectorAll(selector)];
  const money = value => new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' }).format(value);
  function toast(message, error = false) {
    const region = $('#toast-region'); if (!region) return;
    const item = document.createElement('div'); item.className = 'nova-toast' + (error ? ' error' : '');
    item.setAttribute('role', error ? 'alert' : 'status');
    const text = document.createElement('span'); text.textContent = message;
    const close = document.createElement('button'); close.type = 'button'; close.textContent = '×'; close.setAttribute('aria-label', 'Dismiss notification');
    close.addEventListener('click', () => item.remove()); item.append(text, close); region.append(item);
    setTimeout(() => item.remove(), error ? 9000 : 4500);
  }
  async function request(url, options = {}) {
    const headers = new Headers(options.headers || {});
    headers.set('X-Requested-With', 'XMLHttpRequest');
    if (options.method && options.method.toUpperCase() !== 'GET') headers.set('RequestVerificationToken', $('meta[name=csrf-token]')?.content || '');
    const response = await fetch(url, { credentials: 'same-origin', cache: 'no-store', ...options, headers });
    if (response.status === 401) { location.assign('/Account/Login?returnUrl=' + encodeURIComponent(location.pathname + location.search)); throw new Error('Please sign in again.'); }
    if (!response.ok) {
      let message = response.status === 429 ? 'Please slow down and try again shortly.' : 'That action could not be completed. Please try again.';
      if (response.headers.get('content-type')?.includes('json')) { const body = await response.json(); message = body.message || message; }
      throw new Error(message);
    }
    return response;
  }
  function totals(values) { for (const [key, value] of Object.entries(values)) $$(`[data-total="${key}"]`).forEach(el => el.textContent = money(value)); }
  function miniCart(cart) {
    const target = $('#mini-cart-content'); if (!target) return;
    target.replaceChildren();
    if (!cart.lines.length) { const p = document.createElement('p'); p.className = 'muted'; p.textContent = 'A little room for something good. Your bag is empty.'; target.append(p); return; }
    cart.lines.slice(0, 4).forEach(line => {
      const row = document.createElement('div'); row.className = 'mini-cart-item';
      const image = document.createElement('img'); image.src = line.imageUrl; image.alt = line.name + ' — representative photograph'; image.width = 60; image.height = 60;
      const body = document.createElement('div'); const a = document.createElement('a'); a.href = '/products/' + encodeURIComponent(line.slug); a.textContent = line.name;
      const meta = document.createElement('span'); meta.textContent = `${line.quantity} × ${money(line.unitPrice)}`;
      body.append(a, meta); row.append(image, body); target.append(row);
    });
    const p = document.createElement('p'); p.className = 'caption'; p.textContent = `Subtotal ${money(cart.totals.subtotal)} · ${cart.count} item(s)`; target.append(p);
  }
  function renderCart(cart) {
    $$('[data-cart-count]').forEach(el => el.textContent = cart.count);
    $$('[data-cart-item-label]').forEach(el => el.textContent = `${cart.count} item(s)`);
    miniCart(cart);
    const page = $('[data-cart-page]'); if (!page) return;
    totals(cart.totals);
    $$('[data-cart-line]', page).forEach(row => {
      const line = cart.lines.find(item => item.productId.toLowerCase() === row.dataset.cartLine.toLowerCase());
      if (!line) { row.remove(); return; }
      $('[data-line-total]', row).textContent = money(line.total);
      const input = $('input[name=Quantity]', row); if (input) input.value = line.quantity;
      let warning = $('.cart-stock-warning', row);
      if (!line.isAvailable && !warning) { warning = document.createElement('p'); warning.className = 'cart-stock-warning'; $('.cart-line-info', row).append(warning); }
      if (warning) { warning.textContent = line.isAvailable ? '' : 'Stock changed. Reduce the quantity or remove this item.'; warning.hidden = line.isAvailable; }
    });
    if (!cart.lines.length) {
      const section = document.createElement('section'); section.className = 'shell empty-state';
      const h = document.createElement('h2'); h.textContent = 'A little room for something good.';
      const p = document.createElement('p'); p.textContent = 'Your bag is empty. Find your next everyday favourite.';
      const a = document.createElement('a'); a.href = '/Catalog'; a.className = 'button button-dark'; a.textContent = 'Explore the collection ↗';
      section.append(h, p, a); page.replaceWith(section); return;
    }
    // Stock changes can enable or disable checkout without trusting the displayed prices.
    const aside = $('aside', page); if (!aside) return;
    const link = $('a[href^="/Checkout"]', aside);
    if (link) { link.setAttribute('aria-disabled', String(!cart.canCheckout)); link.tabIndex = cart.canCheckout ? 0 : -1; }
    if (cart.canCheckout && !link) {
      const button = document.createElement('a'); button.href = '/Checkout'; button.className = 'button button-dark full'; button.textContent = 'Checkout ↗';
      $('.notice.warning', aside)?.remove(); aside.append(button);
    }
  }
  $('#mini-bag')?.addEventListener('toggle', async event => {
    if (!event.currentTarget.open) return;
    const target = $('#mini-cart-content'); target.replaceChildren();
    const skeleton = document.createElement('div'); skeleton.className = 'skeleton skeleton-line'; skeleton.setAttribute('aria-label', 'Loading bag'); target.append(skeleton);
    try { miniCart(await (await request('/Cart/Summary')).json()); } catch (error) { target.textContent = error.message; }
  });
  let confirmResolver;
  const dialog = $('#confirm-dialog');
  dialog?.addEventListener('close', () => { confirmResolver?.(dialog.returnValue === 'confirm'); confirmResolver = null; });
  async function confirmAction(message) {
    if (!dialog || !dialog.showModal) return window.confirm(message);
    $('#confirm-message').textContent = message; dialog.returnValue = 'cancel';
    return new Promise(resolve => { confirmResolver = resolve; dialog.showModal(); });
  }
  document.addEventListener('submit', async event => {
    const form = event.target; if (!(form instanceof HTMLFormElement)) return;
    if (form.dataset.confirm && form.dataset.confirmed !== 'true') {
      event.preventDefault(); const submitter = event.submitter;
      if (await confirmAction(form.dataset.confirm)) { form.dataset.confirmed = 'true'; form.requestSubmit(submitter || undefined); }
      return;
    }
    delete form.dataset.confirmed;
    if (form.matches('[data-cart-form]')) {
      event.preventDefault(); if (form.dataset.busy === 'true') return;
      const button = event.submitter || $('button[type=submit]', form); const before = button?.disabled;
      form.dataset.busy = 'true'; form.setAttribute('aria-busy', 'true'); if (button) button.disabled = true;
      try { const result = await (await request(form.action, { method: 'POST', body: new FormData(form) })).json(); renderCart(result.cart); toast(result.message); }
      catch (error) { toast(error.message, true); }
      finally { delete form.dataset.busy; form.removeAttribute('aria-busy'); if (button) button.disabled = before || false; }
    }
    if (form.matches('[data-checkout-form]')) {
      if (form.dataset.submitted === 'true') { event.preventDefault(); return; }
      if (!validatePayment(form) || !form.reportValidity()) { event.preventDefault(); return; }
      form.dataset.submitted = 'true'; $('#payment-overlay').hidden = false;
      $$('button[type=submit]', form).forEach(el => { el.disabled = true; el.dataset.paymentDisabled = 'true'; });
    }
  });
  // Progressive enhancement: native constraints remain useful without any validation library.
  $$('form[data-validate]').forEach(form => {
    $$('input,select,textarea', form).forEach(input => {
      if (input.dataset.valRequired && !['checkbox','hidden'].includes(input.type)) input.required = true;
      if (input.dataset.valLengthMax) input.maxLength = Number(input.dataset.valLengthMax);
      if (input.dataset.valLengthMin && Number(input.dataset.valLengthMin) > 0) input.minLength = Number(input.dataset.valLengthMin);
      if (input.dataset.valRegexPattern) input.pattern = input.dataset.valRegexPattern;
      const validateEqual = () => {
        if (!input.dataset.valEqualtoOther) return;
        const name = input.dataset.valEqualtoOther.replace(/^\*\./, '');
        const other = form.elements.namedItem(name);
        input.setCustomValidity(input.value && other && input.value !== other.value ? input.dataset.valEqualto : '');
      };
      input.addEventListener('input', () => { input.setCustomValidity(''); validateEqual(); });
      if (input.dataset.valEqualtoOther) {
        validateEqual(); const other = form.elements.namedItem(input.dataset.valEqualtoOther.replace(/^\*\./, ''));
        other?.addEventListener('input', validateEqual);
      }
    });
  });
  function validatePayment(form) {
    const card = $('[data-card-number]', form); if (!card) return true;
    const digits = card.value.replace(/[\s-]/g, '');
    card.setCustomValidity(['4242424242424242','4000000000000002','4000000000009995'].includes(digits) ? '' : 'Use one of the three listed test cards. Never use a real card.');
    const month = $('#Payment_ExpiryMonth', form), year = $('#Payment_ExpiryYear', form);
    const now = new Date(); const expired = Number(year.value) < now.getFullYear() || (Number(year.value) === now.getFullYear() && Number(month.value) < now.getMonth() + 1);
    year.setCustomValidity(expired ? 'Choose a future test expiry date.' : '');
    return form.reportValidity();
  }
  $$('[data-test-card]').forEach(button => button.addEventListener('click', () => {
    const form = button.closest('form'); const card = $('[data-card-number]', form);
    card.value = button.dataset.testCard.replace(/(.{4})/g, '$1 ').trim(); card.setCustomValidity('');
    $('#Payment_CardholderName', form).value ||= 'Demo Customer'; $('#Payment_Cvv', form).value = '123';
    $('#Payment_ExpiryMonth', form).value = '12'; const year = $('#Payment_ExpiryYear', form); year.value = String(new Date().getFullYear() + 1); year.setCustomValidity('');
    toast('Test card filled. No real money will move.');
  }));
  $$('[data-card-number]').forEach(input => input.addEventListener('input', () => {
    input.setCustomValidity(''); const digits = input.value.replace(/\D/g, '').slice(0, 16); input.value = digits.replace(/(.{4})/g, '$1 ').trim();
  }));
  $('#Payment_ExpiryYear')?.addEventListener('change', e => e.target.setCustomValidity(''));
  $('#Payment_ExpiryMonth')?.addEventListener('change', () => $('#Payment_ExpiryYear')?.setCustomValidity(''));
  function setAddressFields() {
    const select = $('#saved-address'), wrapper = $('#new-address-fields'); if (!select || !wrapper) return;
    const saved = Boolean(select.value); wrapper.hidden = saved;
    $$('input,select,textarea', wrapper).forEach(input => { input.disabled = saved; input.required = !saved && input.hasAttribute('data-address-required'); });
  }
  $('#saved-address')?.addEventListener('change', setAddressFields); setAddressFields();
  let quoteController;
  $$('input[name=ShippingMethod]').forEach(input => input.addEventListener('change', async () => {
    quoteController?.abort(); quoteController = new AbortController();
    try { totals(await (await request('/Checkout/Quote?method=' + encodeURIComponent(input.value), { signal: quoteController.signal })).json()); }
    catch (error) { if (error.name !== 'AbortError') toast('Could not refresh the estimate. The server will calculate the final total.', true); }
  }));
  document.addEventListener('click', event => {
    // aria-disabled describes the state; anchors also need activation prevented.
    if (event.target.closest('a[aria-disabled=true]')) { event.preventDefault(); return; }
    const step = event.target.closest('[data-quantity-step]');
    if (step) { const input = $('input[type=number]', step.parentElement); const amount = Number(input.value) + Number(step.dataset.quantityStep); input.value = Math.max(Number(input.min || 1), Math.min(Number(input.max || 99), amount)); }
    const gallery = event.target.closest('[data-gallery-image]');
    if (gallery) { const image = $('#main-product-image'); image.src = gallery.dataset.galleryImage; image.alt = gallery.dataset.galleryAlt || ''; $$('.thumbnail').forEach(el => { el.classList.toggle('active', el === gallery); el.setAttribute('aria-pressed', String(el === gallery)); }); }
    const toggle = event.target.closest('[data-toggle-password]');
    if (toggle) { const input = $(toggle.dataset.togglePassword); const show = input.type === 'password'; input.type = show ? 'text' : 'password'; toggle.textContent = show ? 'Hide' : 'Show'; toggle.setAttribute('aria-pressed', String(show)); }
    if (event.target.closest('[data-print]')) window.print();
  });
  $$('[data-password-strength]').forEach(input => input.addEventListener('input', () => {
    const value = input.value; const score = [value.length >= 10, /[a-z]/.test(value), /[A-Z]/.test(value), /\d/.test(value), /[^a-zA-Z0-9]/.test(value)].filter(Boolean).length;
    const bar = $('.password-strength span', input.closest('.field')); if (bar) bar.style.width = `${score * 20}%`;
  }));
  const themeButton = $('.theme-toggle');
  themeButton?.setAttribute('aria-pressed', String(document.documentElement.dataset.theme === 'dark'));
  themeButton?.addEventListener('click', () => { const dark = document.documentElement.dataset.theme !== 'dark'; document.documentElement.dataset.theme = dark ? 'dark' : 'light'; themeButton.setAttribute('aria-pressed', String(dark)); try { localStorage.setItem('nova-theme', dark ? 'dark' : 'light'); } catch {} });
  $('.mobile-menu-toggle')?.addEventListener('click', event => { const button = event.currentTarget; const open = $('#main-nav').classList.toggle('open'); button.setAttribute('aria-expanded', String(open)); button.setAttribute('aria-label', open ? 'Close navigation' : 'Open navigation'); });
  const filterDetails = $('.filter-details'); if (filterDetails && matchMedia('(max-width:560px)').matches) filterDetails.open = false;
  $$('.account-nav a').forEach(link => { if (location.pathname.toLowerCase().startsWith(new URL(link.href).pathname.toLowerCase())) { link.classList.add('active'); link.setAttribute('aria-current', 'page'); } });
  // Accessible live suggestions. All external strings are inserted with textContent, never raw HTML.
  const search = $('#site-search'), results = $('#search-suggestions'), searchStatus = $('#search-status'); let searchTimer, searchController, selected = -1;
  function hideSearch() { clearTimeout(searchTimer); searchController?.abort(); if (results) results.hidden = true; if (searchStatus) searchStatus.textContent = ''; search?.setAttribute('aria-expanded', 'false'); search?.removeAttribute('aria-activedescendant'); selected = -1; }
  search?.addEventListener('input', () => {
    clearTimeout(searchTimer); searchController?.abort(); const q = search.value.trim(); if (q.length < 2) { hideSearch(); return; }
    searchTimer = setTimeout(async () => {
      searchController = new AbortController();
      if (searchStatus) searchStatus.textContent = 'Searching products…';
      try {
        const items = await (await request('/Catalog/Suggestions?q=' + encodeURIComponent(q), { signal: searchController.signal })).json();
        if (search.value.trim() !== q) return;
        results.replaceChildren(); selected = -1;
        if (searchStatus) searchStatus.textContent = items.length ? `${items.length} suggestions. Use the arrow keys to choose.` : 'No matches. Try another word.';
        if (!items.length) { const p = document.createElement('p'); p.textContent = 'No matches yet. Try another word.'; results.append(p); }
        items.forEach((item, index) => {
          const link = document.createElement('a'); const target = new URL(item.url, location.origin); if (target.origin !== location.origin) return;
          link.href = target.href; link.id = `search-option-${index}`; link.setAttribute('role','option'); link.setAttribute('aria-selected','false');
          const image = document.createElement('img'); image.src = item.imageUrl; image.alt = item.name + ' — representative photograph'; image.width = 42; image.height = 42;
          const name = document.createElement('span'); name.textContent = item.name; const price = document.createElement('small'); price.textContent = money(item.price);
          link.append(image, name, price); results.append(link);
        }); results.hidden = false; search.setAttribute('aria-expanded','true');
      } catch (error) { if (error.name !== 'AbortError') { hideSearch(); if (searchStatus) searchStatus.textContent = 'Suggestions unavailable. Press Enter to search the catalogue.'; toast('Suggestions unavailable. Press Enter to search the catalogue.', true); } }
    }, 230);
  });
  search?.addEventListener('keydown', event => {
    if (event.key === 'Escape') { hideSearch(); return; }
    const options = $$('[role=option]', results); if (results.hidden || !options.length) return;
    if (['ArrowDown','ArrowUp'].includes(event.key)) { event.preventDefault(); selected = selected < 0 ? (event.key === 'ArrowDown' ? 0 : options.length - 1) : (selected + (event.key === 'ArrowDown' ? 1 : -1) + options.length) % options.length; options.forEach((el,i) => el.setAttribute('aria-selected', String(i === selected))); search.setAttribute('aria-activedescendant', options[selected].id); }
    if (event.key === 'Enter' && selected >= 0) { event.preventDefault(); location.assign(options[selected].href); }
  });
  document.addEventListener('click', event => { if (!event.target.closest('.header-search')) hideSearch(); $$('details.account-menu,details.mini-bag').forEach(el => { if (!el.contains(event.target)) el.open = false; }); });
  document.addEventListener('keydown', event => { if (event.key === '/' && !event.ctrlKey && !event.metaKey && !/INPUT|TEXTAREA|SELECT/.test(event.target.tagName)) { event.preventDefault(); search?.focus(); } });
  document.addEventListener('keydown', event => {
    if (event.key !== 'Escape') return;
    $$('details.account-menu[open],details.mini-bag[open]').forEach(menu => { menu.open = false; $('summary', menu)?.focus(); });
    const nav = $('#main-nav'), toggle = $('.mobile-menu-toggle');
    if (nav?.classList.contains('open')) { nav.classList.remove('open'); toggle.setAttribute('aria-expanded', 'false'); toggle.setAttribute('aria-label', 'Open navigation'); toggle.focus(); }
  });
  window.addEventListener('pageshow', () => { const overlay = $('#payment-overlay'); if (overlay) overlay.hidden = true; $$('[data-checkout-form]').forEach(form => delete form.dataset.submitted); $$('[data-payment-disabled]').forEach(button => { button.disabled = false; delete button.dataset.paymentDisabled; }); });
  window.Nova = { request, toast, money };
})();
