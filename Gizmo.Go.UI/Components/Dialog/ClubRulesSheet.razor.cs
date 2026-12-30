using Gizmo.Go.Core.Models.Agreements;
using Gizmo.Go.UI.View.States;
using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;

namespace Gizmo.Go.UI.Components.Dialog
{
    /// <summary>
    /// Rules of the club: the texts of its agreements one after another.
    /// </summary>
    public partial class ClubRulesSheet : ComponentBase, IDisposable
    {
        private readonly CancellationTokenSource _loadCts = new();
        private readonly ViewBlock<IReadOnlyList<UserAgreement>> _agreements = new();

        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        [Inject]
        private ILogger<ClubRulesSheet> Logger { get; set; } = null!;

        [Parameter, EditorRequired]
        public Func<CancellationToken, Task<IReadOnlyList<UserAgreement>>> LoadAgreements { get; set; } = null!;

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

        public void Dispose()
        {
            _loadCts.Cancel();
            _loadCts.Dispose();
        }

        private Task LoadAsync() =>
            _agreements.LoadAsync(ct => LoadAgreements(ct)!, Logger, "club agreements", StateHasChanged, _loadCts.Token);

        private Task CloseAsync() => DismissCallback.InvokeAsync();
    }
}
