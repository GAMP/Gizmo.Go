using Gizmo.Go.Core.Models.Booking;
using Gizmo.Go.UI.View.States;
using Gizmo.UI.Services;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Dialog
{
    /// <summary>
    /// Booking rules: a sheet built from the booking options.
    /// </summary>
    public partial class RulesDialog : ComponentBase, IDisposable
    {
        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        [Inject]
        private ILogger<RulesDialog> Logger { get; set; } = null!;

        private readonly CancellationTokenSource _loadCts = new();
        private readonly ViewBlock<BookingOptions> _options = new();

        [Parameter, EditorRequired]
        public Func<CancellationToken, Task<BookingOptions>> LoadOptions { get; set; } = null!;

        [Parameter]
        public string Title { get; set; } = string.Empty;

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

        protected override Task OnInitializedAsync() => LoadAsync();

        private Task LoadAsync() =>
            _options.LoadAsync(ct => LoadOptions(ct)!, Logger, "booking rules", StateHasChanged, _loadCts.Token);

        public void Dispose()
        {
            _loadCts.Cancel();
            _loadCts.Dispose();
        }

        private Task CloseAsync() => ResultCallback.InvokeAsync(new EmptyComponentResult());
    }
}
