namespace Gizmo.Go.UI.Services.Common
{
    /// <summary>
    /// State of the device location.
    /// </summary>
    public enum DeviceLocationState
    {
        /// <summary>
        /// The position was not asked yet.
        /// </summary>
        Unknown,

        /// <summary>
        /// The position is known.
        /// </summary>
        Granted,

        /// <summary>
        /// The user denied the location.
        /// </summary>
        Denied,

        /// <summary>
        /// The location cannot be read (insecure page, no location support, timeout).
        /// </summary>
        Unavailable,
    }

    /// <summary>
    /// Position of the device.
    /// </summary>
    public sealed record DevicePosition(double Latitude, double Longitude);

    /// <summary>
    /// The position of the device shared by the map screen and the club cards: one value kept for the session, cleared on the logout.
    /// </summary>
    public interface IDeviceLocationService
    {
        /// <summary>
        /// Gets the location state.
        /// </summary>
        DeviceLocationState State { get; }

        /// <summary>
        /// Gets the last known position; null until it is read.
        /// </summary>
        DevicePosition? Position { get; }

        /// <summary>
        /// Occurs when <see cref="State"/> or <see cref="Position"/> changed. May be raised on any thread.
        /// </summary>
        event EventHandler? Changed;

        /// <summary>
        /// Reads the position only when the permission is already granted; never asks the user.
        /// </summary>
        Task RefreshIfGrantedAsync();

        /// <summary>
        /// Asks the permission when it is not granted yet and reads the position.
        /// </summary>
        Task RequestAsync();
    }
}
