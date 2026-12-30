using Gizmo.Go.UI.Components;
using Gizmo.UI.View.States;
using Microsoft.Extensions.DependencyInjection;

namespace Gizmo.Go.UI.View.States.Pages.Registration
{
    [Register()]
    public sealed class UserRegistrationCallViewState : ViewStateBase
    {
        public ConfirmationStatus Status { get; internal set; }

        /// <summary>
        /// Gets the number of the club the user calls.
        /// </summary>
        public string CallNumber { get; internal set; } = string.Empty;

        /// <summary>
        /// Gets the entered phone.
        /// </summary>
        public string UserPhone { get; internal set; } = string.Empty;

        /// <summary>
        /// Gets if the code can be requested instead of the call.
        /// </summary>
        public bool IsCodeAvailable { get; internal set; }

        public bool IsLoading { get; internal set; }
    }
}
