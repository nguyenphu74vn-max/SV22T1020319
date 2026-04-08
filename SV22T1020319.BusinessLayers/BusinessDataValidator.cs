using System.Net.Mail;

namespace SV22T1020319.BusinessLayers
{
    internal static class BusinessDataValidator
    {
        public static string RequireText(string? value, string message)
        {
            string normalized = NormalizeOptional(value);
            if (string.IsNullOrWhiteSpace(normalized))
                throw new ArgumentException(message);

            return normalized;
        }

        public static string NormalizeOptional(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        }

        public static string NormalizeEmail(string? email, string requiredMessage, string invalidMessage)
        {
            string normalized = RequireText(email, requiredMessage).ToLower();
            if (!IsValidEmail(normalized))
                throw new ArgumentException(invalidMessage);

            return normalized;
        }

        public static void Ensure(bool condition, string message)
        {
            if (!condition)
                throw new ArgumentException(message);
        }

        public static bool IsValidEmail(string email)
        {
            try
            {
                var address = new MailAddress(email);
                return string.Equals(address.Address, email, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }
    }
}
