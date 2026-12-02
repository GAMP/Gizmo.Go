using Gizmo.Go.UI.Components.Profile;
using Gizmo.Go.UI.View.Services.Pages;
using Gizmo.Go.UI.View.States.Pages;
using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Pages
{
    public partial class ProfileAbout : ComponentBase, IDisposable
    {
        private readonly CancellationTokenSource _pageCts = new();

        [Inject]
        private ProfileAboutViewState ProfileAboutViewState { get; set; } = null!;

        [Inject]
        private ProfileAboutViewService ProfileAboutViewService { get; set; } = null!;

        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        [Inject]
        private NavigationManager NavigationManager { get; set; } = null!;

        protected override void OnInitialized()
        {
            this.SubscribeChange(ProfileAboutViewState);
            base.OnInitialized();
        }

        protected override Task OnInitializedAsync() => LoadAsync();

        public void Dispose()
        {
            this.UnsubscribeChange(ProfileAboutViewState);
            _pageCts.Cancel();
            _pageCts.Dispose();
        }

        private IReadOnlyList<DocumentList.DocumentListItem> GetItems() =>
            ProfileAboutViewState.Items.Value
                ?.Select((item, index) => new DocumentList.DocumentListItem(index, item.Title, item.Url != null, item.IconUrl))
                .ToArray() ?? [];

        private Task LoadAsync() => ProfileAboutViewService.LoadAsync(_pageCts.Token);

        private Task OpenItemAsync(int index) => ProfileAboutViewService.OpenItemAsync(index, _pageCts.Token);

        private Task BackAsync() => ProfileAboutViewService.BackAsync(NavigationManager.HistoryEntryState);
    }
}
