using System.Security.Cryptography;

namespace RMS.Utility.HashPassword
{
    public abstract class PasswordHasher
    {
        #region Public Fields
        public abstract string Code { get; }
        #endregion

        #region Public Methods
        public abstract string GenerateHash(string password);
        public abstract bool VerifyHash(string password, string expectedHash, out bool deprecated);
        #endregion

        #region Protected Methods
        protected byte[] GenerateSalt(int length)
        {
            var buffer = new byte[length];

            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(buffer);
            }

            return buffer;
        }
        protected bool SlowEquals(Span<byte> a, Span<byte> b)
        {
            var diff = (uint)a.Length ^ (uint)b.Length;
            for (var i = 0; i < a.Length && i < b.Length; i++)
            {
                diff |= (uint)(a[i] ^ b[i]);
            }
            return diff == 0;
        }
        #endregion
    }
}
