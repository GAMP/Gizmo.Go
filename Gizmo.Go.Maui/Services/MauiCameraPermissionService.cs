using Gizmo.Go.Core.Services;

namespace Gizmo.Go.Maui.Services
{
    /// <summary>
    /// Camera permission of the device: checks it and shows the system request when it is not granted yet.
    /// </summary>
    public sealed class MauiCameraPermissionService : ICameraPermissionService
    {
        public async Task<bool> RequestAsync()
        {
            // the permission request must run on the main thread
            return await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                var status = await Permissions.CheckStatusAsync<Permissions.Camera>();

                if (status != PermissionStatus.Granted)
                    status = await Permissions.RequestAsync<Permissions.Camera>();

                return status == PermissionStatus.Granted;
            });
        }
    }
}
