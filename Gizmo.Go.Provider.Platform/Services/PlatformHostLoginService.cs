using Gizmo.Go.Core.Models.HostLogin;
using Gizmo.Go.Core.Services;

namespace Gizmo.Go.Provider.Platform.Services
{
    internal sealed class PlatformHostLoginService : IHostLoginService
    {
        public Task<HostLoginResult> LoginAsync(Guid hostGuid, Guid? branchGuid, string? pin = null, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();
    }
}
