using Gizmo.Go.Core.Models.HostLogin;

namespace Gizmo.Go.Core.Services
{
    /// <summary>
    /// Logs the current user in on a club PC by the QR code of its login screen.
    /// </summary>
    public interface IHostLoginService
    {
        /// <summary>
        /// Logs the user in on the host whose QR code was scanned.
        /// </summary>
        /// <param name="hostGuid">The host guid read from the QR code.</param>
        /// <param name="branchGuid">The branch guid read from the QR code; null when the code has none.</param>
        /// <param name="pin">PIN of the reservation of the host when the user is not in it; otherwise null.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<HostLoginResult> LoginAsync(Guid hostGuid, Guid? branchGuid, string? pin = null, CancellationToken cancellationToken = default);
    }
}
