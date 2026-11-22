/* Runs before paint. A blocked localStorage never prevents loading the store. */
(() => { try { const value = localStorage.getItem('nova-theme'); if (value === 'dark') document.documentElement.dataset.theme = 'dark'; } catch {} })();
