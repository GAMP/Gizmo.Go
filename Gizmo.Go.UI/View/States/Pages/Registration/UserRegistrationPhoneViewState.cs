using System.ComponentModel.DataAnnotations;
using Gizmo.UI.View.States;
using Gizmo.Go.Core.Models.PhoneValidation;
using Gizmo.UI;
using Microsoft.Extensions.DependencyInjection;

namespace Gizmo.Go.UI.View.States.Pages.Registration
{
    [Register()]
    public sealed class UserRegistrationPhoneViewState : ValidatingViewStateBase
    {
        [ValidatingProperty()]
        public string? Country { get; internal set; }

        [ValidatingProperty()]
        public string? RegionCode { get; internal set; }

        [ValidatingProperty(IsAsync = true)]
        public string? MobilePhone { get; internal set; }

        public IReadOnlyList<PhoneCountry> Countries { get; internal set; } = Array.Empty<PhoneCountry>();

        /// <summary>
        /// Default phone country of the server (ISO 3166-1 alpha-2), preselected by the phone field.
        /// </summary>
        public string? DefaultPhoneRegionCode { get; internal set; }

        public bool IsLoading { get; internal set; }

        /// <summary>
        /// Gets if the club confirms phones only by a call.
        /// </summary>
        public bool IsCallOnly { get; internal set; }

        /// <summary>
        /// Gets if the call is offered next to the code.
        /// </summary>
        public bool IsCallAvailable { get; internal set; }

        public string? ErrorMessage { get; internal set; }
    }
}
