using System;
using System.Runtime.InteropServices;

namespace ServerTestFramework.Utilities
{
	public class Timing
	{
		// The default precision of the timeGetTime function can be five milliseconds or more,
		// depending on the machine.
		[DllImport("winmm.dll")]
		public static extern uint timeGetTime();
		// timeBeginPeriod allegedly slows down the system (high interrupt latency, negative CPU cache effects, etc.)

        // More accurate timing functions that are based on a hardware tick
        [DllImport("Kernel32.dll")]
        public static extern bool QueryPerformanceCounter (out long perfcount);

        [DllImport("Kernel32.dll")]
        public static extern bool QueryPerformanceFrequency (out long freq);

        protected static long _freq = 0;
        protected static bool _queryPerfSupported = true;

        private const string _exceptionString = "QueryPerformanceFrequency does not appear to be supported by the current hardware.";

        /// <summary>
        /// The frequency at which the hardware performance counter ticks.
        /// </summary>
        /// <remarks>
        /// Returns the cached value.  Call QueryPerformanceFrequency() to requery the value from the system.
        /// </remarks>
        /// <exception cref="NotSupportedException">Thrown when the underlying call to QueryPerformanceFrequency returns false.</exception>
        public static long PerformanceFrequency
        {
            get
            {
                if (_freq == 0 && _queryPerfSupported)
                {
                    QueryPerformanceFrequency();
                }

                return _freq;
            }
        }

        /// <summary>
        /// Gets the current value of the hardware performance counter.
        /// </summary>
        /// <returns>The current value of the counter.</returns>
        /// <exception cref="NotSupportedException">Thrown when the underlying call to QueryPerformanceCounter returns false.</exception>
        public static long QueryPerformanceCounter ()
        {
            long ans;
            _queryPerfSupported = QueryPerformanceCounter(out ans);

            if (!_queryPerfSupported)
            {
                throw new NotSupportedException(_exceptionString);
            }

            return ans;
        }

        /// <summary>
        /// Gets the frequency at which the hardware performance counter ticks.
        /// </summary>
        /// <returns>The frequency at which the counter ticks.</returns>
        /// <exception cref="NotSupportedException">Thrown when the underlying call to QueryPerformanceFrequency returns false.</exception>
        public static long QueryPerformanceFrequency ()
        {
            _queryPerfSupported = QueryPerformanceFrequency(out _freq);

            if (!_queryPerfSupported || _freq == 0)
            {
                throw new NotSupportedException(_exceptionString);
            }

            return _freq;
        }

        /// <summary>
        /// Calculates the time between two values of the performance counter, in seconds.
        /// </summary>
        /// <param name="start">The sample of the performance counter taken first.</param>
        /// <param name="end">The sample of the performance counter taken second.</param>
        /// <returns>The time between the two samples of the counter, in seconds.</returns>
        /// <exception cref="NotSupportedException">Thrown when the underlying call to QueryPerformanceFrequency returns false.</exception>
        public static double CalculatePerformanceDelta (long start, long end)
        {
            if (!_queryPerfSupported)
            {
                throw new NotSupportedException(_exceptionString);
            }

            if (end < start)
            {
                return ((double) ((long.MaxValue - start) + end)) / ((double) PerformanceFrequency);
            }
            else
            {
                return ((double) (end - start)) / ((double) PerformanceFrequency);
            }
        }

        public static double SecondsElapsedSince(long start)
        {
            if (!_queryPerfSupported)
            {
                throw new NotSupportedException(_exceptionString);
            }

            return ((double)(QueryPerformanceCounter() - start)) / ((double) PerformanceFrequency);
	}


        }

	/// <summary>
	/// Summary description for Timers.
	/// </summary>
	public class StopWatch
	{
		uint startTime;
		ulong msElapsed;

		private uint GetTimeDelta(uint start, uint stop)
		{
			ulong safeStop = stop;
			if (stop < start)
			{
				// The uint counter rolled over to 0, your hardware is funky, or time slid backwards
				safeStop += uint.MaxValue;
			}
			return((uint)(safeStop - start));
		}

		public TimeSpan ConvertMsToTimeSpan(ulong ms)
		{
			// Supporting 35,791,394+ hours should be long enough
			int hours = (int)(ms / (60 * 60 * 1000));
			ms = ms % (60 * 60 * 1000);
			int minutes = (int)(ms / (60 * 1000));
			ms = ms % (60 * 1000);
			int secs = (int)(ms / 1000);
			ms = ms % 1000;
			return(new TimeSpan(0, hours, minutes, secs, (int)ms));
		}

		public void Start()
		{
			startTime = Timing.timeGetTime();
		}

		public void Reset()
		{
			msElapsed = 0;
		}

		public TimeSpan Stop()
		{
			msElapsed += GetTimeDelta(startTime, Timing.timeGetTime());
			return(ConvertMsToTimeSpan(msElapsed));
		}
	}

	public class TimeBomb
	{
		private StopWatch Timer = new StopWatch();
		public ulong MaxElapsedMs;

		public TimeBomb(ulong maxElapsedMilliseconds)
		{
			MaxElapsedMs = maxElapsedMilliseconds;
		}

		public void Start()
		{
			Timer.Start();
		}

		public void Stop()
		{
			TimeSpan elapsed = Timer.Stop();
			double elapsedMs = ((elapsed.Minutes * 60.0) + elapsed.Seconds) * 1000 + elapsed.Milliseconds;
			if (elapsedMs > MaxElapsedMs)
			{
				throw new Exception("TimeBomb: elapsed time: " + elapsedMs + " (ms) exceeds max allowed: " + MaxElapsedMs + " (ms)");
			}
		}
	}
}
