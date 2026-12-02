namespace Gizmo.Go.UI.Services.Common
{
    /// <summary>
    /// The profile picture of the logged in user shared by Home and Profile: read from the server on the login, cleared on
    /// the logout.
    /// </summary>
    public interface IProfilePictureService
    {
        /// <summary>
        /// Gets the picture as a PNG or JPEG data URL; null when the user has no picture or it is not loaded.
        /// </summary>
        string? DataUrl { get; }

        /// <summary>
        /// Raised when <see cref="DataUrl"/> changes.
        /// </summary>
        event EventHandler? Changed;
    }
}
