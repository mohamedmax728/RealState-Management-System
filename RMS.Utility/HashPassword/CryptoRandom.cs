using System.Security.Cryptography;

namespace RMS.Utility.HashPassword
{
    public class CryptoRandom
    {
        #region Private Constants
        private const int MaxBufferSize = 1024 * 1024; // 1 MB
        #endregion

        #region Private Fields
        private byte[] _buffer;
        private int _position;
        #endregion

        #region Public Constructors
        public CryptoRandom()
        {
            _buffer = new byte[sizeof(long)];
            _position = 0;
        }
        #endregion

        #region Public Methods
        public short GetInt16()
        {
            return GetInt16(0, short.MaxValue);
        }
        public short GetInt16(short maxValue)
        {
            if (maxValue < 0)
            {
                throw new Exception($"{nameof(maxValue)} cannot be negative");
            }

            return GetInt16(0, maxValue);
        }
        public short GetInt16(short minValue, short maxValue)
        {
            if (minValue > maxValue)
            {
                throw new Exception($"{nameof(minValue)} cannot be greater than {nameof(maxValue)}");
            }

            var range = maxValue - minValue;
            if (range == 0)
            {
                return minValue;
            }
            var buffer = GetBuffer(sizeof(short));

            var increment = Math.Abs(BitConverter.ToInt16(buffer) % range);

            return (short)(minValue + increment);
        }
        public int GetInt32()
        {
            return GetInt32(0, int.MaxValue);
        }
        public int GetInt32(int maxValue)
        {
            if (maxValue < 0)
            {
                throw new Exception($"{nameof(maxValue)} cannot be negative");
            }

            return GetInt32(0, maxValue);
        }
        public int GetInt32(int minValue, int maxValue)
        {
            if (minValue > maxValue)
            {
                throw new Exception($"{nameof(minValue)} cannot be greater than {nameof(maxValue)}");
            }

            var range = maxValue - minValue;
            if (range == 0)
            {
                return minValue;
            }
            var buffer = GetBuffer(sizeof(int));

            var increment = Math.Abs(BitConverter.ToInt32(buffer) % range);

            return minValue + increment;
        }
        public long GetInt64()
        {
            return GetInt64(0, long.MaxValue);
        }
        public long GetInt64(long maxValue)
        {
            if (maxValue < 0)
            {
                throw new Exception($"{nameof(maxValue)} cannot be negative");
            }

            return GetInt64(0, maxValue);
        }
        public long GetInt64(long minValue, long maxValue)
        {
            if (minValue > maxValue)
            {
                throw new Exception($"{nameof(minValue)} cannot be greater than {nameof(maxValue)}");
            }

            var range = maxValue - minValue;
            if (range == 0)
            {
                return minValue;
            }
            var buffer = GetBuffer(sizeof(long));

            var increment = Math.Abs(BitConverter.ToInt64(buffer) % range);

            return minValue + increment;
        }
        public ushort GetUInt16()
        {
            return GetUInt16(0, ushort.MaxValue);
        }
        public ushort GetUInt16(ushort maxValue)
        {
            if (maxValue < 0)
            {
                throw new Exception($"{nameof(maxValue)} cannot be negative");
            }

            return GetUInt16(0, maxValue);
        }
        public ushort GetUInt16(ushort minValue, ushort maxValue)
        {
            if (minValue > maxValue)
            {
                throw new Exception($"{nameof(minValue)} cannot be greater than {nameof(maxValue)}");
            }

            var range = maxValue - minValue;
            if (range == 0)
            {
                return minValue;
            }
            var buffer = GetBuffer(sizeof(ushort));

            var increment = BitConverter.ToUInt16(buffer) % range;

            return (ushort)(minValue + increment);
        }
        public uint GetUInt32()
        {
            return GetUInt32(0, uint.MaxValue);
        }
        public uint GetUInt32(uint maxValue)
        {
            if (maxValue < 0)
            {
                throw new Exception($"{nameof(maxValue)} cannot be negative");
            }

            return GetUInt32(0, maxValue);
        }
        public uint GetUInt32(uint minValue, uint maxValue)
        {
            if (minValue > maxValue)
            {
                throw new Exception($"{nameof(minValue)} cannot be greater than {nameof(maxValue)}");
            }

            var range = maxValue - minValue;
            if (range == 0)
            {
                return minValue;
            }
            var buffer = GetBuffer(sizeof(uint));

            var increment = BitConverter.ToUInt32(buffer) % range;

            return minValue + increment;
        }
        public ulong GetUInt64()
        {
            return GetUInt64(0, ulong.MaxValue);
        }
        public ulong GetUInt64(ulong maxValue)
        {
            if (maxValue < 0)
            {
                throw new Exception($"{nameof(maxValue)} cannot be negative");
            }

            return GetUInt64(0, maxValue);
        }
        public ulong GetUInt64(ulong minValue, ulong maxValue)
        {
            if (minValue > maxValue)
            {
                throw new Exception($"{nameof(minValue)} cannot be greater than {nameof(maxValue)}");
            }

            var range = maxValue - minValue;
            if (range == 0)
            {
                return minValue;
            }
            var buffer = GetBuffer(sizeof(ulong));

            var increment = BitConverter.ToUInt64(buffer) % range;

            return minValue + increment;
        }
        public float GetSingle()
        {
            return GetSingle(0, float.MaxValue);
        }
        public float GetSingle(float maxValue)
        {
            if (maxValue < 0)
            {
                throw new Exception($"{nameof(maxValue)} cannot be negative");
            }

            return GetSingle(0, maxValue);
        }
        public float GetSingle(float minValue, float maxValue)
        {
            if (minValue > maxValue)
            {
                throw new Exception($"{nameof(minValue)} cannot be greater than {nameof(maxValue)}");
            }

            var range = maxValue - minValue;
            if (range == 0)
            {
                return minValue;
            }
            var buffer = GetBuffer(sizeof(float));

            var increment = Math.Abs(BitConverter.ToSingle(buffer) % range);

            return minValue + increment;
        }
        public double GetDouble()
        {
            return GetDouble(0, double.MaxValue);
        }
        public double GetDouble(double maxValue)
        {
            if (maxValue < 0)
            {
                throw new Exception($"{nameof(maxValue)} cannot be negative");
            }

            return GetDouble(0, maxValue);
        }
        public double GetDouble(double minValue, double maxValue)
        {
            if (minValue > maxValue)
            {
                throw new Exception($"{nameof(minValue)} cannot be greater than {nameof(maxValue)}");
            }

            var range = maxValue - minValue;
            if (range == 0)
            {
                return minValue;
            }
            var buffer = GetBuffer(sizeof(double));

            var increment = Math.Abs(BitConverter.ToDouble(buffer) % range);

            return minValue + increment;
        }
        public byte[] GetBytes(int length)
        {
            if (length < 0)
            {
                throw new Exception($"{nameof(length)} cannot be negative");
            }

            var buffer = GetBuffer(length);

            return buffer.ToArray();
        }
        #endregion

        #region Private Methods
        private ReadOnlySpan<byte> GetBuffer(int size)
        {
            var available = _buffer.Length - _position;
            if (available < size)
            {
                // Resize
                if (_buffer.Length < size)
                {
                    if (size > MaxBufferSize)
                    {
                        throw new Exception("Requested size greater than maximum allowed buffer size");
                    }

                    var len = HighestPowerOfTwo(size);
                    if (len > _buffer.Length)
                    {
                        len = size;
                    }
                    _buffer = new byte[len];
                }

                _position = 0;
                using (var rng = RandomNumberGenerator.Create())
                {
                    rng.GetBytes(_buffer);
                }
            }

            var pos = _position;
            _position += size;
            return _buffer.AsSpan(pos, size);
        }
        private int HighestPowerOfTwo(int i)
        {
            i--;
            i |= i >> 1;
            i |= i >> 2;
            i |= i >> 4;
            i |= i >> 8;
            i |= i >> 16;
            i++;

            return i;
        }
        #endregion
    }
}
