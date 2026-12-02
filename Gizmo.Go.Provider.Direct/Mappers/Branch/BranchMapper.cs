using System.Globalization;
using Gizmo.Go.Core.Models.Branch;
using Gizmo.Go.Provider.Direct.Helpers;
using Gizmo.Go.Provider.Direct.Mappers.Booking;
using Gizmo.Web.Api.Models;
using Microsoft.Extensions.Logging;

namespace Gizmo.Go.Provider.Direct.Mappers.Branch
{
    internal static class BranchMapper
    {
        internal static Core.Models.Branch.Branch Map(UserBranchModel source, string baseUrl, ILogger logger) =>
            new()
            {
                Id                   = source.Id,
                Name                 = source.Name,
                Country              = source.Country,
                City                 = source.City,
                Address              = source.Address,
                PostalCode           = source.PostalCode,
                Region               = source.Region,
                Latitude             = source.Latitude,
                Longitude            = source.Longitude,
                Phone                = source.Phone,
                Email                = source.Email,
                WebSite              = source.WebSite,
                Info                 = source.Info,
                CoverPhotoUrl        = source.CoverPhotoGuid is { } guid ? BackendUrl.FileUrl(baseUrl, guid) : null,
                TimeZone             = source.TimeZone,
                BusinessStartWeekDay = source.BusinessStartWeekDay,
                BusinessEndWeekDay   = source.BusinessEndWeekDay,
                BusinessDayStart     = ParseTime(source, source.BusinessDayStart, logger),
                BusinessDayEnd       = ParseTime(source, source.BusinessDayEnd, logger),
            };

        internal static BranchDetails Map(UserBranchDetailsModel source, string baseUrl, ILogger logger) =>
            new()
            {
                Branch         = Map(source.Branch, baseUrl, logger),
                TotalComputers = source.TotalComputers,
                FreeComputers  = source.FreeComputers,
                TotalDevices = source.TotalDevices ?? source.TotalComputers,
                FreeDevices = source.FreeDevices ?? source.FreeComputers,
                HostGroups     = source.HostGroups.ToList(),
                PhotoUrls      = (source.PhotoGuids ?? []).Select(guid => BackendUrl.FileUrl(baseUrl, guid)).ToArray(),
                PriceSummary   = source.PriceSummary is { } prices ? BookingMapper.Map(prices) : null,
            };

        // an empty or unparsable time means no business hours; an unparsable one is logged
        private static TimeOnly? ParseTime(UserBranchModel source, string? value, ILogger logger)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            if (TimeOnly.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
                return time;

            logger.LogWarning("Cannot parse the business time {Value} of the branch {BranchId}.", value, source.Id);
            return null;
        }
    }
}
