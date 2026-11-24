namespace Gizmo.Go.UI.View.States.Pages
{
    /// <summary>
    /// Step of the QR login screen.
    /// </summary>
    public enum QrLoginState
    {
        /// <summary>The camera looks for a QR code.</summary>
        Scanning,

        /// <summary>A code was scanned and the server checks the login.</summary>
        Sending,

        /// <summary>The user is logged in on the PC.</summary>
        Success,

        /// <summary>The login failed; <see cref="QrLoginViewState.ErrorKey"/> tells why.</summary>
        Failure,

        /// <summary>The PC is reserved by a reservation the user is not in: the reservation PIN is asked.</summary>
        PinRequired,

        /// <summary>The camera cannot be used (no secure context or no camera).</summary>
        CameraUnavailable,

        /// <summary>The camera permission was refused.</summary>
        CameraDenied,

        /// <summary>The camera stopped or could not start for another reason.</summary>
        CameraError,
    }
}
