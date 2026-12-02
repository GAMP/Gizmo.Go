using Gizmo.Client.Options;
using Gizmo.UI;

namespace Gizmo.Go.Core.Models.Options
{
    /// <summary>
    /// Server options available before user login.
    /// </summary>
    public sealed class GoMobileOptions
    {
        /// <summary>
        /// Gets whether mobile registration is enabled.
        /// </summary>
        public bool IsRegistrationEnabled { get; init; }

        /// <summary>
        /// Gets whether mobile password recovery is enabled.
        /// </summary>
        public bool IsPasswordRecoveryEnabled { get; init; }

        /// <summary>
        /// Gets the logo image URL for the auth screens; null when no logo is configured.
        /// </summary>
        public string? LogoUrl { get; init; }

        /// <summary>
        /// Gets the configured label above the welcome title.
        /// </summary>
        public string? WelcomeLabel { get; init; }

        /// <summary>
        /// Gets the configured first line of the welcome slogan.
        /// </summary>
        public string? WelcomeSloganLine1 { get; init; }

        /// <summary>
        /// Gets the configured second line of the welcome slogan.
        /// </summary>
        public string? WelcomeSloganLine2 { get; init; }

        /// <summary>
        /// Gets the configured description below the welcome slogan.
        /// </summary>
        public string? WelcomeDescription { get; init; }

        /// <summary>
        /// Gets the configured About items.
        /// </summary>
        public IReadOnlyList<GoMobileAboutItem> AboutItems { get; init; } = [];

        /// <summary>
        /// Gets the start UI culture of the server (used when no culture is stored).
        /// </summary>
        public string? PreferredLanguage { get; init; }

        /// <summary>
        /// Gets the default phone country (ISO 3166-1 alpha-2).
        /// </summary>
        public string? CountryCode { get; init; }

        /// <summary>
        /// Gets the server currency options; null or empty fields keep the culture currency format.
        /// </summary>
        public CurrencyOptions? Currency { get; init; }

        /// <summary>
        /// Gets the password rules.
        /// </summary>
        public PasswordValidationOptions PasswordValidation { get; init; } = new();

        /// <summary>
        /// Gets the active map provider; <see cref="GoMapProvider.None"/> when no map is configured.
        /// </summary>
        public GoMapProvider MapProvider { get; init; }

        /// <summary>
        /// Gets the API key of the active map provider; null when no map is configured.
        /// </summary>
        public string? MapApiKey { get; init; }
    }
}
