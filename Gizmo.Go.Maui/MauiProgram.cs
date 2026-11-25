using Gizmo;
using Gizmo.Go.Core.Configuration;
using Gizmo.Go.Core.Extensions;
using Gizmo.Go.Core.Services;
using Gizmo.Go.Maui.Services;
using Gizmo.Go.Provider.Direct.Extensions;
using Gizmo.Go.Provider.Platform.Extensions;
using Gizmo.Go.UI.Providers;
using Gizmo.Go.UI.Extensions;
using Gizmo.UI;
using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;

namespace Gizmo.Go.Maui
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder.UseMauiApp<App>();

            builder.Services.AddMauiBlazorWebView();

#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
            builder.Logging.AddDebug();
#endif

            // configuration from embedded appsettings.json
            var stream = typeof(MauiProgram).Assembly.GetManifestResourceStream("Gizmo.Go.Maui.wwwroot.appsettings.json");
            if (stream is not null)
            {
                var config = new ConfigurationBuilder().AddJsonStream(stream).Build();
                builder.Configuration.AddConfiguration(config);
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("WARNING: appsettings.json embedded resource not found.");
            }

            builder.Services.AddGizmoGoCore(builder.Configuration);

            // localization
            builder.Services.AddLocalization(opt => opt.ResourcesPath = "Resources");
            builder.Services.AddSingleton<IStringLocalizer, StringLocalizer<UI.Resources>>();
            builder.Services.AddSingleton<AssemblyResourcesLocalizationService>();
            builder.Services.AddSingleton<IAssemblyResourcesLocalizationService>(sp => sp.GetRequiredService<AssemblyResourcesLocalizationService>());
            builder.Services.AddSingleton<ILocalizationService, MauiLocalizationService>();

            // UI services, view states, and view services
            var uiAssembly = typeof(UI.App).Assembly;
            builder.Services.AddUIServices();
            builder.Services.AddViewStates(uiAssembly);
            builder.Services.AddViewServices(uiAssembly);

            // token storage (MAUI SecureStorage)
            builder.Services.AddSingleton<ITokenStorageService, SecureStorageTokenStorageService>();

            // device settings (language, notification switches; MAUI Preferences)
            builder.Services.AddSingleton<IDeviceSettingsService, PreferencesDeviceSettingsService>();
            builder.Services.AddGizmoGoUI();

            // external launcher
            builder.Services.AddSingleton<IExternalLauncher, MauiExternalLauncher>();

            // camera (QR login) and location permissions
            builder.Services.AddSingleton<ICameraPermissionService, MauiCameraPermissionService>();
            builder.Services.AddSingleton<ILocationPermissionService, MauiLocationPermissionService>();

            // app lifecycle
            builder.Services.AddSingleton<MauiAppLifecycleService>();
            builder.Services.AddSingleton<IAppLifecycleService>(sp =>
                sp.GetRequiredService<MauiAppLifecycleService>());

            // auth infrastructure
            builder.Services.AddAuthorizationCore();
            builder.Services.AddCascadingAuthenticationState();
            builder.Services.AddSingleton<GoAuthenticationStateProvider>();
            builder.Services.AddSingleton<AuthenticationStateProvider>(sp => sp.GetRequiredService<GoAuthenticationStateProvider>());

            // provider
            var settings = builder.Configuration.GetSection("GizmoGo").Get<GizmoGoSettings>();

            switch (settings?.Provider)
            {
                case ProviderMode.Platform:
                    builder.Services.AddGizmoGoPlatform();
                    break;
                case ProviderMode.Direct:
                default:
                    builder.Services.AddGizmoGoDirect();
                    break;
            }

            var app = builder.Build();

            // the app has no language selection: the start culture always comes from the server mobile options
            // in App.razor.cs (a synchronous call here risks the Android startup deadlock)

            // NOTE: Auth session restore and view service initialization happen in
            // App.razor.cs OnInitializedAsync to avoid blocking the main thread
            // during MAUI startup (which can cause deadlocks on Android).

            return app;
        }
    }
}
