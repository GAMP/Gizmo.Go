using Gizmo.Go.Core.Models.Balance;
using Gizmo.Go.UI.View.States;

namespace Gizmo.Go.UI.Services.Common
{
    /// <summary>
    /// The balance of the logged in user shared by the screens, the payment flow and the top up toast: one value, read from
    /// the server on the login, on a balance signal and on request, cleared on the logout.
    /// </summary>
    public interface IUserBalanceStateService
    {
        /// <summary>
        /// Gets the balance with the loading and failure flags; a reload keeps the shown value until the new one arrives.
        /// </summary>
        ViewBlock<UserBalance> Balance { get; }

        /// <summary>
        /// Occurs when <see cref="Balance"/> changed (loading started, loaded, failed, cleared). May be raised on any thread.
        /// </summary>
        event EventHandler? Changed;

        /// <summary>
        /// Starts following the authentication state and the balance signals; loads at once when the user is already authenticated.
        /// Called once after the app initialization.
        /// </summary>
        void Run();

        /// <summary>
        /// Reads the balance from the server. Requests made while a read is running share the next read.
        /// </summary>
        Task RefreshAsync();
    }
}
