using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace HotelReservations
{
    /// <summary>
    /// Small reusable checks. Each one returns null when the value is OK,
    /// or a human-readable error message when it is not.
    /// </summary>
    public static class Validation
    {
        public static string? Required(string value, string field) =>
            string.IsNullOrWhiteSpace(value) ? $"{field} is required." : null;

        public static string? Name(string value, string field)
        {
            if (string.IsNullOrWhiteSpace(value)) return $"{field} is required.";
            if (value.Trim().Length > 50) return $"{field} must be at most 50 characters.";
            if (!Regex.IsMatch(value.Trim(), @"^[\p{L}\- ]+$")) return $"{field} may contain only letters, spaces and '-'.";
            return null;
        }

        public static string? Username(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "Username is required.";
            if (!Regex.IsMatch(value.Trim(), @"^[A-Za-z0-9_.]{3,20}$"))
                return "Username must be 3-20 characters: letters, digits, '_' or '.'.";
            return null;
        }

        public static string? Password(string value)
        {
            if (string.IsNullOrEmpty(value)) return "Password is required.";
            if (value.Length < 6) return "Password must be at least 6 characters.";
            return null;
        }

        /// <summary>Phone: digits only (optional leading +), max 10 characters.</summary>
        public static string? Phone(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "Phone number is required.";
            string v = value.Trim();
            if (v.Length > 10) return "Phone number must not be longer than 10 characters.";
            if (!Regex.IsMatch(v, @"^\+?[0-9]{6,10}$")) return "Phone number must contain only digits (6-10).";
            return null;
        }

        public static string? Email(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "Email is required.";
            if (!Regex.IsMatch(value.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$")) return "Email address is not valid.";
            return null;
        }

        /// <summary>Bulgarian EGN: 10 digits, valid date and valid control (last) digit.</summary>
        public static string? Egn(string value)
        {
            string v = value.Trim();
            if (!Regex.IsMatch(v, @"^\d{10}$")) return "EGN must be exactly 10 digits.";

            int[] d = v.Select(c => c - '0').ToArray();
            int year = d[0] * 10 + d[1], month = d[2] * 10 + d[3], day = d[4] * 10 + d[5];

            // months 21-32 = born 1800-1899, months 41-52 = born 2000-2099
            if (month > 40) { month -= 40; year += 2000; }
            else if (month > 20) { month -= 20; year += 1800; }
            else year += 1900;

            if (month < 1 || month > 12 || day < 1 || day > DateTime.DaysInMonth(year, month))
                return "EGN contains an invalid birth date.";

            int[] weights = { 2, 4, 8, 5, 10, 9, 7, 3, 6 };
            int sum = 0;
            for (int i = 0; i < 9; i++) sum += d[i] * weights[i];
            int control = sum % 11;
            if (control == 10) control = 0;
            if (control != d[9]) return "EGN control digit is not valid.";

            return null;
        }
    }
}
