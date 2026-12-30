using Gizmo.Extensibility;
using Gizmo.Go.Core.Models.Registration;

namespace Gizmo.Go.UI.Services.Registration
{
    /// <summary>
    /// Kind of a registration method by its capability and channel.
    /// </summary>
    public static class RegistrationProviderExtensions
    {
        private static readonly Guid EmailChannelGuid = new(CommunicationChannels.Email);

        public static bool IsRedirect(this RegistrationProvider provider) =>
            provider.CapabilityGuid == IntegrationCapabilities.VerificationRedirect;

        /// <summary>
        /// Gets whether the user confirms the phone by calling the number of the club.
        /// </summary>
        public static bool IsCall(this RegistrationProvider provider) =>
            provider.CapabilityGuid == IntegrationCapabilities.WaitCall;

        public static bool IsEmail(this RegistrationProvider provider) =>
            !provider.IsRedirect() && provider.ChannelGuid == EmailChannelGuid;

        /// <summary>
        /// Gets whether a code is sent to the entered phone.
        /// </summary>
        public static bool IsPhoneCode(this RegistrationProvider provider) =>
            !provider.IsRedirect() && !provider.IsCall() && !provider.IsEmail();
    }
}
