

namespace ServerTestFramework.LiveService.GI
{
	/// Context and properties that are exposed for the pong
	/// test title ID.
	public class Pong
	{
		public const uint TitleId = 0xFFFF400A;

		/// Context IDs used for creating contexts
		/// see named enums below for context values.
		public enum Context : uint 
		{
            GameMode        = 0x0000800B,
			GameSize 		= 1,
			GameSpeed 		= 20,
			WinScore		= 30
		}
		public enum GameMode : uint
		{
			SinglePlayer 	= 0,
			MultiPlayer 	= 1
		} 
		public enum GameSize : uint
		{
			Small 			= 0,
			Medium			= 1,
			Large			= 2
		}
		public enum GameSpeed : uint
		{
			Slow 			= 0,
			Fast 			= 1
		}
		public enum WinScore : uint
		{
			Points15		= 0,
			Points21		= 1
		}

		// Property type for use with GI property blobs
		public const uint PropertyWins 		 = GITypes.XONLINE_STAT_LONG | 0x22;
		public const uint PropertyLosses 	 = GITypes.XONLINE_STAT_LONG | 0x33;
		public const uint PropertyPoints 	 = GITypes.XONLINE_STAT_LONG | 0x44;
        public const uint PropertyUnicode    = GITypes.XONLINE_STAT_LPCWSTR | 0x5D;
        public const uint PropertyUnicode100 = GITypes.XONLINE_STAT_LPCWSTR | 0x3;
        public const uint PropertyUnicode126 = GITypes.XONLINE_STAT_LPCWSTR | 0x4;
        public const uint PropertyUnicode22  = GITypes.XONLINE_STAT_LPCWSTR | 0x5;
	}
}

