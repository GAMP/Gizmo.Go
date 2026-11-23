using Gizmo.Go.Core.Models.Payment;
using Gizmo.Go.UI.Helpers;
using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Payment
{
    /// <summary>
    /// Top up amount and payment method: the presets, the custom amount and the method selector, as the server returns
    /// them (a part the server does not offer is not shown). Shared by the payment sheet and the booking confirmation step.
    /// </summary>
    public partial class TopUpAmountForm : ComponentBase
    {
        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        // the amounts are formatted with the current culture currency, the custom amount field shows its symbol
        private static string CurrencySymbol => System.Globalization.CultureInfo.CurrentCulture.NumberFormat.CurrencySymbol;

        [Parameter, EditorRequired]
        public PaymentOptions Options { get; set; } = null!;

        [Parameter]
        public decimal? Amount { get; set; }

        [Parameter]
        public bool IsCustom { get; set; }

        [Parameter]
        public string CustomText { get; set; } = string.Empty;

        [Parameter]
        public TopUpAmountError Error { get; set; }

        [Parameter]
        public bool IsDisabled { get; set; }

        [Parameter]
        public EventCallback<decimal> OnPreset { get; set; }

        [Parameter]
        public EventCallback OnCustom { get; set; }

        [Parameter]
        public EventCallback<string> OnCustomText { get; set; }

        private string ErrorText => Error switch
        {
            TopUpAmountError.BelowMinimum => LocalizationService.GetString(TopUpAmountHelper.GetErrorKey(Error), ReservationDisplayHelper.FormatAmount(Options.MinimumValue ?? 0)),
            TopUpAmountError.AboveMaximum => LocalizationService.GetString(TopUpAmountHelper.GetErrorKey(Error), ReservationDisplayHelper.FormatAmount(Options.MaximumValue ?? 0)),
            _ => LocalizationService.GetString(TopUpAmountHelper.GetErrorKey(Error))
        };
    }
}
