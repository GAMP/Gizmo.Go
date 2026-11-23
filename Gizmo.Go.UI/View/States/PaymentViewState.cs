using Gizmo.Go.Core.Models.Payment;
using Gizmo.Go.UI.Helpers;
using Gizmo.Go.UI.Services.Dialog;
using Gizmo.UI;
using Gizmo.UI.View.States;
using Microsoft.Extensions.DependencyInjection;

namespace Gizmo.Go.UI.View.States
{
    /// <summary>
    /// What the payment sheet shows.
    /// </summary>
    public enum PaymentStep
    {
        /// <summary>
        /// The options are loading or the payment is starting.
        /// </summary>
        Loading,

        /// <summary>
        /// Online payment is not available (no method, no amount to choose) or the options could not be loaded.
        /// </summary>
        Unavailable,

        /// <summary>
        /// The top up form: amount and method.
        /// </summary>
        Form,

        /// <summary>
        /// Waiting for the payment on the provider page.
        /// </summary>
        Waiting,

        /// <summary>
        /// A top up is completed.
        /// </summary>
        Success,

        /// <summary>
        /// The payment failed, was declined, expired or was canceled.
        /// </summary>
        Failure
    }

    /// <summary>
    /// State of the payment sheet (top up, payment of a reservation, payment of a booking). One sheet at a time.
    /// </summary>
    [Register()]
    public sealed class PaymentViewState : ViewStateBase
    {
        /// <summary>
        /// Gets the request the sheet is opened with.
        /// </summary>
        public PaymentRequest? Request { get; internal set; }

        public PaymentStep Step { get; internal set; } = PaymentStep.Loading;

        /// <summary>
        /// Gets the top up options and the online payment methods; null until loaded.
        /// </summary>
        public PaymentOptions? Options { get; internal set; }

        /// <summary>
        /// Gets whether the options could not be loaded (the unavailable step offers a retry).
        /// </summary>
        public bool HasLoadError { get; internal set; }

        /// <summary>
        /// Gets the chosen amount; null while a custom amount is empty or not a number.
        /// </summary>
        public decimal? Amount { get; internal set; }

        /// <summary>
        /// Gets whether the custom amount field is the chosen amount.
        /// </summary>
        public bool IsCustom { get; internal set; }

        /// <summary>
        /// Gets the text of the custom amount field.
        /// </summary>
        public string CustomText { get; internal set; } = string.Empty;

        public TopUpAmountError AmountError { get; internal set; }

        /// <summary>
        /// Gets the chosen online payment method id.
        /// </summary>
        public int? MethodId { get; internal set; }

        /// <summary>
        /// Gets whether a server request of the sheet is running.
        /// </summary>
        public bool IsBusy { get; internal set; }

        /// <summary>
        /// Gets the resource key of the reason the payment could not be started; null when there is none.
        /// </summary>
        public string? ErrorKey { get; internal set; }

        /// <summary>
        /// Gets the started payment.
        /// </summary>
        public PaymentStart? Payment { get; internal set; }

        /// <summary>
        /// Gets how the sheet leaves by itself (a reservation or booking payment that is completed, a reservation that
        /// cannot be paid); null while the user decides.
        /// </summary>
        public PaymentDialogOutcome? AutoCloseOutcome { get; internal set; }

        /// <summary>
        /// Gets the chosen online payment method.
        /// </summary>
        public OnlinePaymentMethod? Method => Options?.Methods.FirstOrDefault(method => method.Id == MethodId);

        internal void Reset(PaymentRequest? request)
        {
            Request = request;
            Step = PaymentStep.Loading;
            Options = null;
            HasLoadError = false;
            Amount = null;
            IsCustom = false;
            CustomText = string.Empty;
            AmountError = TopUpAmountError.None;
            MethodId = null;
            IsBusy = false;
            ErrorKey = null;
            Payment = null;
            AutoCloseOutcome = null;
        }
    }
}
