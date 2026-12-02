using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Profile
{
    /// <summary>
    /// List of documents (policies, app documents): an icon, the title and a chevron per row.
    /// </summary>
    public partial class DocumentList : ComponentBase
    {
        /// <summary>One row of the list.</summary>
        /// <param name="Id">Document id passed to <see cref="OnSelect"/>.</param>
        /// <param name="Title">Row title.</param>
        /// <param name="UseLinkIcon">Whether the built-in icon is the link icon instead of the document icon.</param>
        /// <param name="IconUrl">Custom icon; the built-in icon is shown when it is null or fails to load.</param>
        public sealed record DocumentListItem(int Id, string Title, bool UseLinkIcon = false, string? IconUrl = null);

        // icons that failed to load fall back to the built-in icon
        private readonly HashSet<string> _failedIconUrls = new(StringComparer.Ordinal);

        [Parameter]
        public IReadOnlyList<DocumentListItem> Items { get; set; } = [];

        /// <summary>
        /// Gets or sets the callback of a tapped row with the document id.
        /// </summary>
        [Parameter]
        public EventCallback<int> OnSelect { get; set; }

        private void OnIconError(string iconUrl) => _failedIconUrls.Add(iconUrl);
    }
}
