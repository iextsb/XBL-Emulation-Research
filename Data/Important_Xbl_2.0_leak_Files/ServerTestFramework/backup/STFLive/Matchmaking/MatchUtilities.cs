using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Data;
using System.Data.SqlClient;
using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.FakeSG;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Matchmaking
{
	/// <summary>
	/// Summary description for XRLxnaddr.
	/// </summary>
	public class XRLxnaddr : WireData, IDeepCloneable
	{
		[XRLPayloadFld(ArraySize=4)]
		public byte[]	ina;			// IP address(zero is not static/dhcp)
		[XRLPayloadFld(ArraySize=4)]
		public byte[]	inaOnline;		// online IP address (zero if not online)
		public ushort	wPortOnline;	// online port
		[XRLPayloadFld(ArraySize=6)]
		public byte[]	abEnet;			// ethernet mac address
		[XRLPayloadFld(ArraySize=20)]
		public byte[]	abOnline;		// online identification

		public override void WriteStream(BinaryWriter binaryWriter)
		{
			binaryWriter.Write(ina);
			binaryWriter.Write(inaOnline);
			binaryWriter.Write(wPortOnline);
			binaryWriter.Write(abEnet);
			binaryWriter.Write(abOnline);
		}

        public object DeepClone()
		{
			// Start with a shallow clone to avoid WireData::.ctor
			XRLxnaddr clone = (XRLxnaddr)this.MemberwiseClone();
			// All arrays of value types, built-in shallow clone is fine
			clone.ina = (byte[])this.ina.Clone();
			clone.inaOnline = (byte[])this.inaOnline.Clone();
			clone.abEnet = (byte[])this.abEnet.Clone();
			clone.abOnline = (byte[])this.abOnline.Clone();
			return(clone);
		}

		public bool compare(XRLxnaddr hostAddr)
		{
			for(int i = 0; i < this.abEnet.Length; i++)
				if(this.abEnet[i] != hostAddr.abEnet[i])
					return false;
			for(int i = 0; i < this.abOnline.Length; i++)
				if(this.abOnline[i] != hostAddr.abOnline[i])
					return false;
			for(int i = 0; i < this.ina.Length; i++)
				if(this.ina[i] != hostAddr.ina[i])
					return false;
			for(int i = 0; i < this.inaOnline.Length; i++)
				if(this.inaOnline[i] != hostAddr.inaOnline[i])
					return false;
			return true;
		}
	}

	public class SGADDR : WireData
	{
        [XRLPayloadFld(ArraySize = 4)]
        public byte[] inaSg;			// IP address of the SG for the client
        public uint dwSpiSg;		// Pseudo-random id assigned by SG
        public ulong qwXboxID;		// unique id of client machine account
        [XRLPayloadFld(ArraySize = 4)]
        public byte[] abReserved;		// Reserved (must be zero)
		
		public SGADDR()
		{
            Initialize(CSGInfo.ClientType.Xenon);
		}

        public SGADDR(CSGInfo.ClientType clientType)
        {
            Initialize(clientType);
        }

        private void Initialize(CSGInfo.ClientType clientType)
        {
            inaSg = new byte[4] { 1, 2, 3, 4 };
            dwSpiSg = (uint)MatchUtil.RandomGen.Next();
            qwXboxID = MatchUtil.RandomGen.GenerateRandomMachineId(clientType);
            abReserved = new byte[4] { 0, 0, 0, 0 };
        }

        public SGADDR(byte[] sgByteArray)
        {
            inaSg = new byte[4];
            Array.Copy(sgByteArray, inaSg, 4);

            byte[] temp = new byte[4];
            Array.Copy(sgByteArray, 4, temp, 0, 4);
            dwSpiSg = MatchUtil.ByteArrayToUInt(temp);

            temp = new byte[8];
            Array.Copy(sgByteArray, 8, temp, 0, 8);
            qwXboxID = MatchUtil.ByteArrayToULong(temp);

            abReserved = new byte[4];
            Array.Copy(sgByteArray, 16, abReserved, 0, 4);
        }

        // need to be careful about the byte order
		// little endian on the wire and locally:
		// on the wire: 01020304 will be interpreted as 0x04030201 locally
		public byte[] toByteArray()
		{
			byte [] sgByteArray = new byte[Constants.SIZESGADDR];
			Array.Copy(inaSg,sgByteArray,inaSg.Length);
			uint	temp1 = dwSpiSg; ulong temp2 = qwXboxID;
			for(int i = 0; i < 4; i++)
			{
				sgByteArray[i+inaSg.Length] = (byte)(temp1 & 255);
				temp1 >>=8;
			}
			for(int i = 0; i < 8; i++)
			{
				sgByteArray[i+4+inaSg.Length] = (byte)(temp2 & 255);
				temp2 >>=8;
			}
			// the rest are all 0s by default
			return sgByteArray;
		}

        public void CopyTo(byte[] dest)
        {
            toByteArray().CopyTo(dest, 0);
        }
	}

	public class	Constants
	{
		// convert byte[8] to long; integer is little endian on the wire:
		// 01020304 on the wire is actually interpreted as int=0x04030201 internally
		// little endian locally
		public static long sessionIDConvert(byte[] sessID)
		{
			long	lSessID = 0;
			for(int i = 7; i >=0; i--)
			{
				lSessID <<=8;
				lSessID += sessID[i];
			}
			return lSessID;
		}

        public static byte[] sessionIDConvert(long lSessID)
        {
            byte[] sessID = new byte[8];
            for (int i = 0; i < 8; i++)
            {
                sessID[i] = (byte)(lSessID & 0xFF);
                lSessID >>= 8;
            }
            return sessID;
        }

		// Xenon: this change is to make xmatchtest works in any enviroment (for example, xblob)
		/// <summary>
		/// return the number of database that a particular title resides
		/// </summary>
		/// <param name="titleID"></param>
		/// <returns></returns>
		public static uint getNumDBForTitle(uint titleID)
		{
			// convert titleID to int
			uint		numDB = 1;
			int			title = (int)titleID;
			string		dbList = "";
            Npdb        npdb = new Npdb();
			bool		found = false;
			//establish a connection to npdb and query t_match_titles table
            npdb.ConnectToServer();

			string			myQuery = @"SELECT vc_db_list
										FROM t_match_titles t
										WHERE t.i_title_id=" + title;
            try
            {
                SqlDataReader myReader;
                npdb.ReadData(myQuery, out myReader);

                using (myReader)
                {
                    while (myReader.Read())
                    {
                        found = true;
                        dbList = myReader.GetString(0);
                    }
                }
            }
            finally
            {
                npdb.Close();
            }

			if(found)
			{
				for(int i = 0; i < dbList.Length; i++)
				{
					if(dbList[i]==';')
						numDB++;
				}
				return numDB;
			}
			else
			{
				Global.RO.Warn("No title was found in t_match_titles in npdb!");
				return 0;
			}
		}

            //This is deprecated, and replaced by FindServersForSession in the future.
		public static string [] getDBListForTitle(uint titleID)
		{
			// convert titleID to int
			int			title = (int)titleID;
			string	[]	dbList;
			string		dbStr="";
            Npdb        npdb = new Npdb();
            bool        found = false;
			//establish a connection to npdb and query t_match_titles table

			string      myQuery = @"SELECT vc_db_list
										FROM t_match_titles t
										WHERE t.i_title_id=" + title;

            npdb.ConnectToServer();
            try
            {
                
                SqlDataReader myReader;
                npdb.ReadData(myQuery, out myReader);

                using (myReader)
                {
                    while (myReader.Read())
                    {
                        found = true;
                        dbStr = myReader.GetString(0);
                    }
                }
            }
            finally
            {
                npdb.Close();
            }

			if(found)
			{
				char [] separator=new char[1]{';'};
				dbList = dbStr.Split(separator);
				return dbList;
			}
			else
			{
				Global.RO.Warn("No title was found in t_match_titles in npdb!");
				return null;
			}
		}

		// test specific constants
		public const uint	UNKNOWN_TITLE = 0xaaaaaaaa;
		public const uint	TITLE_ID = 0xffed0001;
		public const uint	SAMPLE_INT_ATTRIB = 0x1;	// TITLE_ID has it
		public const uint	SAMPLE_STRING_ATTRIB = 0x100001;	//1048577 decimal
		public const uint	SAMPLE_BLOB_ATTRIB = 0x200002;	//2097154
		public const uint	SAMPLE_STRING_ATTRIB2 = 0x10AAAB;// max length in xms is 20
		public const uint	SAMPLE_BLOB_ATTRIB2 = 0x20AAAC;// max length in xms is 40

		public const uint	SIZESGADDR = 20;
		public const uint	SIZEXNADDR = 36;
		// the size of XMATCH_SESSION_DELETE
		public const uint	SIZEDELETESESSION = 16;
		// the size of XMATCH_SEARCHRESULT_HEADER
		public const uint	SIZESEARCHHEADER = 12;
		// the size of XMATCH_SEARCHRESULT
		public const uint	SIZEBASESEARCHRESULT = 84;
		// the size of XMATCH_SEARCH (including dwNumParameters)
		public const uint	SIZEBASESEARCH = 56;
		// the size of XMATCH_SESSION (including dwNumAttributes)
		public const uint	SIZEBASESESSION = 4*7 + 8 + Constants.SIZEXNADDR;
		// the size of XMATCH_DEAD_XBOX
		public const uint	SIZEDEADXBOX = 8 + Constants.SIZESGADDR;
		// the size of XMATCH_DEADSG
		public const uint	SIZEDEADSG = 8 + Constants.SIZESGADDR;
		// the size of XMATCH_TITLECHANGE
		public const uint	SIZETITLECHANGE = 12 + Constants.SIZESGADDR;
        // the size of XMATCH_SPLIT
        public const uint   SIZESPLIT = 64;

		// got from matchprot.cs
		public const int	XONLINE_MAX_LOGON_USERS = 4;
		public const uint	X_ATTRIBUTE_DATATYPE_MASK = 0x00F00000;
		public const uint	X_ATTRIBUTE_ID_MASK = 0x0000FFFF;

		public const uint	X_MAX_STRING_ATTRIBUTE_LEN = 400;
		public const uint	X_MAX_BLOB_ATTRIBUTE_LEN = 800;
		public const uint	X_ATTRIBUTE_SCOPE_TITLE_SPECIFIC = 0x00000000;
		public const uint	X_ATTRIBUTE_DATATYPE_INTEGER = 0x00000000;
		public const uint	X_ATTRIBUTE_DATATYPE_STRING = 0x00100000;
		public const uint	X_ATTRIBUTE_DATATYPE_BLOB = 0x00200000;
		public const uint	X_ATTRIBUTE_DATATYPE_NULL = 0x00F00000;
		public const uint	X_SSINDEX_GET_SESSION = 0xFFFFFFFF;
                public const uint       X_SSINDEX_GET_SESSION_LIST = 0xFFFFFFFD; // special sproc to retrieve a list of sessions by id
                public const uint       X_MATCH_MAX_QUERY_RESULTS = 50;

		// XNKID definitions
		public const byte XNET_XNKID_MASK                             = 0xF0;    // Mask of flag bits in first byte of XNKID
		public const byte XNET_XNKID_NAT_MASK                         = 0x30;    // Mask of NAT bits for Match create in first byte of XNKID
		public const byte XNET_XNKID_DBINDEX_MASK                     = 0x0F;    // Mask of DB index the session is on for Match-created XNKIDs
		public const byte XNET_XNKID_SYSTEM_LINK                      = 0x00;    // Peer to peer system link session
		public const byte XNET_XNKID_ONLINE_PEER                      = 0x80;    // Peer to peer online session
		public const byte XNET_XNKID_ONLINE_SERVER                    = 0xC0;    // Client to server online session
		public const byte XNET_XNKID_ONLINE_TITLESERVER               = 0xE0;    // Client to title server online session

		// Values for MatchSearch.wFlags
		public const ushort XONLINE_MATCH_SEARCH_FLAG_NAT_TYPE_MASK   = 0x0003; // Contains the NAT type of the calling client, one of XONLINE_NAT_xxx
		public const ushort XONLINE_MATCH_SEARCH_FLAG_NO_CACHE        = 0x8000; // Don't use the session cache for this search
                public const ushort XONLINE_MATCH_SEARCH_WEIGHTED             = 0x4000; // if on, search uses weights provided in the array.
		public const ushort XONLINE_MATCH_SEARCH_FLAGS_RESERVED       = 0x3FFC;
		public enum	XONLINE_NAT_TYPE :ushort {XONLINE_NAT_OPEN=1,XONLINE_NAT_MODERATE,XONLINE_NAT_STRICT}

        // Values for DeadXbox/DeadSg messages
		public const ushort SGMSG_TYPE_NOTIFY_CLI_DEL                 = 0x4712;  // CSgMsgNotifyCliDelete
		public const ushort SGMSG_TYPE_NOTIFY_CLI_TCHG				  = 0x4714;  // CSgMsgNotifyCliTitleChange

		/**************************************************************************************
		 * The followings are used by all Xenon tests
		 *************************************************************************************/
		//Xenon M3 changes: copy/paste from Matchprot.cs
		// Xenon supports the extended datatypes below. In order to not change the
		// protocol for existing clients, these extended types are all considered
		// to be X_ATTRIBUTE_DATATYPE_INTEGER by this class. The front door 
		// checks these extended bits (which were previously unused) 
		// to interpret each of the 64 bit chunks of type INTEGER correctly.
		public const uint X_ATTRIBUTE_XE_SUBTYPE_MASK                = 0x70000000;
		public const uint X_ATTRIBUTE_XE_SUBTYPE_CONTEXT             = 0x00000000;
		public const uint X_ATTRIBUTE_XE_SUBTYPE_UINT32              = 0x10000000;
		public const uint X_ATTRIBUTE_XE_SUBTYPE_UINT64              = 0x20000000;
		public const uint X_ATTRIBUTE_XE_SUBTYPE_FLOAT32             = 0x50000000;
		public const uint X_ATTRIBUTE_XE_SUBTYPE_FLOAT64             = 0x30000000;
		public const uint X_ATTRIBUTE_XE_SUBTYPE_DATETIME            = 0x70000000;

		public const ushort XONLINE_MATCH_SEARCH_FLAG_USE_PRESENCE_EMU = 0x4000;

		/// <summary>
		/// The following const are system defined context/properties
		/// </summary>		
		
		// the attribute id used by the system FindById stored proc, type is UINT64
		public const uint X_ATTRIBUTE_SESSION_ID                     = 0x20008003;
                // the attribute id used by the system FindByIDs, type is blob.
		public const uint X_ATTRIBUTE_SESSION_ID_LIST                          = 0x60208012;
		public const uint X_ATTRIBUTE_GAMER_ZONE                               = 0x10008101;	// uint32
		public const uint X_ATTRIBUTE_GAMER_COUNTRY                            = 0x10008102;	// uint32
		public const uint X_ATTRIBUTE_GAMER_LANGUAGE                           = 0x10008103;	// uint32
		public const uint X_ATTRIBUTE_GAMER_RATING                             = 0x50008104;	// float32
		public const uint X_ATTRIBUTE_GAMER_MU	                               = 0x30008105;	// float64
		public const uint X_ATTRIBUTE_GAMER_SIGMA                              = 0x30008106;	// float64
		public const uint X_ATTRIBUTE_GAMER_PUID                               = 0x20008107;	// uint64
		public const uint X_ATTRIBUTE_AFFILIATE_VALUE                          = 0x20008108;	// uint64
		public const uint X_ATTRIBUTE_HOST_NAME                                = 0x40108109;	// string
                public const uint X_ATTRIBUTE_SESSION_SCORE                            = 0x5000810A;    // float32
		public const uint X_ATTRIBUTE_GAME_TYPE	                               = 0x0000800A;	// context
		public const uint X_ATTRIBUTE_GAME_MODE	                               = 0x0000800B;	// context
		public const long X_ATTRIBUTE_GAME_TYPE_RANKED	                       = 0;
		public const long X_ATTRIBUTE_GAME_TYPE_STANDARD                       = 1;
		public const uint PROPERTY_GAMERNAME                                   = 0x40100002;
                public const uint X_ATTRIBUTE_PLATFORM_TYPE                            = 0x10008201;
                public const uint X_ATTRIBUTE_PLATFORM_LOCK                            = 0x10008202;


        public static uint[] BaseSessionAttributes = new uint[] {
            X_ATTRIBUTE_GAME_TYPE,
            X_ATTRIBUTE_GAME_MODE,
            X_ATTRIBUTE_GAMER_ZONE,
            X_ATTRIBUTE_GAMER_COUNTRY,
            X_ATTRIBUTE_GAMER_LANGUAGE,
            X_ATTRIBUTE_GAMER_RATING,
            X_ATTRIBUTE_GAMER_MU,
            X_ATTRIBUTE_GAMER_SIGMA,
            X_ATTRIBUTE_GAMER_PUID,
            X_ATTRIBUTE_HOST_NAME,
        };

		public const uint XENON_TEST_DEFAULT_GAMER_ZONE				 = 1;
		public const uint XENON_TEST_DEFAULT_GAMER_COUNTRY			 = 1;
		public const uint XENON_TEST_DEFAULT_GAMER_LANG				 = 8;
		public const float XENON_TEST_DEFAULT_GAMER_RATING			 = 1f;
		public const float XENON_TEST_MAX_GAMER_RATING			     = 100.0f;
		public const double XENON_TEST_DEFAULT_GAMER_MU				 = 1.0;
		public const double XENON_TEST_MAX_GAMER_MU				     = 6.0;
		public const double XENON_TEST_DEFAULT_GAMER_SIGMA			 = 1.0;
		public const double XENON_TEST_MAX_GAMER_SIGMA			     = 1.0;
		public const long  XENON_TEST_DEFAULT_GAMER_PUID			 = 0x12345678;

		public const uint XENON_TITLE								 = 0xffed94b2;
		public const uint XENON_TITLE2								 = 0xffedAAAC;
                public const uint XENON_PARTITIONED_TITLE                                                = 0xffed94b3;
                //this title is both round robined and partitioned
                public const uint XENON_ROUND_ROBINED_TITLE                                                = 0xffed94b4;
		
		/// <summary>
		/// The following const are copied from xenonmatchTest.spa.h file
		/// </summary>
		// Context ids
		public const uint CONTEXT_MYCONTEXT1                         = 0x00000002;
		public const uint CONTEXT_MYCONTEXT2                         = 0x00000003;
		
		// Values for CONTEXT_MYCONTEXT1
		public const long CONTEXT_MYCONTEXT1_TRACKA                  = 0;
		public const long CONTEXT_MYCONTEXT1_TRACKB                  = 1;
		public const long CONTEXT_MYCONTEXT1_TRACKC                  = 2;

		// Values for X_X_ATTRIBUTE_GAME_MODE
		public const long CONTEXT_GAME_MODE_MODEA                    = 0;
		public const long CONTEXT_GAME_MODE_MODEB                    = 1;
		public const long CONTEXT_GAME_MODE_MODEC                    = 2;

		// Values for CONTEXT_MYCONTEXT2
		public const long  CONTEXT_MYCONTEXT2_ROUNDA                 = 0;
		public const long  CONTEXT_MYCONTEXT2_ROUNDB                 = 1;
		public const long  CONTEXT_MYCONTEXT2_ROUNDC                 = 2;

		// Property ids for XENON_TITLE
		public const uint PROPERTY_MYINT32PROP1                      = 0x10000002;
		public const uint PROPERTY_MYINT32PROP2                      = 0x1000000D;
		public const uint PROPERTY_MYINT64PROP1                      = 0x20000003;
		public const uint PROPERTY_MYINT64PROP2                      = 0x20000010;
		public const uint PROPERTY_MYFLOAT64PROP1                    = 0x30000008;
		public const uint PROPERTY_MYFLOAT64PROP2                    = 0x3000000F;
		public const uint PROPERTY_MYFLOAT32PROP1                    = 0x50000007;
		public const uint PROPERTY_MYFLOAT32PROP2                    = 0x5000000E;
		public const uint PROPERTY_MYDATETIMEPROP1                   = 0x70000006;
		public const uint PROPERTY_MYDATETIMEPROP2                   = 0x70000011;
		public const uint PROPERTY_MYINT64PROP3                      = 0x20000012;
		public const uint PROPERTY_MYINT64PROP4                      = 0x20000013;
		public const uint PROPERTY_MYINT64PROP5                      = 0x20000014;
		public const uint PROPERTY_MYINT64PROP6                      = 0x20000015;
		public const uint PROPERTY_MYINT64PROP7                      = 0x20000016;
		public const uint PROPERTY_MYINT64PROP8                      = 0x20000017;
		public const uint PROPERTY_MYINT64PROP9                      = 0x20000018;
		public const uint PROPERTY_MYINT64PROP10                     = 0x20000019;
		public const uint PROPERTY_MYINT64PROP11                     = 0x2000001a;
		public const uint PROPERTY_MYINT64PROP12                     = 0x2000001b;
		public const uint PROPERTY_MYINT64PROP13                     = 0x2000001c;
		public const uint PROPERTY_MYINT64PROP14                     = 0x2000001d;
		public const uint PROPERTY_MYINT64PROP15                     = 0x2000001e;
		public const uint PROPERTY_MYINT64PROP16                     = 0x2000001f;
		public const uint PROPERTY_MYINT64PROP17                     = 0x20000020;
		public const uint PROPERTY_MYINT64PROP18                     = 0x20000021;
		public const uint PROPERTY_MYINT64PROP19                     = 0x20000022;
		public const uint PROPERTY_MYINT64PROP20                     = 0x20000023;
		public const uint PROPERTY_MYINT64PROP21                     = 0x20000024;
		public const uint PROPERTY_MYINT64PROP22                     = 0x20000025;
		public const uint PROPERTY_MYINT64PROP23                     = 0x20000026;
		public const uint PROPERTY_MYINT64PROP24                     = 0x20000027;
		public const uint PROPERTY_MYINT64PROP25                     = 0x20000028;
		public const uint PROPERTY_MYINT64PROP26                     = 0x20000029;
		public const uint PROPERTY_MYINT64PROP27                     = 0x2000002a;
		public const uint PROPERTY_MYINT64PROP28                     = 0x2000002b;
		public const uint PROPERTY_MYINT64PROP29                     = 0x2000002c;
		public const uint PROPERTY_MYINT64PROP30                     = 0x2000002d;
		public const uint PROPERTY_MYINT64PROP31                     = 0x2000002e;
		public const uint PROPERTY_MYINT64PROP32                     = 0x2000002f;
		public const uint PROPERTY_MYINT64PROP33                     = 0x20000030;
		public const uint PROPERTY_MYINT64PROP34                     = 0x20000031;
		public const uint PROPERTY_MYINT64PROP35                     = 0x20000032;
		public const uint PROPERTY_MYINT64PROP36                     = 0x20000033;
		public const uint PROPERTY_MYINT64PROP37                     = 0x20000034;
                public const uint PROPERTY_MYINT64PROP38                     = 0x20000035;
		public const uint PROPERTY_MYINT64PROP39                     = 0x20000036;
		public const uint PROPERTY_MYINT64PROP40                     = 0x20000037;
		public const uint PROPERTY_MYINT64PROP41                     = 0x20000038; //this is the
                                                                                           //last one in xlast

		public const uint PROPERTY_MYINT64PROP42                     = 0x20000039;
		public const uint PROPERTY_MYINT64PROP43                     = 0x2000003a;
		public const uint PROPERTY_MYINT64PROP44                     = 0x2000003b;
		public const uint PROPERTY_MYINT64PROP45                     = 0x2000003c;
		public const uint PROPERTY_MYINT64PROP46                     = 0x2000003d;
		public const uint PROPERTY_MYINT64PROP47                     = 0x2000003e;
		public const uint PROPERTY_MYINT64PROP48                     = 0x2000003f;
		public const uint PROPERTY_MYINT64PROP49                     = 0x20000040;
		public const uint PROPERTY_MYINT64PROP50                     = 0x20000041;
		public const uint PROPERTY_MYINT64PROP51                     = 0x20000042;
		public const uint PROPERTY_MYINT64PROP52                     = 0x20000043;
		public const uint PROPERTY_MYINT64PROP53                     = 0x20000044;
		public const uint PROPERTY_MYINT64PROP54                     = 0x20000045;
		public const uint PROPERTY_MYINT64PROP55                     = 0x20000046;
		public const uint PROPERTY_MYINT64PROP56                     = 0x20000047;
		public const uint PROPERTY_MYINT64PROP57                     = 0x20000048;
		public const uint PROPERTY_MYINT64PROP58                     = 0x20000049;
		public const uint PROPERTY_MYINT64PROP59                     = 0x2000004a;
		public const uint PROPERTY_MYINT64PROP60                     = 0x2000004b;
		public const uint PROPERTY_MYINT64PROP61                     = 0x2000004c;
		public const uint PROPERTY_MYINT64PROP62                     = 0x2000004d;
		public const uint PROPERTY_MYINT64PROP63                     = 0x2000004e;
		public const uint PROPERTY_MYINT64PROP64                     = 0x2000004f;
		public const uint PROPERTY_MYINT64PROP65                     = 0x20000050;
		public const uint PROPERTY_MYINT64PROP66                     = 0x20000051;
		public const uint PROPERTY_MYINT64PROP67                     = 0x20000052;
		public const uint PROPERTY_MYINT64PROP68                     = 0x20000053;
		public const uint PROPERTY_MYINT64PROP69                     = 0x20000054;
		public const uint PROPERTY_MYINT64PROP70                     = 0x20000055;
		public const uint PROPERTY_MYINT64PROP71                     = 0x20000056;
		public const uint PROPERTY_MYINT64PROP72                     = 0x20000057;
		public const uint PROPERTY_MYINT64PROP73                     = 0x20000058;
		public const uint PROPERTY_MYINT64PROP74                     = 0x20000059;

		public const uint XENON_TEST_NONEXIST_ATTRIBID               = 0x100000FF;

		// Property ids for XENON_TITLE2
		// the id is the same as xenon_title1: public const uint PROPERTY_MYINT32PROP1                      = 0x10000002;
		public const uint PROPERTY_MYFLOAT32PROP1_XENON_TITLE2       = 0x50000004;
		public const uint PROPERTY_MYDATETIMEPROP1_XENON_TITLE2      = 0x70000003;

		// Matchmaking queries for xenon title 1
		public const uint SESSION_MATCH_QUERY_QUERY1                    = 0;
		public const uint SESSION_MATCH_QUERY_NOPARAMQUERY              = 1;
		public const uint SESSION_MATCH_QUERY_RETURNSTRINGFIRST         = 2;
		public const uint SESSION_MATCH_QUERY_RETURNSTRINGLAST          = 3;
		public const uint SESSION_MATCH_QUERY_CONTEXTVALUEINFILTER      = 4;
		public const uint SESSION_MATCH_QUERY_FUZZYMATCHSAMETYPE        = 5;
		public const uint SESSION_MATCH_QUERY_NOCUSTRETURN              = 6;
		public const uint SESSION_MATCH_QUERY_STRINGATTRIBQUERY         = 7;
		public const uint SESSION_MATCH_QUERY_FUZZYMATCHCROSSTYPE       = 8;
		public const uint SESSION_MATCH_QUERY_FUZZYMATCHDATETIME        = 9;
		public const uint SESSION_MATCH_QUERY_CROSSTYPEFILTER           = 10;
		public const uint SESSION_MATCH_QUERY_FUZZYMATCHMULTISORT       = 11;
		public const uint SESSION_MATCH_QUERY_SOCIALMATCHQUERY1	        = 12;
		public const uint SESSION_MATCH_QUERY_QUERYSORTNOTINRETURN      = 13;
		public const uint SESSION_MATCH_QUERY_CONSTANTVALUEINFILTER     = 14;
		public const uint SESSION_MATCH_QUERY_MAXPARAMS                 = 15;
                public const uint SESSION_MATCH_QUERY_QUERY1WITHGAMERPUID       = 16;
                public const uint SESSION_MATCH_QUERY_WEIGHTED_3INT64_WEIGHTS   = 17;
                //In this next query,2 weighted int32s, 21 int 64s, and all the allowed system attribs
                public const uint SESSION_MATCH_QUERY_GENERAL_WEIGHTED_QUERY    = 18; 
                public const uint SESSION_MATCH_QUERY_WEIGHTED_FLOATS_INTS      = 19;
                public const uint SESSION_MATCH_QUERY_WEIGHTED_FLOATS_INTS_DOUBLES=20;
                public const uint SESSION_MATCH_QUERY_WEIGHTED_INTS_BINARY      = 21;
                public const uint SESSION_MATCH_QUERY_WEIGHTED_ILLEGAL_DATETIME = 22;
                public const uint SESSION_MATCH_QUERY_WEIGHTED_FILTER_AND_PARAM = 23;
                public const uint SESSION_MATCH_QUERY_WEIGHTED_WITH_NORMAL_SORT = 24;
                public const uint SESSION_MATCH_QUERY_OMAHA_USE_CASE            = 25;
                public const uint SESSION_MATCH_QUERY_DEMO                      = 26;
            


		// for xenon title 2
		public const uint SESSION_MATCH_QUERY_SOCIALMATCHQUERYFORTITLEONSINGLEDB = 1;
		public const uint SESSION_MATCH_QUERY_RANKEDMATCHQUERYFORTITLEONSINGLEDB = 2;
		public const uint SESSION_MATCH_QUERY_RANKEDMATCHWITHTITLEDEFINEDSORT	 = 3;


            
	}

    public class MatchUtil
    {
        public static RandomEx RandomGen = new RandomEx();

        public static string ErrMsgFromXRLPayload(string prepend, XRLPayload xrlPayload)
        {
            return (prepend + " [HTTP Status: " + xrlPayload.xAct.httpStatus +
                             ", XErr: " + Global.XErrToString(xrlPayload.XErr) + "]");
        }

        /// <summary>
        /// SQL statement template for determining if a session exists in a particular table
        /// </summary>
        private const string verifySessionExistsCmd =
            @"SELECT count(*) FROM [XMatch].[dbo].[__TABLE_NAME__] where bi_session_id = 0x__SESSION_ID__";


        //convert type, mode, and RRID to a bucketid.
        public static int ConvertToBucketId(long type, long mode, long RRID) {
            //type is bits 23-16
            type = type & 0xFF;  //take eight bits each
            mode = mode & 0xFF;
            RRID = RRID & 0xFF;
            return (int) ((type << 16) | (mode << 8) | RRID);
        }

        //retrieve a certain number of bits from a long.  bits are measured from least significant
        //to most significant, and start from zero.  i.e. calling with 0,3 would be the equivalent
        //of returning a mask of 0x000...000F.  calling with 3,3 would return the third bit, or a
        //mask of 0xA.  Calling with 0,63 would return the number unchanged.
        public static long GetBits(long number, int start, int end) {
            long ans;
            if (end < start) {
                Global.RO.Warn("GetBits called with end < start!");
                return 0;
            } else {
                ans = number << 63 - end;
                ans = ans >> (63 - end) + start;
            }
            return ans;
        }

        public static uint ByteArrayToUInt(byte[] src)
        {
            uint dest = 0;
            for (int i = 3; i >= 0; i--)
            {
                dest <<= 8;
                dest += src[i];
            }
            return dest;
        }

        public static ulong ByteArrayToULong(byte[] src)
        {
            ulong dest = 0;
            for (int i = 7; i >= 0; i--)
            {
                dest <<= 8;
                dest += src[i];
            }
            return dest;
        }

        public static void SetSGInfo_OLD(XRLPayload payload, CSGInfo.ClientType defaultClientType, 
            uint dwTitleID, XRLxnaddr hostAddr)
        {
            if (!payload.ManualSlotSetup)
            {
                payload.ManualPopulateSlot();
                if (payload.Slot.machinePuid == CSGInfo.DefaultMachineId)
                {
                    payload.Slot.SetClientType(defaultClientType);
                }
                payload.Slot.titleId = dwTitleID;
                payload.Slot.AddService(XOService.Matchmaking);
                if (hostAddr != null)
                {
                    payload.Slot.ipaI = ByteArrayToUInt(hostAddr.inaOnline);
                    SGADDR sgAddr = new SGADDR(hostAddr.abOnline);
                    sgAddr.qwXboxID = payload.Slot.machinePuid;
                    hostAddr.abOnline = sgAddr.toByteArray();
                }
            }
        }

        public static void SetSGInfo(XRLPayload payload, CSGInfo.ClientType defaultClientType,
            uint dwTitleID, XRLxnaddr hostAddr)
        {
            if (!payload.ManualSlotSetup)
            {
                payload.ManualPopulateSlot();
                payload.Slot.titleId = dwTitleID;
                payload.Slot.AddService(XOService.Matchmaking);
                if (hostAddr != null)
                {
                    if (payload.Slot.machinePuid == CSGInfo.DefaultMachineId)
                    {
                        SGADDR sgAddr = new SGADDR(hostAddr.abOnline);
                        payload.Slot.machinePuid = sgAddr.qwXboxID;
                        payload.Slot.SetClientType(defaultClientType);
                    }
                    payload.Slot.ipaI = ByteArrayToUInt(hostAddr.inaOnline);
                }
                else if (payload.Slot.machinePuid == CSGInfo.DefaultMachineId)
                {
                    payload.Slot.SetClientType(defaultClientType);
                }
            }
        }

        public static WireData GetAttributeById(WireData []attrs, uint attributeId)
        {
            WireData attr = null;

            for(int i = 0; null == attr && i < attrs.Length; i++)
            {
                WireData wd = attrs[i];
                if(typeof(XRLIntAttribute) == wd.GetType())
                {
                    if(attributeId == ((XRLIntAttribute)wd).AttributeID)
                    {
                        attr = wd;
                    }
                }
                else if(typeof(XRLStringAttribute) == wd.GetType())
                {
                    if(attributeId == ((XRLStringAttribute)wd).AttributeID)
                    {
                        attr = wd;
                    }
                }
                else if(typeof(XRLBlobAttribute) == wd.GetType())
                {
                    if(attributeId == ((XRLBlobAttribute)wd).AttributeID)
                    {
                        attr = wd;
                    }
                }
            }

            return attr;
        }

        public static bool IsRankedGameType(WireData[] attrs)
        {
            bool ranked = false;
            WireData gameTypeAttr = MatchUtil.GetAttributeById(attrs, Constants.X_ATTRIBUTE_GAME_TYPE);

            if(null != gameTypeAttr)
            {
                ranked = (gameTypeAttr as XRLXeIntValue).intValue == Constants.X_ATTRIBUTE_GAME_TYPE_RANKED;
            }

            return ranked;
        }

        /// <summary>
        /// Calculate a set of offsets given a base message size and collection of attributes.
        /// The total message size is and offset collection are returned as out parameters.
        /// </summary>
        public static void CalculateOffsets(uint baseSize, XrlAttributeBase[] attrs, out uint[] offsets, out uint messageLength)
        {
            if (attrs == null) {
                offsets = null;
                messageLength = baseSize;
                return;
            }
            offsets = new uint[attrs.Length];
            messageLength = (uint)(baseSize + (attrs.Length * 4));

            uint offsetIndex = 0;

            foreach (XrlAttributeBase attr in attrs)
            {
                offsets[offsetIndex++] = messageLength;
                messageLength += attr.CalculateSize();
            }
        }

        //This should end up being called if schema version is > 5.3.
        public static void CalculateSearchOffsets(uint baseSize, XrlAttributeBase[] attrs, XrlAttributeBase [] weightedAttrs,
                                                  out uint[] offsets, out uint[] weightedOffsets, out uint messageLength)
        {
            CalculateOffsets(baseSize, attrs, out offsets, out messageLength);
            if (weightedAttrs == null) {
                weightedOffsets = null;
                messageLength += 4; // add 4 for the offsets length.
                return;
            }


            weightedOffsets = new uint[weightedAttrs.Length];
            if (weightedOffsets.Length > 0) {
                weightedOffsets[0] = 0;  //the first offset is always 0.
            }
            //messageLength is now the message prior to any of the weighted offset data.  Now add
            //those on.
            messageLength += (uint)(4 + (4 * weightedAttrs.Length)); //add 4 bytes for the offsets length, plus 4 for each weighted search offset.
            uint offsetIndex = 0;
            foreach (XrlAttributeBase attr in weightedAttrs)
            {
                weightedOffsets[offsetIndex++] = messageLength; //offset 0 is always 0, offset 1 is
                messageLength += attr.CalculateSize();          //where attr 0 has ended.
            }
        }
/*
        public static SGADDR CreateRandomSGADDR()
        {
            SGADDR sgAddr = new SGADDR();
            RandomGen.NextBytes(sgAddr.inaSg);
            sgAddr.dwSpiSg = (uint)RandomGen.Next();
            sgAddr.qwXboxID = RandomGen.NextUlong();
            //sgAddr.abReserved;  // Reserved (must be zero)
            return sgAddr;
        }
*/      

        //Creates a Xenon XNADDR.
        public static XRLxnaddr CreateRandomXNADDR()
        {
            XRLxnaddr xnaddr = new XRLxnaddr();
            xnaddr.ina = new byte[4];
            xnaddr.inaOnline = new byte[4];
            xnaddr.abEnet = new byte[6];
            xnaddr.abOnline = new byte[20];

            RandomGen.NextBytes(xnaddr.ina);
            RandomGen.NextBytes(xnaddr.inaOnline);
            xnaddr.wPortOnline = (ushort)RandomGen.Next(Int32.MinValue, Int32.MaxValue);
            RandomGen.NextBytes(xnaddr.abEnet);
            xnaddr.abOnline = new SGADDR(CSGInfo.ClientType.Xenon).toByteArray();  //create all
                                                                                   //xenon at the moment. 
            return (xnaddr);
        }

        //Creates a new set of attributes with any of the given type filtered out.
        public static XRLXeAttribParam[] FilterOutAttribs(XRLXeAttribParam [] attribs, uint type) {
            ArrayList ans = new ArrayList();
            foreach (XRLXeAttribParam attrib in attribs) {
                if (attrib.attribParamID != type) {
                    ans.Add(attrib);
                }
            }
            return (XRLXeAttribParam []) (ans.ToArray(typeof(XRLXeAttribParam)));
        }

        //This method allows us to override DefaultConfig with Xblob, if we need to.  This is a
        //super-nasty hack, but it's required until we add Xblob as a webstore config.
        public static string GetNpdbEnvironment() {
            if ((Global.CurrentEnvironment.Environment).Equals("DefaultConfig")) {
                return "Xblob";
            }
            return Global.CurrentEnvironment.Environment;
        }


        //Verify this session exists via a direct SQL query.  Use t_match_titles to grab the
        //server(s) the session can exist on.  This will *not* work with partitioning
        static public bool VerifySessionExists(uint titleId, long sessionId)
        {
            MatchTitle matchTitle = MatchTitleMgr.GetMatchTitle(titleId);
            return VerifySessionExists(matchTitle.DbList.Split(';'), titleId, sessionId);
        }

        //Verify this session exists via a direct SQL query.  Use t_match_titles to grab the
        //server(s) the session can exist on.  This will *not* work with partitioning.
        static public bool VerifySessionExists(string[] dbList, uint titleId, long sessionId)
        {
            bool exists = false;
            foreach (string serverName in dbList)
            {
                XMatch xmatch = new XMatch();
                xmatch.ConnectToServer(serverName);
                string tables = xmatch.GetMatchTables((uint)titleId);
                foreach (string table in tables.Split(','))
                {
                    string sql = verifySessionExistsCmd.Trim();
                    sql = sql.Replace("__TABLE_NAME__", table);
                    sql = sql.Replace("__SESSION_ID__", sessionId.ToString("X"));
                    int count = (int)xmatch.ExecuteScalar(sql);
                    if (count != 0)
                    {
                        exists = true;
                    }
                }
                xmatch.Close();
            }
            return exists;
        }

        //Create a MatchQuery or MatchVerify object to put these in?
        //search by direct ID
        public static void FindExistingSessionByID(MatchSession session, out XRL2SearchResults searchResults) {
            XRL2SearchSession searchReq = new XRL2SearchSession(false, Constants.X_SSINDEX_GET_SESSION);
            XRLXeAttribParam[] Params = new XRLXeAttribParam[1] {
                new XRLXeAttribParam(Constants.X_ATTRIBUTE_SESSION_ID,
                                     new XRLXeIntValue(session.GetSessionID())) };
            searchReq.AddParams(Params);
            searchReq.baseSearchSession.dwTitleID = session.TitleID;
            if (!searchReq.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xmatchfd), out searchResults))
            {
                throw new Exception("search for the newly created session failed:" + Global.XErrToString(searchReq.XErr));
            }
        }

        //search by query.  The goal of this is to use all the attributes in the session in an
        //attempt to find just that one.  For it to work, we should leave a unique attribute in the session.
        public static void FindExistingSessionByAllAttribs(MatchSession testSession,
                                                         out XRL2SearchResults searchResults) {
            //create a search designed to find our session.
            XRL2SearchSession searchReq = testSession.CreateSearchSession(Constants.SESSION_MATCH_QUERY_QUERY1);
            if (!searchReq.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xmatchfd), out searchResults))
            {
                throw new Exception("Find by query failed with error:" + Global.XErrToString(searchReq.XErr));
            }
        }


        //this is for use for breadcrumbStates.
        public enum RowState {
            ORIGINAL_ROW = 1,     //this means this is the master row.  The lock is stored
            //here.  This is a "same bucket, same server" and "different
            //bucket, different server" situation.

            SANDWICH_ROW = 2,     //This means this is a session that has moved buckets and is on
            //a different server.  It is pointed to by its master row.

            DIFF_BUCKET_SAME_SERVER_ROW = 3   //This means this is a session where the sandwich would exist,
            //but it happens to be on the same server as the original
            //row.  i.e. "different bucket, same server".  
        }

        public class SessionDBData {
            public SessionID sessID;
            public int sw_bucket;
            public int breadcrumbState;
            public bool isDeleted;



            public override string ToString() {
                string ans = "DBData--sessID:" + sessID.ToString();
                ans += "   sw_bucket:" + sw_bucket;
                ans += "   breadcrumbState:" + breadcrumbState;
                ans += "   isDeleted:" + isDeleted;
                return ans;
            }
        }
        
        //return a unique set of the servers this title relies on.
        public static ArrayList GetAllSqlServersForThisTitle(uint titleID) {
            InterfaceBucketCollection buckets = GetAllMatchBucketsForThisTitle(titleID);
            Hashtable servernames = new Hashtable();
            //put all the servers involved into a hashtable.
            foreach (InterfaceBucket bucket in buckets) {
                servernames[bucket.Server] = 1;
                servernames[bucket.NextServer] = 1;
            }

            ArrayList ans = new ArrayList();
            foreach (string server in servernames.Keys) {
                ans.Add(server);
            }
            return ans;
        }

        //return all the match buckets for this title.
        public static InterfaceBucketCollection GetAllMatchBucketsForThisTitle(uint titleID) {
            Npdb npdbHandle = new Npdb();
            npdbHandle.ConnectToServer();
            InterfaceBucketCollection allBuckets = npdbHandle.GetInterfaceBuckets(titleID, GetNpdbEnvironment());
            npdbHandle.Close();

            if (allBuckets.Count == 0) {
                Global.RO.Warn("Warning!  No buckets found for " + titleID.ToString("X") + " in " + GetNpdbEnvironment() + 
                               ".  Check title and ensure environment name matches the environment in t_interface_buckets!");
            }

            InterfaceBucketCollection matchBuckets = new InterfaceBucketCollection();
            foreach(InterfaceBucket bucket in allBuckets) {
                if (bucket.Interface.Equals("xmatch")) {
                    matchBuckets.Add(bucket);
                }
            }
            return matchBuckets;
        }

        //Return all the buckets for a specific mode and type for the title.
        public static InterfaceBucketCollection GetMatchBucketsForModeAndType(uint titleID, uint type, uint mode) {
            InterfaceBucketCollection buckets = GetAllMatchBucketsForThisTitle(titleID);
            int baseBucketID = ConvertToBucketId(type, mode, 0);  //all target buckets should match
                                                                  //this, minus the RRID.
            InterfaceBucketCollection answer = new InterfaceBucketCollection();
            foreach (InterfaceBucket bucket in buckets) {
                if ((bucket.Bucket & 0xFFFF00) == baseBucketID) { //compare non RRID parts.
                    answer.Add(bucket);
                }
            }
            return answer;
        }

        //Get a bucket, given its ID and title.  Not the most efficient, but gets the job done.
        public static InterfaceBucket GetInterfaceBucketFromId(uint titleID, int bucketIDToFind) {
            InterfaceBucketCollection buckets = GetAllMatchBucketsForThisTitle(titleID);
            foreach (InterfaceBucket bucket in buckets) {
                if (bucket.Bucket == bucketIDToFind) return bucket;
            }
            return null;
        }


        //given a session and a collection of possible buckets, see if the session is on any of
        //these servers.  Returns null if it's on none of them.  The purpose of this method is for
        //round-robined servers, to see where the server actually is, and should only be used for
        //looking by query.  For migrating round-robined servers, we need to poke both the server
        //and the next server.
        //
        //We'll need to look for two items.  First priority is a breadcrumbstate != 1--a
        //sandwich.  If that's present, we know that's the right one and we return it.  If not, then
        //a breadcrumbState 1 among these servers--that means it's an un-breadcrumbed session.  If
        //neither of those are present, fail and return null.
        //
        //TODO:if by some terrible misfortune, we're trying to find-by-query and the two buckets are on
        //the same server, we have no way to determinte what bucket it's on.  in that case we have
        //no choice but to trust i_sw_bucket in the breadcrumb row.
        private static InterfaceBucket FindActualServerByDBPoking(MatchSession session, InterfaceBucketCollection matches) {
//            InterfaceBucket nonOriginalRowBucket = null; //we'll take the non-original-row bucket if
                                                         //we find it--this guarantees it's the one
                                                         //we findByQuery.

            InterfaceBucket originalRowBucket = null;    //if there aren't any others, return this one.
                                                         //This means the findByQuery may point to the
                                                         //original row after all.            
            
            foreach (InterfaceBucket bucket in matches) {
                SessionDBData data = QueryDBForSessionData(bucket.Server, session);
                if ((data != null) && (!data.isDeleted)) {
                    if (data.breadcrumbState != (int) RowState.ORIGINAL_ROW) {
                        return bucket;
                    } else {
                        originalRowBucket = bucket;
                    }
                }

                //skip out if we're not migrating
                if ((bucket.Server == bucket.NextServer) || (bucket.MigrationStart.CompareTo(DateTime.Now) > 0)) continue;

                //otherwise check the migrating-to server too
                data = QueryDBForSessionData(bucket.NextServer, session);
                if ((data != null) && (!data.isDeleted)) {
                    if (data.breadcrumbState != (int) RowState.ORIGINAL_ROW) {
                        return bucket;
                    } else {
                        originalRowBucket = bucket;                        
                    }
                }
            }

            if (originalRowBucket != null) {
                return originalRowBucket;
            } else {
                Global.RO.Error("FindActualServerByDBPoking:Could not find session " + session.GetSessionID() + 
                                " on any of the buckets for its type/mode!  If during findbyquery, session not findable!");
                return null;
            }
        }

        //Return the interface bucket for this session.  For useSessionID is false, there is a case
        //of round-robining where more than one bucket may apply.  There is no way to find the
        //server without 1)relying on the breadcrumb, or 2)poking the database.
        //In the case of multiple matches, this method will poke each of the buckets to see if the
        //session is there, and will then return the matching bucket.  The performance loss is okay,
        //given that this is a special case scenario.  In addition, returning multiple buckets would
        //not suffice, because we need to know the exact server--it could be breadcrumbed or not
        //depending on this information.
        //
        //This does create an element of circularity when verifying partition info, but it can't be
        //helped for the specific case of round-robined sessions.
        public static InterfaceBucket FindInterfaceBucketForSession(MatchSession session, bool useSessionID) {
            Npdb npdbHandle = new Npdb();
            npdbHandle.ConnectToServer();
            InterfaceBucketCollection buckets = npdbHandle.GetInterfaceBuckets(session.TitleID, GetNpdbEnvironment());
            npdbHandle.Close();

            long sessionType = (long) GetBits(session.GetSessionID(), 8,9);
            long sessionMode;
            long sessionRRID;
            if (useSessionID) {
                sessionMode = (long) GetBits(session.GetSessionID(), 10,15);
                sessionRRID = (long) GetBits(session.GetSessionID(), 0,3);
            } else {
                sessionMode = session.GetSessionMode();
                sessionRRID = -1;  //we cannot tell, for a session, which round-robined server it
                                   //will be on
            }
            
            InterfaceBucketCollection matches = new InterfaceBucketCollection();

            //in one case, we just cycle through the buckets looking for a match.
            if (useSessionID) {
                foreach (InterfaceBucket bucket in buckets) {
                    if (bucket.Interface != "xmatch") continue;
/*                Global.RO.Info("Searching bucket:" + (long) GetBits(bucket.Bucket, 16, 23) + 
                  "  mode:" + (long) GetBits(bucket.Bucket, 8, 15) + 
                  "  RRID:" + (long) GetBits(bucket.Bucket, 0, 7)); */
                    if ( (sessionType == (long) GetBits(bucket.Bucket, 16, 23)) && //type
                         (sessionMode == (long) GetBits(bucket.Bucket, 8, 15)) && //mode
                         (sessionRRID == (long) GetBits(bucket.Bucket, 0, 7)))  //RRID
                        return bucket;
                }
                //TO FIX!  Brandenburg has changed the way we get interface buckets.  Look into this!
//                Global.RO.Warn("No matching bucket found for session " + session.GetSessionID().ToString() + 
//                               " when searching by sessionID!");
//                Global.RO.Warn("looking for type:" + sessionType + 
//                               "  mode:" + sessionMode + 
//                               "  RRID:" + sessionRRID);
                return null;
            } else {
                //in this one, we poke each of the servers, provided there are more than one.
                foreach (InterfaceBucket bucket in buckets) {
                    if (bucket.Interface != "xmatch") continue;
                    if ( (sessionType == (long) GetBits(bucket.Bucket, 16, 23)) && //type
                         (sessionMode == (long) GetBits(bucket.Bucket, 8, 15)))
                        matches.Add(bucket);
                }
                if (matches.Count == 0) {
                //TO FIX!  Brandenburg has changed the way we get interface buckets.  Look into this!
//                    Global.RO.Warn("No matching bucket found for session " + session.GetSessionID().ToString() + 
//                                   " when searching by mode/type!");
//                    Global.RO.Warn("looking for type:" + sessionType + 
//                                   "  mode:" + sessionMode + 
//                                   "  RRID:any");
                    return null;
                } else if (matches.Count == 1) {
                    return matches[0]; //return just the one we've got
                } else {
                    //OLD:we must be in a round-robined case.  Look through each of the RRs for where
                    //the session actually is.
                    //return FindActualServerByDBPoking(session, matches);

                    //NEW:the poking doesn't work if the buckets are on the same server.  Instead we're
                    //going to return the server that the original bucket *thinks* the sandwich
                    //should be on.

                    //this is inefficient--but it guarantees we don't depend on those calling us
                    InterfaceBucket breadcrumbBucket = FindInterfaceBucketForSession(session, true);

                    SessionDBData breadcrumbRow = QueryDBForSessionData(breadcrumbBucket.NextServer, session);
                    //if migrating, let's check the old server.
                    if ((breadcrumbRow == null) && (breadcrumbBucket.Server != breadcrumbBucket.NextServer)) {
                        breadcrumbRow = QueryDBForSessionData(breadcrumbBucket.Server, session);
                    }
                    //alright, if the row's still not around, that's a problem.
                    if (breadcrumbRow == null) {
                        Global.RO.Error("Could not use breadcrumb row to find sandwich row, because breacrumb row is missing!");
                        return null;
                    }
                    //if the breadcrumb bucket is null, set the sandwich bucket to equal the
                    //breadcrumb bucket.
                    if (breadcrumbRow.sw_bucket == -1) return breadcrumbBucket; 
                    InterfaceBucket sandwichBucket = GetInterfaceBucketFromId(session.TitleID, breadcrumbRow.sw_bucket);
                    return sandwichBucket;
                }
            }
        }

        //returns, according to the migration rules, which server is the active one in an InterfaceBucket.
        public static string SelectServerFromBucket(InterfaceBucket bucket) {
            if (bucket == null) return "";
            if (bucket.MigrationStart.CompareTo(DateTime.Now) <= 0) {
                return bucket.NextServer;
            } else {
                return bucket.Server;
            }
        }

        //Call the above session, but return a server instead of the bucket.
        public static string FindServerForSession(MatchSession session, bool useSessionID) {
            InterfaceBucket bucket = FindInterfaceBucketForSession(session, useSessionID);
            return SelectServerFromBucket(bucket);
        }

        //Find all the servers this session should be on.  This is one if non-breadcrumbed, and two
        //if it is breadcrumbed.
        public static string [] FindServersForSession(MatchSession session) {
            string origServer = FindInterfaceBucketForSession(session, true).Server;
            string secondServer = FindInterfaceBucketForSession(session, false).Server;
            if (origServer == "") {
                return null;
            }
            if (origServer == secondServer) {
                string [] ans = new string[1];
                ans[0] = origServer;
                return ans;
            } else {
                string [] ans = new string[2];
                ans[0] = origServer;
                ans[1] = secondServer;
                return ans;
            }
        }

        //given a session and an attribute, retrieve the value of that attribute.  Since the data
        //type varies, the caller will be given an SqlDataReader and asked to parse.  Note that when
        //finished, the caller MUST CLOSE the returned Xmatch handle.
        public static SqlDataReader QueryDBForAttribute(XMatch xmatchHandle, MatchSession session, uint attribute) {
            string sql = "select att_0x" + attribute.ToString("X") + " from t_match_sessions_0x" + 
                session.TitleID.ToString("X") + "_" + (session.IsRanked() ? "ranked" : "standard") +
                " where bi_session_id = " + session.GetSessionID();
            SqlDataReader reader;
            xmatchHandle.ReadData(sql, out reader);
            return reader;
        }

        //Given a server and a sessionID, return the SessionDBData for that sessionID.  If the
        //session isn't present, return null.
        public static SessionDBData QueryDBForSessionData(string server, MatchSession session) {
            //generate the sql

            string sql = "select bi_session_id, i_sw_bucket, ti_breadcrumb_state, dt_deletion_time from t_match_sessions_0x" + 
                session.TitleID.ToString("X") + "_" + (session.IsRanked() ? "ranked" : "standard") + 
                " where bi_session_id = " + session.GetSessionID();
/*
            string sql = "select bi_session_id, vc_current_server, ti_breadcrumb_state,  " +
                "from t_match_sessions_0x" + session.TitleID.ToString("X") + "_" + (session.IsRanked() ? "ranked" : "standard") +
                " where bi_session_id = " + session.GetSessionID();
*/
//            Global.RO.Info("Executing sql on server " + server + ":" + sql);
            //execute
            XMatch xmatchHandle = new XMatch();
            xmatchHandle.ConnectToServer(server);
            SqlDataReader reader;
            xmatchHandle.ReadData(sql, out reader);

            //parse
            SessionDBData ans = null;
            if (reader.Read()) {
                ans = new SessionDBData();
                ans.sessID = new SessionID((long) reader.GetInt64(0));
                if (reader.IsDBNull(1)) {
                    ans.sw_bucket = -1;
                } else {
                    ans.sw_bucket = reader.GetInt32(1);
                }
                ans.breadcrumbState = (int) reader.GetSqlByte(2);
                ans.isDeleted = !(reader.IsDBNull(3)); //is deleted if the date != null.
            }
            xmatchHandle.Close();

            return ans;
        }

        //poke a database for a match session.  Normally FindbyID and find by query will be
        //sufficient, but this allows us to verify that a breadcrumb *really* exists or not.
        //Returns information on that row.  In the future this can be modified to return more data.
        //The flag determines if we use the SessionID or the mode.  For non-breadcrumbed sessions
        //they are the same.  But breadcrumbed sessions, using the sessionID returns the breadcrumb,
        //whereas using the mode returns the sandwich.
        public static SessionDBData FindSessionByDirectDBQuery(MatchSession session, bool useSessionID) {
            //find the DB we should hit.
            string servername = FindServerForSession(session, useSessionID);
            if (servername == "") {
                throw new Exception("No server found for a session of this type!  Error in either configuration of " +
                                    "t_interface_buckets or sessionID generation!");
            }
            return QueryDBForSessionData(servername, session);
        }

        //here, we check to ensure there is no session like the testSession by both search-by-ID and
        //search-by-query.  This should work for sessions that are even in the delayed-delete state.
        public static bool VerifySessionNotPresent(MatchSession testSession) {
            XRL2SearchResults searchResults;
            bool success = true;
            FindExistingSessionByID(testSession, out searchResults);
            if (searchResults != null) {
                Global.RO.Error("Session " + testSession.GetSessionID() + 
                                " found when searching by ID, when session should not be present!");
                success = false;
            }
            FindExistingSessionByAllAttribs(testSession, out searchResults);
            if (searchResults != null) {
                //since queries can bring many results, loop through and ensure our sessionID is not
                //among those returned
                foreach (XRL2SingleSearchResult result in searchResults.results) {
                    if ((Constants.sessionIDConvert(result.SessionID) == //match sessionID
                         testSession.GetSessionID())) { 
                        Global.RO.Error("Session " + testSession.GetSessionID() + 
                                        " found when searching by query, when session should not be present!");
                        success = false;
                    }
                }
            }
            return success;
        }

        //Verify that there is absolutely no trace of the session in the database.  This should be
        //true after a session has expired, or has been deleted and is past the delete state.
        public static bool VerifySessionNotInDB(MatchSession testSession) {
            bool success = true;
            if (FindSessionByDirectDBQuery(testSession, false) != null) {
                Global.RO.Error("Session " + testSession.GetSessionID() + 
                                " found when searching by sql(on the server pointed to by mode attribute), " + 
                                "when session should not be present!");
                success = false;
            }
            if (FindSessionByDirectDBQuery(testSession, true) != null) {
                Global.RO.Error("Session " + testSession.GetSessionID() + 
                                " found when searching by sql(on the server pointed to be Session ID), " + 
                                "when session should not be present!");
                success = false;
            }
            return success;
        }

        //Retrieve the session via a search, using the sessionID, and ensure it verifies against the
        //MatchSession's variables.
        public static bool VerifySearchByID(MatchSession testSession) {
            XRL2SearchResults searchResults;
            FindExistingSessionByID(testSession, out searchResults);
            if (searchResults == null) {
                Global.RO.Error("Error!  No matching session found!  Was expecting sessionID " + testSession.GetSessionID());
                return false;
            }
            if (!testSession.Verify(searchResults)) {
                Global.RO.Error("Session values for session " + testSession.GetSessionID() + " are different than expected!");
                return false;
            }
            return true;
        }
        
        //run a search and print out just the sessionIDs returned.  This allows a debugger to
        //re-execute searches easily.
        private static string DebugExecuteSearch(MatchSession testSession) {
            XRL2SearchResults searchResults;
            FindExistingSessionByAllAttribs(testSession, out searchResults);
            if (searchResults == null) {
                return "";
            }

            string sessionIDsFound = "";
            foreach (XRL2SingleSearchResult result in searchResults.results) {
                sessionIDsFound += " 0x" + Constants.sessionIDConvert(result.SessionID).ToString("X");
            }
            return sessionIDsFound;
        }

        //default to expecting a single call, and erroring on failures.
        public static bool VerifySearchByQuery(MatchSession testSession) {
            return VerifySearchByQuery(testSession, false);
        }

        //Retrieve the session via a search using attributes.  This is a different codepath than by
        //ID.  For now verify we get the SessionID that we expect(custom queries provide varying
        //numbers of attributes back, and we can't leverage existing verify code for that.
        //note this may still have issues if we have too many sessions and the query won't return
        //them all.
        //
        //Quiet retries suppresses output of "not-finding the session", so it can be called multiple
        //times without spew.  Specifically for round-robining calls.
        public static bool VerifySearchByQuery(MatchSession testSession, bool quietRetries) {
            XRL2SearchResults searchResults;
            FindExistingSessionByAllAttribs(testSession, out searchResults);

            //if we have no results...
            if (searchResults == null) {
                if (testSession.IsClosed()) {
                    return true;  //it's a good thing if we don't find it and the session's closed.
                }
                if (!quietRetries) Global.RO.Error("Error!  No matching session found!  Was expecting sessionID " + 
                                                   testSession.GetSessionID());
                return false;
            }

            //let's make sure we don't have more than the maxResults.  This should be an argument
            //passed in, but we know it's 50 because this is hardcoded into a constant in the XLAST
            //files..
            //ignoring for now
//            const int MAX_RESULTS = 50;
//            if (searchResults.results.Length > MAX_RESULTS) {
//                Global.RO.Error("Got " + searchResults.results.Length + 
//                                " results in search by query when max should be " + MAX_RESULTS + "!");
//                return false;
//            }

            //if we have lots of results...  first let's check to ensure we don't get
            //duplicates(which shouldn't happen during migrations)
            Hashtable uniqueChecker = new Hashtable();

            foreach (XRL2SingleSearchResult result in searchResults.results) {
                if (uniqueChecker.Contains(Constants.sessionIDConvert(result.SessionID))) {
                    Global.RO.Error("Error!  Found a session of ID 0x" + Constants.sessionIDConvert(result.SessionID).ToString("X") + 
                                    "multiple times in this search result!");
                    return false;
                } else {
                    uniqueChecker.Add(Constants.sessionIDConvert(result.SessionID), "found");
                }
            }


            //now let's check if the session's found.
            string sessionIDsFound = "";
            foreach (XRL2SingleSearchResult result in searchResults.results) {
                if ((Constants.sessionIDConvert(result.SessionID) == //match sessionID
                     testSession.GetSessionID())) {
                    return true;
                } else {
                    sessionIDsFound += " 0x" + Constants.sessionIDConvert(result.SessionID).ToString("X");
                }
            }
            
            //if we didn't find any that matched, that could be good if the session's closed.
            if (testSession.IsClosed()) {
                return true;
            } else {
                if (!quietRetries) Global.RO.Error("Expected sessionID " + testSession.GetSessionID().ToString() + 
                                                   " in search by query, " + "but received IDs:" + sessionIDsFound);
                return false;
            }
        }

        //Verify the breadcrumb and server information.  That is, ensure it's on the correct server
        //by querying the expected servers directly, and verify the breadcrumb states are as expected.
        public static bool VerifyServerAndPartitionInfo(MatchSession testSession) {
            string initialServer = testSession.GetServer();
            string currentServer = testSession.GetSandwichServer();
            //these variables are out here so they stay in scope if we toss an exception and need to debug.
            SessionDBData breadcrumbData;
            SessionDBData sandwichData;
            SessionDBData sessionData;

            //currently we store the server it should have moved to, and the server it was created
            //on.  When an update occurs we find those servers again.

            //we verify the breadcrumb states, plus the fact that the breadcrumb points to the
            //sandwich, if necessary.


            //now:


            //use initial server to find the original row.
            //if the current server is different, use the current server to find the current row.

            //if the current server is different, it's breadcrumbed--initial server is 1, current is
            //2, and the sw_bucket points from 1 to 2.
            //if they're the same, sw_bucket should be null or points to the current bucket.  We
            //should store buckets instead of servers.

            //find the sandwich row, if it exists
            //   2)find by query.  Compare buckets.  if the bucket is the same, 
            //        

            try {
                if (initialServer != currentServer) { //we're in a breadcrumb situation
                    //check the breadcrumb has state 1, current_server == second server.
                    breadcrumbData = QueryDBForSessionData(initialServer, testSession);
                    if (breadcrumbData == null) 
                        throw new ExpectedValueCheckException("Breadcrumb not found on " + initialServer + 
                                                              " with ID " + testSession.GetSessionID());
                    InterfaceBucket expectedSandwichBucket = GetInterfaceBucketFromId(testSession.TitleID, breadcrumbData.sw_bucket);
                    if ((currentServer != expectedSandwichBucket.Server) &&
                        (currentServer != expectedSandwichBucket.NextServer))
                        throw new ExpectedValueCheckException("Breadcrumb should contain pointer to current server:Got " +
                                                              currentServer + ", expecting " + expectedSandwichBucket.Server +
                                                              " or if migrating, possibly " + expectedSandwichBucket.NextServer);
                    ValueCheck.Test("Breadcrumb should contain breadcrumbState ", (int) RowState.ORIGINAL_ROW, breadcrumbData.breadcrumbState);
                    //check the sandwich has state 2, current_server == null.
                    sandwichData = QueryDBForSessionData(currentServer, testSession);
                    if (sandwichData == null) 
                        throw new ExpectedValueCheckException("Sandwich not found on " + currentServer + 
                                                              " with ID " + testSession.GetSessionID());
                    ValueCheck.Test("Sandwich should contain breadcrumbState ", (int) RowState.SANDWICH_ROW, sandwichData.breadcrumbState);
                } else {
                    //we're on the same server--check that the sw_bucket points to self.
                    sessionData = QueryDBForSessionData(initialServer, testSession);
                    if (sessionData == null) 
                        throw new ExpectedValueCheckException("Session not found on " + initialServer + 
                                                              " with ID " + testSession.GetSessionID());
                    
                    //so we're on the same server--but are we on the same bucket?  
                    if (testSession.GetBucket().Bucket == testSession.GetSandwichBucket().Bucket) {
                        //same bucket--we should see 1.
                        ValueCheck.Test("Session should have breadcrumbState ", (int) RowState.ORIGINAL_ROW, sessionData.breadcrumbState);
                        if ((sessionData.sw_bucket != -1) && (sessionData.sw_bucket != testSession.GetBucket().Bucket)) {
                            throw new ExpectedValueCheckException("i_sw_bucket is " + sessionData.sw_bucket + " but should be " + 
                                                                  testSession.GetBucket().Bucket + " for ID " + testSession.GetSessionID());
                        }
                    } else {
                        //different buckets--we should see 3
                        ValueCheck.Test("Session should have breadcrumbState ", 
                                        (int) RowState.DIFF_BUCKET_SAME_SERVER_ROW, sessionData.breadcrumbState);                        
                        if ((sessionData.sw_bucket != -1) && (sessionData.sw_bucket != testSession.GetSandwichBucket().Bucket)) {
                            throw new ExpectedValueCheckException("i_sw_bucket is " + sessionData.sw_bucket + " but should be " + 
                                                                  testSession.GetSandwichBucket().Bucket + " for ID " + testSession.GetSessionID());
                        }
                    }

/*
                    sessionData = QueryDBForSessionData(initialServer, testSession);
                    if (sessionData == null) 
                        throw new ExpectedValueCheckException("Session not found on " + initialServer + 
                                                              " with ID " + testSession.GetSessionID());
                    ValueCheck.Test("Session should have breadcrumbState 0", 0, sessionData.breadcrumbState);
//                    ValueCheck.Test("i_sw_bucket", -1, sessionData.sw_bucket);  //we might not
//                    care if it's nto breadcrumbed...
*/
                }
            } catch (ExpectedValueCheckException e) {
                Global.RO.Error("Error!  VerifyServerAndPartitionInfo fails with following message:" + e.Message);
                return false;
            }
            return true;
        }

        //hack--if the breadcrumbstate is broken, force it to be fixed here.  Should not be used
        //except in emergencies of blocking bugs.
/*
        public static void SetBreadcrumbState(MatchSession testSession, uint newState) {
            XMatch xmatchHandle = new XMatch();
            xmatchHandle.ConnectToServer(testSession.GetServer());
            string sql = "update t_match_sessions_0x" + 
                testSession.TitleID.ToString("X") + "_" + (testSession.IsRanked() ? "ranked" : "standard") +
                " set ti_breadcrumb_state = " + newState + " where bi_session_id = " + testSession.GetSessionID();
            xmatchHandle.IssueCommand(sql);
            xmatchHandle.Close();
        }
*/

        //Create a search and execute it, given the arguments passed in.
        public static XRL2SearchResults CustomSearch(uint titleID, CSGInfo.ClientType clientType, 
                                                     XRLXeAttribParam[] searchParams, uint spIndex)
        {
            XRL2SearchSession searchReq = CreateSearchRequest(titleID, clientType, searchParams, spIndex);
            return CustomSearch(searchReq);
        }

        //Create a search request and return it.  This allows you to create a request and make final
        //modifications before passing it into CustomSearch.
        public static XRL2SearchSession CreateSearchRequest(uint titleID, CSGInfo.ClientType clientType, 
                                                            XRLXeAttribParam[] searchParams, uint spIndex) {
            XRL2SearchSession searchReq = new XRL2SearchSession(true, spIndex);
            searchReq.baseSearchSession.dwTitleID = titleID;
            searchReq.Slot.SetClientType(clientType);
            if (searchParams != null)
            {
                searchReq.AddParams(searchParams);
            }
            return searchReq;
        }

        //Execute a pre-created your search request.
        public static XRL2SearchResults CustomSearch(XRL2SearchSession searchReq) {
            XRL2SearchResults searchResults;
            if (!searchReq.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xmatchfd), out searchResults))
            {
                throw new Exception(ErrMsgFromXRLPayload("SearchSession failed", searchReq));
            }
            return searchResults;
        }

        //Delete a session from the DB.
        public static bool DeleteSession(byte [] sessionID, uint titleID) {
            return DeleteSession(sessionID, titleID, FDTransaction.sReceiveTimeOut);
        }

        public static bool DeleteSession(byte[] sessionID, uint titleID, int timeout)
        {
            XRL2DeleteSession session = new XRL2DeleteSession(sessionID, titleID);
            session.xAct.ReceiveTimeOut = timeout;
            if (!session.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xmatchfd)))
            {
                Global.RO.Warn("Session 0x" + Constants.sessionIDConvert(sessionID).ToString("X") + " failed to delete!");
                return false;
            }
            return true;
        }

        //Clean the table of all sessions.  Useful for starting fresh.  Perform this by a TRUNCATE
        //TABLE command issued directly to all sql servers this title is currently on.
        public static bool TruncateSessionsForTitle(uint titleID, SessionType type) {
            string tableToTruncate = "t_match_sessions_0x" + titleID.ToString("X") + "_" + 
                ((type == SessionType.Ranked) ? "ranked" : "standard");
            string command = "TRUNCATE TABLE " + tableToTruncate;

            TitleSqlServerSet servers = new TitleSqlServerSet(titleID);
            servers.IssueCommand(command);
            return true;
        }

    }


    //A class to handle forcefully, and temporarily setting the InterfaceBuckets of a title

    //A class to handle modifying the cross platform revoke switch, located in
    //npdb..t_match_titles.  It's meant to work on one title at a time.
    public class TitleCrossPlatformRevoker
    {
        private NpdbUtility npdb;
        private uint TitleId;
        private bool Locked = false;
        private byte? PreviousSetting;

        public void Revoke(uint titleId)
        {
            TitleId = titleId;
            MatchTitle thisTitle = MatchTitleMgr.GetMatchTitle(titleId);
            if (thisTitle == null) {
                Global.RO.Error("Title not found in NPDB!  Please ensure this title is propped.");
                throw new Exception("Title not found in NPDB when attempting to revoke cross platform privilege.");
            }
            PreviousSetting = thisTitle.RevokeCrossPlatform;

            npdb = new NpdbUtility();
            npdb.ConnectToServer();
            npdb.SetMatchTitleRevokeCrossPlatform(titleId, 1);
            Locked = true;
            try
            {
                Global.XEnv.ExecuteXmgmtCommand("xmatchfd", "e :xmatchfd reloadtitleinfo", 3);
            }
            catch
            {
                try
                {
                    Restore();
                }
                catch { }
                throw;
            }
        }

        /// <summary>
        /// Unlocked should restore a Title ID to it's original cross-platform revocation setting.
        /// Currently it sets the cross-platform revocation setting to NULL (x-plat allowed).
        /// If Lock() was not called first, calling Unlock() is a no-op.
        /// </summary>
        public void Restore()
        {
            if (Locked)
            {
                npdb = new NpdbUtility();
                npdb.ConnectToServer();
                npdb.SetMatchTitleRevokeCrossPlatform(TitleId, PreviousSetting);
                Locked = false;
                npdb.Close();
                Global.XEnv.ExecuteXmgmtCommand("xmatchfd", "e :xmatchfd reloadtitleinfo", 3);
            }
        }
    }

    static public class MatchTitleMgr
    {
        static private Dictionary<uint, MatchTitle> matchTitlesSnapshots = new Dictionary<uint, MatchTitle>();

        /// <summary>
        /// Retrieves a single match title's info from NPDB
        /// </summary>
        /// <param name="titleId">A valid Match title ID (i.e. defined in the npdb.dbo.t_match_titles table)</param>
        /// <returns>An instance of MatchTitle initialized with the values retrieve from the NPDB server</returns>
        static public MatchTitle GetMatchTitle(uint titleId)
        {
            NpdbUtility npdb = new NpdbUtility();
            npdb.ConnectToServer();
            MatchTitle matchTitle;
            try
            {
                matchTitle = npdb.GetMatchTitle(titleId);
            }
            finally
            {
                try
                {
                    npdb.Close();
                }
                catch { }
            }
            return matchTitle;
        }

        /// <summary>
        /// Retrieves match title info for all match titles
        /// </summary>
        /// <returns>The requested match title info</MatchTitle></returns>
        static public List<MatchTitle> GetMatchTitles()
        {
            List<MatchTitle> matchTitles;
            NpdbUtility npdb = new NpdbUtility();
            npdb.ConnectToServer();
            try
            {
                matchTitles = npdb.GetMatchTitles();
            }
            finally
            {
                try
                {
                    npdb.Close();
                }
                catch { }
            }
            return matchTitles;
        }

        /// <summary>
        /// Retrieves match title info for the caller-provided match title IDs
        /// </summary>
        /// <param name="titleIds">An enumerable container of (uint) title IDs</param>
        /// <returns>The requested match title info</MatchTitle></returns>
        static public List<MatchTitle> GetMatchTitlesByIds(IEnumerable titleIds)
        {
            NpdbUtility npdb = new NpdbUtility();
            npdb.ConnectToServer();
            List<MatchTitle> matchTitles;
            try
            {
                matchTitles = new List<MatchTitle>();
                foreach (uint titleId in titleIds)
                {
                    MatchTitle matchTitle = npdb.GetMatchTitle(titleId);
                    if (matchTitle == null)
                    {
                        throw new UnexpectedTestResultException(
                            "GetMatchTitles: npdb.GetMatchTitle returned null for title ID 0x" + titleId.ToString("X"));
                    }
                    matchTitles.Add(matchTitle);
                }
            }
            finally
            {
                try
                {
                    npdb.Close();
                }
                catch { }
            }
            return matchTitles;
        }

        static public MatchTitle SnapshotMatchTitle(uint titleId)
        {
            lock (matchTitlesSnapshots)
            {
                if (matchTitlesSnapshots.ContainsKey(titleId))
                {
                    throw new ArgumentException("Snapshot for title ID 0x" + titleId.ToString("X") +
                        " already exists.", "titleId");
                }

                NpdbUtility npdb = new NpdbUtility();
                npdb.ConnectToServer();
                MatchTitle matchTitle = GetMatchTitle(titleId);
                matchTitlesSnapshots.Add(titleId, matchTitle);
                return new MatchTitle(matchTitle);
            }
        }

        static public void RestoreMatchTitleFromSnapshot(uint titleId)
        {
            lock (matchTitlesSnapshots)
            {
                if (!matchTitlesSnapshots.ContainsKey(titleId))
                {
                    //throw new ArgumentException("Snapshot for title ID 0x" + titleId.ToString("X") +
                    //" does not exist.", "titleId");
                    Global.RO.Warn("Warning, snapshot for title 0x " + titleId.ToString("X") + "does not exist!");
                }

                if (matchTitlesSnapshots[titleId] == null) {
                    Global.RO.Warn("Warning!  Attempt to restore a null MatchTitle!");
                } else {
                    UpdateMatchTitle(matchTitlesSnapshots[titleId]);
                }
                matchTitlesSnapshots.Remove(titleId);
            }
        }

        static public void UpdateMatchTitle(MatchTitle matchTitle)
        {
            NpdbUtility npdb = new NpdbUtility();
            npdb.ConnectToServer();
            try
            {
                npdb.UpdateMatchTitle(matchTitle);
            }
            finally
            {
                try
                {
                    npdb.Close();
                }
                catch { }
            }
        }
    }

    //represents a set of identically named sprocs across multiple match servers.  Methods called
    //here are passed on to each sproc in the sproc set.
    public class XmatchSprocSet {
        private ArrayList sprocs;
        
        public XmatchSprocSet(string name, params string [] servers) {
            sprocs = new ArrayList();
            foreach (string server in servers) {
                sprocs.Add(new XmatchSproc(name, server));
            }
        }

        //Create a set based only on the server(s) that this session is on.
        public XmatchSprocSet(string name, MatchSession session) {
            sprocs = new ArrayList();
            string firstServer = MatchUtil.FindServerForSession(session, true);
            string secondServer = MatchUtil.FindServerForSession(session, false);
            sprocs.Add(new XmatchSproc(name, firstServer));
            if (secondServer != firstServer) { 
                sprocs.Add(new XmatchSproc(name, secondServer));               
            }
        }

        public void ResetSprocToOriginal() {
            foreach (XmatchSproc sproc in sprocs) {
                sproc.ResetSprocToOriginal();
            }
        }


        public void SetSprocToTimeout() {
            foreach (XmatchSproc sproc in sprocs) {
                sproc.SetSprocToTimeout();
            }
        }
        public void SetSprocToTimeout(string keyString) {
            foreach (XmatchSproc sproc in sprocs) {
                sproc.SetSprocToTimeout(keyString);
            }
        }


        public void SetSprocToDelayedExecution() {
            foreach (XmatchSproc sproc in sprocs) {
                sproc.SetSprocToDelayedExecution();
            }
        }
        public void SetSprocToDelayedExecution(string keyString) {
            foreach (XmatchSproc sproc in sprocs) {
                sproc.SetSprocToDelayedExecution(keyString);
            }
        }

    }

    //represents a single sproc on a single Xmatch server.  Stores the contents of the sproc on
    //creation, and will restore it on either deletion or when instructed to.
    public class XmatchSproc {
        private string name;
        private string server;
        private const string waitBody = 
            "BEGIN\n" + 
            "  -- Force a timeout by sleeping for 1 minute\n" +
            "  WAITFOR DELAY '00:01:00'\n" +
            "END\n";

        private const string delayBody =
            "\n  WAITFOR DELAY '00:00:10'\n";

        private string alterToOriginalSproc;
        private string newContents;
        private bool modified = false;
        private bool sprocPreviouslyExists = false;
        public XmatchSproc(string name, string server) {
            this.name = name;
            this.server = server;
            XMatch xmatchConn = new XMatch();
            xmatchConn.ConnectToServer(server);
            string originalSprocContents = xmatchConn.GetStoredProc(name);

            if (originalSprocContents.Equals("")) {
                //we store something that lets us know we should delete the sproc when we're done
                //with it.
                sprocPreviouslyExists = false;
                alterToOriginalSproc = "DROP PROCEDURE dbo." + name;
            } else {
                sprocPreviouslyExists = true;
                alterToOriginalSproc = CreateToAlterSproc(originalSprocContents);
            }
            xmatchConn.Close();
        }
        
        //Safety--when this gets cleaned up, check if it was modified and re-set the sproc if that
        //hasn't been done already.  Because C# manages memory, it's only guaranteed on a clean exit
        //of xonline.
        ~XmatchSproc() {
            if (modified) {
                ResetSprocToOriginal();
            }
        }

        //Reset the sproc to what it was before modifications.
        public void ResetSprocToOriginal() {
            Global.RO.Info("Resetting sproc named " + name + " on " + server + " to original states.");
            modified = false;
            IssueCommand(alterToOriginalSproc);
        }


        //Set this sproc to timeout
        public void SetSprocToTimeout() {
            SetSprocToTimeout("BEGIN");
        }

        public void SetSprocToTimeout(string keyString) {
            if (!sprocPreviouslyExists) {
                throw new ArgumentException("Cannot set this sproc to delayed execution if no sproc previously existed!");
            }
            Global.RO.Info("Modifying sproc named " + name + " on " + server + " to a timeout");
            string delaySproc = alterToOriginalSproc.Substring(0, alterToOriginalSproc.IndexOf(keyString));
            delaySproc += waitBody;
            delaySproc += GenerateCommentedRepairSproc();
            newContents = delaySproc;
            IssueCommand(delaySproc);
            modified = true;
        }

        //Set this sproc to wait ten seconds before excuting the remainder of its block.
        public void SetSprocToDelayedExecution() {
            SetSprocToDelayedExecution("BEGIN");
        }

        //Set this sproc to wait ten seconds by inserting a wait after the given keystring.  This can easily
        //create invalid sql, so *use with caution*.  Best if it's added to a section with a comment.
        public void SetSprocToDelayedExecution(string keyString) {
            if (!sprocPreviouslyExists) {
                throw new ArgumentException("Cannot set this sproc to delayed execution if no sproc previously existed!");
            }
            Global.RO.Info("Modifying sproc named " + name + " on " + server + " to delayed execution");
            string delaySproc = alterToOriginalSproc.Substring(0, alterToOriginalSproc.IndexOf(keyString) + keyString.Length);
            delaySproc += delayBody;
            delaySproc += alterToOriginalSproc.Substring(alterToOriginalSproc.IndexOf(keyString) + keyString.Length);
            delaySproc += GenerateCommentedRepairSproc();
            newContents = delaySproc;
            IssueCommand(delaySproc);
            modified = true;
        }

        //Set this sproc to be custom, based on a string that is passed in.  Add below it the
        //original sproc text.  This is the only method that can perform a create.  We expect the
        //sproc text to come in the form of ALTER, and we set it to CREATE if we need to.
        public void SetSprocToCustom(string sprocName, string customSprocText) {
            if (!sprocPreviouslyExists) {
                customSprocText = AlterToCreateSproc(customSprocText);
            }            
            Global.RO.Info("Modifying sproc named " + name + " on " + server + " to custom execution");
            string customSproc = customSprocText;
            customSproc += GenerateCommentedRepairSproc();
            newContents = customSproc;
            IssueCommand(customSproc);
            modified = true;
            //after we create the sproc, we need to grant execute permissions.
//            if (!sprocPreviouslyExists) {
                IssueCommand("GRANT EXECUTE ON [" + sprocName + "] TO ClientLib");
//            }            
        }

        //Xmatch helpers//
        public void IssueCommand(string sql) {
            XMatch xmatchConn = new XMatch();
            try {
                xmatchConn.ConnectToServer(server);
                xmatchConn.IssueCommand(sql);
            } catch (Exception) {
                Global.RO.Error("Failed sql command.  Entire SQL statement follows:");
                Global.RO.Error(sql);
                throw;
            } finally {
                xmatchConn.Close();
            }
        }

        //String modification helpers//

        private string GenerateCommentedRepairSproc() {
            return  "\n\n\n" + 
                "--This sproc modified by an automated Match test.  Repair this sproc by running the commented\n" +
                "--command below\n" +
                "/*" +
                alterToOriginalSproc + "\n" + 
                "*/\n";
        }

        private string CreateToAlterSproc(string createSproc)
        {
            if (!createSproc.Trim().ToUpper().StartsWith("CREATE"))
            {
                throw new UnexpectedTestResultException("CREATE not found in expected location");
            }
            createSproc = createSproc.Trim().Remove(0, "CREATE".Length);
            return "ALTER" + createSproc;
        }

        private string AlterToCreateSproc(string alterSproc) {
            if (!alterSproc.Trim().ToUpper().StartsWith("ALTER"))
            {
                throw new UnexpectedTestResultException("ALTER not found in expected location");
            }
            alterSproc = alterSproc.Trim().Remove(0, "ALTER".Length);
            return "CREATE" + alterSproc;
        }

    }


    //A title sql server class, which should encapsulate talking to all match servers for a given title.  Potential dupe
    //of XMatch.cs in the database folder.
    public class TitleSqlServerSet
    {
        private uint titleId;
        private ArrayList matchDBs;

        //construct by grabbing all title sql servers for this title.
        public TitleSqlServerSet(uint titleId) {
            this.titleId = titleId;
            matchDBs = MatchUtil.GetAllSqlServersForThisTitle(titleId);       
        }
        
        //executes command, but drops return.
        public void IssueCommand(string sql) {
            Global.RO.Debug("IssueCommand: Executing statement: " + sql);
            foreach (string serverName in matchDBs) {
                XMatch server = new XMatch();
                server.ConnectToServer(serverName);
                server.IssueCommand(sql);
                server.Close();
            }
        }
        
        public string[] ExecuteScalar(string sql) {
            Global.RO.Debug("ExecuteScalar: Executing statement: " + sql);
            ArrayList results = new ArrayList();
            foreach (string serverName in matchDBs) {
                XMatch server = new XMatch();
                server.ConnectToServer(serverName);
                results.Add(server.ExecuteScalar(sql));
                server.Close();
            }
            return (string[]) results.ToArray(typeof(string));
        }        

        //we're going to make an assumption that they are identical across servers.  Return only the
        //first server's sproc.
        public string[] GetCreateSproc(string sprocName) {
            MatchTitle matchTitle = MatchTitleMgr.GetMatchTitle(titleId);
            if (matchTitle == null) {
                throw new UnexpectedTestResultException("matchTitle == null for title ID 0x" + titleId.ToString("X"));
            }
            string sql = @"SELECT OBJECT_DEFINITION(object_id) FROM sys.procedures WHERE OBJECT_NAME(object_id) = '" + sprocName + "'";

            return ExecuteScalar(sql);
        }


    }

    static public class MatchFDs
    {
        static public void ConfigCacheRefresh()
        {
            Global.XEnv.ExecuteXmgmtCommand(Interface.xmatchfd, "e :xmatchfd configcacherefresh", 3);
        }

        static public void ReloadTitleInfo()
        {
            Global.XEnv.ExecuteXmgmtCommand(Interface.xmatchfd, "e :xmatchfd reloadtitleinfo", 3);
        }
    }
}
