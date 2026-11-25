namespace Gizmo.Go.UI.Components.Map
{
    /// <summary>
    /// Club point shown on the map; <see cref="IsOpen"/> is null for a club without business hours (no state is shown).
    /// </summary>
    public sealed record ClubMapMarker(int Id, decimal Latitude, decimal Longitude, string Name, bool? IsOpen);
}
