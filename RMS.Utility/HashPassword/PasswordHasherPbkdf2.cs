using System.Security.Cryptography;
using System.Text;

namespace RMS.Utility.HashPassword
{
    public class PasswordHasherPbkdf2 : PasswordHasher
    {
        #region Private Constants
        private const int SaltLength = 24;
        private const int HashLength = 18;
        private const int IterationCount = 64_000;
        private const string HashAlgorithm = "sha256";
        #endregion

        #region Public Fields
        public override string Code { get => "pbkdf2"; }
        #endregion

        #region Protected Methods
        public override string GenerateHash(string password)
        {
            var passBytes = Encoding.UTF8.GetBytes(password);

            var saltBytes = GenerateSalt(SaltLength);
            var hashBytes = GenerateHash(passBytes, saltBytes, HashLength, IterationCount, HashAlgorithm);
            var saltString = Convert.ToBase64String(saltBytes);
            var hashString = Convert.ToHexString(hashBytes);

            var result = $"{HashAlgorithm}:{IterationCount}:{saltString}:{hashString}";

            return result;
        }
        public override bool VerifyHash(string password, string hash, out bool deprecated)
        {
            var passBytes = Encoding.UTF8.GetBytes(password);

            var splits = hash.Split(":");
            if (splits.Length != 4)
            {
                throw new Exception("Invalid hash format");
            }

            var hashAlgorithm = splits[0];
            var iterationCount = int.Parse(splits[1]);
            var saltBytes = Convert.FromBase64String(splits[2]);
            var hashBytes = Convert.FromHexString(splits[3]);

            var computedHashBytes = GenerateHash(passBytes, saltBytes, hashBytes.Length, iterationCount, hashAlgorithm);

            deprecated =
                hashAlgorithm != HashAlgorithm
             || iterationCount != IterationCount;

            return SlowEquals(computedHashBytes, hashBytes);
        }
        #endregion

        #region Private Methods
        private byte[] GenerateHash(byte[] password, byte[] salt, int hashLength, int iterationCount, string hashAlgorithm)
        {
            var algorithm = GetHashAlgorithm(hashAlgorithm);

            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterationCount, algorithm))
            {
                return pbkdf2.GetBytes(hashLength);
            }
        }
        private HashAlgorithmName GetHashAlgorithm(string name)
        {
            return name switch
            {
                "md5" => HashAlgorithmName.MD5,
                "sha1" => HashAlgorithmName.SHA1,
                "sha256" => HashAlgorithmName.SHA256,
                "sha384" => HashAlgorithmName.SHA384,
                "sha512" => HashAlgorithmName.SHA512,
                _ => throw new Exception($"Unknown hash algorithm '{name}'"),
            };
        }
        #endregion
    }
}
