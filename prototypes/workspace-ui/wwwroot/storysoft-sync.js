// PROTOTYPE — wegwerpcode. Opslag en synchronisatie zonder server.
// - De nepdata (één JSON) en geüploade foto's/video's (als Blob) staan in IndexedDB van deze browser.
// - Na elke wijziging krijgen de andere tabbladen een seintje via BroadcastChannel en lezen ze de nieuwe stand in.
//   Zo ziet een deellink in een ander tabblad hetzelfde storyboard, net als eerder met de server.
// - Geen IndexedDB (bv. sommige privévensters)? Dan werkt alles nog, alleen per tabblad en zonder bewaren.
window.storysoftSync = (() => {
    const channel = 'BroadcastChannel' in window ? new BroadcastChannel('storysoft') : null;
    const urls = new Map(); // media-id → object-URL in dit tabblad
    let dotnet = null;
    let dbPromise = null;

    function db() {
        return dbPromise ??= new Promise((resolve, reject) => {
            const req = indexedDB.open('storysoft', 1);
            req.onupgradeneeded = () => {
                req.result.createObjectStore('state');
                req.result.createObjectStore('media');
            };
            req.onsuccess = () => resolve(req.result);
            req.onerror = () => reject(req.error);
        });
    }

    // Eén transactie; geeft het resultaat van het laatste verzoek terug als de transactie klaar is.
    async function run(store, mode, fn) {
        const d = await db();
        return new Promise((resolve, reject) => {
            const t = d.transaction(store, mode);
            const req = fn(t.objectStore(store));
            t.oncomplete = () => resolve(req?.result);
            t.onerror = () => reject(t.error);
            t.onabort = () => reject(t.error);
        });
    }

    const readState = () => run('state', 'readonly', s => s.get('current'));

    async function readMedia() {
        const d = await db();
        const entries = await new Promise((resolve, reject) => {
            const out = [];
            const t = d.transaction('media', 'readonly');
            const req = t.objectStore('media').openCursor();
            req.onsuccess = () => {
                const c = req.result;
                if (c) { out.push([c.key, c.value]); c.continue(); }
            };
            t.oncomplete = () => resolve(out);
            t.onerror = () => reject(t.error);
        });
        for (const [id, blob] of entries) {
            if (!urls.has(id)) urls.set(id, URL.createObjectURL(blob));
        }
        return Object.fromEntries(urls);
    }

    async function snapshot() {
        try {
            const [state, media] = await Promise.all([readState(), readMedia()]);
            return { state: state ?? null, media };
        } catch (err) {
            console.warn('storysoft: opslag in de browser niet beschikbaar, alleen dit tabblad', err);
            return { state: null, media: Object.fromEntries(urls) };
        }
    }

    // Start: koppel .NET en geef de bewaarde stand terug (null bij het eerste bezoek).
    async function start(ref) {
        dotnet = ref;
        channel?.addEventListener('message', async e => {
            if (e.data?.type !== 'changed') return;
            const s = await snapshot();
            if (s.state) await dotnet.invokeMethodAsync('RemoteChanged', s.state, s.media);
        });
        return snapshot();
    }

    async function save(json) {
        try {
            await run('state', 'readwrite', s => s.put(json, 'current'));
            channel?.postMessage({ type: 'changed' });
        } catch (err) {
            console.warn('storysoft: bewaren mislukt', err);
        }
    }

    function newId() {
        return (crypto.randomUUID?.() ?? (Math.random().toString(16).slice(2) + Date.now().toString(16))).replaceAll('-', '').slice(0, 12);
    }

    // Bestand bewaren als Blob; het storyboard verwijst ernaar als "media/{id}".
    async function addMedia(file) {
        const id = newId();
        try {
            await run('media', 'readwrite', s => s.put(file, id));
        } catch (err) {
            console.warn('storysoft: bestand alleen in dit tabblad', err);
        }
        const url = URL.createObjectURL(file);
        urls.set(id, url);
        await dotnet?.invokeMethodAsync('MediaUrl', id, url);
        return { src: 'media/' + id, isVideo: file.type.startsWith('video/') };
    }

    // "Data resetten": alles weg, ook de bestanden.
    async function reset() {
        for (const url of urls.values()) URL.revokeObjectURL(url);
        urls.clear();
        try {
            await run('media', 'readwrite', s => s.clear());
            await run('state', 'readwrite', s => s.clear());
        } catch (err) {
            console.warn('storysoft: resetten van de opslag mislukt', err);
        }
    }

    return { start, save, addMedia, reset };
})();
