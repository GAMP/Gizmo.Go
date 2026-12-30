using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Gizmo.Go.UI.Components.Common
{
    /// <summary>
    /// One column of a wheel picker: the item in the middle is the selected one. Several columns stand in one "go-wheel"
    /// container. The scrolling, taps and keys are handled by "gizmoGoWheel", which reports the item that stopped in the middle.
    /// </summary>
    public partial class GoWheel : ComponentBase, IDisposable
    {
        private ElementReference _element;
        private DotNetObjectReference<GoWheel>? _reference;

        [Inject]
        private IJSRuntime JSRuntime { get; set; } = null!;

        [Parameter, EditorRequired]
        public IReadOnlyList<string> Items { get; set; } = [];

        [Parameter]
        public int SelectedIndex { get; set; }

        [Parameter]
        public EventCallback<int> OnSelect { get; set; }

        /// <summary>
        /// Gets or sets the name of the column for the screen readers.
        /// </summary>
        [Parameter]
        public string Label { get; set; } = string.Empty;

        [Parameter]
        public bool IsDisabled { get; set; }

        [Parameter]
        public string? Class { get; set; }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            _reference ??= DotNetObjectReference.Create(this);

            try
            {
                await JSRuntime.InvokeVoidAsync("gizmoGoWheel.update", _element, _reference, SelectedIndex);
            }
            catch (JSException)
            {
                // the wheel stays where the user left it
            }
        }

        [JSInvokable]
        public Task SelectAsync(int index) =>
            index >= 0 && index < Items.Count && index != SelectedIndex ? OnSelect.InvokeAsync(index) : Task.CompletedTask;

        public void Dispose() => _reference?.Dispose();
    }
}
