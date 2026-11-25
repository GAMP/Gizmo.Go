using Gizmo.Go.Core.Services;
using Gizmo.UI.Services;
using Microsoft.JSInterop;

namespace Gizmo.Go.Web.Services
{
    /// <summary>
    /// The browser asks for the location itself when the script reads the position, so a request has nothing to do in advance.
    /// </summary>
    public sealed class WebLocationPermissionService : ILocationPermissionService
    {
        private readonly JSRuntimeService _jsRuntimeService;

        public WebLocationPermissionService(JSRuntimeService jsRuntimeService)
        {
            _jsRuntimeService = jsRuntimeService;
        }

        public async Task<bool> CheckAsync()
        {
            try
            {
                return _jsRuntimeService.JSRuntime is { } jsRuntime
                    && await jsRuntime.InvokeAsync<string>("gizmoGoGeolocation.queryPermission") == "granted";
            }
            catch (JSException)
            {
                return false;
            }
        }

        public Task<bool> RequestAsync() => Task.FromResult(true);
    }
}
