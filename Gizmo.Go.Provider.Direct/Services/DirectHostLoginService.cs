using Gizmo.Go.Core.Models.HostLogin;
using Gizmo.Go.Core.Services;

namespace Gizmo.Go.Provider.Direct.Services
{
    /// <summary>
    /// Login on a host by its QR code. The server has no user endpoint for it yet: every scanned code is answered with a
    /// success, so the screens can be checked.
    /// </summary>
    internal sealed class DirectHostLoginService : IHostLoginService
    {
        // demo data until the server user endpoint of the QR login exists
        private static readonly TimeSpan DemoDelay = TimeSpan.FromSeconds(1);

        public async Task<HostLoginResult> LoginAsync(string code, string? pin = null, CancellationToken cancellationToken = default)
        {
            // the delay shows the sending state of the screen
            await Task.Delay(DemoDelay, cancellationToken);

            return new HostLoginResult
            {
                Code = HostLoginResultCode.Success,
            };
        }
    }
}
