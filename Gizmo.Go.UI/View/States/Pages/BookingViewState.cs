using Gizmo.Go.Core.Models.Agreements;
using Gizmo.Go.Core.Models.Balance;
using Gizmo.Go.Core.Models.Booking;
using Gizmo.Go.Core.Models.Branch;
using Gizmo.Go.Core.Models.Payment;
using Gizmo.Go.UI.Helpers;
using Gizmo.Go.UI.Services.Common;
using Gizmo.Go.UI.Services.Dialog;
using Gizmo.UI;
using Gizmo.UI.View.States;
using Microsoft.Extensions.DependencyInjection;

namespace Gizmo.Go.UI.View.States.Pages
{
    /// <summary>
    /// State of the booking flow of one club: the rules and the session (step 1), the PC selection (step 2) and the order (step 3).
    /// </summary>
    [Register()]
    public sealed class BookingViewState : ViewStateBase
    {
        private readonly IUserBalanceStateService _balanceStateService;

        public BookingViewState(IUserBalanceStateService balanceStateService)
        {
            _balanceStateService = balanceStateService;
        }

        /// <summary>
        /// Gets the club (its card and the time zone).
        /// </summary>
        public ViewBlock<BranchDetails> Club { get; } = new();

        /// <summary>
        /// Gets the reservation options (duration bounds, fee, minimum payment).
        /// </summary>
        public ViewBlock<BookingOptions> Options { get; } = new();

        /// <summary>
        /// Gets the agreements of the club: its rules.
        /// </summary>
        public ViewBlock<IReadOnlyList<UserAgreement>> Agreements { get; } = new();

        /// <summary>
        /// Gets whether everything the first screen needs is loaded.
        /// </summary>
        public bool IsReady { get; internal set; }

        /// <summary>
        /// Gets the rules to accept before the session is chosen.
        /// </summary>
        public BookingRulesStep RulesStep { get; internal set; }

        /// <summary>
        /// Gets the shared balance of the user for the payment method.
        /// </summary>
        public ViewBlock<UserBalance> Balance => _balanceStateService.Balance;

        /// <summary>
        /// Gets the top up options and the online payment methods for the payment method choice.
        /// </summary>
        public ViewBlock<PaymentOptions> PaymentOptions { get; } = new();

        /// <summary>
        /// Gets whether the club does not exist or is not active.
        /// </summary>
        public bool IsNotFound { get; internal set; }

        /// <summary>
        /// Gets the current step: 1 session (the rules in front of it), 2 PC selection, 3 order.
        /// </summary>
        public int Step { get; internal set; } = 1;

        /// <summary>
        /// Gets whether step 1 was opened inside the app (from the club page); false for a link or a reload.
        /// </summary>
        public bool IsFlowStartedInApp { get; internal set; }

        /// <summary>
        /// Gets the number of history entries of the flow before the screen it was opened from: one entry per step
        /// shown, step 1 counts only when it was opened inside the app (a direct step 1 entry has no screen before it).
        /// </summary>
        public int FlowEntries => Step - 1 + (IsFlowStartedInApp ? 1 : 0);

        /// <summary>
        /// Gets the session durations in minutes the user can choose (the options bounds applied).
        /// </summary>
        public IReadOnlyList<int> Durations { get; internal set; } = [];

        /// <summary>
        /// Gets the days the user can choose, in the club time.
        /// </summary>
        public IReadOnlyList<DateOnly> Days { get; internal set; } = [];

        /// <summary>
        /// Gets the start times of the chosen day the user can choose.
        /// </summary>
        public IReadOnlyList<TimeOnly> Slots { get; internal set; } = [];

        /// <summary>
        /// Gets the chosen date in the club time.
        /// </summary>
        public DateOnly? Date { get; internal set; }

        /// <summary>
        /// Gets the chosen start time in the club time.
        /// </summary>
        public TimeOnly? StartTime { get; internal set; }

        /// <summary>
        /// Gets the chosen duration in minutes.
        /// </summary>
        public int? Duration { get; internal set; }

        /// <summary>
        /// Gets whether a server request of a step action is running.
        /// </summary>
        public bool IsBusy { get; internal set; }

        /// <summary>
        /// Gets whether the last step action failed (the step shows the error with a retry).
        /// </summary>
        public bool HasActionError { get; internal set; }

        /// <summary>
        /// Gets the halls, hosts and host groups of the club; null until the PC selection is first opened.
        /// </summary>
        public BookingHalls? Halls { get; internal set; }

        /// <summary>
        /// Gets the halls of the map; empty when the club has no hall with hosts.
        /// </summary>
        public IReadOnlyList<BookingTab> Tabs { get; internal set; } = [];

        /// <summary>
        /// Gets the prices per host group for the chosen session, by host group id.
        /// </summary>
        public IReadOnlyDictionary<int, BookingHostGroupPrice> Prices { get; internal set; } = new Dictionary<int, BookingHostGroupPrice>();

        /// <summary>
        /// Gets the ids of the hosts that are free and have a price for the chosen session.
        /// </summary>
        public IReadOnlySet<int> FreeHostIds { get; internal set; } = new HashSet<int>();

        /// <summary>
        /// Gets the palette position of every host group, by host group id.
        /// </summary>
        public IReadOnlyDictionary<int, int> GroupColors { get; internal set; } = new Dictionary<int, int>();

        /// <summary>
        /// Gets whether availability and prices of the current session are loaded (the PC selection can be shown).
        /// </summary>
        public bool HasAvailability { get; internal set; }

        /// <summary>
        /// Gets the key of the hall shown on the map.
        /// </summary>
        public int SelectedTabKey { get; internal set; }

        /// <summary>
        /// Gets whether the hosts are shown on the map (otherwise as a list); a club without halls has only the list.
        /// </summary>
        public bool IsMapView { get; internal set; } = true;

        /// <summary>
        /// Gets the host groups the user filters by; empty shows all of them.
        /// </summary>
        public IReadOnlySet<int> GroupFilter { get; internal set; } = new HashSet<int>();

        /// <summary>
        /// Gets the map zoom in percent.
        /// </summary>
        public int Zoom { get; internal set; } = 100;

        /// <summary>
        /// Gets the ids of the selected hosts in the order of selection.
        /// </summary>
        public IReadOnlyList<int> SelectedHostIds { get; internal set; } = [];

        /// <summary>
        /// Gets the offer for the selected hosts; null before step 3.
        /// </summary>
        public BookingOffer? Offer { get; internal set; }

        /// <summary>
        /// Gets which amount the user pays.
        /// </summary>
        public BookingAmountKind AmountKind { get; internal set; }

        /// <summary>
        /// Gets the amount that will be paid from the deposit, exactly as sent to the server; null without an offer.
        /// </summary>
        public decimal? PaymentAmount => Offer is null
            ? null
            : AmountKind == BookingAmountKind.Minimum && Offer.MinimumPayment < Offer.Total ? Offer.MinimumPayment : Offer.Total;

        /// <summary>
        /// Gets how the user pays.
        /// </summary>
        public BookingPaymentMethodKind PaymentMethod { get; internal set; }

        /// <summary>
        /// Gets the online payment method of the "Pay" option and of the top up: the first one of the club.
        /// </summary>
        public int? PayMethodId { get; internal set; }

        /// <summary>
        /// Gets whether the amount to pay is the whole total (an online payment pays only the whole amount).
        /// </summary>
        public bool IsFullAmount => Offer is not null && PaymentAmount == Offer.Total;

        /// <summary>
        /// Gets the amount the balance lacks for the payment; 0 when it is enough or the balance is unknown.
        /// </summary>
        public decimal MissingAmount => PaymentAmount is { } amount && Balance.Value is { } balance && balance.Balance < amount
            ? amount - balance.Balance
            : 0;

        /// <summary>
        /// Gets whether the balance is topped up before the booking: the payment goes from the balance and it is not enough.
        /// </summary>
        public bool IsTopUpNeeded => PaymentMethod == BookingPaymentMethodKind.Balance && MissingAmount > 0;

        /// <summary>
        /// Gets the amount of the top up that covers <see cref="MissingAmount"/>; null when it is not needed or the club
        /// offers no online method or no amount that covers it.
        /// </summary>
        public decimal? TopUpAmount => IsTopUpNeeded && PayMethodId is not null && PaymentOptions.Value is { } options
            ? TopUpAmountHelper.GetCovering(options, MissingAmount)
            : null;

        /// <summary>
        /// Gets the state of the booking after its top up.
        /// </summary>
        public BookingTopUpStage TopUpStage { get; internal set; }

        /// <summary>
        /// Gets the amount the balance was topped up with for this booking.
        /// </summary>
        public decimal ToppedUpAmount { get; internal set; }

        /// <summary>
        /// Gets whether the booking can be made with the chosen payment method (after a top up when it is needed).
        /// </summary>
        public bool CanBook => PaymentAmount is { } amount
                               && (amount == 0 || PaymentMethod switch
                               {
                                   BookingPaymentMethodKind.Pay => PayMethodId is not null && IsFullAmount,
                                   _ => Balance.Value is not null && (!IsTopUpNeeded || TopUpAmount is not null)
                               });

        /// <summary>
        /// Gets whether the session (date, start time and duration) is complete.
        /// </summary>
        public bool HasSession => Date is not null && StartTime is not null && Duration is not null;

        /// <summary>
        /// Gets the start of the session in the club time; null while the session is not complete.
        /// </summary>
        public DateTime? SessionStart => HasSession ? Date!.Value.ToDateTime(StartTime!.Value) : null;

        /// <summary>
        /// Gets the end of the session in the club time; null while the session is not complete.
        /// </summary>
        public DateTime? SessionEnd => HasSession && Club.Value is { } club
            ? BookingTimeHelper.GetEnd(club.Branch, Date!.Value, StartTime!.Value, Duration!.Value)
            : null;

        /// <summary>
        /// Gets the session of the offer for the payment screens; null without an offer.
        /// </summary>
        public PaymentSession? PaymentSession => Offer is { } offer && Club.Value is { } club && SessionStart is { } start && SessionEnd is { } end
            ? new PaymentSession
            {
                Club = club.Branch,
                Start = start,
                End = end,
                Duration = offer.Duration,
                HostNumbers = offer.Hosts.Select(item => GetHost(item.HostId)).OfType<BookingHost>().Select(host => host.Number).ToList(),
                Total = offer.Total
            }
            : null;

        /// <summary>
        /// Gets the sum of the prices of the selected hosts (no fee).
        /// </summary>
        public decimal SelectedTotal
        {
            get
            {
                var hosts = Halls?.Hosts;
                if (hosts is null)
                    return 0;

                var total = 0m;
                foreach (var hostId in SelectedHostIds)
                {
                    var host = hosts.FirstOrDefault(h => h.Id == hostId);
                    if (host is not null && Prices.TryGetValue(host.HostGroupId, out var price))
                        total += price.Price ?? 0;
                }

                return total;
            }
        }

        /// <summary>
        /// Gets a host of the club by id; null when unknown.
        /// </summary>
        public BookingHost? GetHost(int hostId) => Halls?.Hosts.FirstOrDefault(host => host.Id == hostId);

        /// <summary>
        /// Gets the name of a host group; empty when unknown.
        /// </summary>
        public string GetGroupName(int groupId) => Halls?.HostGroups.FirstOrDefault(group => group.Id == groupId)?.Name ?? string.Empty;

        /// <summary>
        /// Gets the palette position (0-5) of a host group.
        /// </summary>
        public int GetGroupColor(int groupId) => GroupColors.TryGetValue(groupId, out var index) ? index : 0;

        /// <summary>
        /// Gets the session price of a host of the group; null when the group cannot be booked.
        /// </summary>
        public decimal? GetPrice(int groupId) => Prices.TryGetValue(groupId, out var price) ? price.Price : null;

        /// <summary>
        /// Gets whether the hosts of the group pass the filter.
        /// </summary>
        public bool IsGroupShown(int groupId) => GroupFilter.Count == 0 || GroupFilter.Contains(groupId);

        /// <summary>
        /// Gets the reference hourly rate of the group; null when the server has none.
        /// </summary>
        public decimal? GetHourlyRate(int groupId) => Prices.TryGetValue(groupId, out var price) ? price.HourlyRate : null;

        internal void Reset()
        {
            Club.Reset();
            Options.Reset();
            Agreements.Reset();
            PaymentOptions.Reset();
            IsReady = false;
            RulesStep = BookingRulesStep.None;
            IsNotFound = false;
            Step = 1;
            IsFlowStartedInApp = false;
            Durations = [];
            Days = [];
            Slots = [];
            Date = null;
            StartTime = null;
            Duration = null;
            IsBusy = false;
            HasActionError = false;
            Halls = null;
            ResetSelection();
        }

        /// <summary>
        /// Clears everything that depends on the session: availability, prices, the selected hosts and the offer.
        /// </summary>
        internal void ResetSelection()
        {
            Tabs = [];
            Prices = new Dictionary<int, BookingHostGroupPrice>();
            FreeHostIds = new HashSet<int>();
            HasAvailability = false;
            SelectedTabKey = 0;
            IsMapView = true;
            GroupFilter = new HashSet<int>();
            Zoom = 100;
            SelectedHostIds = [];
            Offer = null;
            TopUpStage = BookingTopUpStage.None;
            AmountKind = BookingAmountKind.Full;
            ResetPaymentMethod();
        }

        /// <summary>
        /// Back to the balance method.
        /// </summary>
        internal void ResetPaymentMethod()
        {
            PaymentMethod = BookingPaymentMethodKind.Balance;
            PayMethodId = null;
        }
    }
}
