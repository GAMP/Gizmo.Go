using Gizmo.Go.Core.Models.Booking;
using Gizmo.Go.UI.View.Services.Pages;
using Gizmo.Go.UI.View.States.Pages;
using Gizmo.UI.Services;
using Microsoft.AspNetCore.Components;

namespace Gizmo.Go.UI.Components.Booking
{
    /// <summary>
    /// PC selection: hall tabs, host group filter, map or list of the hosts, legend and the panel with the selection.
    /// </summary>
    public partial class BookingHostsStep : ComponentBase
    {
        [Inject]
        private BookingViewService Service { get; set; } = null!;

        [Inject]
        private ILocalizationService LocalizationService { get; set; } = null!;

        [Parameter, EditorRequired]
        public BookingViewState State { get; set; } = null!;

        private IEnumerable<BookingHostGroup> Groups => State.Halls!.HostGroups
            .Where(group => State.Halls.Hosts.Any(host => host.HostGroupId == group.Id))
            .OrderBy(group => group.Name, StringComparer.CurrentCulture);

        private bool IsMap => State.IsMapView && State.Tabs.Count > 0;
    }
}
