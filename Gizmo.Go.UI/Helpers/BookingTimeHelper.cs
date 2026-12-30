using System.Globalization;
using Gizmo.Go.Core.Models.Branch;
using Gizmo.Go.Core.Models.Booking;
using Gizmo.UI.Services;

namespace Gizmo.Go.UI.Helpers
{
    /// <summary>
    /// Dates, start time slots, durations and texts of the booking flow. Dates and times are club wall-clock values; the
    /// conversions use <see cref="BranchScheduleHelper"/>.
    /// </summary>
    internal static class BookingTimeHelper
    {
        // number of days to choose from, starting from today of the club
        private const int DaysAhead = 14;

        // step of the start time and of the duration, in minutes
        private const int StepMinutes = 30;

        // the longest duration when the club does not limit it
        private const int DefaultMaximumDuration = 24 * 60;

        private const int DefaultDuration = 60;

        /// <summary>
        /// Gets today in the club time.
        /// </summary>
        internal static DateOnly GetClubToday(Branch branch) =>
            DateOnly.FromDateTime(BranchScheduleHelper.ToBranchTime(branch, DateTime.UtcNow));

        /// <summary>
        /// Gets the days that can be chosen: the ones with a start time.
        /// </summary>
        internal static IReadOnlyList<DateOnly> GetDays(Branch branch)
        {
            var today = GetClubToday(branch);

            return Enumerable.Range(0, DaysAhead).Select(today.AddDays).Where(day => GetSlots(branch, day).Count > 0).ToList();
        }

        /// <summary>
        /// Gets the start times of a day that can be chosen: in the future of the club and existing exactly once
        /// (a daylight saving change makes a local time missing or ambiguous).
        /// </summary>
        internal static IReadOnlyList<TimeOnly> GetSlots(Branch branch, DateOnly date)
        {
            var zone = BranchScheduleHelper.GetTimeZone(branch);
            var now = BranchScheduleHelper.ToBranchTime(branch, DateTime.UtcNow);

            return Enumerable.Range(0, 24 * 60 / StepMinutes)
                .Select(index => TimeOnly.MinValue.AddMinutes(index * StepMinutes))
                .Where(slot => date.ToDateTime(slot) is var local && local > now && BranchScheduleHelper.TryToUtc(zone, local, out _))
                .ToList();
        }

        /// <summary>
        /// Gets the wanted start time when it can be chosen, otherwise the next one (the last one after it); null when there is none.
        /// </summary>
        internal static TimeOnly? GetNearestSlot(IReadOnlyList<TimeOnly> slots, TimeOnly wanted)
        {
            if (slots.Count == 0)
                return null;

            return slots.Any(slot => slot >= wanted) ? slots.First(slot => slot >= wanted) : slots[^1];
        }

        /// <summary>
        /// Gets the durations in minutes the club allows, from the shortest one.
        /// </summary>
        internal static IReadOnlyList<int> GetDurations(BookingOptions options)
        {
            var maximum = options.MaximumTime is { } max && max > 0 ? max : DefaultMaximumDuration;
            var minimum = options.MinimumTime is { } min && min > 0 ? min : Math.Min(StepMinutes, maximum);
            var durations = new List<int> { minimum };

            for (var minutes = minimum + StepMinutes; minutes <= maximum; minutes += StepMinutes)
                durations.Add(minutes);

            return durations;
        }

        /// <summary>
        /// Gets the preselected duration: an hour or the nearest allowed one.
        /// </summary>
        internal static int GetDefaultDuration(IReadOnlyList<int> durations) =>
            durations.MinBy(minutes => Math.Abs(minutes - DefaultDuration));

        /// <summary>
        /// Gets the session start in UTC; false when the local time does not exist or is ambiguous.
        /// </summary>
        internal static bool TryGetStartUtc(Branch branch, DateOnly date, TimeOnly time, out DateTime startUtc) =>
            BranchScheduleHelper.TryToUtc(branch, date.ToDateTime(time), out startUtc);

        /// <summary>
        /// Gets the session end in the club time.
        /// </summary>
        internal static DateTime GetEnd(Branch branch, DateOnly date, TimeOnly time, int minutes) =>
            TryGetStartUtc(branch, date, time, out var startUtc)
                ? BranchScheduleHelper.ToBranchTime(branch, startUtc.AddMinutes(minutes))
                : date.ToDateTime(time).AddMinutes(minutes);

        /// <summary>Gets the date as "d MMM" in the current culture, without the dot some cultures put after the month.</summary>
        internal static string FormatDate(DateOnly date) => date.ToString("d MMM", CultureInfo.CurrentCulture).TrimEnd('.');

        /// <summary>Gets the date as "d MMMM" in the current culture.</summary>
        internal static string FormatDayMonth(DateOnly date) => date.ToString("d MMMM", CultureInfo.CurrentCulture);

        /// <summary>Gets the date with its day: "Today, 24 Dec", "Tomorrow, 25 Dec" or "Fri, 26 Dec".</summary>
        internal static string FormatDay(DateOnly date, DateOnly today, ILocalizationService localizationService)
        {
            var day = (date.DayNumber - today.DayNumber) switch
            {
                0 => localizationService.GetString(nameof(Autogenerated.Resources.GO_HOME_TODAY)),
                1 => localizationService.GetString(nameof(Autogenerated.Resources.GO_HOME_TOMORROW)),
                _ => CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedDayName(date.DayOfWeek)
            };

            return $"{day}, {FormatDate(date)}";
        }

        /// <summary>Gets the time as "HH:mm".</summary>
        internal static string FormatTime(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);

        /// <summary>Gets the session length: "2 h", "45 min" or "1 h 30 min".</summary>
        internal static string FormatDuration(int minutes, ILocalizationService localizationService)
        {
            var hours = minutes / 60;
            var rest = minutes % 60;

            // the arguments go to GetString: GetString(key) formats the resource with no arguments and fails on "{0}"
            if (hours == 0)
                return localizationService.GetString(nameof(Autogenerated.Resources.GO_RESERVATIONS_DURATION_MINUTES), rest);

            if (rest == 0)
                return localizationService.GetString(nameof(Autogenerated.Resources.GO_RESERVATIONS_DURATION_HOURS), hours);

            return localizationService.GetString(nameof(Autogenerated.Resources.GO_RESERVATIONS_DURATION_HOURS_MINUTES), hours, rest);
        }

        /// <summary>Gets the number shown on a host: "09".</summary>
        internal static string FormatNumber(int number) => number.ToString("00", CultureInfo.InvariantCulture);

        /// <summary>Gets the host label "PC 09".</summary>
        internal static string FormatHost(int number, ILocalizationService localizationService) =>
            localizationService.GetString(nameof(Autogenerated.Resources.GO_BOOKING_PC_NUMBER), FormatNumber(number));

        /// <summary>Gets the hosts in one line: "PC 01, 04"; empty without hosts.</summary>
        internal static string FormatHosts(IEnumerable<int> numbers, ILocalizationService localizationService) =>
            string.Join(", ", numbers.Order().Select(FormatNumber)) is { Length: > 0 } list
                ? localizationService.GetString(nameof(Autogenerated.Resources.GO_BOOKING_PC_NUMBER), list)
                : string.Empty;

        /// <summary>Gets the hourly rate "3.50/h"; empty when the host group has no rate.</summary>
        internal static string FormatRate(decimal? rate, ILocalizationService localizationService) =>
            rate is { } value
                ? localizationService.GetString(nameof(Autogenerated.Resources.GO_BOOKING_RATE_PER_HOUR), ReservationDisplayHelper.FormatAmount(value))
                : string.Empty;
    }
}
