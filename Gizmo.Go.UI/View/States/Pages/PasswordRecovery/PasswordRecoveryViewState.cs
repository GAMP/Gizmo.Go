using System.Collections.Generic;
using System.Linq;
using System;
using Gizmo.Go.Core.Models.PasswordRecovery;
using Gizmo.Go.UI.View.States;
using Gizmo.UI.View.States;
using Microsoft.Extensions.DependencyInjection;

namespace Gizmo.Go.UI.View.States.Pages.PasswordRecovery
{
    [Register]
    public sealed class PasswordRecoveryViewState : ViewStateBase
    {
        public IReadOnlyList<PasswordRecoveryProvider> Providers { get; internal set; } = Array.Empty<PasswordRecoveryProvider>();

        /// <summary>
        /// Gets the methods shown now: the primary ones, or all after a failure or a request for another method.
        /// </summary>
        public IReadOnlyList<PasswordRecoveryProvider> ShownProviders =>
            ShowAllProviders ? Providers : GetInitialProviders(Providers);

        /// <summary>
        /// Gets the methods offered first.
        /// </summary>
        public static IReadOnlyList<PasswordRecoveryProvider> GetInitialProviders(IReadOnlyList<PasswordRecoveryProvider> providers)
        {
            var primary = providers.Where(p => p.IsPrimary).ToList();
            return primary.Count > 0 ? primary : providers;
        }

        public bool IsLoading { get; internal set; }

        public string? ErrorMessage { get; internal set; }

        public bool ShowAllProviders { get; internal set; }
    }
}
