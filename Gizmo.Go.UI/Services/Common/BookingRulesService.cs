using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Gizmo.Go.Core.Models.Agreements;
using Gizmo.Go.Core.Models.Booking;
using Gizmo.Go.Core.Models.Settings;
using Gizmo.Go.Core.Services;

namespace Gizmo.Go.UI.Services.Common
{
    /// <inheritdoc cref="IBookingRulesService"/>
    public sealed class BookingRulesService : IBookingRulesService
    {
        private const char Separator = '\u001f';

        private readonly IAuthService _authService;
        private readonly IDeviceSettingsService _deviceSettingsService;

        public BookingRulesService(IAuthService authService, IDeviceSettingsService deviceSettingsService)
        {
            _authService = authService;
            _deviceSettingsService = deviceSettingsService;
        }

        public BookingRulesAcceptance GetCurrent(IReadOnlyList<UserAgreement> agreements, BookingOptions options) => new()
        {
            ClubRules = agreements.Count == 0
                ? null
                : GetValue(agreements.SelectMany(agreement => new[] { agreement.Name, agreement.Text })),
            BookingRules = GetValue(new object?[]
            {
                options.MinimumTime,
                options.MaximumTime,
                options.MultiHostDisable,
                options.FeeType,
                options.Fee,
                options.MinimumPaymentPercentage,
                options.CancellationGracePeriod,
                options.CancellationRefundPercentage
            }.Select(FormatValue))
        };

        public async Task<BookingRulesAcceptance> GetAcceptedAsync(int clubId)
        {
            var settings = await _deviceSettingsService.GetAsync();

            return settings.BookingRules?.GetValueOrDefault(GetKey(clubId)) ?? new BookingRulesAcceptance();
        }

        public async Task AcceptAsync(int clubId, BookingRulesAcceptance accepted)
        {
            // read-modify-write: the other device settings live in the same value
            var settings = await _deviceSettingsService.GetAsync();

            settings.BookingRules ??= [];
            settings.BookingRules[GetKey(clubId)] = accepted;

            await _deviceSettingsService.SetAsync(settings);
        }

        private string GetKey(int clubId) => string.Create(CultureInfo.InvariantCulture, $"{_authService.CurrentUser?.Id}:{clubId}");

        // the same number with another scale (10 and 10.00) is the same rule
        private static string? FormatValue(object? value) =>
            value is decimal number ? number.ToString("0.####", CultureInfo.InvariantCulture) : Convert.ToString(value, CultureInfo.InvariantCulture);

        private static string GetValue(IEnumerable<string?> parts) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join(Separator, parts))));
    }
}
