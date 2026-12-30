namespace Gizmo.Go.UI.Services.Registration
{
    /// <summary>
    /// Last step of the registration, shared by the pages that can finish it.
    /// </summary>
    public interface IRegistrationCompletionService
    {
        /// <summary>
        /// Logs in with the nickname and the password of the created account and opens Home. When the login fails, opens
        /// the login page: the account already exists. The registration session is cleared in both cases.
        /// </summary>
        Task LoginAsync(CancellationToken cancellationToken = default);
    }
}
