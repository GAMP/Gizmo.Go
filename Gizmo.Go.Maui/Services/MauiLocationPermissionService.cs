using Gizmo.Go.Core.Services;

namespace Gizmo.Go.Maui.Services
{
    /// <summary>
    /// Location permission of the device: checks it and shows the system request when it is not granted yet.
    /// </summary>
    public sealed class MauiLocationPermissionService : ILocationPermissionService
    {
        public async Task<bool> CheckAsync()
        {
            return await MainThread.InvokeOnMainThreadAsync(async () =>
                await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>() == PermissionStatus.Granted);
        }

        public async Task<bool> RequestAsync()
        {
            // the permission request must run on the main thread
            return await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();

                if (status != PermissionStatus.Granted)
                    status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();

                return status == PermissionStatus.Granted;
            });
        }
    }
}
