//The core RandomEx + some live-specific functions.

using ServerTestFramework.LiveService.FakeSG;

namespace ServerTestFramework.Utilities
{
	/// <summary>
	/// Summary description for Random.  --(who the heck writes a comment like this?)
	/// </summary>
	unsafe public class RandomEx: ServerTestFramework.Core.Utilities.RandomEx
	{
        public ulong GenerateRandomMachineId(CSGInfo.ClientType clientType)
        {
            return (NextUlong() & (~CSGInfo.ClientInfo.Mask)) | CSGInfo.ClientInfo.ToMachineBase(clientType);
        }
    }
}
