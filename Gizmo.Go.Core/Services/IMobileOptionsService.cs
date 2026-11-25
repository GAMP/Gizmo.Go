using Gizmo.Go.Core.Models.Options;

namespace Gizmo.Go.Core.Services
{
    /// <summary>
    /// Mobile app options provided by the server before user login.
    /// </summary>
    public interface IMobileOptionsService
    {
        /// <summary>
        /// Gets the options. A successful result is cached for the app run; failures are thrown to the caller.
        /// </summary>
        Task<GoMobileOptions> GetAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Reads the options from the server again and replaces the cached ones (settings the operator changes while the app
        /// runs, such as the map provider); failures are thrown to the caller and keep the cache.
        /// </summary>
        Task<GoMobileOptions> RefreshAsync(CancellationToken cancellationToken = default);
    }
}
