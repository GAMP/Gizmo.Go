namespace Gizmo.Go.Core.Models.Options
{
    /// <summary>
    /// Map provider the club configured for the app.
    /// </summary>
    public enum GoMapProvider
    {
        /// <summary>
        /// No map provider is active.
        /// </summary>
        None = 0,

        /// <summary>
        /// Google Maps.
        /// </summary>
        Google = 1,

        /// <summary>
        /// Yandex Maps.
        /// </summary>
        Yandex = 2,
    }
}
