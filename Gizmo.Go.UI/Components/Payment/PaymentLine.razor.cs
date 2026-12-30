using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Payment
{
    /// <summary>
    /// A named amount.
    /// </summary>
    public partial class PaymentLine : ComponentBase
    {
        [Parameter, EditorRequired]
        public string Label { get; set; } = string.Empty;

        [Parameter, EditorRequired]
        public decimal Amount { get; set; }
    }
}
