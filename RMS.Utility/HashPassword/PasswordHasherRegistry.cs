namespace RMS.Utility.HashPassword
{
    public static class PasswordHasherRegistry
    {
        #region Private Static Fields
        private static PasswordHasher s_current;
        private static Dictionary<string, PasswordHasher> s_hashers;
        #endregion

        #region Static Constructors
        static PasswordHasherRegistry()
        {
            s_hashers = new PasswordHasher[]
            {
                new PasswordHasherPbkdf2()
            }
            .ToDictionary(x => x.Code, StringComparer.InvariantCultureIgnoreCase);

            s_current = s_hashers["pbkdf2"];
        }
        #endregion

        #region Public Static Methods
        public static string GenerateHash(string password)
        {
            var hash = s_current.GenerateHash(password);
            return $"{s_current.Code}:{hash}";
        }
        public static bool VerifyHash(string password, string hash, out bool deprecated)
        {
            var ixSplit = hash.IndexOf(':');
            var hasherCode = hash.Substring(0, ixSplit);

            if (hasherCode == null || !s_hashers.TryGetValue(hasherCode, out var hasher))
            {
                throw new Exception("Hasher not found");
            }

            return hasher.VerifyHash(password, hash[(ixSplit + 1)..], out deprecated);
        }
        #endregion
    }
}
