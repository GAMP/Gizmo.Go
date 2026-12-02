using Gizmo.Go.Core.Models.Agreements;
using Gizmo.Go.Core.Services;
using Gizmo.Go.Provider.Direct.Mappers.Agreements;
using Gizmo.Web.Api.Models;
using Microsoft.Extensions.DependencyInjection;
using PendingUserAgreementsClient = Gizmo.Web.Api.User.Clients.PendingUserAgreementsWebApiClient;

namespace Gizmo.Go.Provider.Direct.Services
{
    /// <summary>
    /// Direct Gizmo Server user agreements pending for the current user (api/user/v3/useragreements).
    /// </summary>
    internal sealed class DirectPendingUserAgreementsService : IPendingUserAgreementsService
    {
        private readonly IServiceProvider _serviceProvider;

        public DirectPendingUserAgreementsService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public async Task<IReadOnlyList<PendingUserAgreement>> GetPendingAsync(CancellationToken cancellationToken = default)
        {
            var client = _serviceProvider.GetRequiredService<PendingUserAgreementsClient>();
            var filter = new UserAgreementsFilter();
            var agreements = new List<PendingUserAgreement>();

            do
            {
                cancellationToken.ThrowIfCancellationRequested();
                var result = await client.GetPendingAsync(filter, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();

                if (result.Data is not null)
                    agreements.AddRange(result.Data.Select(PendingUserAgreementMapper.Map));

                filter.Pagination.Cursor = result.NextCursor;
            }
            while (filter.Pagination.Cursor is not null);

            return agreements;
        }

        public async Task AcceptAsync(int userAgreementId, CancellationToken cancellationToken = default)
        {
            var client = _serviceProvider.GetRequiredService<PendingUserAgreementsClient>();
            await client.AcceptAsync(userAgreementId, cancellationToken);
        }
    }
}
