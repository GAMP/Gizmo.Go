using System.Text;
using System.Text.RegularExpressions;

namespace Gizmo.Go.UI.Helpers
{
    /// <summary>
    /// Reads the host and branch guids from the host QR code of the PC client login screen. The client writes the JSON of the
    /// host data, its Base64, or a URL with the query immediately followed by the JSON or its Base64.
    /// </summary>
    public static class HostQrCodeParser
    {
        private const string HostGuidName = "HostGuid";
        private const string BranchGuidName = "BranchGuid";

        private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(1);

        /// <summary>
        /// Tries to read the guids from the scanned text.
        /// </summary>
        /// <param name="text">The scanned QR code text.</param>
        /// <param name="hostGuid">The host guid.</param>
        /// <param name="branchGuid">The branch guid; null when the code has none.</param>
        /// <returns>False when the text is not a host code.</returns>
        public static bool TryParse(string? text, out Guid hostGuid, out Guid? branchGuid)
        {
            hostGuid = Guid.Empty;
            branchGuid = null;

            if (string.IsNullOrWhiteSpace(text))
                return false;

            try
            {
                text = text.Trim();

                if (!text.Contains(HostGuidName, StringComparison.Ordinal))
                {
                    if (!TryDecodeBase64(text, out text))
                        return false;

                    if (!text.Contains(HostGuidName, StringComparison.Ordinal))
                        return false;
                }

                if (!TryReadGuid(text, HostGuidName, out var host) || host == Guid.Empty)
                    return false;

                // the client writes an empty branch guid ("BranchGuid":"", BranchGuid=) for a PC without a branch
                hostGuid = host;
                branchGuid = TryReadGuid(text, BranchGuidName, out var branch) && branch != Guid.Empty ? branch : null;
                return true;
            }
            catch (RegexMatchTimeoutException)
            {
                return false;
            }
        }

        private static bool TryReadGuid(string text, string name, out Guid guid)
        {
            // matches the JSON ("Name":"guid") and the query (Name=guid) wherever a glued tail starts
            var match = Regex.Match(text, name + @"""?\s*[:=]\s*""?([0-9a-fA-F-]{36})", RegexOptions.None, MatchTimeout);

            guid = Guid.Empty;
            return match.Success && Guid.TryParse(match.Groups[1].Value, out guid);
        }

        private static bool TryDecodeBase64(string text, out string decoded)
        {
            decoded = string.Empty;

            try
            {
                decoded = Encoding.UTF8.GetString(Convert.FromBase64String(text));
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
