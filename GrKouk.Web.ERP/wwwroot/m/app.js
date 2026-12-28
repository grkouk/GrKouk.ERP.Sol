// Phone app for entering supplier payments. Plain JavaScript on purpose: the site is served
// over plain HTTP, so there is no service worker to cache a larger framework download.
(function () {
    'use strict';

    // Resolves to <site root>/api/ from both /m/ and /m/index.html.
    var API = new URL('../api/', location.href).href;
    var HEALTH = new URL('../health', location.href).href;
    var REQUEST_TIMEOUT_MS = 30000;
    var PING_TIMEOUT_MS = 8000;
    var PING_INTERVAL_MS = 30000;
    var MAX_SUPPLIER_ROWS = 60;

    var KEY = {
        access: 'mp.accessToken',
        refresh: 'mp.refreshToken',
        company: 'mp.companyCode',
        cfAccount: 'mp.cfAccountId'
    };

    function $(id) { return document.getElementById(id); }

    // ---------- storage ----------

    var store = {
        get: function (k) {
            try { return localStorage.getItem(k); } catch (e) { return null; }
        },
        set: function (k, v) {
            try {
                if (v === null || v === undefined) localStorage.removeItem(k);
                else localStorage.setItem(k, String(v));
            } catch (e) { /* private mode: the app still works for this session */ }
        }
    };

    // ---------- small helpers ----------

    // The server may answer in camelCase or PascalCase depending on serializer settings.
    function camel(v) {
        if (Array.isArray(v)) return v.map(camel);
        if (v && typeof v === 'object') {
            var o = {};
            Object.keys(v).forEach(function (k) {
                o[k.charAt(0).toLowerCase() + k.slice(1)] = camel(v[k]);
            });
            return o;
        }
        return v;
    }

    function el(tag, className, text) {
        var e = document.createElement(tag);
        if (className) e.className = className;
        if (text !== undefined && text !== null) e.textContent = text;
        return e;
    }

    function pad2(n) { return n < 10 ? '0' + n : String(n); }

    function isoDate(d) {
        return d.getFullYear() + '-' + pad2(d.getMonth() + 1) + '-' + pad2(d.getDate());
    }

    function todayIso() { return isoDate(new Date()); }

    function monthStartIso() {
        var d = new Date();
        return isoDate(new Date(d.getFullYear(), d.getMonth(), 1));
    }

    // "2026-11-12T00:00:00" -> "12/11/2026", by slicing so no time zone shift can occur.
    function displayDate(iso) {
        if (!iso) return '';
        return String(iso).slice(0, 10).split('-').reverse().join('/');
    }

    var moneyFormat = new Intl.NumberFormat('el-GR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

    function money(n) { return moneyFormat.format(Number(n) || 0) + ' €'; }

    // Accepts "12,50" or "12.50". Thousands separators are rejected rather than guessed at,
    // because "1.250" is ambiguous between 1250 and 1.25.
    function parseAmount(text) {
        var t = String(text || '').replace(/\s/g, '');
        if (!/^\d+([.,]\d{1,2})?$/.test(t)) return null;
        return Number(t.replace(',', '.'));
    }

    function amountText(n) {
        return (Math.round(Number(n) * 100) / 100).toFixed(2).replace('.', ',');
    }

    // Accent- and case-insensitive Greek matching.
    function fold(s) {
        return String(s || '')
            .normalize('NFD')
            .replace(/[̀-ͯ]/g, '')
            .toLowerCase()
            .replace(/ς/g, 'σ');
    }

    // Same key-position table as the server's KeyboardTransliterator: text typed with the wrong
    // keyboard layout still finds the name ("isaa" finds ΙΣΑΑΚ, "ψοψα" finds COCA).
    var EN_KEYS = 'abcdefghijklmnopqrstuvwxyz';
    var GR_KEYS = 'αβψδεφγηιξκλμνοπ;ρστθωςχυζ';

    function swapKeyboard(text) {
        var s = String(text || '').normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase();
        var out = '';
        for (var i = 0; i < s.length; i++) {
            var ch = s.charAt(i);
            var en = EN_KEYS.indexOf(ch);
            var gr = GR_KEYS.indexOf(ch);
            out += en >= 0 ? GR_KEYS.charAt(en) : gr >= 0 ? EN_KEYS.charAt(gr) : ch;
        }
        return out;
    }

    // crypto.randomUUID needs HTTPS; getRandomValues works on plain HTTP too.
    function newKey() {
        var bytes = new Uint8Array(16);
        if (window.crypto && crypto.getRandomValues) {
            crypto.getRandomValues(bytes);
        } else {
            for (var i = 0; i < bytes.length; i++) bytes[i] = Math.floor(Math.random() * 256);
        }
        return Array.prototype.map.call(bytes, function (b) { return ('0' + b.toString(16)).slice(-2); }).join('');
    }

    var toastTimer = null;

    function toast(message, kind) {
        var t = $('toast');
        t.textContent = message;
        t.className = 'toast' + (kind ? ' ' + kind : '');
        t.hidden = false;
        clearTimeout(toastTimer);
        toastTimer = setTimeout(function () { t.hidden = true; }, kind === 'bad' ? 6000 : 2500);
    }

    function showError(id, message) {
        var e = $(id);
        e.textContent = message || '';
        e.hidden = !message;
    }

    // ---------- API access ----------

    function SessionExpired() { this.message = 'Η σύνδεση έληξε. Συνδεθείτε ξανά.'; }

    function fetchWithTimeout(url, options) {
        var controller = new AbortController();
        var timer = setTimeout(function () { controller.abort(); }, REQUEST_TIMEOUT_MS);
        options = options || {};
        options.signal = controller.signal;
        options.cache = 'no-store';
        return fetch(url, options).then(
            function (r) {
                clearTimeout(timer);
                // Only a success proves it is the ERP. Something else can sit on the same address
                // while the ERP is stopped (macOS AirPlay answers 403 on port 5000).
                if (r.ok) setServer('on');
                return r;
            },
            function () {
                clearTimeout(timer);
                setServer('off');
                throw new Error(NO_SERVER);
            });
    }

    // ---------- server status ----------

    var SERVER_TEXT = {
        on: 'Ο διακομιστής είναι διαθέσιμος',
        warn: 'Ο διακομιστής απαντά, αλλά αναφέρει πρόβλημα',
        off: 'Δεν υπάρχει σύνδεση με τον διακομιστή',
        unknown: 'Έλεγχος σύνδεσης…'
    };

    // Shown as a coloured strip in place of the address while the server cannot be used.
    var SERVER_STRIP = {
        off: 'Εκτός σύνδεσης — δεν αποθηκεύονται πληρωμές',
        warn: 'Πρόβλημα στον διακομιστή — δεν αποθηκεύονται πληρωμές'
    };

    var serverStatus = 'unknown';

    function serverDown() { return serverStatus === 'off' || serverStatus === 'warn'; }

    function setServer(status) {
        serverStatus = status;
        var marks = document.querySelectorAll('.server');
        for (var i = 0; i < marks.length; i++) {
            marks[i].className = 'server' + (status === 'unknown' ? '' : ' ' + status);
            marks[i].title = SERVER_TEXT[status];
            marks[i].setAttribute('aria-label', location.host + ': ' + SERVER_TEXT[status]);
            marks[i].querySelector('.msg').textContent = SERVER_STRIP[status] || '';
        }
        refreshButtons();
    }

    var NO_SERVER = 'Δεν υπάρχει σύνδεση με τον διακομιστή.';
    var checkInFlight = null;

    // /health needs no login and also checks the database, so green means payments can be saved.
    // The body is read too: only the ERP answers "Healthy"/"Unhealthy", so another program
    // listening on the same address counts as "no server". Resolves to 'on', 'warn' or 'off'.
    function checkServer() {
        if (!checkInFlight) {
            var controller = new AbortController();
            var timer = setTimeout(function () { controller.abort(); }, PING_TIMEOUT_MS);
            checkInFlight = fetch(HEALTH, { cache: 'no-store', signal: controller.signal })
                .then(function (r) {
                    return r.text().then(function (body) {
                        if (r.ok && /^(Healthy|Degraded)/.test(body)) return 'on';
                        if (r.status === 503 && /^Unhealthy/.test(body)) return 'warn';
                        return 'off';
                    });
                })
                .catch(function () { return 'off'; })
                .then(function (status) {
                    clearTimeout(timer);
                    checkInFlight = null;
                    setServer(status);
                    return status;
                });
        }
        return checkInFlight;
    }

    function pingServer() {
        if (!document.hidden) checkServer();
    }

    function startServerWatch() {
        var hosts = document.querySelectorAll('.server .host');
        for (var i = 0; i < hosts.length; i++) hosts[i].textContent = location.host;
        // Tapping the line checks again at once, so a wrong "offline" never has to be waited out.
        var marks = document.querySelectorAll('.server');
        for (var j = 0; j < marks.length; j++) marks[j].addEventListener('click', checkServer);
        setServer('unknown');
        pingServer();
        setInterval(pingServer, PING_INTERVAL_MS);
        document.addEventListener('visibilitychange', pingServer);
        window.addEventListener('online', pingServer);
        window.addEventListener('offline', function () { setServer('off'); });
    }

    function tokenExpiresSoon(token) {
        try {
            var payload = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
            return JSON.parse(atob(payload)).exp * 1000 - Date.now() < 60000;
        } catch (e) {
            return true;
        }
    }

    // The server's refresh tokens are single-use, so concurrent callers must share one refresh.
    var refreshInFlight = null;

    function refreshTokens() {
        if (!refreshInFlight) {
            refreshInFlight = (async function () {
                var access = store.get(KEY.access);
                var refresh = store.get(KEY.refresh);
                if (!access || !refresh) return false;
                var r = await fetchWithTimeout(API + 'auth/refresh', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ token: access, refreshToken: refresh })
                });
                // Not the ERP answering: keep the session instead of signing the phone out.
                if (!r.ok && (await checkServer()) === 'off') throw new Error(NO_SERVER);
                if (!r.ok) return false;
                var data = camel(await r.json());
                if (!data.accessToken || !data.refreshToken) return false;
                store.set(KEY.access, data.accessToken);
                store.set(KEY.refresh, data.refreshToken);
                return true;
            })();
            refreshInFlight.then(clearRefresh, clearRefresh);
        }
        return refreshInFlight;
    }

    function clearRefresh() { refreshInFlight = null; }

    async function errorText(r) {
        var text = '';
        try { text = await r.text(); } catch (e) { /* ignore */ }
        try {
            var body = camel(JSON.parse(text));
            if (body && typeof body === 'object') {
                if (body.error) return String(body.error);
                if (body.title) return String(body.title);
            }
            if (typeof body === 'string') return body;
        } catch (e) { /* not JSON */ }
        if (text && text.length < 300 && text.indexOf('<') < 0) return text;
        return 'Σφάλμα διακομιστή (' + r.status + ').';
    }

    async function api(method, path, body, extraHeaders) {
        var access = store.get(KEY.access);
        if (!access) throw new SessionExpired();
        if (tokenExpiresSoon(access)) {
            if (!(await refreshTokens())) throw new SessionExpired();
            access = store.get(KEY.access);
        }

        function send(token) {
            var headers = { 'Authorization': 'Bearer ' + token, 'Accept': 'application/json' };
            if (body !== undefined && body !== null) headers['Content-Type'] = 'application/json';
            Object.keys(extraHeaders || {}).forEach(function (k) { headers[k] = extraHeaders[k]; });
            return fetchWithTimeout(API + path, {
                method: method,
                headers: headers,
                body: body !== undefined && body !== null ? JSON.stringify(body) : undefined
            });
        }

        var r = await send(access);
        if (r.status === 401) {
            if (!(await refreshTokens())) throw new SessionExpired();
            r = await send(store.get(KEY.access));
            if (r.status === 401) throw new SessionExpired();
        }

        var noPermission = 'Ο χρήστης δεν έχει δικαίωμα για αυτή την ενέργεια (απαιτείται ρόλος Admin).';
        // A refusal may come from another program on the address, not from the ERP.
        if (!r.ok && (await checkServer()) === 'off') throw new Error(NO_SERVER);
        if (r.status === 403) throw new Error(noPermission);
        if (!r.ok) throw new Error(await errorText(r));
        if (r.status === 204) return null;

        var text = await r.text();
        if (!text) return null;
        try {
            return camel(JSON.parse(text));
        } catch (e) {
            // A refused request can be redirected to the site's HTML "access denied" page.
            throw new Error(noPermission);
        }
    }

    function query(params) {
        return Object.keys(params)
            .filter(function (k) { return params[k] !== null && params[k] !== undefined && params[k] !== ''; })
            .map(function (k) { return encodeURIComponent(k) + '=' + encodeURIComponent(params[k]); })
            .join('&');
    }

    // ---------- state ----------

    var state = {
        companies: [],      // { code, name }
        suppliers: [],      // { erpId, name, taxNumber, busCode, folded }
        supplier: null,     // selected { erpId, name }
        editing: null,      // the loaded payment when editing, null for a new one
        saveKey: newKey(),  // one key per new payment; reused on retry so a retry cannot duplicate
        listLoaded: false,
        balanceSeq: 0,
        listSeq: 0,
        dataSeq: 0
    };

    function companyCode() { return $('companySelect').value; }

    // ---------- views ----------

    function showLogin(message) {
        $('mainView').hidden = true;
        $('supplierPicker').hidden = true;
        $('loginView').hidden = false;
        showError('loginError', message || '');
        $('loginPass').value = '';
    }

    function handleError(e, errorId) {
        if (e instanceof SessionExpired) {
            store.set(KEY.access, null);
            store.set(KEY.refresh, null);
            showLogin(e.message);
            return;
        }
        var message = (e && e.message) || 'Άγνωστο σφάλμα.';
        if (errorId) showError(errorId, message);
        else toast(message, 'bad');
    }

    var TABS = {
        form: { tab: 'formTab', button: 'tabFormBtn' },
        list: { tab: 'listTab', button: 'tabListBtn' },
        price: { tab: 'priceTab', button: 'tabPriceBtn' }
    };

    function showTab(name) {
        Object.keys(TABS).forEach(function (k) {
            $(TABS[k].tab).hidden = k !== name;
            $(TABS[k].button).classList.toggle('active', k === name);
        });
        // Prices are shown for every shop: the company picker does not apply there. Hidden, not
        // removed, so the bar keeps its layout.
        $('companySelect').style.visibility = name === 'price' ? 'hidden' : '';
        window.scrollTo(0, 0);
        if (name === 'list' && !state.listLoaded) loadList();
        // Fetch the barcode reader now, so it is ready by the time the photo is taken.
        if (name === 'price') loadDecoder().catch(function () { /* reported when a photo is read */ });
    }

    // ---------- login ----------

    async function onLogin(ev) {
        ev.preventDefault();
        showError('loginError', '');
        var btn = $('loginBtn');
        btn.disabled = true;
        try {
            var r = await fetchWithTimeout(API + 'auth/login', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ username: $('loginUser').value.trim(), password: $('loginPass').value })
            });
            if (!r.ok && (await checkServer()) === 'off') throw new Error(NO_SERVER);
            if (r.status === 401) throw new Error('Λάθος όνομα χρήστη ή κωδικός.');
            if (!r.ok) throw new Error(await errorText(r));
            var data = camel(await r.json());
            if (!data.accessToken || !data.refreshToken) throw new Error('Μη αναμενόμενη απάντηση από τον διακομιστή.');
            store.set(KEY.access, data.accessToken);
            store.set(KEY.refresh, data.refreshToken);
            $('loginPass').value = '';
            await enterApp();
        } catch (e) {
            showError('loginError', (e && e.message) || 'Η σύνδεση απέτυχε.');
        } finally {
            btn.disabled = false;
        }
    }

    // Only this phone is signed out. The server's "revoke all" is deliberately not called:
    // the same ERP user may be signed in on the shop computers.
    function onLogout() {
        store.set(KEY.access, null);
        store.set(KEY.refresh, null);
        showLogin('');
    }

    // ---------- start-up data ----------

    async function enterApp() {
        try {
            state.companies = (await api('GET', 'CashierApi/companies')) || [];
        } catch (e) {
            if (e instanceof SessionExpired) { handleError(e); return; }
            showLogin((e && e.message) || 'Η φόρτωση απέτυχε.');
            return;
        }

        var select = $('companySelect');
        select.textContent = '';
        state.companies.forEach(function (c) {
            var option = el('option', null, c.name ? c.code + ' — ' + c.name : c.code);
            option.value = c.code;
            select.appendChild(option);
        });
        var last = store.get(KEY.company);
        if (last && state.companies.some(function (c) { return c.code === last; })) select.value = last;

        $('loginView').hidden = true;
        $('mainView').hidden = false;
        $('listFrom').value = monthStartIso();
        $('listTo').value = todayIso();
        resetForm();
        showTab('form');
        await loadCompanyData();
    }

    async function loadCompanyData() {
        var code = companyCode();
        var seq = ++state.dataSeq;
        state.suppliers = [];
        state.listLoaded = false;
        if (!code) {
            toast('Δεν βρέθηκαν εταιρείες.', 'bad');
            return;
        }
        store.set(KEY.company, code);
        try {
            var results = await Promise.all([
                api('GET', 'CashierApi/GetErpLookupSuppliers?' + query({ companyCode: code })),
                api('GET', 'CashierApi/cfaccounts?' + query({ companyCode: code }))
            ]);
            if (seq !== state.dataSeq) return;

            state.suppliers = (results[0] || []).map(function (s) {
                return {
                    erpId: s.erpId,
                    name: s.name || '',
                    taxNumber: s.taxNumber || '',
                    busCode: s.busCode || '',
                    folded: fold(s.name)
                };
            });

            var select = $('cfAccount');
            var wanted = select.dataset.wanted || store.get(KEY.cfAccount);
            select.textContent = '';
            (results[1] || []).forEach(function (a) {
                var option = el('option', null, a.name);
                option.value = String(a.id);
                select.appendChild(option);
            });
            if (wanted && select.querySelector('option[value="' + String(wanted).replace(/"/g, '') + '"]')) {
                select.value = String(wanted);
            }
            delete select.dataset.wanted;
        } catch (e) {
            handleError(e);
        }
        if (!$('listTab').hidden) loadList();
    }

    function onCompanyChange() {
        resetForm();
        loadCompanyData();
    }

    // ---------- supplier picker ----------

    function openSupplierPicker() {
        $('supplierPicker').hidden = false;
        $('supplierSearch').value = '';
        renderSuppliers();
        $('supplierSearch').focus();
    }

    function closeSupplierPicker() { $('supplierPicker').hidden = true; }

    function renderSuppliers() {
        var box = $('supplierRows');
        box.textContent = '';
        var raw = $('supplierSearch').value.trim();
        // Each word may match as typed or as it would read on the other keyboard layout.
        var terms = raw.split(/\s+/).filter(Boolean).map(function (t) {
            return { typed: fold(t), swapped: fold(swapKeyboard(t)) };
        });
        var rawLower = raw.toLowerCase();

        var matches = state.suppliers.filter(function (s) {
            if (terms.length === 0) return true;
            if (terms.every(function (t) {
                return s.folded.indexOf(t.typed) >= 0 || s.folded.indexOf(t.swapped) >= 0;
            })) return true;
            return (s.taxNumber && s.taxNumber.indexOf(raw) >= 0) ||
                   (s.busCode && s.busCode.toLowerCase().indexOf(rawLower) >= 0);
        });

        if (matches.length === 0) {
            box.appendChild(el('p', 'empty',
                state.suppliers.length === 0 ? 'Δεν υπάρχουν προμηθευτές για αυτή την εταιρεία.' : 'Δεν βρέθηκε προμηθευτής.'));
            return;
        }

        matches.slice(0, MAX_SUPPLIER_ROWS).forEach(function (s) {
            var row = el('button', 'item');
            row.type = 'button';
            row.appendChild(el('div', 'name', s.name));
            if (s.taxNumber) row.appendChild(el('div', 'line2', 'ΑΦΜ ' + s.taxNumber));
            row.addEventListener('click', function () {
                selectSupplier({ erpId: s.erpId, name: s.name });
                closeSupplierPicker();
            });
            box.appendChild(row);
        });

        if (matches.length > MAX_SUPPLIER_ROWS) {
            box.appendChild(el('p', 'empty', 'Εμφανίζονται οι πρώτοι ' + MAX_SUPPLIER_ROWS + '. Γράψτε περισσότερα για να περιορίσετε.'));
        }
    }

    function selectSupplier(supplier) {
        state.supplier = supplier;
        var btn = $('supplierBtn');
        btn.textContent = supplier ? supplier.name : 'Επιλογή προμηθευτή…';
        btn.classList.toggle('placeholder', !supplier);
        loadBalance();
    }

    // Balance pooled over all companies: the supplier holds one account for the whole business.
    async function loadBalance() {
        var line = $('balanceLine');
        var seq = ++state.balanceSeq;
        line.hidden = true;
        line.textContent = '';
        if (!state.supplier || state.companies.length === 0) return;
        try {
            var codes = state.companies.map(function (c) { return c.code; }).join(',');
            var data = await api('GET', 'CashierApi/GetErpSupplierOpenItems?' +
                query({ companyCodes: codes, transactorId: state.supplier.erpId }));
            if (seq !== state.balanceSeq || !data) return;
            line.appendChild(document.createTextNode('Υπόλοιπο: '));
            line.appendChild(el('strong', null, money(data.combinedBalance)));
            line.appendChild(document.createTextNode(' · ληξιπρόθεσμα: ' + money(data.currentTotal)));
            line.hidden = false;
        } catch (e) {
            if (e instanceof SessionExpired) handleError(e);
            // Otherwise the balance is only informative: a failure here must not block a payment.
        }
    }

    // ---------- payment form ----------

    function resetForm() {
        state.editing = null;
        state.saveKey = newKey();
        $('formTitle').textContent = 'Νέα πληρωμή';
        $('payDate').value = todayIso();
        $('payAmount').value = '';
        $('payRef').value = '';
        $('payEtiology').value = '';
        $('amountNote').hidden = true;
        $('editActions').hidden = true;
        $('companySelect').disabled = false;
        setReadOnly(false);
        disarmDelete();
        showError('formError', '');
        selectSupplier(null);
    }

    // A payment created by a buy document is shown for viewing only: it belongs to its document.
    var FORM_FIELDS = ['supplierBtn', 'payDate', 'payAmount', 'cfAccount', 'payRef', 'payEtiology'];

    function setReadOnly(on) {
        state.readOnly = on;
        FORM_FIELDS.forEach(function (id) { $(id).disabled = on; });
        $('saveBtn').hidden = on;
        $('deleteBtn').hidden = on;
        $('cancelEditBtn').textContent = on ? 'Πίσω στη λίστα' : 'Ακύρωση';
        if (!on) {
            $('lockNote').hidden = true;
            $('lockNote').textContent = '';
        }
    }

    function showLockNote(dto) {
        var note = $('lockNote');
        note.textContent = '';
        note.appendChild(el('strong', null, 'Πληρωμή από παραστατικό αγοράς'));
        var source = [dto.sourceDocSeriesName, dto.sourceDocRefCode].filter(Boolean).join(' ');
        var parts = [];
        if (source) parts.push(source);
        if (dto.sourceDocDate) parts.push(displayDate(dto.sourceDocDate));
        if (dto.sourcePaymentMethodName) parts.push(dto.sourcePaymentMethodName);
        if (parts.length) note.appendChild(el('span', null, parts.join(' · ') + '. '));
        note.appendChild(document.createTextNode('Δεν αλλάζει και δεν διαγράφεται από εδώ, μόνο από το παραστατικό.'));
        note.hidden = false;
    }

    var saving = false;

    function setBusy(busy) {
        saving = busy;
        refreshButtons();
    }

    // Save and delete are also held back while the server cannot be reached.
    function refreshButtons() {
        var down = serverDown();
        $('saveBtn').disabled = saving || down;
        $('deleteBtn').disabled = saving || down;
        $('cancelEditBtn').disabled = saving;
        $('saveBtn').textContent = saving ? 'Αποθήκευση…' : down ? 'Εκτός σύνδεσης' : 'Αποθήκευση';
    }

    async function onSave(ev) {
        ev.preventDefault();
        if (state.readOnly) return;
        showError('formError', '');

        var amount = parseAmount($('payAmount').value);
        var date = $('payDate').value;
        var cfAccountId = Number($('cfAccount').value);

        if (!state.supplier) return showError('formError', 'Επιλέξτε προμηθευτή.');
        if (!date) return showError('formError', 'Συμπληρώστε ημερομηνία.');
        if (amount === null) return showError('formError', 'Το ποσό δεν είναι έγκυρο. Παράδειγμα: 125,50');
        if (amount <= 0) return showError('formError', 'Το ποσό πρέπει να είναι μεγαλύτερο από μηδέν.');
        if (!cfAccountId) return showError('formError', 'Επιλέξτε λογαριασμό πληρωμής.');

        var editing = state.editing;
        var dto = {
            id: editing ? editing.id : null,
            companyCode: editing ? editing.companyCode : companyCode(),
            transactorId: state.supplier.erpId,
            cfAccountId: cfAccountId,
            transDate: date + 'T00:00:00',
            transRefCode: $('payRef').value.trim() || null,
            amountNet: amount,
            // The phone edits one amount. VAT and discount parts entered elsewhere are kept as they are.
            amountFpa: editing ? editing.amountFpa : 0,
            amountDiscount: editing ? editing.amountDiscount : 0,
            fpaRate: editing ? editing.fpaRate : 0,
            discountRate: editing ? editing.discountRate : 0,
            etiology: $('payEtiology').value.trim() || null,
            timestamp: editing ? editing.timestamp : null
        };

        setBusy(true);
        try {
            if (editing) {
                await api('PUT', 'CashierApi/supplier-payments/' + editing.id, dto);
            } else {
                await api('POST', 'CashierApi/supplier-payments', dto, { 'X-Idempotency-Key': state.saveKey });
            }
            store.set(KEY.cfAccount, cfAccountId);
            toast(editing ? 'Η πληρωμή ενημερώθηκε.' : 'Η πληρωμή αποθηκεύτηκε.', 'ok');
            state.listLoaded = false;
            resetForm();
            if (editing) showTab('list');
        } catch (e) {
            handleError(e, 'formError');
        } finally {
            setBusy(false);
        }
    }

    async function startEdit(row) {
        try {
            var dto = await api('GET', 'CashierApi/supplier-payments/' + row.id);
            if (!dto) throw new Error('Η πληρωμή δεν βρέθηκε.');
            resetForm();
            state.editing = dto;
            var locked = !!dto.isAutoGenerated;
            $('formTitle').textContent = locked ? 'Προβολή πληρωμής' : 'Διόρθωση πληρωμής';
            $('payDate').value = String(dto.transDate).slice(0, 10);
            // A locked payment shows what was paid in total; an editable one shows the net it edits.
            $('payAmount').value = amountText(locked
                ? Number(dto.amountNet) + Number(dto.amountFpa) - Number(dto.amountDiscount)
                : dto.amountNet);
            $('payRef').value = dto.transRefCode || '';
            $('payEtiology').value = dto.etiology || '';

            var select = $('cfAccount');
            if (select.querySelector('option[value="' + Number(dto.cfAccountId) + '"]')) {
                select.value = String(dto.cfAccountId);
            } else if (locked) {
                // Paid from an account this list does not offer: show none rather than a wrong one.
                select.selectedIndex = -1;
            }

            var extra = Number(dto.amountFpa) - Number(dto.amountDiscount);
            if (!locked && (Number(dto.amountFpa) !== 0 || Number(dto.amountDiscount) !== 0)) {
                $('amountNote').textContent = 'Η πληρωμή έχει και ΦΠΑ/έκπτωση ' + money(extra) +
                    ' που δεν αλλάζουν από εδώ. Το ποσό παραπάνω είναι το καθαρό.';
                $('amountNote').hidden = false;
            }

            $('editActions').hidden = false;
            // A payment keeps the company it was entered for.
            $('companySelect').disabled = true;
            selectSupplier({ erpId: dto.transactorId, name: row.transactorName || '' });
            if (locked) {
                setReadOnly(true);
                showLockNote(dto);
            }
            showTab('form');
        } catch (e) {
            handleError(e);
        }
    }

    // Delete asks for a second tap instead of a browser confirm box.
    var deleteArmTimer = null;

    function disarmDelete() {
        clearTimeout(deleteArmTimer);
        deleteArmTimer = null;
        $('deleteBtn').textContent = 'Διαγραφή';
    }

    async function onDelete() {
        if (!state.editing) return;
        if (!deleteArmTimer) {
            $('deleteBtn').textContent = 'Πατήστε ξανά για διαγραφή';
            deleteArmTimer = setTimeout(disarmDelete, 4000);
            return;
        }
        disarmDelete();
        setBusy(true);
        try {
            await api('DELETE', 'CashierApi/supplier-payments/' + state.editing.id);
            toast('Η πληρωμή διαγράφηκε.', 'ok');
            state.listLoaded = false;
            resetForm();
            showTab('list');
        } catch (e) {
            handleError(e, 'formError');
        } finally {
            setBusy(false);
        }
    }

    function onCancelEdit() {
        resetForm();
        showTab('list');
    }

    // ---------- payments list ----------

    async function loadList() {
        var seq = ++state.listSeq;
        var box = $('listRows');
        var code = companyCode();
        if (!code) return;
        $('listSummary').textContent = 'Φόρτωση…';
        try {
            var rows = await api('GET', 'CashierApi/GetErpSupplierPayments?' + query({
                companyCode: code,
                searchText: $('listSearch').value.trim(),
                dateFrom: $('listFrom').value,
                dateTo: $('listTo').value
            }));
            if (seq !== state.listSeq) return;
            rows = rows || [];
            state.listLoaded = true;

            // Newest first.
            rows.sort(function (a, b) {
                var d = String(b.transDate).localeCompare(String(a.transDate));
                return d !== 0 ? d : b.id - a.id;
            });

            var total = rows.reduce(function (sum, r) { return sum + (Number(r.amountSum) || 0); }, 0);
            $('listSummary').textContent = rows.length + (rows.length === 1 ? ' πληρωμή' : ' πληρωμές') + ' · σύνολο ' + money(total);

            box.textContent = '';
            if (rows.length === 0) {
                box.appendChild(el('p', 'empty', 'Δεν υπάρχουν πληρωμές σε αυτό το διάστημα.'));
                return;
            }
            rows.forEach(function (r) {
                var item = el('button', 'item');
                item.type = 'button';
                var line1 = el('div', 'line1');
                line1.appendChild(el('span', 'name', r.transactorName || ''));
                line1.appendChild(el('span', 'amount', money(r.amountSum)));
                item.appendChild(line1);
                var details = [displayDate(r.transDate)];
                if (r.transRefCode) details.push(r.transRefCode);
                if (r.etiology) details.push(r.etiology);
                var line2 = el('div', 'line2');
                if (r.isAutoGenerated) line2.appendChild(el('span', 'tag', 'από παραστατικό'));
                line2.appendChild(document.createTextNode(details.join(' · ')));
                item.appendChild(line2);
                item.addEventListener('click', function () { startEdit(r); });
                box.appendChild(item);
            });
        } catch (e) {
            if (seq !== state.listSeq) return;
            $('listSummary').textContent = '';
            handleError(e);
        }
    }

    var searchTimer = null;

    function onListSearch() {
        clearTimeout(searchTimer);
        searchTimer = setTimeout(loadList, 500);
    }

    // ---------- price check ----------
    //
    // What each shop pays for an item, for comparing with a cash & carry shelf price. Barcodes are
    // read from a PHOTO (file input), not a live camera: the site is plain HTTP and iOS gives an
    // insecure page no camera stream. The reader (zxing-wasm, lib/zxing) is loaded the first time
    // the tab opens, so the payments screens never download it.

    // Retail codes on single items + Code128 / ITF-14 seen on cartons.
    var DECODE_FORMATS = ['EAN13', 'EAN8', 'UPCA', 'UPCE', 'Code128', 'ITF14'];
    // Longest side of each attempt. A 12 MP photo is ~4000 px and slow to read whole; barcodes
    // usually read best around 1000-2000 px. Same order as the test page (scan-test.html).
    var DECODE_SIZES = [1600, 1000, 2400, 3200];

    var decoderPromise = null;

    function loadDecoder() {
        if (!decoderPromise) {
            decoderPromise = new Promise(function (resolve, reject) {
                if (window.ZXingWASM) { resolve(); return; }
                var script = document.createElement('script');
                script.src = 'lib/zxing/zxing-reader.js?v=1';
                script.onload = function () { resolve(); };
                script.onerror = function () { reject(new Error('Δεν φορτώθηκε ο αναγνώστης barcode.')); };
                document.head.appendChild(script);
            }).then(function () {
                var wasmUrl = new URL('lib/zxing/zxing_reader.wasm?v=1', location.href).href;
                return window.ZXingWASM.prepareZXingModule({
                    // The library's default is a CDN; the file is served by this site.
                    overrides: {
                        locateFile: function (path, prefix) { return /\.wasm$/.test(path) ? wasmUrl : prefix + path; }
                    },
                    fireImmediately: true
                });
            });
            // A failed load is tried again next time instead of being remembered.
            decoderPromise.catch(function () { decoderPromise = null; });
        }
        return decoderPromise;
    }

    function loadImage(file) {
        return new Promise(function (resolve, reject) {
            var url = URL.createObjectURL(file);
            var img = new Image();
            img.onload = function () { URL.revokeObjectURL(url); resolve(img); };
            img.onerror = function () { URL.revokeObjectURL(url); reject(new Error('Η φωτογραφία δεν ανοίγει.')); };
            img.src = url;
        });
    }

    // The photo with its longest side = maxSide (never enlarged). Safari applies EXIF orientation.
    function scaledCanvas(img, maxSide) {
        var w = img.naturalWidth, h = img.naturalHeight;
        var k = Math.min(1, maxSide / Math.max(w, h));
        var canvas = document.createElement('canvas');
        canvas.width = Math.max(1, Math.round(w * k));
        canvas.height = Math.max(1, Math.round(h * k));
        canvas.getContext('2d', { willReadFrequently: true }).drawImage(img, 0, 0, canvas.width, canvas.height);
        return canvas;
    }

    // iOS holds canvas memory until the size is reset; a few full-size canvases can crash the page.
    function releaseCanvas(canvas) {
        canvas.width = 0;
        canvas.height = 0;
    }

    // The barcode text, or null when none is found at any size.
    async function decodePhoto(file) {
        await loadDecoder();
        var img = await loadImage(file);
        var full = Math.max(img.naturalWidth, img.naturalHeight);
        var options = {
            formats: DECODE_FORMATS,
            tryHarder: true,
            tryRotate: true,
            tryInvert: false,
            tryDownscale: true,
            maxNumberOfSymbols: 1
        };
        var tried = [];
        for (var i = 0; i < DECODE_SIZES.length; i++) {
            var side = Math.min(DECODE_SIZES[i], full);
            if (tried.indexOf(side) >= 0) continue;
            tried.push(side);
            var canvas = scaledCanvas(img, side);
            try {
                var data = canvas.getContext('2d').getImageData(0, 0, canvas.width, canvas.height);
                var results = await window.ZXingWASM.readBarcodes(data, options);
                for (var j = 0; j < results.length; j++) {
                    if (results[j].isValid && results[j].text) return results[j].text;
                }
            } finally {
                releaseCanvas(canvas);
            }
        }
        return null;
    }

    var priceMoneyFormat = new Intl.NumberFormat('el-GR', { minimumFractionDigits: 2, maximumFractionDigits: 3 });
    var quantityFormat = new Intl.NumberFormat('el-GR', { maximumFractionDigits: 3 });

    // Unit prices keep a third decimal: a cheap item's cost differs in it.
    function priceMoney(n) { return priceMoneyFormat.format(Number(n) || 0) + ' €'; }

    function priceStatus(message, kind) {
        var p = $('priceStatus');
        p.textContent = message || '';
        p.className = 'hint pricestatus' + (kind === 'bad' ? ' error' : '');
        p.hidden = !message;
    }

    var priceBusy = false;
    var priceSeq = 0;

    function setPriceBusy(on) {
        priceBusy = on;
        $('priceCameraBtn').classList.toggle('busy', on);
        $('priceLibraryBtn').classList.toggle('busy', on);
        $('priceFindBtn').disabled = on;
    }

    function priceError(e) {
        if (e instanceof SessionExpired) { handleError(e); return; }
        priceStatus((e && e.message) || 'Άγνωστο σφάλμα.', 'bad');
    }

    async function onPricePhoto(input) {
        var file = input.files && input.files[0];
        input.value = ''; // the same photo can be chosen again
        if (!file || priceBusy) return;
        var seq = ++priceSeq;
        setPriceBusy(true);
        $('priceRows').textContent = '';
        priceStatus('Ανάγνωση barcode…');
        try {
            var code = await decodePhoto(file);
            if (seq !== priceSeq) return;
            if (!code) {
                priceStatus('Δεν διαβάστηκε barcode. Δοκιμάστε πιο κοντά, χωρίς αντανάκλαση, ή γράψτε τα ψηφία.', 'bad');
                return;
            }
            $('priceQuery').value = code;
            await findByCode(code, seq);
        } catch (e) {
            if (seq === priceSeq) priceError(e);
        } finally {
            if (seq === priceSeq) setPriceBusy(false);
        }
    }

    async function onPriceSubmit(ev) {
        ev.preventDefault();
        var text = $('priceQuery').value.trim();
        if (!text || priceBusy) return;
        $('priceQuery').blur(); // closes the keyboard so the result is visible
        var seq = ++priceSeq;
        setPriceBusy(true);
        $('priceRows').textContent = '';
        try {
            // Digits only = a barcode typed by hand (or read with the keyboard's "Scan Text").
            var compact = text.replace(/\s/g, '');
            if (/^\d{6,}$/.test(compact)) await findByCode(compact, seq);
            else await findByName(text, seq);
        } catch (e) {
            if (seq === priceSeq) priceError(e);
        } finally {
            if (seq === priceSeq) setPriceBusy(false);
        }
    }

    async function findByCode(code, seq) {
        priceStatus('Αναζήτηση ' + code + '…');
        var data = await api('GET', 'PriceCheck/by-code?' + query({ code: code }));
        if (seq !== priceSeq) return;
        var items = (data && data.items) || [];
        if (items.length === 0) {
            priceStatus('Ο κωδικός ' + code + ' δεν βρέθηκε. Δοκιμάστε με το όνομα του είδους.', 'bad');
            return;
        }
        priceStatus(items.length > 1 ? 'Ο κωδικός ανήκει σε ' + items.length + ' είδη.' : '');
        renderPrices(items, true);
    }

    async function findByName(text, seq) {
        priceStatus('Αναζήτηση…');
        var data = await api('GET', 'PriceCheck/search?' + query({ q: text }));
        if (seq !== priceSeq) return;
        var items = (data && data.items) || [];
        if (items.length === 0) {
            priceStatus('Δεν βρέθηκε είδος. Γράψτε τουλάχιστον δύο γράμματα ανά λέξη.', 'bad');
            return;
        }
        priceStatus(items.length + (items.length === 1 ? ' είδος' : ' είδη') +
            (data.more ? ' — υπάρχουν κι άλλα, γράψτε περισσότερα για να περιορίσετε' : '') + '.');
        renderPrices(items, items.length === 1);
    }

    function renderPrices(items, expanded) {
        var box = $('priceRows');
        box.textContent = '';
        items.forEach(function (it) { box.appendChild(priceCard(it, expanded)); });
    }

    // The lowest last purchase price over the shops, per main unit; null when no shop has one.
    function lowestPrice(it) {
        var prices = (it.shops || [])
            .filter(function (s) { return s.hasCost && Number(s.lastPurchasePrice) > 0; })
            .map(function (s) { return Number(s.lastPurchasePrice); });
        return prices.length ? Math.min.apply(null, prices) : null;
    }

    function priceCard(it, expanded) {
        var card = el('div', 'item price');
        var qty = Number(it.matchedQuantity) || 1;
        var unit = it.mainUnit || 'μον.';
        var rate = it.vatRate === null || it.vatRate === undefined ? null : Number(it.vatRate);

        var head = el('div', 'head');
        head.appendChild(el('span', 'name', it.name || ''));
        var best = lowestPrice(it);
        head.appendChild(el('span', 'best', best === null ? '—' : priceMoney(best)));
        card.appendChild(head);

        var codes = el('div', 'codes');
        if (!it.active) codes.appendChild(el('span', 'tag', 'ανενεργό'));
        var codeParts = ['Κωδ. ' + (it.itemCode || '')];
        if (it.matchedCode && it.matchedCode !== it.itemCode) codeParts.push(it.matchedCode);
        codeParts.push(rate === null ? 'ΦΠΑ ;' : 'ΦΠΑ ' + quantityFormat.format(rate * 100) + '%');
        codes.appendChild(document.createTextNode(codeParts.join(' · ')));
        card.appendChild(codes);

        if (qty !== 1) {
            card.appendChild(el('div', 'pack', 'Ο κωδικός είναι ' + (it.matchedUnit || 'συσκευασία') + ' = ' +
                quantityFormat.format(qty) + ' ' + unit + '. Τιμές ανά ' + unit + ' και ανά συσκευασία.'));
        }

        var shops = el('div', 'shops');
        (it.shops || []).forEach(function (s) { shops.appendChild(shopRow(s, qty, unit, rate)); });
        if (!it.shops || it.shops.length === 0) shops.appendChild(el('div', 'codes', 'Κανένα κατάστημα δεν έχει τιμή αγοράς.'));
        shops.hidden = !expanded;
        card.appendChild(shops);

        // A name search lists items closed; a tap opens one. Keyboard: Enter/Space.
        if (!expanded) {
            card.setAttribute('role', 'button');
            card.tabIndex = 0;
            var toggle = function () { shops.hidden = !shops.hidden; };
            card.addEventListener('click', toggle);
            card.addEventListener('keydown', function (e) {
                if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); toggle(); }
            });
        }
        return card;
    }

    function withVat(net, rate) { return rate === null ? null : net * (1 + rate); }

    function shopRow(s, qty, unit, rate) {
        var row = el('div', 'shop');
        row.appendChild(el('div', 'sname', s.shopName || s.shopId || ''));
        var last = Number(s.lastPurchasePrice) || 0;
        var avg = Number(s.averageCost) || 0;

        if (!s.hasCost) {
            row.classList.add('none');
            row.appendChild(el('div', 'main', 'Χωρίς τιμή αγοράς σε αυτό το κατάστημα'));
            return row;
        }

        var main = el('div', 'main');
        if (last > 0) {
            var left = el('span');
            left.appendChild(el('strong', null, priceMoney(last)));
            left.appendChild(document.createTextNode(' + ΦΠΑ'));
            main.appendChild(left);
            var gross = withVat(last, rate);
            main.appendChild(el('span', null, gross === null ? '' : priceMoney(gross) + ' με ΦΠΑ'));
        } else {
            main.appendChild(el('span', null, 'Χωρίς τελευταία τιμή αγοράς'));
        }
        row.appendChild(main);

        var lines = [];
        if (last > 0) {
            lines.push('Τελευταία αγορά, ανά ' + unit);
            if (qty !== 1) {
                var pack = last * qty;
                var packGross = withVat(pack, rate);
                lines.push('× ' + quantityFormat.format(qty) + ' = ' + priceMoney(pack) + ' + ΦΠΑ' +
                    (packGross === null ? '' : ' · ' + priceMoney(packGross) + ' με ΦΠΑ'));
            }
        }
        if (avg > 0) lines.push('Μέσο κόστος ' + priceMoney(avg) + ' + ΦΠΑ');
        lines.forEach(function (l) { row.appendChild(el('div', 'sub', l)); });
        return row;
    }

    // ---------- wiring ----------

    function init() {
        $('loginForm').addEventListener('submit', onLogin);
        $('logoutBtn').addEventListener('click', onLogout);
        $('companySelect').addEventListener('change', onCompanyChange);
        $('tabFormBtn').addEventListener('click', function () {
            // The payment tab is for entering: leave a view-only payment behind.
            if (state.readOnly) resetForm();
            showTab('form');
        });
        $('tabListBtn').addEventListener('click', function () { showTab('list'); });
        $('tabPriceBtn').addEventListener('click', function () { showTab('price'); });

        $('priceCamera').addEventListener('change', function (e) { onPricePhoto(e.target); });
        $('priceLibrary').addEventListener('change', function (e) { onPricePhoto(e.target); });
        $('priceForm').addEventListener('submit', onPriceSubmit);

        $('supplierBtn').addEventListener('click', openSupplierPicker);
        $('supplierCloseBtn').addEventListener('click', closeSupplierPicker);
        $('supplierSearch').addEventListener('input', renderSuppliers);

        $('payForm').addEventListener('submit', onSave);
        $('deleteBtn').addEventListener('click', onDelete);
        $('cancelEditBtn').addEventListener('click', onCancelEdit);

        $('listFrom').addEventListener('change', loadList);
        $('listTo').addEventListener('change', loadList);
        $('listSearch').addEventListener('input', onListSearch);

        startServerWatch();
        watchTopbarHeight();

        if (store.get(KEY.access) && store.get(KEY.refresh)) enterApp();
        else showLogin('');
    }

    // The payments list filters stick right under the top bar; its height changes with the
    // server strip and the safe area, so it is measured rather than fixed in CSS.
    function watchTopbarHeight() {
        var bar = document.querySelector('#mainView .topbar');
        if (!bar) return;
        var set = function () {
            document.documentElement.style.setProperty('--topbar-h', bar.offsetHeight + 'px');
        };
        if (window.ResizeObserver) new ResizeObserver(set).observe(bar);
        window.addEventListener('resize', set);
        set();
    }

    init();
})();
