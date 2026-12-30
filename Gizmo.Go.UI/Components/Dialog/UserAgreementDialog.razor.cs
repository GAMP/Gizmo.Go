using Gizmo.Client.UI;
using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Dialog
{
    public partial class UserAgreementDialog : ComponentBase
    {
        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        [Parameter]
        public string Name { get; set; } = string.Empty;

        [Parameter]
        public string Agreement { get; set; } = string.Empty;

        [Parameter]
        public bool IsRejectable { get; set; }

        [Parameter]
        public DialogDisplayOptions? DisplayOptions { get; set; }

        [Parameter]
        public EventCallback DismissCallback { get; set; }

        [Parameter]
        public EventCallback<UserAgreementResult> ResultCallback { get; set; }

        // ErrorCallback, SuspendTimeoutCallback and Identifier are always supplied by the dialog controller (IComponentController.Parameters)
        [Parameter]
        public EventCallback<Exception> ErrorCallback { get; set; }

        [Parameter]
        public EventCallback<bool> SuspendTimeoutCallback { get; set; }

        [Parameter]
        public int Identifier { get; set; }

        private Task AcceptAsync() => ResultCallback.InvokeAsync(new UserAgreementResult() { Accepted = true });

        // the caller skips an optional agreement and routes a mandatory one back to login
        private Task CloseAsync() => DismissCallback.InvokeAsync();
    }
}
