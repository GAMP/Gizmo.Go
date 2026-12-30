using Gizmo.Go.Core.Models.PhoneValidation;

namespace Gizmo.Go.UI.Services.Common
{
    public static class PhoneFormatting
    {
        /// <summary>
        /// Formats a phone as "+7 900 000-00-42": the calling code, the first 3 national digits and the rest in groups.
        /// The calling code is the longest one from <paramref name="countries"/> that the number starts with; without
        /// a match the digits are shown as they are.
        /// </summary>
        public static string Format(string phone, IReadOnlyList<PhoneCountry> countries)
        {
            var digits = new string(phone.Where(char.IsDigit).ToArray());

            var callingCode = countries
                .Select(c => new string(c.CallingCode.Where(char.IsDigit).ToArray()))
                .Where(code => code.Length > 0 && digits.Length > code.Length && digits.StartsWith(code, StringComparison.Ordinal))
                .OrderByDescending(code => code.Length)
                .FirstOrDefault();

            if (callingCode is null)
                return "+" + digits;

            var national = digits[callingCode.Length..];
            if (national.Length <= 5)
                return $"+{callingCode} {national}";

            // the rest is grouped from the end by two digits: "000-00-42"
            var rest = national[3..];
            var groups = rest.Length > 4
                ? new[] { rest[..^4], rest[^4..^2], rest[^2..] }
                : new[] { rest[..^2], rest[^2..] };

            return $"+{callingCode} {national[..3]} {string.Join("-", groups.Where(g => g.Length > 0))}";
        }
    }
}
