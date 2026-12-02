using Gizmo.Go.Core.Models.Agreements;
using Gizmo.Go.Core.Models.Branch;
using Gizmo.Go.Core.Models.Options;
using Gizmo.UI;
using Gizmo.UI.View.States;
using Microsoft.Extensions.DependencyInjection;

namespace Gizmo.Go.UI.View.States.Pages
{
    [Register()]
    public sealed class ClubViewState : ViewStateBase
    {
        public ViewBlock<BranchDetails> Details { get; } = new();

        public ViewBlock<IReadOnlyList<UserAgreement>> Agreements { get; } = new();

        public bool IsClubRulesExpanded { get; internal set; }

        /// <summary>
        /// Gets the active map provider; <see cref="GoMapProvider.None"/> when no map is configured or the options are not loaded.
        /// </summary>
        public GoMapProvider MapProvider { get; internal set; }

        public string? MapApiKey { get; internal set; }

        /// <summary>
        /// Gets whether the club does not exist or is not active (the load succeeded without a result).
        /// </summary>
        public bool IsNotFound { get; internal set; }

        /// <summary>
        /// Gets whether the working hours of the whole week are shown.
        /// </summary>
        public bool IsScheduleExpanded { get; internal set; }
    }
}
