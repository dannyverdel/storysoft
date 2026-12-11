// PROTOTYPE — wegwerpcode. Browserkant van het storyboard-vel: bestanden kiezen, slepen, plakken,
// shots verslepen, link kopiëren. Bestanden blijven in de browser (IndexedDB, zie storysoft-sync.js).
window.storysoft = (() => {
    const FRAME_TYPE = 'application/x-storysoft-frame';
    const sheets = new Map();

    const upload = file => window.storysoftSync.addMedia(file); // { src, isVideo }

    const isMedia = f => f.type.startsWith('image/') || f.type.startsWith('video/');
    const isVideoUrl = u => /\.(mp4|webm|mov|m4v)(\?|#|$)/i.test(u);
    const isUrl = t => /^https?:\/\/\S+$/i.test((t || '').trim());

    // Eerste bestand op het gekozen shot, de rest als nieuwe shots erachter. frameId null = alles nieuw.
    async function sendFiles(bridge, frameId, files) {
        const list = [...files].filter(isMedia);
        if (!list.length) {
            if (files.length) await bridge.invokeMethodAsync('Failed', 'type');
            return;
        }
        await bridge.invokeMethodAsync('Busy', frameId, true);
        try {
            for (let i = 0; i < list.length; i++) {
                const r = await upload(list[i]);
                await bridge.invokeMethodAsync('MediaAdded', i === 0 ? frameId : null, r.src, r.isVideo, 'upload');
            }
        } catch (e) {
            await bridge.invokeMethodAsync('Failed', String(e.message || e));
        } finally {
            await bridge.invokeMethodAsync('Busy', frameId, false);
        }
    }

    function pickFiles(bridge, frameId, multiple) {
        const input = document.createElement('input');
        input.type = 'file';
        input.accept = 'image/*,video/*';
        input.multiple = !!multiple;
        input.onchange = () => sendFiles(bridge, frameId, input.files);
        input.click();
    }

    function targetOf(el) {
        const fig = el.closest('[data-frame]');
        if (fig) return { el: fig, frameId: fig.dataset.frame, index: +fig.dataset.index };
        const add = el.closest('[data-addframe]');
        if (add) return { el: add, frameId: null, index: Infinity };
        return null;
    }

    // ── Kadrering in de shot-editor: slepen = verplaatsen; schuifje, Ctrl+scrollen of knijpen = zoomen ──
    // Alles gebeurt live hier (geen ronde via .NET per beweging); bij loslaten gaat de stand via Reframe naar .NET.
    // Rekensom, gelijk aan FrameThumb.Placement: punt p van het beeld staat op p van het kader en daar wordt
    // omheen ingezoomd. De linkerrand van het beeld ligt dan op p·(kader − beeld·zoom); slepen met dx verschuift
    // p dus met −dx / (beeld·zoom − kader). Met p tussen 0 en 100% dekt het beeld altijd het hele kader.
    const CROP = '.edmedia .thumb > img, .edmedia .thumb > video';
    const clamp = (v, lo, hi) => Math.min(hi, Math.max(lo, v));
    const round = v => Math.round(v * 100) / 100;
    const num = (v, d) => { const n = parseFloat(v); return Number.isFinite(n) ? n : d; };
    const natural = m => m.tagName === 'VIDEO' ? [m.videoWidth, m.videoHeight] : [m.naturalWidth, m.naturalHeight];
    const readPlace = m => ({ x: num(m.dataset.x, 50), y: num(m.dataset.y, 50), z: num(m.dataset.z, 1) });
    const frameOf = el => el.closest('[data-frame]')?.dataset.frame;

    function place(m, p) {
        m.dataset.x = p.x; m.dataset.y = p.y; m.dataset.z = p.z;
        m.style.objectPosition = `${p.x}% ${p.y}%`;
        m.style.transformOrigin = `${p.x}% ${p.y}%`;
        m.style.transform = `scale(${p.z})`;
        checkRes(m);
    }

    // Waarschuwing als het beeld te weinig pixels heeft voor een vol scherm (Full HD-breedte, staand 720).
    // Een miniatuur (bijv. gekopieerd uit Google Afbeeldingen) ziet er op een kaartje goed uit, maar wordt groot wazig.
    function checkRes(m) {
        const warn = m.closest('.edmedia')?.querySelector('.reswarn');
        const [nw, nh] = natural(m);
        if (!warn || !nw || !nh) return;
        const vertical = !!m.closest('.thumb.v');
        const a = vertical ? 9 / 16 : 16 / 9;
        const wider = nw / nh > a;
        const full = m.classList.contains('whole') ? (wider ? nw : nh * a) : (wider ? nh * a : nw);
        const z = m.classList.contains('whole') ? 1 : num(m.dataset.z, 1);
        const min = vertical ? 720 : 1280;
        if (full / z >= min) { delete warn.dataset.res; delete warn.dataset.zoomed; return; }
        // Is het beeld zelf groot genoeg en komt het tekort alleen door het inzoomen? Dan zeggen we dat.
        const zoomed = full >= min;
        warn.dataset.res = zoomed ? `${nw} × ${nh} px → ${Math.round(full / z)} px` : `${nw} × ${nh} px`;
        if (zoomed) warn.dataset.zoomed = ''; else delete warn.dataset.zoomed;
    }
    document.addEventListener('load', e => { if (e.target.matches?.(CROP)) checkRes(e.target); }, true);
    document.addEventListener('loadedmetadata', e => { if (e.target.matches?.(CROP)) checkRes(e.target); }, true);

    function initSheet(sheet, bridge) {
        disposeSheet(sheet);

        const commit = (m, p) => {
            const id = frameOf(m);
            if (id) bridge.invokeMethodAsync('Reframe', id, round(p.x), round(p.y), round(p.z));
        };

        const onPointerDown = e => {
            const m = e.target.closest?.(CROP);
            if (!m || m.classList.contains('whole') || e.button !== 0) return;
            const [nw, nh] = natural(m);
            if (!nw || !nh) return;
            e.preventDefault();
            try { m.setPointerCapture(e.pointerId); } catch { /* blijft werken, alleen zonder vangen buiten het beeld */ }
            const start = readPlace(m), sx = e.clientX, sy = e.clientY;
            // offsetWidth = maat zonder transform (de zoom zelf telt hier niet mee).
            const cw = m.offsetWidth, ch = m.offsetHeight, s = Math.max(cw / nw, ch / nh);
            const ox = nw * s * start.z - cw, oy = nh * s * start.z - ch;
            let p = start;
            m.dataset.panning = '';
            const move = ev => {
                p = {
                    x: ox > .5 ? round(clamp(start.x - (ev.clientX - sx) / ox * 100, 0, 100)) : start.x,
                    y: oy > .5 ? round(clamp(start.y - (ev.clientY - sy) / oy * 100, 0, 100)) : start.y,
                    z: start.z,
                };
                place(m, p);
            };
            const up = () => {
                m.removeEventListener('pointermove', move);
                m.removeEventListener('pointerup', up);
                m.removeEventListener('pointercancel', up);
                delete m.dataset.panning;
                if (p.x !== start.x || p.y !== start.y) commit(m, p);
            };
            m.addEventListener('pointermove', move);
            m.addEventListener('pointerup', up);
            m.addEventListener('pointercancel', up);
        };

        const zoomTarget = el => el.closest('.edmedia')?.querySelector('.thumb > img:not(.whole), .thumb > video:not(.whole)');
        const onZoomInput = e => {
            if (!e.target.matches?.('.cropzoom')) return;
            const m = zoomTarget(e.target);
            if (m) place(m, { ...readPlace(m), z: round(clamp(+e.target.value, 1, 4)) });
        };
        const onZoomChange = e => {
            if (!e.target.matches?.('.cropzoom')) return;
            const m = zoomTarget(e.target);
            if (m) commit(m, readPlace(m));
        };
        let wheelTimer;
        const onWheel = e => {
            if (!e.ctrlKey) return; // gewoon scrollen blijft scrollen; Ctrl+scrollen en knijpen (trackpad) zoomen
            const m = e.target.closest?.(CROP);
            if (!m || m.classList.contains('whole')) return;
            e.preventDefault();
            const p = readPlace(m);
            p.z = round(clamp(p.z * Math.exp(-e.deltaY * .01), 1, 4));
            place(m, p);
            const range = m.closest('.edmedia')?.querySelector('.cropzoom');
            if (range) range.value = p.z;
            clearTimeout(wheelTimer);
            wheelTimer = setTimeout(() => commit(m, readPlace(m)), 250);
        };
        // "Vullen"/"Hele beeld" wisselen verandert alleen de class: dan opnieuw de resolutie bekijken.
        const watcher = new MutationObserver(list => {
            for (const r of list) if (r.target.matches?.(CROP)) checkRes(r.target);
        });
        watcher.observe(sheet, { subtree: true, attributes: true, attributeFilter: ['class', 'data-z'] });

        sheet.addEventListener('pointerdown', onPointerDown);
        sheet.addEventListener('input', onZoomInput);
        sheet.addEventListener('change', onZoomChange);
        sheet.addEventListener('wheel', onWheel, { passive: false });
        const disposeCrop = () => {
            sheet.removeEventListener('pointerdown', onPointerDown);
            sheet.removeEventListener('input', onZoomInput);
            sheet.removeEventListener('change', onZoomChange);
            sheet.removeEventListener('wheel', onWheel);
            watcher.disconnect();
            clearTimeout(wheelTimer);
        };

        let dragId = null;
        let over = null;
        const clearOver = () => { over?.classList.remove('dropping', 'dropbefore', 'dropafter'); over = null; };

        const onDragStart = e => {
            const fig = e.target.closest?.('[data-frame][draggable="true"]');
            if (!fig) return;
            dragId = fig.dataset.frame;
            e.dataTransfer.effectAllowed = 'move';
            e.dataTransfer.setData(FRAME_TYPE, dragId);
            fig.classList.add('dragging');
        };
        const onDragEnd = e => {
            e.target.closest?.('[data-frame]')?.classList.remove('dragging');
            dragId = null;
            clearOver();
        };
        const onDragOver = e => {
            const types = [...e.dataTransfer.types];
            const internal = types.includes(FRAME_TYPE);
            const external = types.includes('Files') || types.includes('text/uri-list');
            if (!internal && !external) return;
            const t = targetOf(e.target);
            if (!t) return;
            e.preventDefault();
            e.dataTransfer.dropEffect = internal ? 'move' : 'copy';
            if (over !== t.el) { clearOver(); over = t.el; }
            if (internal) {
                const r = t.el.getBoundingClientRect();
                const after = e.clientX > r.left + r.width / 2;
                t.el.classList.toggle('dropafter', after);
                t.el.classList.toggle('dropbefore', !after);
            } else {
                t.el.classList.add('dropping');
            }
        };
        const onDragLeave = e => {
            if (over && !over.contains(e.relatedTarget)) clearOver();
        };
        const onDrop = async e => {
            const t = targetOf(e.target);
            const after = over?.classList.contains('dropafter');
            clearOver();
            if (!t) return;
            e.preventDefault();
            const moving = e.dataTransfer.getData(FRAME_TYPE);
            if (moving) {
                if (moving === t.frameId) return;
                const from = +sheet.querySelector(`[data-frame="${moving}"]`)?.dataset.index;
                let to = t.frameId === null ? 9999 : t.index + (after ? 1 : 0);
                if (from < to) to -= 1;
                await bridge.invokeMethodAsync('MoveFrame', moving, to);
                return;
            }
            if (e.dataTransfer.files.length) return sendFiles(bridge, t.frameId, e.dataTransfer.files);
            const url = (e.dataTransfer.getData('text/uri-list') || '').split('\n').find(l => isUrl(l));
            if (url) await bridge.invokeMethodAsync('MediaAdded', t.frameId, url.trim(), isVideoUrl(url), 'link');
        };
        const onPaste = async e => {
            if (e.target.closest?.('.ndoc')) return; // plakken in een notitie hoort bij de notitie
            const files = [...(e.clipboardData?.files || [])];
            const selected = sheet.querySelector('[data-frame][data-selected]')?.dataset.frame ?? null;
            if (files.length) {
                e.preventDefault();
                return sendFiles(bridge, selected, files);
            }
            const tag = (e.target.tagName || '').toLowerCase();
            if (tag === 'input' || tag === 'textarea' || e.target.isContentEditable) return;
            const text = e.clipboardData?.getData('text') || '';
            if (isUrl(text)) {
                e.preventDefault();
                await bridge.invokeMethodAsync('MediaAdded', selected, text.trim(), isVideoUrl(text), 'link');
            }
        };

        sheet.addEventListener('dragstart', onDragStart);
        sheet.addEventListener('dragend', onDragEnd);
        sheet.addEventListener('dragover', onDragOver);
        sheet.addEventListener('dragleave', onDragLeave);
        sheet.addEventListener('drop', onDrop);
        document.addEventListener('paste', onPaste);
        sheets.set(sheet, () => {
            disposeCrop();
            sheet.removeEventListener('dragstart', onDragStart);
            sheet.removeEventListener('dragend', onDragEnd);
            sheet.removeEventListener('dragover', onDragOver);
            sheet.removeEventListener('dragleave', onDragLeave);
            sheet.removeEventListener('drop', onDrop);
            document.removeEventListener('paste', onPaste);
        });
    }

    function disposeSheet(sheet) {
        sheets.get(sheet)?.();
        sheets.delete(sheet);
    }

    // Een bestand dat naast het vel valt, mag de pagina niet vervangen.
    window.addEventListener('dragover', e => { if ([...e.dataTransfer.types].includes('Files')) e.preventDefault(); });
    window.addEventListener('drop', e => { if ([...e.dataTransfer.types].includes('Files')) e.preventDefault(); });

    async function copy(text) {
        try { await navigator.clipboard.writeText(text); return true; } catch { return false; }
    }

    function scrollToFrame(id) {
        document.querySelector(`[data-frame="${id}"]`)?.scrollIntoView({ behavior: 'smooth', block: 'center' });
    }

    return { pickFiles, initSheet, disposeSheet, copy, scrollToFrame };
})();
