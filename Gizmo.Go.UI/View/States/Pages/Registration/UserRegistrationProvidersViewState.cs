using Gizmo.Go.Core.Models.Registration;
using Gizmo.UI.View.States;
using Microsoft.Extensions.DependencyInjection;

namespace Gizmo.Go.UI.View.States.Pages.Registration
{
    [Register()]
    public sealed class UserRegistrationProvidersViewState : ViewStateBase
    {
        /// <summary>
        /// Gets the methods shown now: the primary ones, or all after a failure or a request for another method.
        /// </summary>
        public IReadOnlyList<RegistrationProvider> Providers { get; internal set; } = [];

        public int? SelectedMethodId { get; internal set; }

        public IReadOnlyList<RegistrationAgreement> Agreements { get; internal set; } = [];

        public IReadOnlySet<int> AcceptedAgreementIds { get; internal set; } = new HashSet<int>();

        /// <summary>
        /// Gets if a method is chosen and all mandatory agreements are accepted.
        /// </summary>
        public bool CanContinue =>
            SelectedMethodId.HasValue && Agreements.All(a => a.IsRejectable || AcceptedAgreementIds.Contains(a.Id));

        /// <summary>
        /// Gets if the methods and the agreements are loaded.
        /// </summary>
        public bool IsLoaded { get; internal set; }

        public bool HasLoadError { get; internal set; }

        /// <summary>
        /// Gets the text about the method that has just failed.
        /// </summary>
        public string? ErrorMessage { get; internal set; }
    }
}
