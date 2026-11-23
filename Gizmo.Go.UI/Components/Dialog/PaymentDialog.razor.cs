using Gizmo.Go.UI.Services.Dialog;
using Gizmo.Go.UI.View.Services;
using Gizmo.Go.UI.View.States;
using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;

namespace Gizmo.Go.UI.Components.Dialog
{
    /// <summary>
    /// Payment sheet: the top up form, the method choice of a reservation payment, the waiting for the provider page
    /// and the result. All logic is in <see cref="PaymentViewService"/>.
    /// </summary>
    public partial class PaymentDialog : ComponentBase, IDisposable
    {
        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        [Inject]
        private PaymentViewState State { get; set; } = null!;

        [Inject]
        private PaymentViewService Service { get; set; } = null!;

        [Inject]
        private ILogger<PaymentDialog> Logger { get; set; } = null!;

        [Parameter, EditorRequired]
        public PaymentRequest Request { get; set; } = null!;

        [Parameter]
        public DialogDisplayOptions? DisplayOptions { get; set; }

        [Parameter]
        public EventCallback DismissCallback { get; set; }

        [Parameter]
        public EventCallback<PaymentDialogResult> ResultCallback { get; set; }

        // ErrorCallback, SuspendTimeoutCallback and Identifier are always supplied by the dialog controller (IComponentController.Parameters)
        [Parameter]
        public EventCallback<Exception> ErrorCallback { get; set; }

        [Parameter]
        public EventCallback<bool> SuspendTimeoutCallback { get; set; }

        [Parameter]
        public int Identifier { get; set; }

        private bool _isClosing;

        // the result card (success or failure) is a third of the screen
        private string ResultClass => State.Step switch
        {
            PaymentStep.Success => "giz-payment-dialog--result giz-payment-dialog--success",
            PaymentStep.Failure => "giz-payment-dialog--result giz-payment-dialog--failure",
            _ => string.Empty
        };

        protected override Task OnInitializedAsync()
        {
            State.OnChange += OnStateChanged;

            // the request is applied to the state before the first render
            return Service.InitializeAsync(Request);
        }

        public void Dispose()
        {
            State.OnChange -= OnStateChanged;
            Service.Detach(Request);
        }

        private void OnStateChanged(object? sender, EventArgs e) => _ = InvokeAsync(OnStateChangedAsync);

        private async Task OnStateChangedAsync()
        {
            try
            {
                StateHasChanged();

                // a completed reservation or booking payment, or a reservation that cannot be paid: the caller continues
                if (State.AutoCloseOutcome is not null)
                    await CloseAsync();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Cannot update the payment sheet.");
            }
        }

        private async Task CloseAsync()
        {
            if (_isClosing)
                return;

            _isClosing = true;
            var result = await Service.CloseAsync();
            await ResultCallback.InvokeAsync(result);
        }
    }
}
