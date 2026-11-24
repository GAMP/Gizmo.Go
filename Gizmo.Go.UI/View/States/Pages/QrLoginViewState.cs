using Gizmo.UI;
using Gizmo.UI.View.States;
using Microsoft.Extensions.DependencyInjection;

namespace Gizmo.Go.UI.View.States.Pages
{
    [Register()]
    public sealed class QrLoginViewState : ViewStateBase
    {
        /// <summary>
        /// Gets the current step of the screen.
        /// </summary>
        public QrLoginState State { get; internal set; } = QrLoginState.Scanning;

        /// <summary>
        /// Gets the name of the club the user logged in (set on success).
        /// </summary>
        public string? BranchName { get; internal set; }

        /// <summary>
        /// Gets the resource key of the failure reason text.
        /// </summary>
        public string ErrorKey { get; internal set; } = string.Empty;

        /// <summary>
        /// Gets the reservation PIN typed by the user (<see cref="QrLoginState.PinRequired"/>).
        /// </summary>
        public string? Pin { get; internal set; }

        /// <summary>
        /// Gets whether the last sent PIN did not let the user in.
        /// </summary>
        public bool IsPinInvalid { get; internal set; }

        /// <summary>
        /// Gets whether the login with the PIN is being sent.
        /// </summary>
        public bool IsSendingPin { get; internal set; }
    }
}
