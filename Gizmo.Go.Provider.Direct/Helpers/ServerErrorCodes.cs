namespace Gizmo.Go.Provider.Direct.Helpers
{
    // The server enums of the error codes live in Gizmo.Server.Shared, which the app does not reference: only the values the
    // app reacts to are mirrored here, the exception filter compares the numeric code.

    /// <summary>
    /// Values of the server <c>ReservationExceptionErrorCode</c> (exception code <c>HostReservation</c>).
    /// </summary>
    internal enum ReservationErrorCode
    {
        PaymentInProgress = 9
    }

    /// <summary>
    /// Values of the server <c>PaymentExceptionErrorCode</c> (exception code <c>Payment</c>).
    /// </summary>
    internal enum PaymentErrorCode
    {
        AmountZeroOrLess = 2,
        InvalidPaymentMethod = 4,
        AmountBelowMinimum = 6,
        AmountAboveMaximum = 7,
        CustomAmountNotAllowed = 8
    }
}
