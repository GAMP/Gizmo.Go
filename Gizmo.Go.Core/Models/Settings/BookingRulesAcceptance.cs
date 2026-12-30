namespace Gizmo.Go.Core.Models.Settings
{
    /// <summary>
    /// Rules a user accepted before booking in a club. The values identify the accepted texts: other rules give other values.
    /// </summary>
    public sealed class BookingRulesAcceptance
    {
        /// <summary>
        /// Gets or sets the value of the accepted club rules; null when they were not accepted.
        /// </summary>
        public string? ClubRules { get; set; }

        /// <summary>
        /// Gets or sets the value of the accepted booking rules; null when they were not accepted.
        /// </summary>
        public string? BookingRules { get; set; }
    }
}
