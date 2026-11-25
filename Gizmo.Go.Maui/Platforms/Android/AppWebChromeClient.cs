using Android;
using Android.Content.PM;
using Android.OS;
using Android.Webkit;
using AndroidX.Core.Content;

namespace Gizmo.Go.Maui
{
    /// <summary>
    /// Wraps the chrome client of the BlazorWebView: lets the app page use the camera and the location when the app has the matching permission
    /// and leaves everything else to the wrapped client.
    /// </summary>
    internal sealed class AppWebChromeClient : WebChromeClient
    {
        private readonly WebChromeClient _inner;
        private readonly global::Android.Webkit.WebView _webView;

        public AppWebChromeClient(WebChromeClient inner, global::Android.Webkit.WebView webView)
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

        public override void OnGeolocationPermissionsShowPrompt(string? origin, GeolocationPermissions.ICallback? callback)
        {
            if (callback is null)
                return;

            var context = Platform.CurrentActivity;
            var granted = context is not null
                && (ContextCompat.CheckSelfPermission(context, Manifest.Permission.AccessFineLocation) == Permission.Granted
                    || ContextCompat.CheckSelfPermission(context, Manifest.Permission.AccessCoarseLocation) == Permission.Granted);

            // allowed once (not retained) and only for the page of the app itself
            callback.Invoke(origin, granted && IsAppOrigin(origin), false);
        }

        public override bool OnCreateWindow(global::Android.Webkit.WebView? view, bool isDialog, bool isUserGesture, Message? resultMsg) =>
            _inner.OnCreateWindow(view, isDialog, isUserGesture, resultMsg);

        public override bool OnShowFileChooser(global::Android.Webkit.WebView? webView, IValueCallback? filePathCallback, FileChooserParams? fileChooserParams) =>
            _inner.OnShowFileChooser(webView, filePathCallback, fileChooserParams);

        // only the page of the app itself gets the camera and the location, not a frame of another site
        private bool IsAppOrigin(global::Android.Net.Uri? origin) =>
            origin is not null && IsAppOrigin(origin.Scheme, origin.Host, origin.Port);

        // the geolocation prompt gives the origin as a string such as "https://host:port"
        private bool IsAppOrigin(string? origin)
        {
            if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri))
                return false;

            return IsAppOrigin(uri.Scheme, uri.Host, uri.IsDefaultPort ? -1 : uri.Port);
        }

        private bool IsAppOrigin(string? scheme, string? host, int port)
        {
            if (!Uri.TryCreate(_webView.Url, UriKind.Absolute, out var page))
                return false;

            var pagePort = page.IsDefaultPort ? -1 : page.Port;

            return string.Equals(scheme, page.Scheme, StringComparison.OrdinalIgnoreCase)
                && string.Equals(host, page.Host, StringComparison.OrdinalIgnoreCase)
                && port == pagePort;
        }
    }
}
