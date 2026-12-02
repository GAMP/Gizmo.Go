namespace Gizmo.Go.Core.Models.Options
{
    /// <summary>
    /// Configured About row with an optional operator icon and a link or plain text.
    /// </summary>
    /// <param name="Title">Item title.</param>
    /// <param name="IconUrl">URL of the icon uploaded by the operator; null shows the built-in icon of the item kind.</param>
    /// <param name="Url">External link, when configured.</param>
    /// <param name="Text">Plain text, when configured.</param>
    public sealed record GoMobileAboutItem(string Title, string? IconUrl, string? Url, string? Text);
}
