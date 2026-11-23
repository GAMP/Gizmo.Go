using Gizmo.Go.Core.Models.Payment;
using Gizmo.Go.Core.Services;

namespace Gizmo.Go.Provider.Platform.Services
{
    internal sealed class PlatformPaymentService : IPaymentService
    {
        public Task<PaymentOptions> GetOptionsAsync(CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<DepositResult> CreateDepositAsync(decimal amount, int methodId, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<PaymentIntentStatus?> GetStateAsync(Guid intent, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<PaymentIntentStatus?> CancelAsync(Guid intent, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();
    }
}
