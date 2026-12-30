using Gizmo.Go.UI.Components;
using Gizmo.UI.View.States;
using Microsoft.Extensions.DependencyInjection;

namespace Gizmo.Go.UI.View.States.Pages.Registration
{
    [Register()]
    public sealed class UserRegistrationRedirectViewState : ViewStateBase
    {
        public ConfirmationStatus Status { get; internal set; } = ConfirmationStatus.Waiting;

        /// <summary>
        /// Gets the server name of the method (Telegram).
        /// </summary>
        public string MethodName { get; internal set; } = string.Empty;

        public Guid ChannelGuid { get; internal set; }

        public string? RedirectUrl { get; internal set; }
    }
}
