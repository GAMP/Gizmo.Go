using System.Reflection;
using Gizmo.Go.Core.Services;
using Gizmo.Go.UI.Helpers;
using Gizmo.Go.UI.Services.Dialog;
using Gizmo.Go.UI.View.States.Pages;
using Gizmo.UI;
using Gizmo.UI.Services;
using Gizmo.UI.View.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Gizmo.Go.UI.View.Services.Pages
{
    /// <summary>
    /// "About the app" screen: the version and the app-side documents.
    /// </summary>
    [Register()]
    [Route(NavigationHelper.ProfileAboutRoute)]
    public sealed class ProfileAboutViewService : ViewStateServiceBase<ProfileAboutViewState>
    {
        private readonly NavigationService _navigationService;
        private readonly IMobileOptionsService _mobileOptionsService;
        private readonly IExternalLauncher _externalLauncher;
        private readonly IGizmoGoDialogService _dialogService;

        public ProfileAboutViewService(
            ProfileAboutViewState viewState,
            ILogger<ProfileAboutViewService> logger,
            IServiceProvider serviceProvider,
            NavigationService navigationService,
            IMobileOptionsService mobileOptionsService,
            IExternalLauncher externalLauncher,
            IGizmoGoDialogService dialogService) : base(viewState, logger, serviceProvider)
        {
            _navigationService = navigationService;
            _mobileOptionsService = mobileOptionsService;
            _externalLauncher = externalLauncher;
            _dialogService = dialogService;
            ViewState.Version = GetVersion();
        }

        public Task LoadAsync(CancellationToken cancellationToken)
        {
            ViewState.Items.Reset();
            ViewState.HasOpenError = false;
            return ViewState.Items.LoadAsync(async ct => (await _mobileOptionsService.GetAsync(ct)).AboutItems,
                Logger, "mobile About items", RaiseViewStateChanged, cancellationToken);
        }

        public async Task OpenItemAsync(int index, CancellationToken cancellationToken)
        {
            if (ViewState.Items.Value is not { } items || index < 0 || index >= items.Count)
                return;

            ViewState.HasOpenError = false;
            RaiseViewStateChanged();

            var item = items[index];
            try
            {
                if (item.Url is { } url && Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                    (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                {
                    await _externalLauncher.OpenWebLinkAsync(uri.AbsoluteUri, cancellationToken);
                }
                else if (item.Text is { } body)
                {
                    await _dialogService.ShowAboutTextDialogAsync(item.Title, body, cancellationToken);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                if (cancellationToken.IsCancellationRequested)
                    return;

                Logger.LogError(ex, "Cannot open the mobile About item.");
                ViewState.HasOpenError = true;
                RaiseViewStateChanged();
            }
        }

        /// <summary>
        /// Returns to the previous screen; an entry opened directly (without an app history) opens the profile.
        /// </summary>
        /// <param name="historyEntryState">History entry state of the current screen.</param>
        public Task BackAsync(string? historyEntryState) => _navigationService.GoBackOrNavigateAsync(historyEntryState, NavigationHelper.ProfileRoute);

        // the informational version carries the build metadata after '+' (the commit), which is not a part of the version
        private static string GetVersion()
        {
            var assembly = typeof(App).Assembly;
            var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                ?? assembly.GetName().Version?.ToString()
                ?? string.Empty;

            var metadataIndex = version.IndexOf('+');
            return metadataIndex < 0 ? version : version[..metadataIndex];
        }
    }
}
