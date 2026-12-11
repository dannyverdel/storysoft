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

    function initSheet(sheet, bridge) {
        disposeSheet(sheet);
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
