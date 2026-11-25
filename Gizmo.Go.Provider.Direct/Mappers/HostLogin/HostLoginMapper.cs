using Gizmo.Go.Core.Models.HostLogin;
using Gizmo.Web.Api.Models;

namespace Gizmo.Go.Provider.Direct.Mappers.HostLogin
{
    internal static class HostLoginMapper
    {
        internal static HostLoginResult Map(UserHostLoginResultModel source) =>
            new()
            {
                Code       = Map(source.Result),
                BranchName = source.BranchName,
                HostNumber = source.HostNumber,
            };

        // the names and numbers are the same; an unknown value is treated as a failed login
        private static HostLoginResultCode Map(UserHostLoginResult source) =>
            Enum.IsDefined(typeof(HostLoginResultCode), (int)source)
                ? (HostLoginResultCode)(int)source
                : HostLoginResultCode.Failed;
    }
}
