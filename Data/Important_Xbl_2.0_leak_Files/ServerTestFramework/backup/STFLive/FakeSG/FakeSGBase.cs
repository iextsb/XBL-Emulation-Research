using System;
using System.Net;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Text;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections;
using MemoryMappedFile;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.FakeSG
{
    public unsafe class FakeSGBase : InfiniteLifetimeMarshalByRefObject
    {
        ///////////////////////////////////////////////////
        /// <summary>
        /// Version shared by client and service to ensure compatability
        /// IMPORTANT: Increment this when making changes to client / service interaction
        /// </summary>
        /// <returns>FakeSG version number</returns>
        public static int GetCompiledVersion()
        {
            return CurrentVersion;
        }

        // 32=authdata3 changes by kgoodier
        // 33=support for IsXenonTitle and improved ClientVersion by kgoodier
        // 34=change default behavior to return UserNotFound message unless slot is intentionally populated
        // 35=jacobr - support for lossless qval processing
        // 36=jacobr - support for language ID and user flags for PNUser/PNXbox
		// 37=jacobr - support for clearing all xbox state from FakeSG and Presence servers
		// 38=jacobr - disabled exception throwing in service RemoveXbox() for unknown Xbox, fixed LoadSGInfo for client type
		// 39=jacobr - updates to user lookup and stale xbox removal
		// 40=jacobr - made deadxbox explicit, remove user does not auto remove xbox (support for deaduser)
		// 41=jacobr - qval update, increased length of queueing to support burst scenarios
		// 42=jacobr - messaging qval bug fix, more test support for csgclinotifyupdate
		// 43=jacobr - added support for user assigned _ipaI, _ipportI and _liNonce
        // 44=paully - senduserstate bug fix
        // 45=paully - SG Authentication uses ClientType
        // 46=mifish - Switched InstallService from ServerTestFramework.dll to STFCore.dll & STFLive.dll
        // 47=a-mabrow - Added new default privileges for new users.
        // 48=paully - LoadSlot now adds Major/Minor/Build/QFE versions to SGInfo
        // 49=paully - ClientVersion is the combination of Major/Minor/Build/QFE versions
        // 50=johnmcp - Add XblCore.dll to install
        // 50=shailesh - Converted hashtable to list/array so that multiuser on same xbox goes in to the correct place. 
		//				No version change since there is no signature change, and to maintain compat with other branches.
        // 52=johnmcp - Add new SGInfo protocol and flowtoken support to FakeSG, skipped 51 because it was used for a short
        //              time during shailesh's last change.
        //Updating the interval to mili second to mimic prod behavior, and adding error handling for some cases where it was killing fakesgsvc.
        // 54=lukel - Add support for per-user privileges that are present in AuthDataV4.
        protected const int CurrentVersion = 54;  

        ///////////////////////////////////////////////////
        /// <summary>
        /// Get the current FakeSG Service or Client object
        /// </summary>
        /// <returns>Instance of FakeSG Service or Client</returns>
        public static FakeSGBase GetSingleton()
        {
            return Singleton;
        }
        protected static FakeSGBase Singleton = null;

        ///////////////////////////////////////////////////
        /// <summary>
        /// SPI Auth Data
        ///	Uses Memory Mapped file to allow direct maniplation of slots
        /// by both Client and Service
        /// Format:  Header then a table of 0xFFFF slot entries for each local IP (interface)
        /// </summary>
        static protected MMF mmf = new MMF();
        protected static byte*		mmfPtr   = null; // Points to shared data (mmf)
        protected static byte*      slotPtrs = null; // Points to Slot tables for each interface
        protected static MmfHeader*	header   = null; // Points to metadata

        protected static readonly int tableSize = 65536 * sizeof( CSGInfo );

        [StructLayout(LayoutKind.Sequential)]
            public struct MmfHeader
        {
            public int Version;
            public int Interfaces;
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Sets up Shared Memory Mapped File
        /// </summary>
        protected void SetUpMMF( int interfaces )
        {
            uint size = (uint) (sizeof( MmfHeader ) + ( interfaces * tableSize ));
            mmf.Create( size );
			
            mmfPtr = mmf.GetData();

            slotPtrs = mmfPtr + sizeof(MmfHeader);
			
            header = (MmfHeader*) mmfPtr;
            header->Interfaces = interfaces; 
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Gets version in user when MMF was created
        /// </summary>
        /// <returns>Version number in MMF header</returns>
        protected int GetMMFVersion()
        {
            return header->Version;
        }

        public void Shutdown()
        {
            mmfPtr = null;
            slotPtrs = null;
            header = null;

            mmf.Close();
        }
    }
}
