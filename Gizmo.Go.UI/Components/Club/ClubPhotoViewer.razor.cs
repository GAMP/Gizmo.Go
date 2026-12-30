using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Gizmo.Go.UI.Components.Club
{
    /// <summary>
    /// One photo of the club photos in the size of its container.
    /// </summary>
    public partial class ClubPhotoViewer : ComponentBase
    {
        private const double SwipeDistance = 40;

        private double? _startX;

        // a mouse swipe also ends with a click on a half: it must not change the photo twice
        private bool _isSwiped;

        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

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

        private void OnPointerDown(PointerEventArgs e)
        {
            _startX = e.ClientX;
            _isSwiped = false;
        }

        private Task OnPointerUpAsync(PointerEventArgs e)
        {
            var distance = e.ClientX - (_startX ?? e.ClientX);
            _startX = null;

            if (Math.Abs(distance) < SwipeDistance)
                return Task.CompletedTask;

            _isSwiped = true;
            return MoveAsync(distance < 0 ? 1 : -1);
        }

        private Task TapAsync(int step) => _isSwiped ? Task.CompletedTask : MoveAsync(step);

        private Task MoveAsync(int step)
        {
            var index = Math.Clamp(Index + step, 0, Urls.Count - 1);
            return index == Index ? Task.CompletedTask : IndexChanged.InvokeAsync(index);
        }
    }
}
