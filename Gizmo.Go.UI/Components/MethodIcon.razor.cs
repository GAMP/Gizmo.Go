using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components
{
    /// <summary>
    /// Outline icon of a registration or recovery method.
    /// </summary>
    public partial class MethodIcon : ComponentBase
    {
        private static readonly Guid SmsGuid = new(CommunicationChannels.Sms);
        private static readonly Guid EmailGuid = new(CommunicationChannels.Email);
        private static readonly Guid TelegramGuid = new(CommunicationChannels.Telegram);

        [Parameter]
        [EditorRequired]
        public MethodIconKind Kind { get; set; }

        [Parameter]
        public Guid ChannelGuid { get; set; }

        /// <summary>
        /// Gets the icon of the channel: its own outline icon or the common channel icon.
        /// </summary>
        public static MethodIconKind GetKind(Guid channelGuid) =>
            channelGuid == SmsGuid ? MethodIconKind.Phone
            : channelGuid == EmailGuid ? MethodIconKind.Email
            : channelGuid == TelegramGuid ? MethodIconKind.Telegram
            : MethodIconKind.Channel;
    }
}
