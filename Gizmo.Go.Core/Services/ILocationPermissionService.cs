namespace Gizmo.Go.Core.Services
{
    /// <summary>
    /// Location permission of the host platform.
    /// </summary>
    public interface ILocationPermissionService
    {
        /// <summary>
        /// Checks the location permission without asking the user.
        /// </summary>
        /// <returns>True when the location may be read.</returns>
        Task<bool> CheckAsync();

        /// <summary>
        /// Checks the location permission and asks the user when it is not granted yet.
        /// </summary>
        /// <returns>True when the location may be read.</returns>
        Task<bool> RequestAsync();
    }
}
