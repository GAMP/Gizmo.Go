using Gizmo.Go.Core.Models.Registration;
using Gizmo.Go.Core.Services;

namespace Gizmo.Go.UI.Services.Registration
{
    /// <summary>
    /// Start of a phone confirmation, by a code or by a call; shared by the phone and the call pages.
    /// </summary>
    internal static class RegistrationPhoneStart
    {
        /// <summary>
        /// Starts the confirmation and stores a successful start in the session.
        /// </summary>
        internal static async Task<RegistrationStartResult> StartAsync(
            IUserRegistrationService registrationService,
            IRegistrationSessionService session,
            RegistrationProvider provider,
            string phone,
            string? country,
            CancellationToken cancellationToken = default)
        {
            session.SetSelectedProvider(provider);

            var result = await registrationService.StartAsync(new RegistrationStartRequest
            {
                MethodId = provider.MethodId,
                Kind = RegistrationStartKind.MobilePhone,
                Value = phone
            }, cancellationToken);

            switch (result)
            {
                case RegistrationStartResult.CodeInputRequired r:
                    session.SetStartResult(r.Token, r.Destination ?? string.Empty, r.CodeLength, r.ExpiresInSeconds, RegistrationFlow.Sms);
                    session.SetContactDetails(phone, country);
                    break;

                case RegistrationStartResult.CallRequired r:
                    // the destination is the number the user calls
                    session.SetStartResult(r.Token, r.PhoneNumber, 0, r.ExpiresInSeconds, RegistrationFlow.Call);
                    session.SetContactDetails(phone, country);
                    break;
            }

            return result;
        }

        /// <summary>
        /// Gets the page of the started confirmation; null when the start has failed.
        /// </summary>
        internal static string? GetRoute(RegistrationStartResult result) => result switch
        {
            RegistrationStartResult.CodeInputRequired => Helpers.NavigationHelper.RegistrationConfirmationRoute,
            RegistrationStartResult.CallRequired => Helpers.NavigationHelper.RegistrationCallRoute,
            _ => null
        };
    }
}
