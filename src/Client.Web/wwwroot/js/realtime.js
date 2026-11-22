/* Minimal SignalR JSON v1/WebSockets notification receiver, with same-origin cookie auth.
   Scope: receive server notifications, not general Hub invocation/streaming. No CDN JS required.
   See docs/TECHNICAL_NOTES.md for protocol sources, reconnection, and limitations. */
'use strict';
(() => {
  if (document.body.dataset.authenticated !== 'true' || !window.Nova) return;
  const RS = '\u001e'; let socket, connected = false, stopped = false, retry = 0, refreshBusy = false;
  let reconnectTimer, pingTimer, handshakeTimer, lastReceive = Date.now();
  function label() { document.querySelectorAll('[data-live-label]').forEach(el => el.textContent = connected ? 'Live updates connected' : 'Checking for updates periodically'); }
  async function refresh() {
    const target = document.getElementById('order-live'); if (!target || refreshBusy || document.hidden) return;
    refreshBusy = true;
    try {
      const response = await Nova.request('/Orders/Live/' + encodeURIComponent(target.dataset.orderId));
      const html = await response.text();
      // This is a trusted same-origin, owner-authorized Razor partial; customer strings are HTML encoded there.
      target.innerHTML = html; label();
    } catch {
      document.querySelectorAll('[data-live-label]').forEach(el => el.textContent = 'Updates delayed. Trying again…');
    }
    finally { refreshBusy = false; }
  }
  function schedule() {
    clearTimeout(reconnectTimer); if (stopped) return;
    const delay = Math.min(30000, 1000 * Math.pow(2, Math.min(retry++, 5))) + Math.random() * 500;
    reconnectTimer = setTimeout(connect, delay);
  }
  async function connect() {
    if (stopped || (socket && socket.readyState < 2)) return;
    let local;
    try {
      const response = await Nova.request('/hubs/orders/negotiate?negotiateVersion=1', { method: 'POST' });
      const negotiation = await response.json();
      if (negotiation.error || !negotiation.connectionToken || !negotiation.availableTransports?.some(t => t.transport === 'WebSockets')) throw new Error('WebSocket transport is unavailable.');
      const url = new URL('/hubs/orders', location.origin); url.protocol = location.protocol === 'https:' ? 'wss:' : 'ws:'; url.searchParams.set('id', negotiation.connectionToken);
      local = new WebSocket(url); socket = local; let buffer = '', handshaken = false;
      local.onopen = () => { local.send(JSON.stringify({ protocol: 'json', version: 1 }) + RS); handshakeTimer = setTimeout(() => local.close(), 15000); };
      local.onmessage = event => {
        lastReceive = Date.now(); buffer += event.data;
        if (buffer.length > 1024 * 1024) { local.close(); return; }
        let end;
        while ((end = buffer.indexOf(RS)) >= 0) {
          const frame = buffer.slice(0, end); buffer = buffer.slice(end + 1); if (!frame) continue;
          let msg; try { msg = JSON.parse(frame); } catch { local.close(); return; }
          if (!handshaken) {
            if (msg.error) { local.close(); return; }
            handshaken = true; connected = true; retry = 0; clearTimeout(handshakeTimer); label(); refresh();
            clearInterval(pingTimer); pingTimer = setInterval(() => {
              if (Date.now() - lastReceive > 45000) { local.close(); return; }
              if (local.readyState === WebSocket.OPEN) local.send('{"type":6}' + RS);
            }, 15000); continue;
          }
          if (msg.type === 1 && msg.target === 'OrderStatusChanged' && msg.arguments?.[0]) {
            const update = msg.arguments[0]; const current = document.getElementById('order-live')?.dataset.orderId;
            if (current?.toLowerCase() === String(update.orderId).toLowerCase()) refresh();
            Nova.toast('Order update: ' + (update.label || update.status));
          }
          if (msg.type === 7) { local.close(); return; }
        }
      };
      local.onclose = () => { if (socket !== local) return; connected = false; clearInterval(pingTimer); clearTimeout(handshakeTimer); label(); schedule(); };
      local.onerror = () => local.close();
    } catch (error) { connected = false; label(); schedule(); }
  }
  const poll = setInterval(() => { if (!connected) refresh(); }, 10000);
  document.addEventListener('visibilitychange', () => { if (!document.hidden) { refresh(); if (!connected) connect(); } });
  window.addEventListener('pagehide', () => { stopped = true; clearInterval(poll); clearInterval(pingTimer); clearTimeout(reconnectTimer); clearTimeout(handshakeTimer); socket?.close(); });
  // Back/forward cache restores the document and its event handlers; reload to establish a fresh connection.
  window.addEventListener('pageshow', event => { if (event.persisted) location.reload(); });
  label(); connect();
})();
