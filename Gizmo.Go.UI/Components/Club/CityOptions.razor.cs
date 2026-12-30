using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Club
{
    /// <summary>
    /// "All cities" and the cities of the clubs as a single choice.
    /// </summary>
    public partial class CityOptions : ComponentBase
    {
        private readonly string _name = $"city-{Guid.NewGuid():N}";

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
        public EventCallback<string?> OnSelect { get; set; }

        private bool IsSelected(string city) => string.Equals(city, SelectedCity, StringComparison.OrdinalIgnoreCase);
    }
}
