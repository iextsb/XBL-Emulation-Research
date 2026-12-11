using System;
using System.IO;
using System.Net;
using System.Text;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Stats;
using ServerTestFramework.LiveService.Stats.Util;
using ServerTestFramework.LiveService.FakeSG;
using xonline.common.config;
using xonline.common.service;


namespace ServerTestFramework.LiveService.Stats
{
	public class XRLReloadDBmap:XRLPayload
	{
		protected override string GetServiceName()
		{
			return "/xstats/xstatsreloaddbmap.ashx";
		}
		new public bool Execute(IPEndPoint endPoint)
		{
			// Prepare request
			MemoryStream reqStream = new MemoryStream();


			bool bRet = InternalExecute(endPoint,reqStream);

			return bRet;


		}
	}
	/// <summary>
	///
	/// </summary>
	public class XRLSetRequest:XRLPayload
	{
		[XRLPayloadFld(IsTitleId=true)]
		public uint	titleId=10;
		[XRLPayloadFld(IsUPuid=true, ArraySize=4)]
		public ulong[] userPuid= null;
		public uint SetReqLen=0;
		public SetRequestData []  SetReq=null;
		private uint NoRecAdded=0;
		public bool NoAuthResp=false;
		public bool NoUserInAuth=false;
		public bool WrongTitleInAuth=false;

		public XRLSetRequest(uint title,uint RecCount)
		{
			titleId = title;
			SetReqLen = RecCount;
			SetReq = new SetRequestData[SetReqLen];
			userPuid = new ulong[4];
			ServiceId=XOService.Stats;

		}
		protected bool Adduser(ulong uid)
		{
			if(userPuid[0]== 0)
			{
				userPuid[0]= uid;
			}
			else if(userPuid[0]!=uid && userPuid[1]==0)
			{
				userPuid[1]= uid;
			}
			else if(userPuid[0]!=uid && userPuid[1]!=uid && userPuid[2]==0)
			{
				userPuid[2]=uid;
			}
			else if(userPuid[0]!=uid && userPuid[1]!=uid && userPuid[2]!=uid && userPuid[3]==0)
			{
				userPuid[3]= uid;
			}


			return true;
		}

		public bool AddSetData(uint LBType,ulong luserPuid,uint AttCount,int SpecialAttMask,ulong URating,ushort Attid, ulong Attrvalue)
		{

			if(NoRecAdded < SetReqLen)
			{
				if(Adduser(luserPuid))
				{
					SetReq[NoRecAdded] = new SetRequestData(titleId,LBType,
						luserPuid,
						AttCount,
						SpecialAttMask,URating,Attid,Attrvalue);
					NoRecAdded++;
					return true;
				}

			}

			return false;
		}


		public bool AddSetData(uint LBType,ulong luserPuid,uint AttCount,int SpecialAttMask,ulong URating)
		{

			if(NoRecAdded < SetReqLen)
			{
				if(Adduser(luserPuid))
				{
					SetReq[NoRecAdded] = new SetRequestData(titleId,LBType,
						luserPuid,
						AttCount,
						SpecialAttMask,URating);
					NoRecAdded++;
					return true;
				}

			}

			return false;
		}

		public bool AddSetData(uint LBType,ulong luserPuid,uint TotalAttCount,int SpecialAttMask,ulong URating,uint NoOfNullAttr)
		{

			if(NoRecAdded < SetReqLen)
			{
				if(Adduser(luserPuid))
				{
					SetReq[NoRecAdded] = new SetRequestData(titleId,LBType,
						luserPuid,
						TotalAttCount,
						SpecialAttMask,URating,NoOfNullAttr);
					NoRecAdded++;
					return true;
				}

			}

			return false;
		}


		public bool AddSetData(uint LBType,ulong luserPuid,uint AttCount,int SpecialAttMask,ulong URating,string NickName)
		{

			if(NoRecAdded < SetReqLen)
			{
				if(Adduser(luserPuid))
				{
					SetReq[NoRecAdded] = new SetRequestData(titleId,LBType,
						luserPuid,
						AttCount,
						SpecialAttMask,URating,NickName);
					NoRecAdded++;
					return true;
				}

			}

			return false;
		}


		public bool AddSetData(uint LBType,ulong luserPuid ,XrlSubAttr[] stats)
		{

			if(NoRecAdded < SetReqLen)
			{
				if(Adduser(luserPuid))
				{
					SetReq[NoRecAdded] = new SetRequestData(titleId,LBType,luserPuid,stats);
					NoRecAdded++;
					return true;
				}

			}

			return false;
		}


		public bool AddSetData(uint LBType,ulong luserPuid ,uint attribcount,XrlSubAttr[] stats)
		{

			if(NoRecAdded < SetReqLen)
			{
				if(Adduser(luserPuid))
				{
					SetReq[NoRecAdded] = new SetRequestData(titleId,LBType,luserPuid,attribcount,stats);
					NoRecAdded++;
					return true;
				}

			}

			return false;
		}


		protected override string GetServiceName()
		{
			return "/xstats/xstatsset.ashx";
		}

		new public XRLSetResponse Execute(IPEndPoint IpendPT)
		{
			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );
			for(int count=0; count < SetReqLen; count++)
			{
				SetReq[count].WriteStream(reqStream);
			}

			bool bRet = InternalExecute(IpendPT,reqStream);

			// create a response object here;
			XRLSetResponse SetResp = (XRLSetResponse)new XRLSetResponse().ReadBytes(XErr,xAct.ResponseContents);
			return SetResp;


		}


		new public XRLSetResponse Execute()
		{
			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );
			for(int count=0; count < SetReqLen; count++)
			{
				SetReq[count].WriteStream(reqStream);
			}

			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);

			// create a response object here;
			XRLSetResponse SetResp = (XRLSetResponse)new XRLSetResponse().ReadBytes(XErr,xAct.ResponseContents);
			return SetResp;


		}
		public bool ExecuteNoResp() // this request cannot be used with  Stats with attachments
		{
			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );
			for(int count=0; count < SetReqLen; count++)
			{
				SetReq[count].WriteStream(reqStream);
			}

			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);

			// create a response object here;
			XRLSetResponse SetResp = (XRLSetResponse)new XRLSetResponse().ReadBytes(XErr,xAct.ResponseContents);
			if(SetResp !=null )
			{
				return true;
			}
			else
			{
				System.Console.WriteLine(" retval = "+bRet+"XERR"+XErr+"httpStatus"+httpStatus);
			}


			return( false );


		}


		public override void ManualPopulateSlot()
		{
			if(!NoAuthResp)
			{
				PopulateSlot(ref Slot);
				if(WrongTitleInAuth)
				{
					Slot.titleId= titleId+10000;

				}

				if( NoUserInAuth)
				{
					Slot.userPuid0=0;
					Slot.userPuid1=0;
					Slot.userPuid2=0;
					Slot.userPuid3=0;
				}




			}
			ManualSlotSetup=true;
		}

	}




	public class XRLSetResponse:XRLResponse
	{
		public AccessToken Token;
		public ushort SetRefLen;
		public SetDataReference[] SetRef;

		public XRLSetResponse()
		{
		}

		public XRLSetResponse ReadBytes(uint XErr, byte[]  Respdata)
		{
			base.xResult =XErr ;
			if(XErr == XResult.XONLINE_S_STAT_CAN_UPLOAD_ATTACHMENT)
			{
				MemoryStream RespStream = new MemoryStream(Respdata);
				BinaryReader _reader= new BinaryReader(RespStream);


				Token =(AccessToken) new AccessToken().ReadStream(RespStream);
				SetRefLen = _reader.ReadUInt16();
				SetRef = new SetDataReference[SetRefLen];
				for(int i=0;i< SetRefLen;i++)
				{
					SetRef[i] = (SetDataReference)new SetDataReference().ReadStream(RespStream);
				}
			}

			return this;
		}

	}

}

namespace ServerTestFramework.LiveService.Stats.Util
{
	public class SpecialAttrib
	{
		public static ushort Rank				= 0xFFFF;
		public static ushort Rating				= 0xFFFE;
		public static ushort Nickname			= 0xFFFD;
		public static ushort LeaderboardSize	= 0xFFFC;
		public static ushort AttachmentPathName = 0xFFFB;
		public static ushort AttachmentSize     = 0xFFFA;
		public static ushort UnitActivity        = 0xFFF9;
		public static ushort UnitLastPlayedDate  = 0xFFF8;
		public static ushort ReservedEnd		 = 0xFFF7;
		 // MuSigma attributes
		public static ushort Skill				= 61;
		public static ushort GamesPlayed        = 62;
		public static  ushort Mu                = 63;
		public static ushort Sigma              = 64;
	}

	public class SpecialAttribMask
	{
		public  static int Null					 = 0x0000;
		public  static int Rank					 = 0x0001;
		public  static int Rating				 = 0x0002;
		public  static int Nickname				 = 0x0004;
		public  static int LeaderboardSize		 = 0x0008;
		public  static int AttachmentPathName	 = 0x0010;
		public  static int AttachmentSize		 = 0x0020;

	}

	public enum AttrType
	{
		None = 0,
		Long = 1,
		LongLong = 2,
		Double = 3,
		String = 4
	}


	public class SetDataReference :WireData
	{
		public uint LeaderBoardId;
		public ulong UserPuid;

	}

	public class UserState
	{
		public static int Unknown = -1;
		public static int CommitedAtt = 0;
		public static int UnCommitedAtt = 1;
		public static int NOAtt = 2;
	}

	public class UserRatingMap
	{
		public uint LBtype;
		public int AttStatus;
		public ulong user;
		public ulong rating;

		public UserRatingMap(ulong userid,ulong urating)
		{
			user = userid;
			rating = urating;
			AttStatus = UserState.Unknown;
		}
		public UserRatingMap(ulong userid,ulong urating,int attFlag)
		{
			user = userid;
			rating = urating;
			AttStatus = attFlag;

		}
		public UserRatingMap(ulong userid,ulong urating,int attFlag,uint lbt)
		{
			user = userid;
			rating = urating;
			AttStatus = attFlag;
			LBtype = lbt;

		}

	};

	public class AccessToken :WireData
	{
		public ushort	Operation=0;
		public ushort	Version=0;
		public uint		ServiceId=0;
		public uint		Flags=0;
		public ulong	UserPuid;
		public ulong	XboxPuid;
		public ushort	PathNameLen;
		public byte[]	PathName;
		public long		TokenExpirationDate;
		public long		FileExpirationDate;
		public uint		maxFileSize;
		public ushort	SignatureLen;
		public byte[]	Signature;

		public byte[] WriteSignData()
		{
			MemoryStream ReqStream = new MemoryStream();
			BinaryWriter w= new BinaryWriter(ReqStream);

			w.Write(Operation);
			w.Write(Version);
			w.Write(ServiceId);
			w.Write(Flags);
			w.Write(UserPuid);
			w.Write(XboxPuid);
			w.Write(PathNameLen);
			if ( PathNameLen > 0 )
			{
				w.Write(PathName);
			}
			w.Write(TokenExpirationDate);
			w.Write(FileExpirationDate);
			w.Write(maxFileSize);

			return ReqStream.ToArray();

		}

	}



	public class DataGen
	{
		static public Random			RandRatingGen=new System.Random(400);

		static public ulong GetRandomVal()
		{
			return (ulong)RandRatingGen.Next(1,5000);
		}
	}
	public class SetRequestData: WireData
	{
		public uint	titleId=10;
		public ulong userPuid = 0;
		public uint dwLeaderBoardType;
		public uint SubAttrLen=0;
		public XrlSubAttr[] SubAttr=null;

		public SetRequestData(uint	utitleId,uint LBType,ulong luserPuid,uint AttCount,int SpecialAttMask,ulong Urating,ushort attrid,ulong attrVal)
		{
			//int flag=1;
			uint ActualAttCnt=AttCount;
			titleId=utitleId;
			userPuid = luserPuid;
			dwLeaderBoardType = LBType;
			SubAttrLen = AttCount;
			SubAttr = new XrlSubAttr[AttCount];




			ushort addattr=1;
			for (uint index=0;index <AttCount;index++)
			{
				if(index==0)
				{
					SubAttr[index]= new XrlSubAttr(attrid,attrVal);
					ActualAttCnt--;
					continue;
				}

				if((SpecialAttMask & SpecialAttribMask.Nickname)==SpecialAttribMask.Nickname)
				{
					SubAttr[index]= new XrlSubAttr(SpecialAttrib.Nickname,"pankaj");
					SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.Nickname);
					ActualAttCnt--;
				}
				else if((SpecialAttMask & SpecialAttribMask.Rating) == SpecialAttribMask.Rating)
				{
					SubAttr[index]= new XrlSubAttr(SpecialAttrib.Rating,Urating);
					SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.Rating);
					ActualAttCnt--;
				}
				else if((SpecialAttMask & SpecialAttribMask.AttachmentPathName)==SpecialAttribMask.AttachmentPathName)
				{
					SubAttr[index]= new XrlSubAttr(SpecialAttrib.AttachmentPathName,"pankaj");
					SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.AttachmentPathName);
					ActualAttCnt--;
				}
				else if((SpecialAttMask & SpecialAttribMask.AttachmentSize)==SpecialAttribMask.AttachmentSize)
				{
					SubAttr[index]= new XrlSubAttr(SpecialAttrib.AttachmentSize,(uint)20);
					SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.AttachmentSize);
					ActualAttCnt--;
				}
				else
				{
					if(addattr >=1 && addattr<21)
					{
						SubAttr[index]= new XrlSubAttr((ushort)addattr,(uint)DataGen.GetRandomVal());
						addattr++;
					}
					else if(addattr >=21 && addattr<41)
					{
						SubAttr[index]= new XrlSubAttr((ushort)addattr,DataGen.GetRandomVal());
						addattr++;
					}
					else if(addattr>=41)
					{
						SubAttr[index]= new XrlSubAttr((ushort)addattr,(double)DataGen.GetRandomVal());
						addattr++;
					}
					ActualAttCnt++;

				}
			}



		}


		public SetRequestData(uint	utitleId,uint LBType,ulong luserPuid,uint AttCount,int SpecialAttMask,ulong Urating,uint NoOfNullAttr)
		{
			//int flag=1;
			uint ActualAttCnt=AttCount;
			titleId=utitleId;
			userPuid = luserPuid;
			dwLeaderBoardType = LBType;
			SubAttrLen = AttCount;
			SubAttr = new XrlSubAttr[AttCount];




			ushort addattr=1;
			for (uint index=0;index <AttCount;index++)
			{

				if((SpecialAttMask & SpecialAttribMask.Nickname)==SpecialAttribMask.Nickname)
				{
					SubAttr[index]= new XrlSubAttr(SpecialAttrib.Nickname,"pankaj");
					SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.Nickname);
					ActualAttCnt--;
				}
				else if((SpecialAttMask & SpecialAttribMask.Rating) == SpecialAttribMask.Rating)
				{
					SubAttr[index]= new XrlSubAttr(SpecialAttrib.Rating,Urating);
					SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.Rating);
					ActualAttCnt--;
				}
				else if((SpecialAttMask & SpecialAttribMask.AttachmentPathName)==SpecialAttribMask.AttachmentPathName)
				{
					SubAttr[index]= new XrlSubAttr(SpecialAttrib.AttachmentPathName,"pankaj");
					SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.AttachmentPathName);
					ActualAttCnt--;
				}
				else if((SpecialAttMask & SpecialAttribMask.AttachmentSize)==SpecialAttribMask.AttachmentSize)
				{
					SubAttr[index]= new XrlSubAttr(SpecialAttrib.AttachmentSize,(uint)20);
					SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.AttachmentSize);
					ActualAttCnt--;
				}
				else
				{
					if(NoOfNullAttr>0)
					{
						SubAttr[index]= new XrlSubAttr((ushort)addattr);
						addattr++;
						NoOfNullAttr--;
					}
					else if(addattr >=1 && addattr<21)
					{
						SubAttr[index]= new XrlSubAttr((ushort)addattr,(uint)DataGen.GetRandomVal());
						addattr++;
					}
					else if(addattr >=21 && addattr<41)
					{
						SubAttr[index]= new XrlSubAttr((ushort)addattr,DataGen.GetRandomVal());
						addattr++;
					}
					else if(addattr>=41)
					{
						SubAttr[index]= new XrlSubAttr((ushort)addattr,(double)DataGen.GetRandomVal());
						addattr++;
					}
					ActualAttCnt++;

				}
			}



		}

		public SetRequestData(uint	utitleId,uint LBType,ulong luserPuid,uint AttCount,int SpecialAttMask,ulong Urating)
		{
			//int flag=1;
			uint ActualAttCnt=AttCount;
			titleId=utitleId;
			userPuid = luserPuid;
			dwLeaderBoardType = LBType;
			SubAttrLen = AttCount;
			SubAttr = new XrlSubAttr[AttCount];




			ushort addattr=1;
			for (uint index=0;index <AttCount;index++)
			{

				if((SpecialAttMask & SpecialAttribMask.Nickname)==SpecialAttribMask.Nickname)
				{
					SubAttr[index]= new XrlSubAttr(SpecialAttrib.Nickname,"pankaj");
					SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.Nickname);
					ActualAttCnt--;
				}
				else if((SpecialAttMask & SpecialAttribMask.Rating) == SpecialAttribMask.Rating)
				{
					SubAttr[index]= new XrlSubAttr(SpecialAttrib.Rating,Urating);
					SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.Rating);
					ActualAttCnt--;
				}
				else if((SpecialAttMask & SpecialAttribMask.AttachmentPathName)==SpecialAttribMask.AttachmentPathName)
				{
					SubAttr[index]= new XrlSubAttr(SpecialAttrib.AttachmentPathName,"pankaj");
					SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.AttachmentPathName);
					ActualAttCnt--;
				}
				else if((SpecialAttMask & SpecialAttribMask.AttachmentSize)==SpecialAttribMask.AttachmentSize)
				{
					SubAttr[index]= new XrlSubAttr(SpecialAttrib.AttachmentSize,(uint)20);
					SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.AttachmentSize);
					ActualAttCnt--;
				}
				else
				{
					if(addattr >=1 && addattr<21)
					{
						SubAttr[index]= new XrlSubAttr((ushort)addattr,(uint)DataGen.GetRandomVal());
						addattr++;
					}
					else if(addattr >=21 && addattr<41)
					{
						SubAttr[index]= new XrlSubAttr((ushort)addattr,DataGen.GetRandomVal());
						addattr++;
					}
					else if(addattr>=41)
					{
						SubAttr[index]= new XrlSubAttr((ushort)addattr,(double)DataGen.GetRandomVal());
						addattr++;
					}
					ActualAttCnt++;

				}
			}



		}

		public SetRequestData(uint	utitleId,uint LBType,ulong luserPuid,uint AttCount,int SpecialAttMask,ulong Urating,string NickName)
		{
			titleId=utitleId;
			userPuid = luserPuid;
			dwLeaderBoardType = LBType;
			SubAttrLen = AttCount;
			SubAttr = new XrlSubAttr[AttCount];


			ushort addattr=1;
			for (uint index=0;index <AttCount;index++)
			{

				if((SpecialAttMask & SpecialAttribMask.Nickname)==SpecialAttribMask.Nickname)
				{
					SubAttr[index]= new XrlSubAttr(SpecialAttrib.Nickname,NickName);
					SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.Nickname);
				}
				else if((SpecialAttMask & SpecialAttribMask.Rating) == SpecialAttribMask.Rating)
				{
					SubAttr[index]= new XrlSubAttr(SpecialAttrib.Rating,Urating);
					SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.Rating);
				}
				else if((SpecialAttMask & SpecialAttribMask.AttachmentPathName)==SpecialAttribMask.AttachmentPathName)
				{
					SubAttr[index]= new XrlSubAttr(SpecialAttrib.AttachmentPathName,"pankaj");
					SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.AttachmentPathName);
				}
				else if((SpecialAttMask & SpecialAttribMask.AttachmentSize)==SpecialAttribMask.AttachmentSize)
				{
					SubAttr[index]= new XrlSubAttr(SpecialAttrib.AttachmentSize,(uint)20);
					SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.AttachmentSize);
				}
				else
				{
					SubAttr[index]= new XrlSubAttr((ushort)addattr,(ulong)123456);
					addattr++;
				}
			}



		}

		public SetRequestData(uint	utitleId,uint LBType,ulong luserPuid,XrlSubAttr[] stats)
		{
			titleId=utitleId;
			userPuid = luserPuid;
			dwLeaderBoardType = LBType;
			SubAttrLen =(uint) stats.Length;
			SubAttr = stats;

		}

		public SetRequestData(uint	utitleId,uint LBType,ulong luserPuid,uint length ,XrlSubAttr[] stats)
		{
			titleId=utitleId;
			userPuid = luserPuid;
			dwLeaderBoardType = LBType;
			SubAttrLen =(uint)length;
			SubAttr = stats;

		}

		public override void WriteStream(BinaryWriter binaryWriter)
		{
			binaryWriter.Write(titleId);
			binaryWriter.Write(userPuid);
			binaryWriter.Write(dwLeaderBoardType);
			binaryWriter.Write(SubAttrLen);
			for(int i=0;i<SubAttr.Length;i++)
			{
				SubAttr[i].WriteStream(binaryWriter);
			}
		}
	}
}
