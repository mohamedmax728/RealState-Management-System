using System.Text;

namespace RMS.Utility.HashPassword
{
    public class PasswordGenerator
    {
        #region Private Constants
        private const string CharSetAll = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!\"#$%&'()*+,-./:;<=>?@[\\]^_{|}";
        private const string CharSetNumber = "123456789";
        private const string CharSetLower = "abcdefghijkmnopqrstuvwxyz";
        private const string CharSetUpper = "ABCDEFGHIJKLMNPQRSTUVWXYZ";
        private const string CharSetSpecial = "!\"#$%&'()*+,-./:;<=>?@[\\]^_{|}";
        #endregion

        #region Private Fields
        private CryptoRandom _random;
        #endregion

        #region Public Fields
        public int MinimumLength { get; set; }
        public int MaximumLength { get; set; }
        public int MinimumLowerChars { get; set; }
        public int MinimumUpperChars { get; set; }
        public int MinimumNumberChars { get; set; }
        public int MinimumSpecialChars { get; set; }
        #endregion

        #region Public Constructors
        public PasswordGenerator()
        {
            _random = new CryptoRandom();
            MinimumLength = 12;
            MaximumLength = 15;
            MinimumLowerChars = 1;
            MinimumUpperChars = 1;
            MinimumSpecialChars = 1;
        }
        #endregion

        #region Public Methods
        public string Generate()
        {
            if (MinimumLength < 0)
            {
                throw new ArgumentException(nameof(MinimumLength), $"{nameof(MinimumLength)} cannot be negative");
            }
            if (MaximumLength < 0)
            {
                throw new ArgumentException(nameof(MaximumLength), $"{nameof(MaximumLength)} cannot be negative");
            }
            if (MinimumLength > MaximumLength)
            {
                throw new ArgumentException(nameof(MinimumLength), $"{nameof(MinimumLength)} cannot be greater than {nameof(MaximumLength)}");
            }
            if (MinimumLength < (MinimumLowerChars + MinimumUpperChars + MinimumNumberChars + MinimumSpecialChars))
            {
                throw new ArgumentException(nameof(MinimumLength), $"{nameof(MinimumLength)} is too small to accomodate for the minimum character requirements");
            }

            var length = _random.GetInt32(MinimumLength, MaximumLength + 1);
            if (length == 0)
            {
                return string.Empty;
            }

            var password = new StringBuilder(length);
            var shuffle = new int[length];
            var shufflePos = 0;

            for (var i = 0; i < length; i++)
            {
                var p = _random.GetInt32(0, CharSetAll.Length);
                var c = CharSetAll[p];
                password.Append(c);

                shuffle[i] = i;
            }

            for (var i = 0; i < length; i++)
            {
                var p = _random.GetInt32(0, length);
                var tmp = shuffle[p];

                shuffle[p] = shuffle[i];
                shuffle[i] = tmp;
            }

            // Lower
            if (MinimumLowerChars > 0)
            {
                InjectChar(password, CharSetLower, MinimumLowerChars, shuffle, ref shufflePos);
            }

            // Upper
            if (MinimumUpperChars > 0)
            {
                InjectChar(password, CharSetUpper, MinimumUpperChars, shuffle, ref shufflePos);
            }

            // Number
            if (MinimumNumberChars > 0)
            {
                InjectChar(password, CharSetNumber, MinimumNumberChars, shuffle, ref shufflePos);
            }

            // Special
            if (MinimumSpecialChars > 0)
            {
                InjectChar(password, CharSetSpecial, MinimumSpecialChars, shuffle, ref shufflePos);
            }

            return password.ToString();
        }
        #endregion

        #region Private Methods
        private void InjectChar(StringBuilder password, string charset, int count, int[] shuffle, ref int shufflePos)
        {
            for (var i = 0; i < count; i++)
            {
                var c = charset[_random.GetInt32(0, charset.Length)];
                var p = shuffle[shufflePos++];

                password[p] = c;
            }
        }
        #endregion
    }
}
