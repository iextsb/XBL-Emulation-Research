using System;
using System.Collections.Generic;
using System.Text;

namespace ServerTestFramework.STFLive.Utilities
{
    /// <summary>
    /// Generates random numbers, but keeps track of enough information to recreate any specific event.
    /// </summary>
    public class DeterministicRandom
    {
        /// <summary>The random number generator.</summary>
        protected Random _rand = null;
        /// <summary>The value used to seed the generator.</summary>
        protected int _seed = -1;
        /// <summary>The number of times a function was called on the generator.</summary>
        protected ulong _iterations = 0;

        /// <summary>
        /// Creates a new DeterministicRandom using the current time as a seed value.
        /// </summary>
        public DeterministicRandom ()
        {
            _seed = Math.Abs((int) DateTime.Now.Ticks);
            _rand = new Random(_seed);
        }

        /// <summary>
        /// Creates a new DeterministicRandom using the given value as a seed.
        /// </summary>
        /// <param name="seed">The value to use as a seed.</param>
        public DeterministicRandom (int seed)
        {
            _seed = (seed == -1 ? Math.Abs((int) DateTime.Now.Ticks) : seed);
            _rand = new Random(_seed);
        }

        /// <summary>
        /// Gets or sets the seed value.  Setting the value to -1 causes a time based number to be chosen.
        /// </summary>
        public int Seed
        {
            get { return _seed; }
            set
            {
                _seed = (value == -1 ? Math.Abs((int) DateTime.Now.Ticks) : value);
                Reset();
            }
        }

        /// <summary>
        /// Gets the number of times a function was called on the generator.
        /// </summary>
        public ulong Iterations
        {
            get { return _iterations; }
            set
            {
                if (value < _iterations)
                {
                    Reset();
                }

                lock (_rand)
                {
                    for (; _iterations < value; ++_iterations)
                    {
                        _rand.Next();
                    }
                }
            }
        }

        /// <summary>
        /// Resets the state of the DeterministicRandom.
        /// </summary>
        public void Reset ()
        {
            lock (_rand)
            {
                _rand = new Random(_seed);
                _iterations = 0;
            }
        }

        /// <summary>
        /// Gets a random int in the range [minValue, maxValue).
        /// </summary>
        /// <param name="minValue">The inclusive minimum value to generate.</param>
        /// <param name="maxValue">The exclusive maximum value to generate.</param>
        /// <returns>An integer in the range [minValue, maxValue).</returns>
        public int Next (int minValue, int maxValue)
        {
            if (minValue > maxValue)
            {
                throw new ArgumentOutOfRangeException("minValue cannot be greater than maxValue.");
            }

            if (minValue == maxValue)
            {
                return minValue;
            }

            // will maxValue - minValue overflow?
            if (minValue < 0 && int.MaxValue - maxValue < -minValue)
            {
                uint diff = ((uint) maxValue) + ((uint) (-minValue));
                uint val = (uint) (NextLong() >> 8);
                return (int) (((uint) minValue) + (val % diff));
            }
            else
            {
                int diff = maxValue - minValue;
                int val = Next();
                return minValue + (val % diff);
            }
        }

        /// <summary>
        /// Gets a random int in the range [0, maxValue).
        /// </summary>
        /// <param name="maxValue">The exclusive maximum value to generate.</param>
        /// <returns>An integer in the range [0, maxValue).</returns>
        public int Next (int maxValue)
        {
            if (maxValue < 0)
            {
                throw new ArgumentOutOfRangeException("maxValue cannot be less than zero.");
            }

            return Next() % maxValue;
        }

        /// <summary>
        /// Gets a random int.
        /// </summary>
        /// <returns>An int in the range [0, int.MaxValue).</returns>
        public int Next ()
        {
            lock (_rand)
            {
                ++_iterations;
                return _rand.Next();
            }
        }

        /// <summary>
        /// Gets a random byte.
        /// </summary>
        /// <returns>A random byte in the range [0, 255].</returns>
        public byte NextByte ()
        {
            return (byte) ((Next() >> 8) & 0xFF);
        }

        /// <summary>
        /// Gets a random long.
        /// </summary>
        /// <returns>A random long in the range [0, long.MaxValue).</returns>
        public long NextLong ()
        {
            int[] vals = new int[3];

            lock (_rand)
            {
                _iterations += 3;
                vals[0] = _rand.Next();
                vals[1] = _rand.Next();
                vals[2] = _rand.Next();
            }

            ulong ans, temp;

            // shift out to get high dword
            ans = (ulong) vals[0];
            ans <<= 32;
            // get low dword
            temp = (ulong) vals[1];
            temp &= 0x7FFFFFFF;
            ans |= temp;
            // overwrite bit 31 and 32 because they aren't random
            // 31 because it is always zero
            // 32 because it is slightly biased towards zero
            temp = (ulong) vals[2];
            temp >>= 16;
            temp &= 0x3;
            temp <<= 31;
            ans &= 0xFFFFFFFE7FFFFFFF;
            ans |= temp;

            return (long) ans;
        }

        /// <summary>
        /// Gets a random double.
        /// </summary>
        /// <returns>A double in the range [0, 1)</returns>
        public double NextDouble ()
        {
            return ((double) NextLong()) / ((double) long.MaxValue);
        }

        /// <summary>
        /// Fills the given array with random bytes.
        /// </summary>
        /// <param name="bytes">The array to fill with random bytes.</param>
        public void NextBytes (byte[] bytes)
        {
            int lenOdd = bytes.Length % 2;
            int lenInInts = bytes.Length / 2 + lenOdd;
            int[] ints = new int[lenInInts];

            lock (_rand)
            {
                for (int i = 0; i < lenInInts; ++i)
                {
                    ints[i] = _rand.Next();
                }
                _iterations += (ulong) lenInInts;
            }

            for (int i = 0, j = lenInInts - lenOdd; i < j; ++i)
            {
                bytes[2 * i] = (byte) ((ints[i] >> 8) & 0xFF);
                bytes[2 * i + 1] = (byte) ((ints[i] >> 16) & 0xFF);
            }

            if (lenOdd == 1)
            {
                bytes[bytes.Length - 1] = (byte) ((ints[ints.Length - 1] >> 8) & 0xFF);
            }
        }

        /// <summary>
        /// Changes random bytes in an array to random values.
        /// </summary>
        /// <param name="data">The array of bytes to change.</param>
        /// <param name="iterations">The number of times to change a random byte.</param>
        public void MutateBytes (byte[] data, int iterations)
        {
            MutateBytes(data, 0, data.Length, iterations);
        }

        /// <summary>
        /// Changes random bytes in an array to random values.
        /// </summary>
        /// <param name="data">The array of bytes to change.</param>
        /// <param name="length">The number of bytes after offset to consider for change.</param>
        /// <param name="iterations">The number of times to change a random byte.</param>
        public void MutateBytes (byte[] data, int length, int iterations)
        {
            MutateBytes(data, 0, length, iterations);
        }

        /// <summary>
        /// Changes random bytes in an array to random values.
        /// </summary>
        /// <param name="data">The array of bytes to change.</param>
        /// <param name="offset">The offset from the beginning of the array to start from.</param>
        /// <param name="length">The number of bytes after offset to consider for change.</param>
        /// <param name="iterations">The number of times to change a random byte.</param>
        public void MutateBytes (byte[] data, int offset, int length, int iterations)
        {
            byte temp = 0;

            for (int i = 0; i < iterations; ++i)
            {
                int idx = Next(offset, length);

                byte val;
                if (i % 2 == 0)
                {
                    int itemp = Next();
                    temp = (byte) ((itemp >> 8) & 0xFF);
                    val = (byte) ((itemp >> 16) & 0xFF);
                }
                else
                {
                    val = temp;
                }

                data[idx] = val;
            }
        }
    }
}
