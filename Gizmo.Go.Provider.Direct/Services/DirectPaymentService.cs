using Gizmo.Go.Core.Models.Payment;
using Gizmo.Go.Core.Services;
using Gizmo.Go.Provider.Direct.Helpers;
using Gizmo.Go.Provider.Direct.Mappers.Payment;
using Gizmo.Server.Exceptions;
using Gizmo.Web.Api.Clients;
using Gizmo.Web.Api.Models;
using Microsoft.Extensions.DependencyInjection;
using PaymentsClient = Gizmo.Web.Api.User.Clients.PaymentsWebApiClient;

namespace Gizmo.Go.Provider.Direct.Services
{
    /// <summary>
    /// Direct Gizmo Server online top up (api/user/v3/payments: options, deposit, state, cancel; secured).
    /// </summary>
    internal sealed class DirectPaymentService : IPaymentService
    {
        private readonly IServiceProvider _serviceProvider;

        public DirectPaymentService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public async Task<PaymentOptions> GetOptionsAsync(CancellationToken cancellationToken = default)
        {
            var model = await Client.OptionsAsync(cancellationToken);
            return PaymentMapper.Map(model);
        }

        public async Task<DepositResult> CreateDepositAsync(decimal amount, int methodId, CancellationToken cancellationToken = default)
        {
            var model = new UserDepositCreateModel
            {
                Amount          = amount,
                PaymentMethodId = methodId,
            };

            try
            {
                var intent = await Client.DepositAsync(model, cancellationToken);
                return new DepositResult { Code = DepositResultCode.Success, Payment = PaymentMapper.Map(intent) };
            }
            catch (Exception ex) when (IsAmountError(ex))
            {
                return new DepositResult { Code = DepositResultCode.InvalidAmount };
            }
            catch (Exception ex) when (ex.IsExceptionCode(ExceptionCode.Payment, PaymentErrorCode.InvalidPaymentMethod))
            {
                return new DepositResult { Code = DepositResultCode.MethodUnavailable };
            }
            catch (Exception ex) when (ex.IsExceptionCode(ExceptionCode.PaymentRequest))
            {
                return new DepositResult { Code = DepositResultCode.Failed };
            }
        }

        public async Task<PaymentIntentStatus?> GetStateAsync(Guid intent, CancellationToken cancellationToken = default)
        {
            try
            {
                var model = await Client.StateAsync(new UserPaymentIntentFilter { Intent = intent }, cancellationToken);
                return PaymentMapper.Map(model);
            }
            catch (Exception ex) when (ex.IsExceptionCode(ExceptionCode.EntityNotFound))
            {
                return null;
            }
        }

        public async Task<PaymentIntentStatus?> CancelAsync(Guid intent, CancellationToken cancellationToken = default)
        {
            try
            {
                var model = await Client.CancelAsync(new UserPaymentIntentCancelModel { Intent = intent }, cancellationToken);
                return PaymentMapper.Map(model);
            }
            catch (Exception ex) when (ex.IsExceptionCode(ExceptionCode.EntityNotFound))
            {
                return null;
            }
        }

        private PaymentsClient Client => _serviceProvider.GetRequiredService<PaymentsClient>();

        private static bool IsAmountError(Exception ex) =>
            ex.IsExceptionCode(ExceptionCode.Payment, PaymentErrorCode.AmountZeroOrLess)
            || ex.IsExceptionCode(ExceptionCode.Payment, PaymentErrorCode.CustomAmountNotAllowed)
            || ex.IsExceptionCode(ExceptionCode.Payment, PaymentErrorCode.AmountBelowMinimum)
            || ex.IsExceptionCode(ExceptionCode.Payment, PaymentErrorCode.AmountAboveMaximum);
    }
}
