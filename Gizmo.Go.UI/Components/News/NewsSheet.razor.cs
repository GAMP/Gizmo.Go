using System.Globalization;
using Gizmo.Go.Core.Models.News;
using Gizmo.Go.UI.View.States;
using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;

namespace Gizmo.Go.UI.Components.News
{
    /// <summary>
    /// All news one by one, opened on one of them. The tapped news is shown at once, the others load behind it.
    /// </summary>
    public partial class NewsSheet : ComponentBase, IDisposable
    {
        private readonly CancellationTokenSource _loadCts = new();
        private readonly ViewBlock<IReadOnlyList<NewsItem>> _news = new();
        private readonly HashSet<string> _failedImages = [];

        // -1 when the requested news is not in the list
        private int _index;

        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        [Inject]
        private ILogger<NewsSheet> Logger { get; set; } = null!;

        [Parameter, EditorRequired]
        public Func<CancellationToken, Task<IReadOnlyList<NewsItem>>> LoadNews { get; set; } = null!;

        /// <summary>
        /// Gets or sets the id of the news the sheet opens on.
        /// </summary>
        [Parameter]
        public int NewsId { get; set; }

        /// <summary>
        /// Gets or sets the news the sheet opens on when the caller already has it.
        /// </summary>
        [Parameter]
        public NewsItem? InitialNews { get; set; }

        [Parameter]
        public DialogDisplayOptions? DisplayOptions { get; set; }

        [Parameter]
        public EventCallback DismissCallback { get; set; }

        [Parameter]
        public EventCallback<EmptyComponentResult> ResultCallback { get; set; }

        // ErrorCallback, SuspendTimeoutCallback and Identifier are always supplied by the dialog controller (IComponentController.Parameters)
        [Parameter]
        public EventCallback<Exception> ErrorCallback { get; set; }

        [Parameter]
        public EventCallback<bool> SuspendTimeoutCallback { get; set; }

        [Parameter]
        public int Identifier { get; set; }

        private int Count => _index >= 0 ? _news.Value?.Count ?? 0 : 0;

        private NewsItem? Current => _news.Value is { } news ? news.ElementAtOrDefault(_index) : InitialNews;

        protected override Task OnInitializedAsync() => LoadAsync();

        public void Dispose()
        {
            _loadCts.Cancel();
            _loadCts.Dispose();
        }

        private async Task LoadAsync()
        {
            await _news.LoadAsync(async ct =>
            {
                var news = await LoadNews(ct);
                _index = news.Select(item => item.Id).ToList().IndexOf(NewsId);
                return news;
            }, Logger, "news", StateHasChanged, _loadCts.Token);
        }

        private void SetIndex(int index) => _index = index;

        // the day and the month in the order of the culture, the year only for another year
        private static string? GetDateText(NewsItem item) =>
            item.Date?.ToString(item.Date.Value.Year == DateTime.Now.Year ? "M" : "d MMMM yyyy", CultureInfo.CurrentCulture);

        private Task CloseAsync() => DismissCallback.InvokeAsync();
    }
}
