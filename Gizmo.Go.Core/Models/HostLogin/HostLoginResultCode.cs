namespace Gizmo.Go.Core.Models.HostLogin
{
    /// <summary>
    /// Result of a login on a host by its QR code. The names and numbers mirror the server result.
    /// </summary>
    public enum HostLoginResultCode
    {
        /// <summary>The user is logged in on the host.</summary>
        Success = 0,

        /// <summary>No such host, or the branch of the QR code is not the branch of the host.</summary>
        HostNotFound = 1,

        /// <summary>The PC is out of order or its client is not connected.</summary>
        HostUnavailable = 2,

        /// <summary>Another session is on the PC.</summary>
        HostOccupied = 3,

        /// <summary>The user already has a session on another PC.</summary>
        AlreadyLoggedIn = 4,

        /// <summary>A reservation the user is not in holds the PC; repeat with its PIN.</summary>
        PinRequired = 5,

        /// <summary>The PIN sent does not open the reservation.</summary>
        PinInvalid = 6,

        /// <summary>The account is disabled.</summary>
        AccountDisabled = 7,

        /// <summary>No balance or time for this PC.</summary>
        InsufficientBalance = 8,

        /// <summary>The login is restricted by age.</summary>
        RestrictedByAge = 9,

        /// <summary>The waiting line of the host group does not let the user in.</summary>
        NotInWaitingLine = 10,

        /// <summary>The login is not allowed for the user.</summary>
        Denied = 11,

        /// <summary>Anything else (also any value this app does not know).</summary>
        Failed = 12,

        /// <summary>Too many wrong PINs in a row; a PIN is refused for a while.</summary>
        PinAttemptsExceeded = 13,
    }
}
