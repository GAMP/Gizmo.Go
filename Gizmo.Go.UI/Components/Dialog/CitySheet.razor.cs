using Gizmo.Go.UI.Services.Dialog;
using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Dialog
{
    /// <summary>
    /// City choice of the clubs list. A choice completes the sheet, a close keeps the shown city.
    /// </summary>
    public partial class CitySheet : ComponentBase
    {
        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        [Parameter]
        public IReadOnlyList<string> Cities { get; set; } = [];

        /// <summary>
        /// Gets or sets the selected city; null means all cities.
        /// </summary>
        [Parameter]
        public string? SelectedCity { get; set; }

        [Parameter]
        public DialogDisplayOptions? DisplayOptions { get; set; }

        [Parameter]
        public EventCallback DismissCallback { get; set; }

        [Parameter]
        public EventCallback<CitySheetResult> ResultCallback { get; set; }

        // ErrorCallback, SuspendTimeoutCallback and Identifier are always supplied by the dialog controller (IComponentController.Parameters)
        [Parameter]
        public EventCallback<Exception> ErrorCallback { get; set; }

        [Parameter]
        public EventCallback<bool> SuspendTimeoutCallback { get; set; }

        [Parameter]
        public int Identifier { get; set; }

        private Task SelectAsync(string? city) => ResultCallback.InvokeAsync(new CitySheetResult { City = city });

        private Task CloseAsync() => DismissCallback.InvokeAsync();
    }
}
