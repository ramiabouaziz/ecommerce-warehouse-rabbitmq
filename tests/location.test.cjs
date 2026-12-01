const { test } = require('node:test');
const assert = require('node:assert/strict');
const { position, lookup, apply } = require('../src/Client.Web/wwwroot/js/location.js');

test('location requires browser support and a secure context', async () => {
  await assert.rejects(position(null), /unavailable/);
  await assert.rejects(position({}, false), /unavailable/);
});
for (const [code, message] of [[1, /declined/], [2, /determined/], [3, /too long/]]) {
  test(`geolocation error ${code} has a useful manual-entry fallback`, async () => {
    await assert.rejects(position({ getCurrentPosition(success, error) { error({ code }); } }), message);
  });
}
test('coordinates are requested once with a bounded timeout and no cached position', async () => {
  const answer = await position({ getCurrentPosition(success, error, options) {
    assert.equal(options.timeout, 10000); assert.equal(options.maximumAge, 0);
    success({ coords: { latitude: 33, longitude: 35 } });
  } });
  assert.equal(answer.coords.latitude, 33);
});
test('lookup posts coordinates and antiforgery token to NOVA without a Google key', async () => {
  const answer = await lookup(async (url, options) => {
    assert.equal(url, '/Location/Address'); assert.equal(options.method, 'POST');
    assert.equal(options.headers.RequestVerificationToken, 'csrf-test');
    assert.deepEqual(JSON.parse(options.body), { latitude: 33, longitude: 35 });
    assert.equal(options.credentials, 'same-origin');
    return { ok: true, status: 200, headers: new Headers({ 'content-type': 'application/json' }), json: async () => ({ line1: 'Test Street', country: 'Lebanon' }) };
  }, '/Location/Address', 'csrf-test', { latitude: 33, longitude: 35 });
  assert.equal(answer.line1, 'Test Street');
});
test('invalid coordinates cannot trigger a provider request', async () => {
  await assert.rejects(lookup(() => { throw new Error('must not call'); }, '/', '', { latitude: NaN, longitude: 35 }), /could not be read/);
});
test('expired sessions and rate limits have specific messages', async () => {
  await assert.rejects(lookup(async () => ({ status: 401 }), '/', '', { latitude: 33, longitude: 35 }), /session expired/);
  await assert.rejects(lookup(async () => ({ status: 429 }), '/', '', { latitude: 33, longitude: 35 }), /wait a minute/);
});
test('applying a reviewed suggestion changes address fields only and does not submit', () => {
  const fields = Object.fromEntries(['Line1', 'Line2', 'City', 'Region', 'PostalCode', 'Country', 'Phone', 'Recipient'].map(name => [name, { value: 'original', dispatchEvent() {} }]));
  const form = { querySelector(selector) { return fields[selector.match(/name="(.*?)"/)[1]]; }, submit() { assert.fail('must not submit'); } };
  apply(form, { line1: '<script>literal text</script>', city: 'Beirut', country: 'Lebanon' });
  assert.equal(fields.Line1.value, '<script>literal text</script>');
  assert.equal(fields.PostalCode.value, ''); assert.equal(fields.Region.value, '');
  assert.equal(fields.Line2.value, 'original'); assert.equal(fields.Phone.value, 'original'); assert.equal(fields.Recipient.value, 'original');
});
