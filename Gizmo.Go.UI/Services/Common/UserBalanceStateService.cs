using Gizmo.Go.Core.Models.Auth;
using Gizmo.Go.Core.Models.Balance;
using Gizmo.Go.Core.Models.Events;
using Gizmo.Go.Core.Services;
using Gizmo.Go.UI.View.States;
using Microsoft.Extensions.Logging;

namespace Gizmo.Go.UI.Services.Common
{
    /// <inheritdoc cref="IUserBalanceStateService"/>
    public sealed class UserBalanceStateService : IUserBalanceStateService
    {
        private readonly IAuthService _authService;
        private readonly IUserEventsService _userEventsService;
        private readonly IUserBalanceService _userBalanceService;
        private readonly ILogger<UserBalanceStateService> _logger;

        // one read at a time: parallel reads may answer out of order. A request is served by a read that started after it
        private readonly SemaphoreSlim _readLock = new(1, 1);
        private long _requested;
        private long _served;

        // canceled on the logout, so the balance of a previous user is never applied
        private CancellationTokenSource _sessionCts = new();
        private bool _isRunning;

        public UserBalanceStateService(
            IAuthService authService,
            IUserEventsService userEventsService,
            IUserBalanceService userBalanceService,
            ILogger<UserBalanceStateService> logger)
        {
            _authService = authService;
            _userEventsService = userEventsService;
            _userBalanceService = userBalanceService;
            _logger = logger;
        }

        public ViewBlock<UserBalance> Balance { get; } = new();

        public event EventHandler? Changed;

        public void Run()
        {
            if (_isRunning)
                return;

            _isRunning = true;

            _authService.StateChanged += OnAuthStateChanged;
            _userEventsService.EventReceived += OnEventReceived;

            if (_authService.State == AuthState.Authenticated)
                _ = TryRefreshAsync();
        }

        public async Task RefreshAsync()
        {
            var ticket = Interlocked.Increment(ref _requested);
            var token = _sessionCts.Token;

            try
            {
                await _readLock.WaitAsync(token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            try
            {
                if (ticket <= _served)
                    return;

                var startedAt = Interlocked.Read(ref _requested);
                await Balance.LoadAsync(ct => _userBalanceService.GetAsync(ct)!, _logger, "balance", RaiseChanged, token);
                _served = startedAt;
            }
            finally
            {
                _readLock.Release();
            }
        }

        private void OnAuthStateChanged(object? sender, AuthState state)
        {
            if (state == AuthState.Authenticated)
            {
                _ = TryRefreshAsync();
            }
            else if (state == AuthState.Unauthenticated)
            {
                // the balance of the previous user is never shown to the next one
                var previous = _sessionCts;
                _sessionCts = new CancellationTokenSource();
                previous.Cancel();

                Balance.Reset();
                RaiseChanged();
            }
        }

        private void OnEventReceived(object? sender, UserEvent userEvent)
        {
            if (userEvent is UserBalanceChangedEvent)
                _ = TryRefreshAsync();
        }

        private async Task TryRefreshAsync()
        {
            try
            {
                await RefreshAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Cannot refresh the user balance.");
            }
        }

        private void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
    }
}
