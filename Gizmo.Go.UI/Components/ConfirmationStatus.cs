namespace Gizmo.Go.UI.Components
{
    /// <summary>
    /// State of a confirmation that the user makes outside the app (a messenger, a phone call).
    /// </summary>
    public enum ConfirmationStatus
    {
        /// <summary>The user reads what to do (a call only).</summary>
        Instruction,

        Waiting,

        Confirmed,

        Failed
    }
}
