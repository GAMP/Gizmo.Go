using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components
{
    /// <summary>
    /// Confirmation in another app (Telegram): waiting, confirmed and failed states.
    /// Shared by registration and password recovery.
    /// </summary>
    public partial class RedirectConfirmation : ComponentBase
    {
        [Inject] private ILocalizationService LocalizationService { get; set; } = null!;

        [Parameter] public ConfirmationStatus Status { get; set; }

        [Parameter] public string MethodName { get; set; } = string.Empty;

        [Parameter] public Guid ChannelGuid { get; set; }

        /// <summary>
        /// Shows the button that opens the link: the browser can block the automatic opening.
        /// </summary>
        [Parameter] public bool CanOpen { get; set; }

        [Parameter] public EventCallback OnOpen { get; set; }
        [Parameter] public EventCallback OnContinue { get; set; }
        [Parameter] public EventCallback OnRetry { get; set; }
        [Parameter] public EventCallback OnAlternative { get; set; }
    }
}
