using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Club
{
    /// <summary>
    /// Photos of the club over the club page: a large photo, the pager and the thumbnails.
    /// </summary>
    public partial class ClubGallery : ComponentBase
    {
        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        [Parameter]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the photos; the list is not empty.
        /// </summary>
        [Parameter, EditorRequired]
        public IReadOnlyList<string> Urls { get; set; } = [];

        [Parameter]
        public int Index { get; set; }

        [Parameter]
        public EventCallback<int> IndexChanged { get; set; }

        /// <summary>
        /// Raised with the url of a photo that did not load.
        /// </summary>
        [Parameter]
        public EventCallback<string> OnError { get; set; }

        [Parameter]
        public EventCallback OnBack { get; set; }
    }
}
