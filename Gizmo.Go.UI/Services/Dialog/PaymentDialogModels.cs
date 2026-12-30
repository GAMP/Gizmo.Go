using Gizmo.Go.Core.Models.Branch;
using Gizmo.Go.Core.Models.Payment;

namespace Gizmo.Go.UI.Services.Dialog
{
    /// <summary>
    /// What the payment sheet is opened for.
    /// </summary>
    public enum PaymentRequestKind
    {
        /// <summary>
        /// The top up form of the balance.
        /// </summary>
        TopUp,

        /// <summary>
        /// A top up of a chosen amount with a chosen method, started at once.
        /// </summary>
        TopUpStart,

        /// <summary>
        /// The online payment of a not paid reservation.
        /// </summary>
        ReservationPay,

        /// <summary>
        /// A payment the caller already started (the booking with an online payment).
        /// </summary>
        Existing
    }

    /// <summary>
    /// The booked or reserved session a payment belongs to.
    /// </summary>
    public sealed class PaymentSession
    {
        public required Branch Club { get; init; }

        /// <summary>
        /// Gets the start in the club time.
        /// </summary>
        public DateTime Start { get; init; }

        /// <summary>
        /// Gets the end in the club time.
        /// </summary>
        public DateTime End { get; init; }

        /// <summary>
        /// Gets the duration in minutes.
        /// </summary>
        public int Duration { get; init; }

        public IReadOnlyList<int> HostNumbers { get; init; } = [];

        /// <summary>
        /// Gets the price of the whole order.
        /// </summary>
        public decimal Total { get; init; }
    }

    /// <summary>
    /// Request to the payment sheet.
    /// </summary>
    public sealed class PaymentRequest
    {
        private PaymentRequest(PaymentRequestKind kind)
        {
            Kind = kind;
        }

        public PaymentRequestKind Kind { get; }

        /// <summary>
        /// Gets the amount: the preselected top up amount or the amount to top up.
        /// </summary>
        public decimal? Amount { get; private init; }

        /// <summary>
        /// Gets the online payment method id of a top up started at once.
        /// </summary>
        public int? MethodId { get; private init; }

        /// <summary>
        /// Gets the reservation to pay.
        /// </summary>
        public int? ReservationId { get; private init; }

        /// <summary>
        /// Gets the payment that is already started.
        /// </summary>
        public PaymentStart? Payment { get; private init; }

        /// <summary>
        /// Gets the session that is paid or topped up for; null for a top up of the balance and for an unknown session.
        /// </summary>
        public PaymentSession? Session { get; private init; }

        /// <summary>
        /// Gets the window opened in the click of the user for the payment page (null when none was opened).
        /// The sheet redirects it to the payment page or closes it.
        /// </summary>
        public IDisposable? Placeholder { get; private init; }

        /// <summary>
        /// Gets whether the money goes to the balance of the user.
        /// </summary>
        public bool IsTopUp => Kind is PaymentRequestKind.TopUp or PaymentRequestKind.TopUpStart;

        /// <summary>
        /// The top up form; <paramref name="amount"/> is the preselected amount.
        /// </summary>
        public static PaymentRequest TopUp(decimal? amount = null) =>
            new(PaymentRequestKind.TopUp) { Amount = amount };

        /// <summary>
        /// A top up the booking of the session needs, started at once.
        /// </summary>
        public static PaymentRequest TopUpStart(decimal amount, int methodId, PaymentSession? session, IDisposable? placeholder = null) =>
            new(PaymentRequestKind.TopUpStart) { Amount = amount, MethodId = methodId, Session = session, Placeholder = placeholder };

        /// <summary>
        /// The payment of a not paid reservation with the first online method, started at once.
        /// </summary>
        public static PaymentRequest ReservationPay(int reservationId, PaymentSession? session, IDisposable? placeholder = null) =>
            new(PaymentRequestKind.ReservationPay) { ReservationId = reservationId, Session = session, Placeholder = placeholder };

        /// <summary>
        /// Waiting for a payment the caller already started.
        /// </summary>
        public static PaymentRequest Existing(PaymentStart payment, PaymentSession? session, IDisposable? placeholder = null) =>
            new(PaymentRequestKind.Existing) { Payment = payment, Amount = payment.Amount, Session = session, Placeholder = placeholder };
    }

    /// <summary>
    /// How the payment sheet was left.
    /// </summary>
    public enum PaymentDialogOutcome
    {
        /// <summary>
        /// The sheet was closed without a result (also the global cancellation).
        /// </summary>
        Closed,

        /// <summary>
        /// The user left the payment for Home; the payment itself goes on.
        /// </summary>
        Home,

        /// <summary>
        /// The payment is completed.
        /// </summary>
        Completed,

        /// <summary>
        /// The payment failed, was declined, expired or was canceled.
        /// </summary>
        Failed,

        /// <summary>
        /// The reservation cannot be paid online any more.
        /// </summary>
        NotPayable
    }

    /// <summary>
    /// Result of the payment sheet.
    /// </summary>
    public sealed class PaymentDialogResult
    {
        public PaymentDialogOutcome Outcome { get; set; }
    }
}
