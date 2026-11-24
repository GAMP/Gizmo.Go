using Gizmo.Go.Core.Services;

namespace Gizmo.Go.Web.Services
{
    /// <summary>
    /// The browser asks for the camera itself when the scanner script opens it, so there is nothing to request in advance.
    /// </summary>
    public sealed class WebCameraPermissionService : ICameraPermissionService
    {
        public Task<bool> RequestAsync() => Task.FromResult(true);
    }
}
