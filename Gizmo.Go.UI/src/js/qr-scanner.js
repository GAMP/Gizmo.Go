// Gizmo Go - QR scanner: camera preview in a <video> element and QR decoding with jsQR.
import jsQR from 'jsqr';

const MAX_FRAME_SIZE = 640;

// decoding every display frame costs battery on weak phones; a few attempts per second are enough for a held phone
const SCAN_INTERVAL_MS = 150;

let _stream = null;
let _video = null;
let _dotNetRef = null;
let _frameRequest = 0;
let _lastScan = 0;
let _canvas = null;
let _context = null;

function stopLoop() {
    if (_frameRequest) {
        cancelAnimationFrame(_frameRequest);
        _frameRequest = 0;
    }
}

function stopStream() {
    if (_stream) {
        _stream.getTracks().forEach(function (track) {
            track.onended = null;
            track.stop();
        });
        _stream = null;
    }

    if (_video) {
        _video.srcObject = null;
        _video = null;
    }
}

function notify(method, argument) {
    if (!_dotNetRef) return;

    // the .NET reference may be disposed already (the page was left)
    try {
        const call = argument === undefined
            ? _dotNetRef.invokeMethodAsync(method)
            : _dotNetRef.invokeMethodAsync(method, argument);
        call.catch(function () { });
    } catch { }
}

function scanFrame(time) {
    _frameRequest = 0;
    if (!_stream || !_video) return;

    if (time - _lastScan < SCAN_INTERVAL_MS) {
        _frameRequest = requestAnimationFrame(scanFrame);
        return;
    }

    _lastScan = time;

    if (_video.readyState === _video.HAVE_ENOUGH_DATA && _video.videoWidth > 0) {
        const scale = Math.min(1, MAX_FRAME_SIZE / Math.max(_video.videoWidth, _video.videoHeight));
        const width = Math.max(1, Math.round(_video.videoWidth * scale));
        const height = Math.max(1, Math.round(_video.videoHeight * scale));

        if (!_canvas) {
            _canvas = document.createElement('canvas');
            _context = _canvas.getContext('2d', { willReadFrequently: true });
        }

        _canvas.width = width;
        _canvas.height = height;
        _context.drawImage(_video, 0, 0, width, height);

        const image = _context.getImageData(0, 0, width, height);
        const code = jsQR(image.data, width, height, { inversionAttempts: 'dontInvert' });
        if (code && code.data) {
            // one code per run: the page starts the scanner again for the next scan
            notify('OnQrDecoded', code.data);
            return;
        }
    }

    _frameRequest = requestAnimationFrame(scanFrame);
}

function startLoop() {
    stopLoop();
    _lastScan = 0;
    _frameRequest = requestAnimationFrame(scanFrame);
}

window.gizmoGoQrScanner = {
    // Starts the camera in the video element. Returns 'ok', 'insecure', 'nocamera', 'denied' or 'error'.
    start: async function (video, dotNetRef) {
        window.gizmoGoQrScanner.stop();

        if (!window.isSecureContext || !navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
            return 'insecure';
        }

        let stream;
        try {
            stream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' }, audio: false });
        } catch (error) {
            const name = error && error.name;
            if (name === 'NotAllowedError' || name === 'SecurityError') return 'denied';
            if (name === 'NotFoundError' || name === 'OverconstrainedError' || name === 'DevicesNotFoundError') return 'nocamera';
            return 'error';
        }

        try {
            video.setAttribute('playsinline', '');
            video.muted = true;
            video.srcObject = stream;
            await video.play();
        } catch {
            stream.getTracks().forEach(function (track) { track.stop(); });
            video.srcObject = null;
            return 'error';
        }

        _stream = stream;
        _video = video;
        _dotNetRef = dotNetRef;

        stream.getVideoTracks().forEach(function (track) {
            track.onended = function () {
                stopLoop();
                notify('OnQrScannerError', 'error');
            };
        });

        startLoop();
        return 'ok';
    },

    // Stops the decoding and the camera.
    stop: function () {
        stopLoop();
        stopStream();
        _dotNetRef = null;
    }
};
