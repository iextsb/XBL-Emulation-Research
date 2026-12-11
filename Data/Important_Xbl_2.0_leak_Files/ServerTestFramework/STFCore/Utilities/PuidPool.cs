using System;

namespace ServerTestFramework.Utilities
{
	/// <summary>
	/// A static accessor class for the service defined pre-allocated puid pools.
	/// </summary>
	public class PuidPool
	{
		/// <summary>
		/// Define your own puid pool enum here if you want to allocate a specific
		/// type of puid.
		/// </summary>
		public enum Type
		{ 
			Public, // calculated automatically
			Comps,
			TotalPools
		};

		static private ulong	[]puidPoolOffsets = new ulong[(int)Type.TotalPools];
		static private ulong	[]puidPoolLengths = new ulong[(int)Type.TotalPools]; 
		static private uint		[]puidPoolAllocPnts = new uint[(int)Type.TotalPools];
		static private bool		initialized = false;


		public static ulong NextPuid(Type type)
		{
			ulong puid = 0;

			lock(puidPoolOffsets)
			{
				if(!initialized)
				{
					//
					// Add your privately allcoated PUID pool here.
					//
					puidPoolOffsets[(int)Type.Comps] = 0x0009FFFFFFFFFC00;
					puidPoolLengths[(int)Type.Comps] = 1023;
				
					//
					// Public puid allocations start here
					puidPoolOffsets[(int)Type.Public] = 0x9500000000000;

					// Find highest number we can generate for regular puid 
					// randomizing
					puidPoolLengths[0] = 0xffffffffffffffff - puidPoolOffsets[0];

					for(int i = 1; i < (int)Type.TotalPools; ++i)
					{
						if(puidPoolOffsets[i] - puidPoolOffsets[0] < puidPoolLengths[0])
							puidPoolLengths[0] = puidPoolOffsets[i] - puidPoolOffsets[0];

						puidPoolAllocPnts[i] = 0;
					}

					initialized = true;
				}

				// 
				// Provide the next puid available in the pool and cycle back to beginning
				// when we run out
				puid = puidPoolOffsets[(int)type] + puidPoolAllocPnts[(int)type]++;
				if(puidPoolAllocPnts[(int)type] >= puidPoolLengths[(int)type]) 
					puidPoolAllocPnts[(int)type] = 0;

			}
			return puid;
		}
	}
}
