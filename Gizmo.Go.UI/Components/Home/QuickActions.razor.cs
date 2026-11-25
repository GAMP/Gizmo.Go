using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Home
{
    /// <summary>
    /// Quick actions row: clubs on the map, my reservations, QR login.
    /// </summary>
    public partial class QuickActions : ComponentBase
    {
        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        /// <summary>
        /// Gets or sets whether the "Clubs on the map" action is shown (a map provider is configured).
        /// </summary>
        [Parameter]
        public bool ShowMap { get; set; }

        /// <summary>
        /// Gets or sets whether <see cref="ShowMap"/> is not known yet: the row keeps its place but is not shown.
        /// </summary>
        [Parameter]
        public bool IsPending { get; set; }

        /// <summary>
        /// Gets or sets the callback raised when "Clubs on the map" is tapped.
        /// </summary>
        [Parameter]
        public EventCallback OnOpenMap { get; set; }

        /// <summary>
        /// Gets or sets the callback raised when "My reservations" is tapped.
        /// </summary>
        [Parameter]
        public EventCallback OnOpenReservations { get; set; }

        /// <summary>
        /// Gets or sets the callback raised when "Login by QR" is tapped.
        /// </summary>
        [Parameter]
        public EventCallback OnQrLogin { get; set; }
    }
}
