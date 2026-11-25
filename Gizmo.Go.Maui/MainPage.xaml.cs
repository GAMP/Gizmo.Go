using Microsoft.AspNetCore.Components.WebView;

namespace Gizmo.Go.Maui
{
    public partial class MainPage : ContentPage
    {
        public MainPage()
        {
            InitializeComponent();
        }

        // a <video> element with the camera plays inside the page instead of the full screen player
        private void OnBlazorWebViewInitializing(object? sender, BlazorWebViewInitializingEventArgs e)
        {
#if IOS || MACCATALYST
            e.Configuration.AllowsInlineMediaPlayback = true;
#endif
        }

        // the page asks the WebView for the camera (QR login scanner) and the location (map)
        private void OnBlazorWebViewInitialized(object? sender, BlazorWebViewInitializedEventArgs e)
        {
#if ANDROID
            // the current chrome client can be read from API 26; below it the WebView keeps its own client and has no camera
            // (Android 7: the page reports the camera as denied, a known limit)
            if (OperatingSystem.IsAndroidVersionAtLeast(26) && e.WebView.WebChromeClient is { } chromeClient)
                e.WebView.SetWebChromeClient(new AppWebChromeClient(chromeClient, e.WebView));
#endif
        }
    }
}
