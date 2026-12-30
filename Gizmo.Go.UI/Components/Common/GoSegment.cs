namespace Gizmo.Go.UI.Components.Common
{
    /// <summary>
    /// Option of <see cref="GoSegments{TValue}"/>.
    /// </summary>
    /// <param name="Value">Value of the option.</param>
    /// <param name="Text">Localized text.</param>
    public sealed record GoSegment<TValue>(TValue Value, string Text);
}
