using Gizmo.Go.Core.Models.Balance;
using Gizmo.Go.Core.Models.Branch;
using Gizmo.Go.Core.Models.Ladder;
using Gizmo.Go.Core.Models.News;
using Gizmo.Go.Core.Models.Payment;
using Gizmo.Go.Core.Models.Reservation;
using Gizmo.Go.UI.Services.Common;
using Gizmo.UI;
using Gizmo.UI.View.States;
using Microsoft.Extensions.DependencyInjection;

namespace Gizmo.Go.UI.View.States.Pages
{
    [Register()]
    public sealed class HomeViewState : ViewStateBase
    {
        private readonly IUserBalanceStateService _balanceStateService;

        public HomeViewState(IUserBalanceStateService balanceStateService)
        {
            _balanceStateService = balanceStateService;
        }

        public ViewBlock<string> Logo { get; } = new();

        public ViewBlock<LadderLevel> Level { get; } = new();

        /// <summary>
        /// Gets the shared balance of the user.
        /// </summary>
        public ViewBlock<UserBalance> Balance => _balanceStateService.Balance;

        public ViewBlock<Reservation> Reservation { get; } = new();

        /// <summary>
        /// Gets the top up options; they only decide whether "Top up" is available.
        /// </summary>
        public ViewBlock<PaymentOptions> PaymentOptions { get; } = new();

        /// <summary>
        /// Gets whether the balance can be topped up online: not available only when the server offers no online method or
        /// no amount to choose (a failed or running load keeps it available, the sheet loads the options itself).
        /// </summary>
        public bool IsTopUpEnabled => PaymentOptions.Value is not { } options
                                      || (options.Methods.Count > 0 && (options.Presets.Count > 0 || options.IsCustomValueAllowed));

        /// <summary>
        /// Gets the latest news shown in the carousel.
        /// </summary>
        public ViewBlock<IReadOnlyList<NewsItem>> News { get; } = new();

        /// <summary>
        /// Gets all active clubs.
        /// </summary>
        public ViewBlock<IReadOnlyList<Branch>> Clubs { get; } = new();

        /// <summary>
        /// Gets the selected city; null means all cities.
        /// </summary>
        public string? SelectedCity { get; internal set; }

        /// <summary>
        /// Gets the distinct cities of the loaded clubs (trimmed, case-insensitive, by name); clubs without a city add none.
        /// </summary>
        public IReadOnlyList<string> Cities => (Clubs.Value ?? [])
            .Select(club => club.City?.Trim())
            .Where(city => !string.IsNullOrEmpty(city))
            .Cast<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();

        /// <summary>
        /// Gets the clubs of the selected city; all clubs (with or without a city) when no city is selected.
        /// </summary>
        public IReadOnlyList<Branch> ShownClubs => SelectedCity is not { } city
            ? Clubs.Value ?? []
            : (Clubs.Value ?? []).Where(club => string.Equals(club.City?.Trim(), city, StringComparison.OrdinalIgnoreCase)).ToList();
    }
}
