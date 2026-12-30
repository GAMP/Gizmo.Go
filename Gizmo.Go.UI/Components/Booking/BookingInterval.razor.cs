using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Booking
{
    /// <summary>
    /// Start and end of a session with its duration between them.
    /// </summary>
    public partial class BookingInterval : ComponentBase
    {
        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        /// <summary>
        /// Gets or sets the start in the club time.
        /// </summary>
        [Parameter, EditorRequired]
        public DateTime Start { get; set; }

        /// <summary>
        /// Gets or sets the end in the club time.
        /// </summary>
        [Parameter, EditorRequired]
        public DateTime End { get; set; }

        /// <summary>
        /// Gets or sets the duration in minutes.
        /// </summary>
        [Parameter, EditorRequired]
        public int Duration { get; set; }
    }
}
