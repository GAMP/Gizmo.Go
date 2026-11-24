namespace Gizmo.Go.Core.Services
{
    /// <summary>
    /// Camera permission of the host platform.
    /// </summary>
    public interface ICameraPermissionService
    {
        /// <summary>
        /// Checks the camera permission and asks the user when it is not granted yet.
        /// </summary>
        /// <returns>True when the camera may be used.</returns>
        Task<bool> RequestAsync();
    }
}
