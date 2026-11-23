using Gizmo.Go.Core.Models.Payment;
using Gizmo.Web.Api.Models;

namespace Gizmo.Go.Provider.Direct.Mappers.Payment
{
    internal static class PaymentMapper
    {
        internal static PaymentOptions Map(UserPaymentOptionsModel source) =>
            new()
            {
                Presets              = source.Presets.ToList(),
                IsCustomValueAllowed = source.IsCustomValueAllowed,
                MinimumValue         = source.MinimumValue,
                MaximumValue         = source.MaximumValue,
                Methods              = source.PaymentMethods.Select(Map).ToList(),
            };

        internal static OnlinePaymentMethod Map(UserOnlinePaymentMethodModel source) =>
            new()
            {
                Id   = source.Id,
                Name = source.Name,
            };

        internal static PaymentStart Map(UserPaymentIntentModel source) =>
            new()
            {
                Intent     = source.Intent,
                PaymentUrl = source.PaymentUrl,
                Amount     = source.Amount,
            };

        internal static PaymentIntentStatus Map(UserPaymentIntentStateModel source) =>
            new()
            {
                Intent = source.Intent,
                State  = Map(source.State),
            };

        // an unknown value is treated as a failed payment
        internal static GoPaymentIntentState Map(PaymentIntentState source) =>
            source switch
            {
                PaymentIntentState.Pending   => GoPaymentIntentState.Pending,
                PaymentIntentState.Completed => GoPaymentIntentState.Completed,
                PaymentIntentState.Failed    => GoPaymentIntentState.Failed,
                PaymentIntentState.Expired   => GoPaymentIntentState.Expired,
                PaymentIntentState.Cancelled => GoPaymentIntentState.Cancelled,
                PaymentIntentState.Captured  => GoPaymentIntentState.Captured,
                PaymentIntentState.Declined  => GoPaymentIntentState.Declined,
                _                            => GoPaymentIntentState.Failed,
            };
    }
}
