// Gizmo Go - club map: one set of calls over the Google Maps JavaScript API and the Yandex Maps JS API v3.
// The provider SDK is loaded at runtime with the key of the club on the first map show; nothing is bundled.

const SINGLE_POINT_ZOOM = 15;
// room for a marker with its label and for the buttons over the map
const FIT_PADDING_X = 64;
const FIT_PADDING_Y = 88;
// below the first zoom the cities stand for their clubs, from the second one every club has its label
const CLUBS_ZOOM = 10;
const LABELS_ZOOM = 12;
const MOVE_DURATION_MS = 300;

const SVG_START = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">';
const MARKER_ICON = SVG_START + '<path d="M4.5 4h15A1.5 1.5 0 0 1 21 5.5v10a1.5 1.5 0 0 1-1.5 1.5h-15A1.5 1.5 0 0 1 3 15.5v-10A1.5 1.5 0 0 1 4.5 4z'
    + 'M9.5 17v4M14.5 17v4M7 21h10"/></svg>';
const CITY_ICON = SVG_START + '<path d="M12 2.8a8 8 0 0 0-8 8c0 4.2 3 7.2 6.7 10.5a2 2 0 0 0 2.6 0C17 18 20 15 20 10.8a8 8 0 0 0-8-8z'
    + 'M12 8a2.8 2.8 0 1 0 0 5.6A2.8 2.8 0 0 0 12 8z"/></svg>';

// a load that takes longer is reported as failed; the script keeps loading and a retry waits for the same script
const LOAD_TIMEOUT_MS = 15000;

// one SDK per provider ({ key, state: 'loading' | 'loaded' | 'failed', promise, authFailed }): both providers can live in
// one page, but a loaded SDK cannot be replaced, so a new key of a loaded provider needs a page reload
const _sdk = { google: null, yandex: null };
let _googleOverlayClass = null;

const _maps = new Map();
let _nextId = 1;

function cssValue(name) {
    return getComputedStyle(document.documentElement).getPropertyValue(name).trim();
}

function notify(state, method, argument) {
    if (!state || !state.dotNetRef) return;

    // the .NET reference may be disposed already (the component was left)
    try {
        const call = argument === undefined
            ? state.dotNetRef.invokeMethodAsync(method)
            : state.dotNetRef.invokeMethodAsync(method, argument);
        call.catch(function () { });
    } catch { }
}

function notifyProviderFailed(provider) {
    _maps.forEach(function (state) {
        if (state.provider === provider) notify(state, 'OnLoadFailed');
    });
}

function appendText(parent, className, text) {
    const span = document.createElement('span');
    span.className = className;
    span.textContent = text;
    parent.appendChild(span);
}

// ---------------------------------------------------------------------------------------------------------------------
// Marker elements

function createMarkerElement(data, isSelected, onClick) {
    const root = document.createElement('div');
    root.className = 'club-map-marker';
    // a club without business hours (isOpen null) has no state: the neutral look and no state text
    if (data.isOpen === true) root.classList.add('club-map-marker--open');
    else if (data.isOpen === false) root.classList.add('club-map-marker--closed');
    if (isSelected) root.classList.add('club-map-marker--selected');

    // the circle with the icon, its centre is the point
    const circle = document.createElement('span');
    circle.className = 'club-map-marker__circle';
    circle.innerHTML = MARKER_ICON;
    root.appendChild(circle);

    // the name, the address and the state to the right of the circle
    const text = document.createElement('span');
    text.className = 'club-map-marker__text';
    appendText(text, 'club-map-marker__name', data.name);
    if (data.address) appendText(text, 'club-map-marker__address', data.address);
    if (data.stateText) appendText(text, 'club-map-marker__state', data.stateText);
    root.appendChild(text);

    root.addEventListener('click', function (event) {
        event.stopPropagation();
        onClick();
    });

    return root;
}

function createCityElement(data, onClick) {
    const root = document.createElement('div');
    root.className = 'club-map-city';

    const pill = document.createElement('span');
    pill.className = 'club-map-city__pill';
    pill.innerHTML = CITY_ICON;
    // the only club of a city has no number
    if (data.count > 1) appendText(pill, 'club-map-city__count', String(data.count));
    root.appendChild(pill);

    appendText(root, 'club-map-city__name', data.name);

    root.addEventListener('click', function (event) {
        event.stopPropagation();
        onClick();
    });

    return root;
}

// The zoom decides what the styles show: the cities, the clubs or the clubs with their labels.
function updateScale(state) {
    const scale = state.zoom < CLUBS_ZOOM && state.cities.length > 0 ? 'cities'
        : state.zoom < LABELS_ZOOM ? 'clubs'
        : 'close';

    if (state.element.dataset.scale !== scale) state.element.dataset.scale = scale;
}

function setZoom(state, zoom) {
    if (typeof zoom !== 'number') return;
    state.zoom = zoom;
    updateScale(state);
}

function createUserElement() {
    const root = document.createElement('div');
    root.className = 'club-map-user';
    root.appendChild(document.createElement('span'));
    return root;
}

// ---------------------------------------------------------------------------------------------------------------------
// Google adapter

function googleStyles() {
    const land = cssValue('--club-map-land');
    const water = cssValue('--club-map-water');
    const park = cssValue('--club-map-park');
    const road = cssValue('--club-map-road');
    const roadMajor = cssValue('--club-map-road-major');
    const label = cssValue('--club-map-label');
    const labelStroke = cssValue('--club-map-label-stroke');

    return [
        { elementType: 'geometry', stylers: [{ color: land }] },
        { elementType: 'labels.icon', stylers: [{ visibility: 'off' }] },
        { elementType: 'labels.text.fill', stylers: [{ color: label }] },
        { elementType: 'labels.text.stroke', stylers: [{ color: labelStroke }] },
        { featureType: 'administrative.land_parcel', stylers: [{ visibility: 'off' }] },
        { featureType: 'poi', stylers: [{ visibility: 'off' }] },
        { featureType: 'poi.park', elementType: 'geometry', stylers: [{ visibility: 'on' }, { color: park }] },
        { featureType: 'transit', stylers: [{ visibility: 'off' }] },
        { featureType: 'road', elementType: 'geometry', stylers: [{ color: road }] },
        { featureType: 'road.highway', elementType: 'geometry', stylers: [{ color: roadMajor }] },
        { featureType: 'water', elementType: 'geometry', stylers: [{ color: water }] }
    ];
}

function googleOverlay() {
    if (_googleOverlayClass) return _googleOverlayClass;

    // defined after the SDK is loaded: the class extends a Google type
    _googleOverlayClass = class extends google.maps.OverlayView {
        constructor(element, lat, lon) {
            super();
            this._element = element;
            this._element.classList.add('club-map-overlay');
            this._position = new google.maps.LatLng(lat, lon);
        }

        onAdd() {
            // a tap on the overlay must not also be a map click (it would close the card it opens) or start a drag
            google.maps.OverlayView.preventMapHitsAndGesturesFrom(this._element);
            this.getPanes().overlayMouseTarget.appendChild(this._element);
        }

        draw() {
            const projection = this.getProjection();
            const point = projection && projection.fromLatLngToDivPixel(this._position);
            if (!point) return;

            this._element.style.left = point.x + 'px';
            this._element.style.top = point.y + 'px';
        }

        onRemove() {
            this._element.remove();
        }
    };

    return _googleOverlayClass;
}

const googleAdapter = {
    async create(state, element, options) {
        const { Map } = await google.maps.importLibrary('maps');
        const isPreview = options.mode === 'preview';

        state.map = new Map(element, {
            center: { lat: options.center.lat, lng: options.center.lon },
            zoom: options.zoom,
            styles: googleStyles(),
            backgroundColor: cssValue('--club-map-land'),
            disableDefaultUI: true,
            clickableIcons: false,
            keyboardShortcuts: false,
            gestureHandling: isPreview ? 'none' : 'greedy'
        });

        state.map.addListener('click', function () { notify(state, 'OnMapClick'); });
        state.map.addListener('zoom_changed', function () { setZoom(state, state.map.getZoom()); });
    },

    addOverlay(state, element, lat, lon) {
        const overlay = new (googleOverlay())(element, lat, lon);
        overlay.setMap(state.map);
        return overlay;
    },

    removeOverlay(state, overlay) {
        overlay.setMap(null);
    },

    fitPoints(state, points) {
        const bounds = new google.maps.LatLngBounds();
        points.forEach(function (point) { bounds.extend({ lat: point.lat, lng: point.lon }); });
        state.map.fitBounds(bounds, { top: FIT_PADDING_Y, right: FIT_PADDING_X, bottom: FIT_PADDING_Y, left: FIT_PADDING_X });
    },

    centerOn(state, lat, lon, zoom) {
        state.map.panTo({ lat: lat, lng: lon });
        if (zoom) state.map.setZoom(zoom);
    },

    zoomBy(state, delta) {
        state.map.setZoom((state.map.getZoom() || 0) + delta);
    },

    destroy(state) {
        google.maps.event.clearInstanceListeners(state.map);
        state.map = null;
    }
};

// ---------------------------------------------------------------------------------------------------------------------
// Yandex adapter

function yandexCustomization() {
    return [
        { tags: { any: ['landscape'] }, elements: 'geometry', stylers: [{ color: cssValue('--club-map-land') }] },
        { tags: { any: ['park'] }, elements: 'geometry', stylers: [{ color: cssValue('--club-map-park') }] },
        { tags: { any: ['water'] }, elements: 'geometry', stylers: [{ color: cssValue('--club-map-water') }] },
        { tags: { any: ['road'] }, elements: 'geometry.fill', stylers: [{ color: cssValue('--club-map-road') }] },
        { tags: { any: ['poi'] }, stylers: [{ visibility: 'off' }] }
    ];
}

const yandexAdapter = {
    async create(state, element, options) {
        await ymaps3.ready;

        const { YMap, YMapDefaultSchemeLayer, YMapDefaultFeaturesLayer, YMapListener } = ymaps3;
        const isPreview = options.mode === 'preview';

        state.map = new YMap(element, {
            location: { center: [options.center.lon, options.center.lat], zoom: options.zoom },
            behaviors: isPreview ? [] : ['drag', 'pinchZoom', 'scrollZoom', 'dblClick']
        });

        state.map.addChild(new YMapDefaultSchemeLayer({ theme: 'dark', customization: yandexCustomization() }));
        state.map.addChild(new YMapDefaultFeaturesLayer({}));

        // an object is given when a marker or a map feature is hit; a click on the empty map has none
        state.map.addChild(new YMapListener({
            layer: 'any',
            onClick: function (object) {
                if (!object) notify(state, 'OnMapClick');
            },
            onUpdate: function (event) { setZoom(state, event.location.zoom); }
        }));
    },

    addOverlay(state, element, lat, lon) {
        const marker = new ymaps3.YMapMarker({ coordinates: [lon, lat] }, element);
        state.map.addChild(marker);
        return marker;
    },

    removeOverlay(state, marker) {
        state.map.removeChild(marker);
    },

    fitPoints(state, points) {
        const lons = points.map(function (point) { return point.lon; });
        const lats = points.map(function (point) { return point.lat; });

        state.map.update({
            location: {
                bounds: [[Math.min.apply(null, lons), Math.min.apply(null, lats)], [Math.max.apply(null, lons), Math.max.apply(null, lats)]],
                duration: MOVE_DURATION_MS
            },
            margin: [FIT_PADDING_Y, FIT_PADDING_X, FIT_PADDING_Y, FIT_PADDING_X]
        });
    },

    centerOn(state, lat, lon, zoom) {
        const location = { center: [lon, lat], duration: MOVE_DURATION_MS };
        if (zoom) location.zoom = zoom;
        state.map.update({ location: location });
    },

    zoomBy(state, delta) {
        state.map.update({ location: { zoom: state.map.zoom + delta, duration: MOVE_DURATION_MS / 2 } });
    },

    destroy(state) {
        state.map.destroy();
        state.map = null;
    }
};

const adapters = { google: googleAdapter, yandex: yandexAdapter };

// ---------------------------------------------------------------------------------------------------------------------
// SDK loading

function injectScript(src) {
    return new Promise(function (resolve, reject) {
        const script = document.createElement('script');
        script.src = src;
        script.async = true;
        script.onload = function () { resolve(script); };
        script.onerror = function () {
            script.remove();
            reject(new Error('The map script did not load.'));
        };
        document.head.appendChild(script);
    });
}

function withTimeout(promise, ms) {
    return new Promise(function (resolve, reject) {
        const timer = setTimeout(function () { reject(new Error('The map script did not load in time.')); }, ms);

        promise.then(
            function (value) { clearTimeout(timer); resolve(value); },
            function (error) { clearTimeout(timer); reject(error); });
    });
}

async function loadGoogle(sdk, key, lang) {
    // Google reports a rejected key (wrong key, API not enabled, site not allowed) after the script is loaded
    window.gm_authFailure = function () {
        sdk.authFailed = true;
        notifyProviderFailed('google');
    };

    await new Promise(function (resolve, reject) {
        window.__gizmoGoGoogleMapsReady = resolve;

        const src = 'https://maps.googleapis.com/maps/api/js?key=' + encodeURIComponent(key)
            + '&loading=async&callback=__gizmoGoGoogleMapsReady'
            + (lang ? '&language=' + encodeURIComponent(lang) : '');

        injectScript(src).catch(reject);
    });
}

async function loadYandex(sdk, key, lang) {
    await injectScript('https://api-maps.yandex.ru/v3/?apikey=' + encodeURIComponent(key) + '&lang=' + encodeURIComponent(lang || 'en_US'));
    await ymaps3.ready;
}

function startSdk(provider, key, lang) {
    const sdk = { key: key, state: 'loading', promise: null, authFailed: false };
    const run = provider === 'google' ? loadGoogle : loadYandex;

    sdk.promise = run(sdk, key, lang).then(
        function () { sdk.state = 'loaded'; },
        function (error) { sdk.state = 'failed'; throw error; });
    // the rejection is handled by every load call; this keeps it from being reported as unhandled
    sdk.promise.catch(function () { });

    _sdk[provider] = sdk;
    return sdk;
}

// ---------------------------------------------------------------------------------------------------------------------
// Public API

function getState(id) {
    return _maps.get(id);
}

function markerPoints(state) {
    const points = [];
    state.markers.forEach(function (entry) { points.push({ lat: entry.data.lat, lon: entry.data.lon }); });
    return points;
}

function addMarker(state, data) {
    const element = createMarkerElement(data, state.selectedId === data.id, function () { notify(state, 'OnMarkerClick', data.id); });
    const overlay = state.adapter.addOverlay(state, element, data.lat, data.lon);
    state.markers.set(data.id, { data: data, element: element, overlay: overlay });
}

function removeMarker(state, id) {
    const entry = state.markers.get(id);
    if (!entry) return;

    state.adapter.removeOverlay(state, entry.overlay);
    state.markers.delete(id);
}

window.gizmoGoMap = {
    // Loads the SDK of the provider with the key. Returns 'ok', 'failed' (can be repeated) or 'reload': the provider SDK is
    // already loaded with another key (the operator changed it) and only a page reload can load the new one.
    load: function (provider, key, lang) {
        if (!adapters[provider]) return Promise.resolve('failed');

        let sdk = _sdk[provider];

        if (sdk && sdk.key !== key && sdk.state !== 'failed') return Promise.resolve('reload');

        // a script that did not load is injected again
        if (!sdk || sdk.state === 'failed') sdk = startSdk(provider, key, lang);

        // a timed out load keeps loading: the next call waits for the same script
        return withTimeout(sdk.promise, LOAD_TIMEOUT_MS).then(
            function () { return sdk.authFailed ? 'failed' : 'ok'; },
            function () { return 'failed'; });
    },

    // Creates a map in the element. options: { provider: 'google' | 'yandex', mode: 'full' | 'preview', center: { lat, lon },
    // zoom }; the provider SDK must be loaded. Returns the map id.
    create: async function (element, options, dotNetRef) {
        const adapter = adapters[options.provider];
        if (!adapter) throw new Error('Unknown map provider.');

        const state = {
            id: _nextId++,
            provider: options.provider,
            adapter: adapter,
            map: null,
            dotNetRef: dotNetRef,
            element: element,
            zoom: options.zoom,
            markers: new Map(),
            cities: [],
            selectedId: null,
            user: null
        };

        await adapter.create(state, element, options);
        _maps.set(state.id, state);
        updateScale(state);

        const sdk = _sdk[options.provider];
        if (sdk && sdk.authFailed) notify(state, 'OnLoadFailed');

        return state.id;
    },

    // Replaces the club markers: [{ id, lat, lon, name, address, stateText, isOpen }].
    setMarkers: function (id, markers) {
        const state = getState(id);
        if (!state) return;

        const next = new Map();
        markers.forEach(function (data) { next.set(data.id, data); });

        Array.from(state.markers.keys()).forEach(function (markerId) {
            const entry = state.markers.get(markerId);
            const data = next.get(markerId);

            // a marker whose data changed is built again
            if (!data || JSON.stringify(data) !== JSON.stringify(entry.data)) removeMarker(state, markerId);
        });

        next.forEach(function (data, markerId) {
            if (!state.markers.has(markerId)) addMarker(state, data);
        });
    },

    // Replaces the city points: [{ lat, lon, name, count }]; a tap is reported with the index of the point.
    setCities: function (id, cities) {
        const state = getState(id);
        if (!state) return;

        state.cities.forEach(function (overlay) { state.adapter.removeOverlay(state, overlay); });
        state.cities = cities.map(function (data, index) {
            return state.adapter.addOverlay(state, createCityElement(data, function () { notify(state, 'OnCityClick', index); }), data.lat, data.lon);
        });
        updateScale(state);
    },

    // Marks the club marker as selected; null clears the selection.
    select: function (id, clubId) {
        const state = getState(id);
        if (!state) return;

        const previous = state.markers.get(state.selectedId);
        if (previous) previous.element.classList.remove('club-map-marker--selected');

        state.selectedId = clubId === undefined ? null : clubId;

        const current = state.markers.get(state.selectedId);
        if (current) current.element.classList.add('club-map-marker--selected');
    },

    // Fits the camera to all markers; one marker is centered with a close zoom.
    fit: function (id) {
        const state = getState(id);
        if (!state) return;

        const points = markerPoints(state);
        if (points.length === 0) return;

        if (points.length === 1) state.adapter.centerOn(state, points[0].lat, points[0].lon, SINGLE_POINT_ZOOM);
        else state.adapter.fitPoints(state, points);
    },

    zoomBy: function (id, delta) {
        const state = getState(id);
        if (state) state.adapter.zoomBy(state, delta);
    },

    // Shows the position of the device; null coordinates remove the dot.
    setUser: function (id, lat, lon) {
        const state = getState(id);
        if (!state) return;

        if (state.user) {
            state.adapter.removeOverlay(state, state.user);
            state.user = null;
        }

        if (lat === null || lat === undefined || lon === null || lon === undefined) return;

        state.user = state.adapter.addOverlay(state, createUserElement(), lat, lon);
    },

    centerOn: function (id, lat, lon, zoom) {
        const state = getState(id);
        if (state) state.adapter.centerOn(state, lat, lon, zoom);
    },

    // Removes the map; an unknown id is ignored.
    dispose: function (id) {
        const state = getState(id);
        if (!state) return;

        _maps.delete(id);
        state.dotNetRef = null;

        try {
            Array.from(state.markers.keys()).forEach(function (markerId) { removeMarker(state, markerId); });
            state.cities.forEach(function (overlay) { state.adapter.removeOverlay(state, overlay); });
            if (state.user) state.adapter.removeOverlay(state, state.user);
            state.adapter.destroy(state);
        } catch { }

        state.markers.clear();
        state.user = null;
    }
};
