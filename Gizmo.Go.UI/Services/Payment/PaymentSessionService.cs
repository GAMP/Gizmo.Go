namespace Gizmo.Go.UI.Services.Payment
{
    /// <inheritdoc cref="IPaymentSessionService"/>
    public sealed class PaymentSessionService : IPaymentSessionService
    {
        // how long a shown top up result suppresses the toast of the balance change that follows it
        private static readonly TimeSpan ShownTopUpLifetime = TimeSpan.FromSeconds(30);

        private readonly object _lock = new();
        private bool _isTopUpOpen;
        private DateTime? _topUpShownAt;

        public bool IsTopUpOpen
        {
            get
            {
                lock (_lock)
                    return _isTopUpOpen;
            }
        }

        public void Open(bool isTopUp)
        {
            lock (_lock)
            {
                _isTopUpOpen = isTopUp;
                _topUpShownAt = null;
            }
        }

        public void Close()
        {
            lock (_lock)
                _isTopUpOpen = false;
        }

        public void MarkTopUpShown()
        {
            lock (_lock)
                _topUpShownAt = DateTime.UtcNow;
        }

        public bool ConsumeTopUpToastSuppression()
        {
            lock (_lock)
            {
                if (_isTopUpOpen)
                    return true;

                var isShown = _topUpShownAt.HasValue && DateTime.UtcNow - _topUpShownAt.Value <= ShownTopUpLifetime;
                _topUpShownAt = null;
                return isShown;
            }
        }
    }
}
