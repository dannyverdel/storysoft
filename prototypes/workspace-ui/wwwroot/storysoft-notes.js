// PROTOTYPE — teksteditor voor notities en concepten (zie Components/Shared/NotesEditor.razor).
// Bewust zonder bibliotheek: contenteditable + document.execCommand. execCommand heet "verouderd", maar werkt in alle
// browsers en geeft ongedaan maken (Ctrl+Z) gratis. Voor het echte product: een editor als Tiptap of Lexical,
// en opschonen op de server (hier gebeurt dat alleen in de browser).
window.storysoft.notes = (() => {
    const editors = new Map(); // root-element -> toestand

    // ── Opschonen: alleen deze opmaak mag erin en gaat mee naar de opslag. ──────
    const BLOCK = { P: 'p', DIV: 'p', H1: 'h2', H2: 'h2', H3: 'h3', H4: 'h3', H5: 'h3', H6: 'h3', BLOCKQUOTE: 'blockquote', UL: 'ul', OL: 'ol', LI: 'li' };
    const INLINE = { B: 'strong', STRONG: 'strong', I: 'em', EM: 'em', U: 'u', S: 's', STRIKE: 's', BR: 'br', A: 'a' };
    const DROP = new Set(['SCRIPT', 'STYLE', 'IFRAME', 'OBJECT', 'EMBED', 'TEMPLATE', 'NOSCRIPT', 'HEAD', 'TITLE', 'META', 'LINK',
        'IMG', 'PICTURE', 'VIDEO', 'AUDIO', 'CANVAS', 'SVG', 'MATH', 'INPUT', 'BUTTON', 'SELECT', 'TEXTAREA', 'FORM']);

    function copyClean(from, to) {
        for (const n of from.childNodes) {
            if (n.nodeType === Node.TEXT_NODE) { to.append(n.nodeValue); continue; }
            if (n.nodeType !== Node.ELEMENT_NODE) continue;
            const tag = n.tagName.toUpperCase();
            if (DROP.has(tag)) continue;
            const name = BLOCK[tag] || INLINE[tag];
            const href = name === 'a' ? (n.getAttribute('href') || '').trim() : '';
            if (!name || (name === 'a' && !/^(https?:|mailto:)/i.test(href))) { copyClean(n, to); continue; }
            const el = document.createElement(name);
            if (name === 'ul' && n.classList.contains('todo')) el.className = 'todo';
            if (name === 'li' && n.hasAttribute('data-done')) el.setAttribute('data-done', '');
            if (name === 'a') { el.setAttribute('href', href); el.rel = 'noopener noreferrer'; el.target = '_blank'; }
            if (name !== 'br') copyClean(n, el);
            to.append(el);
        }
    }

    // Een <template> voert niets uit (geen scripts, geen onerror van plaatjes): veilig om vreemde HTML in te lezen.
    function clean(html) {
        const t = document.createElement('template');
        t.innerHTML = html || '';
        const out = document.createElement('div');
        copyClean(t.content, out);
        return out;
    }

    const isEmpty = el => !el.textContent.trim() && !el.querySelector('li, h2, h3, blockquote');
    const serialize = doc => { const out = clean(doc.innerHTML); return isEmpty(out) ? '' : out.innerHTML; };

    // Na slepen van opgemaakte tekst zet de browser soms losse stijlen in de tekst: die halen we weg.
    function tidy(doc) {
        doc.querySelectorAll('[style]').forEach(el => el.removeAttribute('style'));
        doc.querySelectorAll('span, font').forEach(el => el.replaceWith(...el.childNodes));
    }

    // ── Waar staat de cursor? ────────────────────────────────────────────────
    const elementOf = n => (n?.nodeType === Node.TEXT_NODE ? n.parentNode : n);
    function blockOf(node, doc) {
        for (let n = elementOf(node); n && n !== doc; n = n.parentNode) {
            if (/^(P|DIV|H2|H3|BLOCKQUOTE|LI)$/.test(n.tagName)) return n;
        }
        return doc;
    }
    function listOf(node, doc) {
        for (let n = elementOf(node); n && n !== doc; n = n.parentNode) {
            if (n.tagName === 'UL' || n.tagName === 'OL') return n;
        }
        return null;
    }
    const isTodo = li => li?.tagName === 'LI' && li.parentNode?.classList?.contains('todo');
    function caretIn(el) {
        const r = document.createRange();
        r.setStart(el, 0);
        r.collapse(true);
        const s = getSelection();
        s.removeAllRanges();
        s.addRange(r);
    }
    // Nieuwe lege alinea na een blok (kop, citaat, lijst), cursor erin.
    function paragraphAfter(block) {
        const p = document.createElement('p');
        p.append(document.createElement('br'));
        block.after(p);
        caretIn(p);
        return p;
    }
    const textBefore = (block, sel) => {
        const r = document.createRange();
        r.setStart(block, 0);
        r.setEnd(sel.anchorNode, sel.anchorOffset);
        return r;
    };

    // ── Opmaak toepassen (werkbalk en sneltoetsen) ───────────────────────────
    function format(st, cmd) {
        const { doc } = st;
        const sel = getSelection();
        if (!sel.rangeCount || !doc.contains(sel.anchorNode)) {
            doc.focus();
            sel.selectAllChildren(doc);
            sel.collapseToEnd();
        }
        const block = () => blockOf(getSelection().anchorNode, doc);
        const list = () => listOf(getSelection().anchorNode, doc);
        // Tekst los in het veld (bv. na alles wissen): eerst een gewone alinea van maken, zodat opmaak nooit het
        // veld zelf raakt.
        if (block() === doc) document.execCommand('formatBlock', false, 'p');
        const plain = () => { if (/^(H2|H3|BLOCKQUOTE)$/.test(block().tagName)) document.execCommand('formatBlock', false, 'p'); };
        const unlist = () => { const l = list(); if (l) document.execCommand(l.tagName === 'OL' ? 'insertOrderedList' : 'insertUnorderedList'); };
        // Nieuwe lijst. Op een lege regel bouwen we hem zelf: Chrome zet hem daar anders bínnen de lege alinea.
        const makeList = (tag, todo) => {
            plain();
            const b = block();
            if (b !== doc && /^(P|DIV)$/.test(b.tagName) && !b.textContent.trim()) {
                const l = document.createElement(tag);
                if (todo) l.className = 'todo';
                const li = document.createElement('li');
                li.append(document.createElement('br'));
                l.append(li);
                b.replaceWith(l);
                caretIn(li);
                return;
            }
            document.execCommand(tag === 'ul' ? 'insertUnorderedList' : 'insertOrderedList');
            if (todo) list()?.classList.add('todo');
        };

        switch (cmd) {
            case 'bold':
            case 'italic':
                document.execCommand(cmd);
                break;
            case 'h2':
            case 'h3':
            case 'quote': {
                const tag = cmd === 'quote' ? 'BLOCKQUOTE' : cmd.toUpperCase();
                unlist();
                document.execCommand('formatBlock', false, block().tagName === tag ? 'p' : tag.toLowerCase());
                break;
            }
            case 'ul': {
                const l = list();
                if (l?.classList.contains('todo')) { l.classList.remove('todo'); break; } // takenlijst wordt gewone opsomming
                if (l?.tagName === 'UL') { unlist(); break; }
                if (l) { document.execCommand('insertUnorderedList'); break; } // genummerd wordt opsomming
                makeList('ul', false);
                break;
            }
            case 'ol': {
                const l = list();
                if (l) { document.execCommand('insertOrderedList'); break; } // uit, of opsomming wordt genummerd
                makeList('ol', false);
                break;
            }
            case 'todo': {
                const l = list();
                if (l?.classList.contains('todo')) { unlist(); break; }
                if (l?.tagName === 'UL') { l.classList.add('todo'); break; }
                if (l) { document.execCommand('insertUnorderedList'); list()?.classList.add('todo'); break; }
                makeList('ul', true);
                break;
            }
        }
        changed(st);
        refresh(st);
    }

    // Typ aan het begin van een regel een teken en een spatie, zoals in Notion. (Ctrl+Z zet het teken terug.)
    const SHORTCUTS = { '#': 'h2', '##': 'h3', '-': 'ul', '*': 'ul', '1.': 'ol', '[]': 'todo', '[ ]': 'todo', '>': 'quote' };

    // Op de ingevoerde tekst (niet op de spatietoets), zodat het ook werkt met mobiele toetsenborden en dicteren.
    function shortcut(e, st) {
        if (e.inputType !== 'insertText' || (e.data !== ' ' && e.data !== '\u00a0')) return false;
        const sel = getSelection();
        if (!sel.rangeCount || !sel.isCollapsed) return false;
        const block = blockOf(sel.anchorNode, st.doc);
        if (!/^(P|DIV)$/.test(block.tagName) && block !== st.doc) return false;
        const r = textBefore(block, sel);
        const typed = r.toString().replace(/\u00a0/g, ' ');
        const cmd = SHORTCUTS[typed.slice(0, -1)];
        if (!cmd) return false;
        // Net na de invoer, niet erin: een opmaakopdracht binnen een lopende invoer slaat de browser soms over.
        queueMicrotask(() => {
            const s = getSelection();
            s.removeAllRanges();
            s.addRange(r);
            document.execCommand('delete');
            format(st, cmd);
        });
        return true;
    }

    function onKeyDown(e, st) {
        const { doc } = st;
        const sel = getSelection();
        if (!sel.rangeCount) return;
        const block = blockOf(sel.anchorNode, doc);

        // Ctrl+Enter vinkt een taak af (of weer aan).
        if (e.key === 'Enter' && (e.ctrlKey || e.metaKey)) {
            if (isTodo(block)) { e.preventDefault(); block.toggleAttribute('data-done'); changed(st); }
            return;
        }
        const plainEnter = e.key === 'Enter' && !e.shiftKey && !e.altKey && sel.isCollapsed;
        // Enter op een lege laatste regel van een lijst: uit de lijst, verder met gewone tekst.
        if (plainEnter && block.tagName === 'LI' && !block.textContent.trim() && !block.nextElementSibling && block.parentNode.parentNode === doc) {
            e.preventDefault();
            const l = block.parentNode;
            block.remove();
            paragraphAfter(l);
            if (!l.children.length) l.remove();
            changed(st);
            return;
        }
        // Enter aan het eind van een kop of citaat: daarna gewone tekst (zoals in Notion).
        if (plainEnter && /^(H2|H3|BLOCKQUOTE)$/.test(block.tagName) && block.parentNode === doc) {
            const r = document.createRange();
            r.setStart(sel.anchorNode, sel.anchorOffset);
            r.setEndAfter(block.lastChild ?? block);
            if (!r.toString()) {
                e.preventDefault();
                paragraphAfter(block);
                changed(st);
                return;
            }
        }
        // Nieuwe taak na een afgevinkte taak: niet meteen ook afgevinkt.
        if (e.key === 'Enter' && isTodo(block)) {
            setTimeout(() => {
                const now = blockOf(getSelection().anchorNode, doc);
                if (now !== block && isTodo(now)) now.removeAttribute('data-done');
            });
            return;
        }
        // Backspace aan het begin van een kop of citaat: terug naar gewone tekst.
        if (e.key === 'Backspace' && sel.isCollapsed && /^(H2|H3|BLOCKQUOTE)$/.test(block.tagName) && textBefore(block, sel).toString() === '') {
            e.preventDefault();
            document.execCommand('formatBlock', false, 'p');
            changed(st);
            return;
        }
        // Tab in een lijst: inspringen.
        if (e.key === 'Tab' && listOf(sel.anchorNode, doc)) {
            e.preventDefault();
            document.execCommand(e.shiftKey ? 'outdent' : 'indent');
        }
    }

    // Plakken: alleen de tekst (opmaak uit Word of een website past hier niet). Afbeeldingen horen niet in notities.
    function onPaste(e) {
        e.preventDefault();
        e.stopPropagation(); // niet ook als foto of link op het storyboard terechtkomen
        const text = e.clipboardData?.getData('text/plain') || '';
        if (text) document.execCommand('insertText', false, text.replace(/\r\n?/g, '\n'));
    }

    // Klik op het vakje voor een taak: afvinken.
    function onClick(e, st) {
        const li = e.target.closest?.('ul.todo > li');
        if (!li || !st.doc.contains(li)) return;
        if (e.clientX - li.getBoundingClientRect().left > 26) return;
        e.preventDefault();
        li.toggleAttribute('data-done');
        changed(st);
    }

    function refresh(st) {
        const sel = getSelection();
        if (!sel.rangeCount || !st.doc.contains(sel.anchorNode)) return;
        const block = blockOf(sel.anchorNode, st.doc);
        const list = listOf(sel.anchorNode, st.doc);
        const todo = !!list?.classList.contains('todo');
        const on = {
            h2: block.tagName === 'H2', h3: block.tagName === 'H3', quote: block.tagName === 'BLOCKQUOTE',
            // Uit de opmaak zelf, niet uit de weergave (een citaat is schuin, maar niet "cursief").
            bold: !!elementOf(sel.anchorNode).closest('strong, b'), italic: !!elementOf(sel.anchorNode).closest('em, i'),
            ul: list?.tagName === 'UL' && !todo, ol: list?.tagName === 'OL', todo,
        };
        for (const b of st.tools) b.setAttribute('aria-pressed', on[b.dataset.cmd] ? 'true' : 'false');
    }
    document.addEventListener('selectionchange', () => editors.forEach(refresh));

    // ── Bewaren: na een korte pauze, of meteen als je het veld verlaat. ─────────
    const placeholder = st => st.doc.toggleAttribute('data-empty', isEmpty(st.doc));

    function changed(st) {
        st.root.dataset.dirty = '';
        placeholder(st);
        clearTimeout(st.timer);
        st.timer = setTimeout(() => save(st), 600);
    }

    function save(st) {
        clearTimeout(st.timer);
        st.timer = 0;
        delete st.root.dataset.dirty;
        const html = serialize(st.doc);
        if (html === st.sent) return;
        st.sent = html;
        st.ref.invokeMethodAsync('Changed', html).catch(() => { });
    }

    function load(st, html) {
        st.sent = html || '';
        const out = clean(html);
        // Leeg veld: begin met een lege alinea, zodat de eerste regel net zo werkt als elke andere regel.
        if (isEmpty(out)) out.innerHTML = '<p><br></p>';
        st.doc.replaceChildren(...out.childNodes);
        delete st.root.dataset.dirty;
        placeholder(st);
    }

    function init(root, ref, html) {
        dispose(root);
        document.execCommand('defaultParagraphSeparator', false, 'p');
        document.execCommand('styleWithCSS', false, false);
        const doc = root.querySelector('.ndoc');
        const st = { root, ref, doc, tools: [...root.querySelectorAll('[data-cmd]')], sent: '', timer: 0, off: [] };
        const on = (el, type, fn) => { el.addEventListener(type, fn); st.off.push(() => el.removeEventListener(type, fn)); };
        const hasFiles = e => [...(e.dataTransfer?.types || [])].includes('Files');

        load(st, html);
        on(doc, 'input', e => {
            if (e.inputType === 'insertFromDrop') tidy(doc);
            if (!shortcut(e, st)) changed(st);
        });
        on(doc, 'keydown', e => onKeyDown(e, st));
        on(doc, 'paste', onPaste);
        on(doc, 'click', e => onClick(e, st));
        on(doc, 'blur', () => { if (st.timer) save(st); });
        on(doc, 'dragover', e => { if (hasFiles(e)) { e.preventDefault(); e.dataTransfer.dropEffect = 'none'; } });
        on(doc, 'drop', e => { if (hasFiles(e)) { e.preventDefault(); e.stopPropagation(); } });
        const bar = root.querySelector('.ntools');
        on(bar, 'mousedown', e => { if (e.target.closest('[data-cmd]')) e.preventDefault(); }); // selectie in de tekst laten staan
        on(bar, 'click', e => { const b = e.target.closest('[data-cmd]'); if (b) format(st, b.dataset.cmd); });
        editors.set(root, st);
    }

    // Nieuwe inhoud van buitenaf. force = ander document; anders alleen als je er niet in aan het typen bent.
    function set(root, html, force) {
        const st = editors.get(root);
        if (!st) return;
        if (!force && (document.activeElement === st.doc || st.timer)) return;
        clearTimeout(st.timer);
        st.timer = 0;
        load(st, html);
    }

    function dispose(root) {
        const st = editors.get(root);
        if (!st) return;
        if (st.timer) save(st);
        st.off.forEach(off => off());
        editors.delete(root);
    }

    // Alleen lezen (deellink): ook hier eerst door het filter, nooit ruwe HTML in de pagina.
    function render(el, html) {
        el.replaceChildren(...clean(html).childNodes);
    }

    return { init, set, dispose, render };
})();
