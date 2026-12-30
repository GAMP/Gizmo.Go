using Gizmo.Go.Core.Models.Branch;
using Gizmo.Go.UI.Helpers;
using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Club
{
    /// <summary>
    /// Club card of Home and of the map: the photo and the texts open the club, the button starts the booking.
    /// </summary>
    public partial class ClubCard : ComponentBase
    {
        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        [Parameter, EditorRequired]
        public Branch Club { get; set; } = null!;

        /// <summary>
        /// Gets or sets whether the card has the wide photo (the only club).
        /// </summary>
        [Parameter]
        public bool IsLarge { get; set; }

        /// <summary>
        /// Gets or sets the distance from the device to the club, shown after the hours.
        /// </summary>
        [Parameter]
        public string? DistanceText { get; set; }

        /// <summary>
        /// Raised with the club id when the photo or the texts are tapped.
        /// </summary>
        [Parameter]
        public EventCallback<int> OnOpen { get; set; }

        /// <summary>
        /// Raised with the club id when "Book a PC" is tapped.
        /// </summary>
        [Parameter]
        public EventCallback<int> OnBook { get; set; }

        /// <summary>
        /// Gets or sets the route action; without it there is no route button.
        /// </summary>
        [Parameter]
        public EventCallback OnRoute { get; set; }

        private bool HasAddress => !string.IsNullOrWhiteSpace(Club.Address);

        private string HoursText => ClubDisplayHelper.Join(ClubDisplayHelper.GetShortHours(Club), DistanceText);
    }
}
