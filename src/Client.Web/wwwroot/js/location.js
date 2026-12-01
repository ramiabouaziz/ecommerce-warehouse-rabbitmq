'use strict';
(() => {
  function position(geolocation, secure = true) {
    if (!secure || !geolocation) return Promise.reject(new Error('Location is unavailable in this browser. Please enter your address manually.'));
    return new Promise((resolve, reject) => geolocation.getCurrentPosition(resolve, error => {
      const messages = { 1: 'Location permission was declined. You can enter your address manually.',
        2: 'Your location could not be determined. Please enter your address manually.',
        3: 'Finding your location took too long. Try again or enter your address manually.' };
      reject(new Error(messages[error.code] || 'Location lookup failed. Please enter your address manually.'));
    }, { enableHighAccuracy: true, timeout: 10000, maximumAge: 0 }));
  }

  async function lookup(fetcher, endpoint, token, coords) {
    if (!Number.isFinite(coords.latitude) || !Number.isFinite(coords.longitude) || Math.abs(coords.latitude) > 90 || Math.abs(coords.longitude) > 180)
      throw new Error('The location could not be read. Please enter your address manually.');
    const response = await fetcher(endpoint, { method: 'POST', credentials: 'same-origin', cache: 'no-store',
      headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token, 'X-Requested-With': 'XMLHttpRequest' },
      body: JSON.stringify({ latitude: coords.latitude, longitude: coords.longitude }), signal: AbortSignal.timeout(15000) });
    if (response.status === 401) throw new Error('Your session expired. Sign in again before looking up your location.');
    if (response.status === 429) throw new Error('Please wait a minute before looking up another location.');
    if (!response.headers.get('content-type')?.includes('json')) throw new Error('Location lookup is unavailable. Please enter your address manually.');
    const address = await response.json();
    if (!response.ok) throw new Error(address.message || 'Location lookup is unavailable. Please enter your address manually.');
    if (!address || typeof address.line1 !== 'string' || typeof address.country !== 'string') throw new Error('No address was found. Please enter it manually.');
    return address;
  }

  function apply(form, address) {
    // Never alter recipient, phone, apartment details or saved-address IDs.
    const limits = { Line1: 200, City: 80, Region: 80, PostalCode: 20, Country: 80 };
    for (const [name, limit] of Object.entries(limits)) {
      const field = form.querySelector(`[name="${name}"]`);
      const value = address[name[0].toLowerCase() + name.slice(1)];
      if (!field) continue;
      field.value = typeof value === 'string' && value.length <= limit ? value : '';
      field.dispatchEvent(new Event('input', { bubbles: true }));
      field.dispatchEvent(new Event('change', { bubbles: true }));
    }
  }

  if (typeof module !== 'undefined' && module.exports) module.exports = { position, lookup, apply };
  if (typeof document === 'undefined') return;
  document.querySelectorAll('[data-location-lookup]').forEach(panel => {
    const start = panel.querySelector('[data-location-start]');
    const status = panel.querySelector('[data-location-status]');
    const preview = panel.querySelector('[data-location-preview]');
    const use = panel.querySelector('[data-location-apply]');
    let suggestion;
    start.addEventListener('click', async () => {
      start.disabled = true; preview.hidden = true; suggestion = null;
      panel.setAttribute('aria-busy', 'true'); status.textContent = 'Finding your location…';
      try {
        const location = await position(navigator.geolocation, window.isSecureContext);
        status.textContent = 'Looking up a nearby address…';
        suggestion = await lookup(fetch, panel.dataset.endpoint, document.querySelector('meta[name="csrf-token"]')?.content || '', location.coords);
        panel.querySelector('[data-location-address]').textContent = [suggestion.line1, suggestion.city, suggestion.region, suggestion.postalCode, suggestion.country].filter(Boolean).join(', ');
        preview.hidden = false;
        status.textContent = 'Location is approximate. Review the suggestion, then choose Use this address.';
      } catch (error) {
        status.textContent = error.name === 'TimeoutError' || error.name === 'AbortError'
          ? 'Address lookup took too long. Please try again or enter your address manually.'
          : error instanceof TypeError ? 'Cannot connect right now. Please enter your address manually.' : error.message;
      } finally { start.disabled = false; panel.removeAttribute('aria-busy'); }
    });
    use.addEventListener('click', () => {
      if (!suggestion) return;
      apply(panel.closest('form'), suggestion);
      preview.hidden = true;
      status.textContent = 'Address fields filled. Check every field and add your building or apartment details before continuing.';
      panel.closest('form').querySelector('[name="Line1"]')?.focus();
    });
  });
})();
