using Gizmo.Go.Core.Models.Options;
using Gizmo.Go.Provider.Direct.Helpers;
using Gizmo.Web.Api.Models;

namespace Gizmo.Go.Provider.Direct.Mappers.Options
{
    internal static class MobileOptionsMapper
    {
        internal static GoMobileOptions Map(MobileOptionsModel source, string baseUrl) =>
            new()
            {
                IsRegistrationEnabled     = source.IsRegistrationEnabled,
                IsPasswordRecoveryEnabled = source.IsPasswordRecoveryEnabled,
                LogoUrl                   = source.LogoImageGuid is { } guid
                    ? $"{baseUrl.TrimEnd('/')}/files/{guid:N}"
                    : null,
                WelcomeLabel              = source.WelcomeLabel,
                WelcomeSloganLine1        = source.WelcomeSloganLine1,
                WelcomeSloganLine2        = source.WelcomeSloganLine2,
                WelcomeDescription        = source.WelcomeDescription,
                AboutItems                 = source.AboutItems?.Select(item => new GoMobileAboutItem(
                    item.Title,
                    item.IconImageGuid is { } iconGuid ? BackendUrl.FileUrl(baseUrl, iconGuid) : null,
                    item.Url, item.Text)).ToArray() ?? [],
                PreferredLanguage         = source.PreferredLanguage,
                CountryCode               = source.CountryCode,
                Currency                  = source.Currency,
                PasswordValidation        = source.PasswordValidation,
                MapProvider               = source.MapProvider switch
                {
                    MapProvider.Google => GoMapProvider.Google,
                    MapProvider.Yandex => GoMapProvider.Yandex,
                    _                  => GoMapProvider.None,
                },
                MapApiKey                 = source.MapApiKey,
            };
    }
}
