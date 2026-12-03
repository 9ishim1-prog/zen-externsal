using System;

namespace ZenExternal.Ui
{
    /// <summary>
    /// Local gate in front of the cheat. Plain constants - this is a lock on the
    /// front door, not a licence server.
    /// </summary>
    public static class Auth
    {
        public const string User = "zenishim";

        // the password was written without a separator, so both readings work
        private static readonly string[] Passwords = { "123456", "password123456" };

        public static bool Check(string user, string password)
        {
            if (string.IsNullOrEmpty(user) || password == null)
                return false;

            if (!string.Equals(user.Trim(), User, StringComparison.OrdinalIgnoreCase))
                return false;

            foreach (var candidate in Passwords)
            {
                if (string.Equals(password, candidate, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }
    }
}
