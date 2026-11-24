namespace Gizmo.Go.Core.Models.HostLogin
{
    /// <summary>
    /// Result of a login on a host by its QR code. The values are the numbers of the server login result.
    /// </summary>
    public enum HostLoginResultCode
    {
        /// <summary>The user is logged in on the host.</summary>
        Success = 0,

        /// <summary>The request parameters are invalid.</summary>
        InvalidParameters = 1,

        /// <summary>The account is disabled.</summary>
        AccountDisabled = 2,

        /// <summary>Unspecified error (also any value this app does not know).</summary>
        Failed = 16,

        /// <summary>The login was denied (the host is reserved, closed for the user group, out of order, …).</summary>
        Denied = 32,

        /// <summary>The host cannot take the login now (not a computer or its client is not connected).</summary>
        CantExecute = 128,

        /// <summary>The user is already logged in on a host.</summary>
        AlreadyLoggedIn = 256,

        /// <summary>The user id is invalid.</summary>
        InvalidUserId = 2048,

        /// <summary>The code is not a host QR code, or the host is not found.</summary>
        InvalidHostId = 4096,

        /// <summary>The balance or time is not enough.</summary>
        InsufficientBalance = 16384,

        /// <summary>The host is occupied by another session.</summary>
        SlotInUse = 65536,

        /// <summary>The user must be in the waiting line first.</summary>
        NotInWaitingLine = 262144,

        /// <summary>The login is restricted by the age hours.</summary>
        RestrictedByAge = 1048576,
    }
}
