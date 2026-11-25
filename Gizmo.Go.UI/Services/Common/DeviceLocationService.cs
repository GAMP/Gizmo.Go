using Gizmo.Go.Core.Models.Auth;
using Gizmo.Go.Core.Services;
using Microsoft.Extensions.Logging;
using Gizmo.UI.Services;
using Microsoft.JSInterop;

namespace Gizmo.Go.UI.Services.Common
{
    /// <inheritdoc cref="IDeviceLocationService"/>
    public sealed class DeviceLocationService : IDeviceLocationService
    {
        private readonly ILocationPermissionService _permissionService;
        private readonly JSRuntimeService _jsRuntimeService;
        private readonly ILogger<DeviceLocationService> _logger;

        // one read at a time
        private readonly SemaphoreSlim _readLock = new(1, 1);

        public DeviceLocationService(
            ILocationPermissionService permissionService,
            IAuthService authService,
            JSRuntimeService jsRuntimeService,
            ILogger<DeviceLocationService> logger)
        {
            _permissionService = permissionService;
            _jsRuntimeService = jsRuntimeService;
            _logger = logger;

            authService.StateChanged += OnAuthStateChanged;
        }

        public DeviceLocationState State { get; private set; } = DeviceLocationState.Unknown;

        public DevicePosition? Position { get; private set; }

        public event EventHandler? Changed;

        public async Task RefreshIfGrantedAsync()
        {
            if (!await _readLock.WaitAsync(0))
                return;

            try
            {
                if (!await _permissionService.CheckAsync())
                    return;

                await ReadAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Cannot read the device location.");
            }
            finally
            {
                _readLock.Release();
            }
        }

        public async Task RequestAsync()
        {
            await _readLock.WaitAsync();

            try
            {
                if (!await _permissionService.RequestAsync())
                {
                    Update(DeviceLocationState.Denied, null);
                    return;
                }

                await ReadAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Cannot read the device location.");
            }
            finally
            {
                _readLock.Release();
            }
        }

        private async Task ReadAsync()
        {
            // the JS runtime is associated by App.razor.cs; without it (before the first render) there is no position
            if (_jsRuntimeService.JSRuntime is not { } jsRuntime)
                return;

            var result = await jsRuntime.InvokeAsync<PositionResult>("gizmoGoGeolocation.getPosition");

            switch (result.Status)
            {
                case "ok":
                    Update(DeviceLocationState.Granted, new DevicePosition(result.Lat, result.Lon));
                    break;
                case "denied":
                    // the user revoked the permission while the app runs
                    Update(DeviceLocationState.Denied, null);
                    break;
                case "unavailable":
                    Update(DeviceLocationState.Unavailable, null);
                    break;
                default:
                    // timeout: the state and the last position stay as they were
                    break;
            }
        }

        private void Update(DeviceLocationState state, DevicePosition? position)
        {
            if (State == state && Position == position)
                return;

            State = state;
            Position = position;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        private void OnAuthStateChanged(object? sender, AuthState state)
        {
            if (state == AuthState.Unauthenticated)
                Update(DeviceLocationState.Unknown, null);
        }

        private sealed class PositionResult
        {
            public string Status { get; set; } = string.Empty;

            public double Lat { get; set; }

            public double Lon { get; set; }
        }
    }
}
