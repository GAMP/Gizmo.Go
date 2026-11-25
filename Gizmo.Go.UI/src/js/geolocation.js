// Gizmo Go - device geolocation over navigator.geolocation (both hosts).

const POSITION_TIMEOUT_MS = 10000;

// a position read less than a minute ago is reused
const POSITION_MAX_AGE_MS = 60000;

window.gizmoGoGeolocation = {
    // Returns 'granted', 'denied', 'prompt' or 'unknown' (no Permissions API) without asking the user.
    queryPermission: async function () {
        if (!navigator.permissions || !navigator.permissions.query) return 'unknown';

        try {
            const status = await navigator.permissions.query({ name: 'geolocation' });
            return status.state;
        } catch {
            return 'unknown';
        }
    },

    // Reads the position. Returns { status: 'ok' | 'denied' | 'unavailable' | 'timeout', lat, lon }.
    getPosition: function () {
        return new Promise(function (resolve) {
            if (!window.isSecureContext || !navigator.geolocation) {
                resolve({ status: 'unavailable', lat: 0, lon: 0 });
                return;
            }

            navigator.geolocation.getCurrentPosition(
                function (position) {
                    resolve({ status: 'ok', lat: position.coords.latitude, lon: position.coords.longitude });
                },
                function (error) {
                    // 1 = PERMISSION_DENIED, 3 = TIMEOUT
                    const status = error && error.code === 1 ? 'denied' : error && error.code === 3 ? 'timeout' : 'unavailable';
                    resolve({ status: status, lat: 0, lon: 0 });
                },
                { enableHighAccuracy: false, timeout: POSITION_TIMEOUT_MS, maximumAge: POSITION_MAX_AGE_MS });
        });
    }
};
