namespace Gizmo.Go.UI.Components.Common
{
    /// <summary>
    /// Role of a <see cref="GoButton"/>.
    /// </summary>
    public enum GoButtonVariant
    {
        /// <summary>
        /// Main action of the screen, one per screen.
        /// </summary>
        Primary,

        /// <summary>
        /// Neutral action next to the main one.
        /// </summary>
        Control,

        /// <summary>
        /// Repeated or quiet confirming action.
        /// </summary>
        AccentMuted,

        /// <summary>
        /// Action that removes something.
        /// </summary>
        Danger,

        /// <summary>
        /// Action without a fill.
        /// </summary>
        Text,
    }
}
