using Gizmo.Go.Core.Models.HostLogin;
using Gizmo.Go.Core.Services;
using Gizmo.Go.Provider.Direct.Mappers.HostLogin;
using Gizmo.Web.Api.Models;
using Microsoft.Extensions.DependencyInjection;
using HostsClient = Gizmo.Web.Api.User.Clients.HostsWebApiClient;

namespace Gizmo.Go.Provider.Direct.Services
{
    /// <summary>
    /// Direct Gizmo Server login on a host by its QR code (api/user/v3/hosts/login; secured).
    /// </summary>
    internal sealed class DirectHostLoginService : IHostLoginService
    {
        private readonly IServiceProvider _serviceProvider;

        public DirectHostLoginService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public async Task<HostLoginResult> LoginAsync(Guid hostGuid, Guid? branchGuid, string? pin = null, CancellationToken cancellationToken = default)
        {
            var model = new UserHostLoginModel
            {
                HostGuid   = hostGuid,
                BranchGuid = branchGuid,
                Pin        = pin,
            };

            var result = await Client.LoginAsync(model, cancellationToken);
            return HostLoginMapper.Map(result);
        }

        private HostsClient Client => _serviceProvider.GetRequiredService<HostsClient>();
    }
}
