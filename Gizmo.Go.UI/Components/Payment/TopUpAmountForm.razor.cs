using System.Globalization;
using Gizmo.Go.Core.Models.Payment;
using Gizmo.Go.UI.Helpers;
using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Payment
{
    /// <summary>
    /// Top up amount: the field and the presets that fill it. A part the club does not offer is not shown.
    /// </summary>
    public partial class TopUpAmountForm : ComponentBase
    {
        private const string InputId = "top-up-amount";

        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        // the amounts are formatted with the currency of the current culture, the field shows its symbol
        private static string CurrencySymbol => CultureInfo.CurrentCulture.NumberFormat.CurrencySymbol;

        [Parameter, EditorRequired]
        public PaymentOptions Options { get; set; } = null!;

        [Parameter]
        public decimal? Amount { get; set; }

        [Parameter]
        public string AmountText { get; set; } = string.Empty;

        [Parameter]
        public bool IsDisabled { get; set; }

        [Parameter]
        public EventCallback<decimal> OnPreset { get; set; }

        [Parameter]
        public EventCallback<string> OnAmountText { get; set; }

        // an empty field is not a mistake yet
        private string? ErrorText => string.IsNullOrWhiteSpace(AmountText) || TopUpAmountHelper.IsValid(Options, Amount)
            ? null
            : TopUpAmountHelper.GetErrorText(Options, LocalizationService);
    }
}
