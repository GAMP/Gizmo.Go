using Gizmo.Go.Core.Models.Branch;
using Gizmo.Go.Core.Models.Options;

namespace Gizmo.Go.UI.Services.Common
{
    /// <summary>
    /// Route to a club and call to a club: both are confirmed in a sheet and leave for another application.
    /// </summary>
    public interface IClubContactService
    {
        /// <summary>
        /// Opens the route in the maps of the provider the club has chosen.
        /// </summary>
        Task OpenRouteAsync(Branch club, GoMapProvider provider);

        /// <summary>
        /// Opens the system dialer with the phone of the club.
        /// </summary>
        Task CallAsync(Branch club);
    }
}
