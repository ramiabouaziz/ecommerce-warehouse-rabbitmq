// Live updates for the warehouse pages.
// The server (DashboardHub) pushes an event when an order arrives or changes.
// This script shows a small toast and re-reads only the page regions marked data-live,
// so nothing the user is typing in a form is lost.
(() => {
    if (typeof signalR === 'undefined') return;

    const connection = new signalR.HubConnectionBuilder()
        .withUrl('/hubs/dashboard')
        .withAutomaticReconnect()
        .build();

    function toast(text) {
        let host = document.getElementById('live-toasts');
        if (!host) {
            host = document.createElement('div');
            host.id = 'live-toasts';
            document.body.appendChild(host);
        }
        const item = document.createElement('div');
        item.className = 'live-toast';
        item.textContent = text; // textContent, never innerHTML: customer names are untrusted
        host.appendChild(item);
        setTimeout(() => item.remove(), 6000);
    }

    async function refreshRegions() {
        const regions = document.querySelectorAll('[data-live]');
        if (regions.length === 0) return;
        try {
            const response = await fetch(location.href, { credentials: 'same-origin' });
            if (!response.ok) return;
            const doc = new DOMParser().parseFromString(await response.text(), 'text/html');
            regions.forEach(region => {
                const fresh = doc.querySelector('[data-live="' + region.dataset.live + '"]');
                if (fresh) region.innerHTML = fresh.innerHTML;
            });
        } catch {
            // The next event or reconnect will refresh again.
        }
    }

    connection.on('OrderReceived', order => {
        toast('New order ' + order.orderNumber + ' from ' + order.customerName +
            ' (' + Number(order.total).toFixed(2) + ' ' + order.currency + ')');
        refreshRegions();
    });

    connection.on('OrderChanged', change => {
        toast(change.text);
        refreshRegions();
    });

    // After a dropped connection, events were missed: re-read the page once to catch up.
    connection.onreconnected(refreshRegions);

    // withAutomaticReconnect does not cover the very first connection, so retry it here.
    async function start() {
        try {
            await connection.start();
        } catch {
            setTimeout(start, 5000);
        }
    }
    start();
})();
