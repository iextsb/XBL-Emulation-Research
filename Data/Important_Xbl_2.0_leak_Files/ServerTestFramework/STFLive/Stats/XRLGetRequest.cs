using System;
using System.IO;
using System.Net;
using System.Text;
using ServerTestFramework;
using System.Threading;
using System.ComponentModel;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Stats;
using ServerTestFramework.LiveService.Stats.Util;
using xonline.common.config;
using xonline.common.service;


namespace ServerTestFramework.LiveService.Stats
{

		/// <summary>
		///
		/// </summary>
		public class XRLGetRequest:XRLPayload
		{
			public uint ReqDataLen=0;
			public GetRequestData[] ReqData=null;
			private uint NoRecAdded=0;

			public XRLGetRequest(uint RecCount)
			{
				ServiceId=XOService.Stats;
				ReqDataLen =RecCount;
				ReqData = new GetRequestData[ReqDataLen];

			}
			protected override string GetServiceName()
			{
				return "/xstats/xstatsget.ashx";
			}

			public bool AddGetData(uint titleid,ulong userid,uint LBType,ushort[] Attribs)
			{
				if(NoRecAdded < ReqDataLen)
				{
					ReqData[NoRecAdded]= new GetRequestData(titleid,
						userid,LBType,Attribs);
					NoRecAdded++;
					return true;
				}
				return false;

			}


			public bool AddGetData(uint titleid,ulong userid,uint LBType,uint AttribCount ,ushort[] Attribs)
			{
				if(NoRecAdded < ReqDataLen)
				{
					ReqData[NoRecAdded]= new GetRequestData(titleid,
						userid,LBType,AttribCount,Attribs);
					NoRecAdded++;
					return true;
				}
				return false;

			}



			public bool AddGetData(uint titleid,ulong userid,uint LBType,uint Attcount,int SpecialAttMask)
			{
				if(NoRecAdded < ReqDataLen)
				{
					ReqData[NoRecAdded]= new GetRequestData(titleid,
						userid,LBType,Attcount,SpecialAttMask);
					NoRecAdded++;
					return true;
				}
				return false;

			}

			public bool AddGetData(uint titleid,ulong userid,uint LBType)
			{
				if(NoRecAdded < ReqDataLen)
				{
					ReqData[NoRecAdded]= new GetRequestData(titleid,
						userid,LBType);
					NoRecAdded++;
					return true;
				}
				return false;

			}

			new public XRLGetResponse Execute()
			{
				// Prepare request
				MemoryStream reqStream = new MemoryStream( 512 );
				for(int count=0; count < ReqDataLen; count++)
				{
					ReqData[count].WriteStream(reqStream);
				}

				bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);
				// create a streem here and then read all data;
				XRLGetResponse GetResp = (XRLGetResponse)new XRLGetResponse().ReadBytes(XErr,xAct.ResponseContents,this);
				return GetResp;

			}

			public uint ExecuteStress()
			{
				// Prepare request
				MemoryStream reqStream = new MemoryStream( 512 );
				for(int count=0; count < ReqDataLen; count++)
				{
					ReqData[count].WriteStream(reqStream);
				}

				bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);
				// create a streem here and then read all data;
				
				return xAct.XErr;

			}

		}


		public class XRLGetResponse:XRLResponse
		{
			public uint RespDataLen=0;
			public GetResponseData[] RespData=null;

			public XRLGetResponse()
			{
			}
			public XRLGetResponse ReadBytes(uint XErr,byte[]  Respdata,XRLGetRequest Request)
			{
				base.xResult = XErr;
				if(XResult.Succeeded(XErr))
				{

					MemoryStream RespStream = new MemoryStream(Respdata);
					RespDataLen= Request.ReqDataLen;
					RespData = new GetResponseData[RespDataLen];
					for(int count =0 ; count< RespDataLen; count++ )
					{
						uint AttCount =Request.ReqData[count].AttribIdLen;
						RespData[count] = (GetResponseData)new GetResponseData(AttCount).ReadStream(RespStream);
						//RespData[count]= new GetResponseData().
					}

				}
				return this;
			}
		}


	namespace Util
	{
		public class GetRequestData : WireData
		{
			public uint m_dwTitleId=0;
			public ulong m_qwUserId=0;
			public uint m_dwLeaderBoardType=0;
			public uint AttribIdLen=0;
			public ushort[]  AttribId = null;

			public GetRequestData()
			{
			}
			public GetRequestData(uint titleid,ulong userid,uint LBType,uint AttribCount,ushort[] Attribs)
			{
				m_dwTitleId = titleid;
				m_qwUserId =userid;
				m_dwLeaderBoardType =LBType;
				AttribIdLen= AttribCount;
				AttribId = Attribs;
			}

			public GetRequestData(uint titleid,ulong userid,uint LBType,ushort[] Attribs)
			{
				m_dwTitleId = titleid;
				m_qwUserId =userid;
				m_dwLeaderBoardType =LBType;
				AttribIdLen= (uint)Attribs.Length;
				AttribId = Attribs;
			}


			public GetRequestData(uint titleid,ulong userid,uint LBType,uint Attcount,int SpecialAttMask)
			{
				m_dwTitleId = titleid;
				m_qwUserId =userid;
				m_dwLeaderBoardType =LBType;
				AttribIdLen= Attcount;
                AttribId = new ushort[Attcount];

				ushort addattr=1;
				for (uint index=0;index <Attcount;index++)
				{
					if((SpecialAttMask & SpecialAttribMask.Nickname) == SpecialAttribMask.Nickname)
					{
						AttribId[index] =SpecialAttrib.Nickname;
						SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.Nickname);
					}
					else if((SpecialAttMask & SpecialAttribMask.Rating) == SpecialAttribMask.Rating)
					{
						AttribId[index] =SpecialAttrib.Rating;
						SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.Rating);
					}
					else if((SpecialAttMask & SpecialAttribMask.Rank) == SpecialAttribMask.Rank)
					{
						AttribId[index] = SpecialAttrib.Rank;
						SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.Rank);
					}
					else if((SpecialAttMask & SpecialAttribMask.AttachmentPathName) == SpecialAttribMask.AttachmentPathName)
					{
						AttribId[index] = SpecialAttrib.AttachmentPathName;
						SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.AttachmentPathName);
					}
					else if((SpecialAttMask & SpecialAttribMask.AttachmentSize) == SpecialAttribMask.AttachmentSize)
					{
						AttribId[index] = SpecialAttrib.AttachmentSize;
						SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.AttachmentSize);
					}
					else
					{
						AttribId[index]= addattr;
						addattr++;
					}

				}


			}


			public GetRequestData(uint titleid,ulong userid,uint LBType)
			{
				m_dwTitleId = titleid;
				m_qwUserId =userid;
				m_dwLeaderBoardType =LBType;
				AttribIdLen= 1;
				AttribId = new ushort[1];

				AttribId[0] = SpecialAttrib.LeaderboardSize;




			}


			public override void WriteStream(BinaryWriter binaryWriter)
			{
				binaryWriter.Write(m_dwTitleId);
				binaryWriter.Write(m_qwUserId);
				binaryWriter.Write(m_dwLeaderBoardType);
				binaryWriter.Write(AttribIdLen);
				for(int i=0;i<AttribId.Length;i++)
				{
					binaryWriter.Write(AttribId[i]);
				}
			}


		}

		public class GetResponseData
		{
			public XRLGetHeader Resphead;
			public uint AttlistSize;
			public XRLAttList AttList;

			public GetResponseData(uint AttSize)
			{
				AttlistSize = AttSize;

			}

			//new MemoryStream
			public GetResponseData ReadStream(Stream stream)
			{
				Resphead = (XRLGetHeader)new XRLGetHeader().ReadStream(stream);
				AttList = (XRLAttList)new XRLAttList(AttlistSize).ReadStream(stream);
				return  this;
			}


			public class XRLGetHeader: WireData
			{
				public ulong userPuid = 0;
				public uint dwLeaderBoardType=0;

			}


		}

		public class XRLAttList
		{
			public uint SubAttrSize=0;
			public XrlSubAttr[] SubAttr=null;

			public XRLAttList(uint size)
			{
				SubAttrSize= size;
				SubAttr = new XrlSubAttr[size];
			}

			public XRLAttList ReadStream(Stream stream)
			{
				for (int i=0;i<SubAttrSize;i++)
				{
					SubAttr[i]= (XrlSubAttr)new XrlSubAttr().ReadStream(stream);
				}

				return this;
			}

		}

		public class XResult
		{
			public static bool Failed(uint hr)
			{
				return (hr >> 31 == 1);
			}

			public static bool Succeeded(uint hr)
			{
				return (hr >> 31 == 0);
			}


			// standard HRESULTS
			//
			public const uint S_OK                      = 0x0;
			public const uint S_FALSE                   = 0x1;
			public const uint E_FAIL                    = 0x80004005;
			public const uint E_INVALIDARG              = 0x80070057;

			// XOnline facility-wide HRESULTS
			//
			public const uint XONLINE_E_INTERNAL_ERROR      = 0x80150007;
			public const uint XONLINE_E_SERVER_ERROR        = 0x8015000A;
			public const uint XONLINE_E_INVALID_REQUEST     = 0x80150010;


			// Stats HRESULTS
			public const uint XONLINE_E_STAT_BAD_REQUEST                        = 0x80159001;   // server received incorrectly formatted request.
			public const uint XONLINE_E_STAT_INVALID_TITLE_OR_LEADERBOARD       = 0x80159002;   // title or leaderboard id were not recognized by the server.
			public const uint XONLINE_E_STAT_USER_NOT_FOUND                     = 0x80159003;   // user not found.
			public const uint XONLINE_E_STAT_TOO_MANY_SPECS                     = 0x80159004;   // too many stat specs in a request.
			public const uint XONLINE_E_STAT_TOO_MANY_STATS                     = 0x80159005;   // too manu stats in a spec.
			public const uint XONLINE_E_STAT_SET_FAILED_0                       = 0x80159100;   // set operation failed on spec index 0
			public const uint XONLINE_E_STAT_PERMISSION_DENIED                  = 0x80159200;   // operation failed because of credentials. UserId is not logged in or this operation is not supported in production (e.g. userId=0 in XOnlineStatReset)
			public const uint XONLINE_E_STAT_LEADERBOARD_WAS_RESET              = 0x80159201;   // operation failed because user was logged on before the leaderboard was reset.
			public const uint XONLINE_E_STAT_INVALID_ATTACHMENT                 = 0x80159202;   // attachment is invalid.
			public const uint XONLINE_S_STAT_CAN_UPLOAD_ATTACHMENT              = 0x00159203;   // Use XOnlineStatWriteGetResults to get a handle to upload a attachment.

		}
	}
}
