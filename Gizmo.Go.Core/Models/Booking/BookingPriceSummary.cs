namespace Gizmo.Go.Core.Models.Booking
{
    /// <summary>
    /// Indicative hourly prices for a club and its eligible host groups.
    /// </summary>
    public sealed class BookingPriceSummary
    {
        public IReadOnlyList<BookingHostGroupPriceSummary> HostGroups { get; init; } = [];

        public decimal? MinimumHourlyPrice { get; init; }
    }

    /// <summary>
    /// Indicative hourly minimum for one host group.
    /// </summary>
    public sealed record BookingHostGroupPriceSummary(int HostGroupId, string Name, decimal? MinimumHourlyPrice);
}
