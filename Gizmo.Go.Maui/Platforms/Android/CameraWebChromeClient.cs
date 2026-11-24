using Android;
using Android.Content.PM;
using Android.OS;
using Android.Webkit;
using AndroidX.Core.Content;

namespace Gizmo.Go.Maui
{
    /// <summary>
    /// Wraps the chrome client of the BlazorWebView: lets the app page use the camera when the app has the camera permission
    /// and leaves everything else to the wrapped client.
    /// </summary>
    internal sealed class CameraWebChromeClient : WebChromeClient
    {
        private readonly WebChromeClient _inner;
        private readonly global::Android.Webkit.WebView _webView;

        public CameraWebChromeClient(WebChromeClient inner, global::Android.Webkit.WebView webView)
        {
            _inner = inner;
            _webView = webView;
        }

        public override void OnPermissionRequest(PermissionRequest? request)
        {
            if (request is null)
                return;

            var resources = request.GetResources() ?? [];
            var onlyCamera = resources.Length > 0 && resources.All(resource => resource == PermissionRequest.ResourceVideoCapture);
            var context = Platform.CurrentActivity;

            if (onlyCamera && IsAppOrigin(request.Origin) && context is not null
                && ContextCompat.CheckSelfPermission(context, Manifest.Permission.Camera) == Permission.Granted)
                request.Grant(resources);
            else
                request.Deny();
        }

        public override bool OnCreateWindow(global::Android.Webkit.WebView? view, bool isDialog, bool isUserGesture, Message? resultMsg) =>
            _inner.OnCreateWindow(view, isDialog, isUserGesture, resultMsg);

        public override bool OnShowFileChooser(global::Android.Webkit.WebView? webView, IValueCallback? filePathCallback, FileChooserParams? fileChooserParams) =>
            _inner.OnShowFileChooser(webView, filePathCallback, fileChooserParams);

        // only the page of the app itself gets the camera, not a frame of another site
        private bool IsAppOrigin(global::Android.Net.Uri? origin)
        {
            if (origin is null || !Uri.TryCreate(_webView.Url, UriKind.Absolute, out var page))
                return false;

            var pagePort = page.IsDefaultPort ? -1 : page.Port;

            return string.Equals(origin.Scheme, page.Scheme, StringComparison.OrdinalIgnoreCase)
                && string.Equals(origin.Host, page.Host, StringComparison.OrdinalIgnoreCase)
                && origin.Port == pagePort;
        }
    }
}
