namespace Gizmo.Go.Core.Models.HostLogin
{
    /// <summary>
    /// Answer of the login on a host by its QR code.
    /// </summary>
    public sealed class HostLoginResult
    {
        /// <summary>
        /// Gets the result code.
        /// </summary>
        public HostLoginResultCode Code { get; init; }

        /// <summary>
        /// Gets the name of the club the host belongs to (set on success).
        /// </summary>
        public string? BranchName { get; init; }

        /// <summary>
        /// Gets the number of the host (set on success).
        /// </summary>
        public int? HostNumber { get; init; }

        /// <summary>
        /// Gets whether the host is reserved by a reservation the user is not in and its PIN would let the user in
        /// (set with <see cref="HostLoginResultCode.Denied"/>).
        /// </summary>
        public bool IsPinRequired { get; init; }
    }
}
