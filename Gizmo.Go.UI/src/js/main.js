// Gizmo Go - main JS entry point.
import '../scss/app.scss';
import './qr-scanner';
import './geolocation';
import './map';

window.gizmoGoLifecycle = {
    // Комбинированный детектор возврата пользователя из внешнего приложения (Telegram).
    //
    // Два механизма дополняют друг друга:
    //   - visibilitychange: работает на мобильном браузере — когда браузер уходит
    //     в фон целиком (document.hidden = true), например при открытии Telegram.
    //   - window blur/focus: работает на десктопе — когда другое приложение встаёт
    //     поверх браузерного окна, document.hidden остаётся false, но window.blur
    //     срабатывает корректно.
    //
    // Оба источника пишут в один _hiddenAt и читают из него onShow, что исключает
    // двойной вызов OnResumed: первый сработавший event сбрасывает _hiddenAt в null.
    //
    // startWatching() сбрасывает _hiddenAt до нуля — вызывается со страницы ожидания
    // после подписки на Resumed, чтобы аннулировать stale blur от window.open("tg://..."),
    // который произошёл до загрузки страницы.
    _hiddenAt: null,
    _MIN_AWAY_MS: 300,
    register: function(dotNetRef) {
        var lc = window.gizmoGoLifecycle;

        function onHide() {
            if (lc._hiddenAt === null) {
                lc._hiddenAt = Date.now();
            }
        }

        function onShow() {
            if (lc._hiddenAt === null) return;
            var elapsed = Date.now() - lc._hiddenAt;
            lc._hiddenAt = null;
            if (elapsed >= lc._MIN_AWAY_MS) {
                dotNetRef.invokeMethodAsync('OnResumed');
            }
        }

        document.addEventListener('visibilitychange', function() {
            if (document.hidden) onHide(); else onShow();
        });
        window.addEventListener('blur', onHide);
        window.addEventListener('focus', onShow);
    },
    isActive: function() {
        return !document.hidden && document.hasFocus();
    },
    startWatching: function() {
        var lc = window.gizmoGoLifecycle;
        // Если браузер уже без фокуса (Telegram уже на переднем плане) —
        // начинаем отсчёт прямо сейчас, чтобы не потерять текущий "ушёл" цикл.
        // Иначе сбрасываем stale состояние и ждём нового blur.
        if (document.hidden || !document.hasFocus()) {
            lc._hiddenAt = Date.now();
        } else {
            lc._hiddenAt = null;
        }
    },
    _placeholderWindow: null,
    openPlaceholder: function() {
        try {
            var w = window.open('about:blank', '_blank');
            if (w) { window.gizmoGoLifecycle._placeholderWindow = w; return true; }
            return false;
        } catch { return false; }
    },
    redirectPlaceholder: function(url) {
        var w = window.gizmoGoLifecycle._placeholderWindow;
        if (w && !w.closed) w.location.href = url;
        window.gizmoGoLifecycle._placeholderWindow = null;
    },
    closePlaceholder: function() {
        var lc = window.gizmoGoLifecycle;
        if (lc._placeholderWindow && !lc._placeholderWindow.closed) {
            try { lc._placeholderWindow.close(); } catch {}
        }
        lc._placeholderWindow = null;
    },
    triggerProtocol: function(url) {
        var a = document.createElement('a');
        a.href = url;
        a.target = '_self';
        a.style.display = 'none';
        document.body.appendChild(a);
        a.click();
        document.body.removeChild(a);
    }
};

const boundHeadings = new WeakSet();

window.gizmoGoScroll = {
    // Scrolls a horizontal track back to its start (the news carousel when a new first news arrives).
    toStart: function (element) {
        if (!element) return;
        element.scrollTo({ left: 0, behavior: 'smooth' });
    },
    // Marks the page while its heading is scrolled away: the header shows the heading text then.
    bindHeading: function (heading) {
        if (!heading || boundHeadings.has(heading)) return;

        const page = heading.closest('.go-page');
        if (!page) return;

        boundHeadings.add(heading);
        new IntersectionObserver(
            entries => {
                // a heading that was replaced (the page was loaded again) says nothing about the new one
                if (heading.isConnected) page.classList.toggle('is-heading-scrolled', !entries[entries.length - 1].isIntersecting);
            },
            { rootMargin: '-60px 0px 0px 0px' }).observe(heading);
    }
};

const wheels = new WeakMap();

function getWheelRow(element) {
    return element.firstElementChild ? element.firstElementChild.offsetHeight : 0;
}

function getWheelIndex(element) {
    const row = getWheelRow(element);
    return row ? Math.max(0, Math.min(element.childElementCount - 1, Math.round(element.scrollTop / row))) : 0;
}

function markWheelItem(element) {
    const current = element.children[getWheelIndex(element)];
    for (const item of element.children) item.toggleAttribute('data-current', item === current);
}

function bindWheel(element, state) {
    // the wheel stopped: the item in the middle is the choice
    const settle = () => {
        state.isMoving = false;
        const index = getWheelIndex(element);
        if (index === state.index) return;
        state.index = index;
        state.reference.invokeMethodAsync('SelectAsync', index).catch(() => { /* the page is closed */ });
    };

    const scrollTo = index => element.scrollTo({ top: index * getWheelRow(element), behavior: 'smooth' });

    element.addEventListener('scroll', () => {
        clearTimeout(state.timer);
        markWheelItem(element);
        // the position set by the page itself is no choice of the user
        state.isMoving = Math.abs(element.scrollTop - state.index * getWheelRow(element)) >= 1;
        if (state.isMoving) state.timer = setTimeout(settle, 120);
    }, { passive: true });

    element.addEventListener('click', event => {
        const index = Array.prototype.indexOf.call(element.children, event.target);
        if (index >= 0) scrollTo(index);
    });

    element.addEventListener('keydown', event => {
        const last = element.childElementCount - 1;
        const current = getWheelIndex(element);
        const target = { ArrowUp: current - 1, ArrowDown: current + 1, Home: 0, End: last }[event.key];
        if (target === undefined || element.tabIndex < 0) return;
        event.preventDefault();
        scrollTo(Math.max(0, Math.min(last, target)));
    });
}

window.gizmoGoWheel = {
    // Puts the selected item in the middle after every render; a wheel the user is moving is left alone.
    update: function (element, reference, index) {
        if (!element) return;

        let state = wheels.get(element);
        if (!state) {
            state = { index: index, isMoving: false, timer: null, reference: reference };
            wheels.set(element, state);
            bindWheel(element, state);
        }

        state.reference = reference;
        state.index = index;
        if (!state.isMoving && getWheelIndex(element) !== index) element.scrollTop = index * getWheelRow(element);
        markWheelItem(element);
    }
};
