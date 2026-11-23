namespace Gizmo.Go.UI.Services.Payment
{
    /// <summary>
    /// What the open payment sheet shows, for the parts of the app that must not duplicate it (the top up toast).
    /// </summary>
    public interface IPaymentSessionService
    {
        /// <summary>
        /// Gets whether a sheet of a top up is open (the form, the waiting state or the result).
        /// </summary>
        bool IsTopUpOpen { get; }

        /// <summary>
        /// Marks the payment sheet as open; <paramref name="isTopUp"/> is true when the money goes to the user balance.
        /// </summary>
        void Open(bool isTopUp);

        /// <summary>
        /// Marks the payment sheet as closed.
        /// </summary>
        void Close();

        /// <summary>
        /// Remembers that the sheet showed a completed top up, so the toast of the same top up is skipped even when the
        /// balance change reaches the app after the sheet was closed.
        /// </summary>
        void MarkTopUpShown();

        /// <summary>
        /// Returns whether the toast of the top up must be skipped (a top up sheet is open or its result was shown);
        /// the shown result is used up by the call.
        /// </summary>
        bool ConsumeTopUpToastSuppression();
    }
}
