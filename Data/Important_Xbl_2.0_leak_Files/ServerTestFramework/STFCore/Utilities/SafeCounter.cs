using System;
using System.Threading;

namespace ServerTestFramework.Utilities
{
	//
	// This object wraps a counter in interlocked operations
	// this object can be passed by reference to multiple threads
	// to keep a safe master counter.
	//
	public class SafeCounter
	{
		private int _Value;

		public int Value {
			get {
				return _Value;
			}
			set 
			{
				Interlocked.Exchange(ref _Value, value);
			}
		}

		public SafeCounter()
		{
			_Value = 0;
		}

		public SafeCounter(int value)
		{
			_Value = value;
		}

		public int Increment()
		{
			return Interlocked.Increment(ref _Value);
		}

		public int Decrement()
		{
			return Interlocked.Decrement(ref _Value);
		}
	}
}
