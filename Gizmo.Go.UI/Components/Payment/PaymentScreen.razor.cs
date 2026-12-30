using Gizmo.Go.UI.Components.Common;
using Gizmo.Go.UI.Services.Dialog;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Payment
{
    /// <summary>
    /// State of a payment on the full screen: what happens, the session and the amount.
    /// </summary>
    public partial class PaymentScreen : ComponentBase
    {
        [Parameter, EditorRequired]
        public string Title { get; set; } = string.Empty;

        [Parameter]
        public GoIconKind Icon { get; set; } = GoIconKind.Clock;

        /// <summary>
        /// Gets or sets what happens with the payment; null while it is loading.
        /// </summary>
        [Parameter]
        public string? Heading { get; set; }

        [Parameter]
        public string? Text { get; set; }

        /// <summary>
        /// Gets or sets the session to show; null shows none.
        /// </summary>
        [Parameter]
        public PaymentSession? Session { get; set; }

        [Parameter]
        public string AmountLabel { get; set; } = string.Empty;

        [Parameter]
        public decimal Amount { get; set; }

        /// <summary>
        /// Gets or sets the text under the amount.
        /// </summary>
        [Parameter]
        public string? Note { get; set; }

        [Parameter]
        public RenderFragment? Actions { get; set; }

        /// <summary>
        /// Gets or sets the back action; without it there is no button.
        /// </summary>
        [Parameter]
        public EventCallback OnBack { get; set; }
    }
}
