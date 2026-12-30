namespace Gizmo.Go.UI.Components.Map
{
    /// <summary>
    /// City point that stands for its clubs on a distant zoom.
    /// </summary>
    /// <param name="Label">Name of the city; the club name for a club without a city.</param>
    /// <param name="ClubId">The club when it is the only one of the point.</param>
    public sealed record ClubMapCity(string Label, decimal Latitude, decimal Longitude, int Count, int? ClubId);
}
