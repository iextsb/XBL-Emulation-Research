using System;
using System.IO;
using System.Net;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.FakeSG;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Matchmaking
{
	/// <summary>
	/// This class is used to represent BOTH session attributes returned in search Results
	/// AND search parameters in the search requests
	/// </summary>
	public class XRLAttribParam : WireData, IDeepCloneable
	{
		public uint type;
		public XRLAttribParamValue aValue;

		// default constructor needs by readValue in wiredata.cs
		public XRLAttribParam()
		{
			type = 0;
			aValue = null;
		}

		public object DeepClone()
		{
			// Start with a shallow clone to avoid WireData::.ctor
			XRLAttribParam clone = (XRLAttribParam)this.MemberwiseClone();
			clone.aValue = (XRLAttribParamValue)this.aValue.DeepClone();
			return(clone);
		}

		public XRLAttribParam(uint valType, XRLAttribParamValue paramValue)
		{
			XRLIntParam	intParam;
			XRLStringParam	stringParam;
			XRLBlobParam	blobParam;
			XRLNullParam	nullParam;

			type = valType;
			if((intParam = (paramValue as XRLIntParam)) != null)
			{
				aValue = new XRLIntParam(intParam.intValue);
			}
			else if ((stringParam = (paramValue as XRLStringParam)) != null)
			{
				aValue = new XRLStringParam(stringParam.strValue);
			}
			else if ((blobParam = (paramValue as XRLBlobParam)) != null)
			{
				aValue = new XRLBlobParam(blobParam.blob);
			}
			else if ((nullParam = (paramValue as XRLNullParam)) != null)
			{
				aValue = new XRLNullParam();
			}
		}

		public override WireData ReadStream(BinaryReader binaryReader)
		{
			type = binaryReader.ReadUInt32();
			if (type == Constants.X_ATTRIBUTE_DATATYPE_INTEGER) 
			{
				aValue = new XRLIntParam();
			}
			else if (type == Constants.X_ATTRIBUTE_DATATYPE_STRING)
			{
				aValue = new XRLStringParam();
			}
			else if (type == Constants.X_ATTRIBUTE_DATATYPE_BLOB)
			{
				aValue = new XRLBlobParam();
			}
			else if (type == Constants.X_ATTRIBUTE_DATATYPE_NULL)
			{
				aValue = new XRLNullParam();
			}
			aValue.ReadStream(binaryReader);
			return this;
		}
	}
/*
	public class XRLAttribParamType : WireData
	{
		public uint		type;
		public XRLAttribParamType(uint t)
		{
			type = t;
		}
	}
*/
	public abstract class XRLAttribParamValue : WireData, IDeepCloneable
	{
		public abstract object DeepClone();
	}

	public class XRLIntParam : XRLAttribParamValue
	{
		public long			intValue;

		/// <summary>
		/// create an intParam with specified value
		/// </summary>
		/// <param name="val"></param>
		public XRLIntParam(long val)
		{
			intValue = val;
		}

		public XRLIntParam()
		{
		}

		public override void WriteStream(BinaryWriter binaryWriter)
		{
			binaryWriter.Write(intValue);
		}

		public override object DeepClone()
		{
			// Value type only, built-in shallow clone is fine
			return(this.MemberwiseClone());
		}
	}

	public class XRLStringParam : XRLAttribParamValue
	{
		public ushort	strValueLen;
		public string	strValue;
		/// <summary>
		/// create a stringParam with specified string value
		/// </summary>
		/// <param name="val"></param>
		public XRLStringParam(string val)
		{
			if(val != null)
			{
				strValueLen = (ushort)val.Length;
			}
			else
			{
				strValueLen = 0;
			}
			strValue = val;
		}

		public XRLStringParam()
		{
		}

		public override void WriteStream(BinaryWriter binaryWriter)
		{
			if (strValue == null)
			{
				strValueLen = 0;
				binaryWriter.Write(strValueLen);
			}
			else
			{
				System.Diagnostics.Debug.Assert(strValue.Length <= ushort.MaxValue);
				strValueLen = (ushort)strValue.Length;
				binaryWriter.Write(strValueLen);
				binaryWriter.Write(strValue.ToCharArray());
			}
		}

		public override object DeepClone()
		{
			// Start with a shallow clone
			XRLStringParam clone = (XRLStringParam)this.MemberwiseClone();
			// Can't use String.Clone():  "The return value is not an independent copy of this instance;
			// it is simply another view of the same data."
			clone.strValue = string.Copy(this.strValue);
			return(clone);
		}
	}

	public class XRLBlobParam : XRLAttribParamValue
	{
		public ushort	blobLen;
		public byte[]	blob;

		/// <summary>
		/// create a blob parameter with specified blob value
		/// </summary>
		/// <param name="val"></param>
		public XRLBlobParam(byte[] val)
		{
			if(val != null)
			{
				blobLen = (ushort)val.Length;
				blob = new byte[blobLen];
				Array.Copy(val,blob,blobLen);
			}
			else
			{
				blobLen = 0;
				blob = null;
			}
		}

		public XRLBlobParam()
		{
		}

		public override void WriteStream(BinaryWriter binaryWriter)
		{
			if (blob == null)
			{
				blobLen = 0;
				binaryWriter.Write(blobLen);
			}
			else
			{
				System.Diagnostics.Debug.Assert(blob.Length <= ushort.MaxValue);
				blobLen = (ushort)blob.Length;
				binaryWriter.Write(blobLen);
				binaryWriter.Write(blob);
			}
		}

		public override object DeepClone()
		{
			// Start with a shallow clone
			XRLBlobParam clone = (XRLBlobParam)this.MemberwiseClone();
			if (blob != null)
			{
				clone.blob = (byte[])this.blob.Clone();
			}
			return(clone);
		}
	}

	public class XRLNullParam : XRLAttribParamValue
	{
		public XRLNullParam()
		{
		}

		public override void WriteStream(BinaryWriter binaryWriter)
		{
		}

		public override object DeepClone()
		{
			// Start with a shallow clone
			XRLNullParam clone = (XRLNullParam)this.MemberwiseClone();
			return(clone);
		}
	}

	/// <summary>
	/// basic fields of search session request
	/// </summary>
	public class XRLBaseSearchSession : WireData, IDeepCloneable
	{
		public	uint		dwMessageLength;
		public	uint		dwTitleID;
		public	uint		dwProcedureIndex;
		public	XRLxnaddr	ClientAddress;
		public	ushort		wNumUsers;
		public	ushort		wFlags;

		public override void WriteStream(BinaryWriter binaryWriter)
		{
			binaryWriter.Write(dwMessageLength);
			binaryWriter.Write(dwTitleID);
			binaryWriter.Write(dwProcedureIndex);
			ClientAddress.WriteStream(binaryWriter);
			binaryWriter.Write(wNumUsers);
			binaryWriter.Write(wFlags);
		}

		public object DeepClone()
		{
			// Start with a shallow clone to avoid WireData::.ctor
			XRLBaseSearchSession clone = (XRLBaseSearchSession)this.MemberwiseClone();
			// Fix-up for ClientAddress which is not a value type
			clone.ClientAddress = (XRLxnaddr)this.ClientAddress.DeepClone();
			return(clone);
		}
	}
	/// <summary>
	/// counter part of XMATCH_SEARCH_SESSION
	/// </summary>
	public class XRLSearchSession : XRLPayload, IDeepCloneable
	{
		public	XRLBaseSearchSession	baseSearchSession;
		public	uint					searchParamsOffsetsLen;	//dwNumParameters
		public	uint[]					searchParamsOffsets;
		[WireInfo(SizeParam="searchParamsOffsetsLen")]
		public	XRLAttribParam[]		searchParams;

		protected override string GetServiceName()
		{
			return "/xmatch/xmatchClient.srf";
		}

		public override void WriteStream(BinaryWriter binaryWriter)
		{
			baseSearchSession.WriteStream(binaryWriter);
			if (searchParamsOffsets != null)
			{
				searchParamsOffsetsLen = (uint)searchParamsOffsets.Length;
				binaryWriter.Write(searchParamsOffsetsLen);
				for (int i = 0; i < searchParamsOffsetsLen; i++)
				{
					binaryWriter.Write(searchParamsOffsets[i]);
				}
				for (int i = 0; i < searchParams.Length; i++)
				{
					searchParams[i].WriteStream(binaryWriter);
				}
			}
			else
			{
				binaryWriter.Write(searchParamsOffsetsLen);
			}
		}

		public object DeepClone()
		{
			// Start with a shallow clone to avoid WireData::.ctor
			XRLSearchSession clone = (XRLSearchSession)this.MemberwiseClone();
			// Clone XRLPayload objects
			XRLPayload clonePayload = (XRLPayload)clone;
			base.DeepCloneTo(ref clonePayload);

			// Clone XRLSearchSession properties
			clone.baseSearchSession = (XRLBaseSearchSession)this.baseSearchSession.DeepClone();
			clone.searchParamsOffsetsLen = this.searchParamsOffsetsLen;
			if (this.searchParamsOffsets != null)
			{
				// Array of value types, built-in shallow clone is fine
				clone.searchParamsOffsets = (uint[])this.searchParamsOffsets.Clone();
			}
			if (this.searchParams != null)
			{
				clone.searchParams = new XRLAttribParam[this.searchParams.Length];
				for (int i = 0; i < this.searchParams.Length; i++)
				{
					clone.searchParams[i] = (XRLAttribParam)this.searchParams[i].DeepClone();
				}
			}
			return(clone);
		}

		/// <summary>
		/// create a search session request with specified spIndex
		/// </summary>
		/// <param name="spIndex">stored procedure index that used for search request</param>
		public XRLSearchSession(uint spIndex)
		{
			baseSearchSession = new XRLBaseSearchSession();
			baseSearchSession.dwMessageLength = Constants.SIZEBASESEARCH;
			baseSearchSession.wNumUsers = Constants.XONLINE_MAX_LOGON_USERS;
			baseSearchSession.wFlags = (ushort)Constants.XONLINE_NAT_TYPE.XONLINE_NAT_OPEN;
			baseSearchSession.dwTitleID = Constants.TITLE_ID;
			baseSearchSession.dwProcedureIndex = spIndex;
			baseSearchSession.ClientAddress = new XRLxnaddr();
			baseSearchSession.ClientAddress.ina = new byte[4]{0,0,0,0};
			baseSearchSession.ClientAddress.inaOnline = new byte[4]{0x07,0x08,0x09,0x0a};
			baseSearchSession.ClientAddress.wPortOnline = 0x0506;
			baseSearchSession.ClientAddress.abEnet = new byte[6]{0x01,0x02,0x03,0x04,0x05,0x06};
//			baseSearchSession.ClientAddress.abOnline = new byte[20]{0x08,0x08,0x08,0x08,0x08,
//															   0x06,0x07,0x08,0x09,0x0a,
//															   0x0b,0x0c,0x0d,0x0e,0x0f,
//															   0x10,0x11,0x12,0x13,0x14};
			 baseSearchSession.ClientAddress.abOnline = new SGADDR(CSGInfo.ClientType.Xbox).toByteArray();
			this.ServiceId = XOService.Matchmaking;
		}

		/// <summary>
		/// append search parameters at the end of search requests
		/// </summary>
		/// <param name="Params"></param>
		public void AddParams(XRLAttribParam[] Params)
		{
			// add searchParamsOffsets to the total length
			this.baseSearchSession.dwMessageLength += (uint)Params.Length * 4;

			// then add search parameters
			XRLIntParam		intTemp;
			XRLStringParam	stringTemp;
			XRLBlobParam	blobTemp;
			uint	dwNumParams = (uint)Params.Length;
			this.searchParamsOffsetsLen = dwNumParams;
			this.searchParamsOffsets = new uint[dwNumParams];
			this.searchParams = new XRLAttribParam[dwNumParams];
			this.searchParamsOffsets[0] = Constants.SIZEBASESEARCH + dwNumParams * 4;
			
			for(int i = 0; i < dwNumParams; i++)
			{
				if((intTemp = Params[i].aValue as XRLIntParam) != null)
				{
					this.baseSearchSession.dwMessageLength += 4+8;
					this.searchParams[i] = new XRLAttribParam(Constants.X_ATTRIBUTE_DATATYPE_INTEGER,new XRLIntParam(intTemp.intValue));
					if(i != (dwNumParams-1))
						this.searchParamsOffsets[i+1] = this.searchParamsOffsets[i]+4+8;
				}
				else if((stringTemp = Params[i].aValue as XRLStringParam) != null)
				{
					this.searchParams[i] = new XRLAttribParam(Constants.X_ATTRIBUTE_DATATYPE_STRING,new XRLStringParam(stringTemp.strValue));
					if(i != (dwNumParams-1))
						this.searchParamsOffsets[i+1] = this.searchParamsOffsets[i]+4+2+stringTemp.strValueLen;
					// update total message length
					this.baseSearchSession.dwMessageLength += (uint)(4+2+stringTemp.strValueLen);
				}
				else if((blobTemp = Params[i].aValue as XRLBlobParam) != null)
				{
					this.searchParams[i] = new XRLAttribParam(Constants.X_ATTRIBUTE_DATATYPE_BLOB,new XRLBlobParam(blobTemp.blob));
					if(i != (dwNumParams-1))
						this.searchParamsOffsets[i+1] = this.searchParamsOffsets[i]+4+2+blobTemp.blobLen;
					// update total message length
					this.baseSearchSession.dwMessageLength += (uint)(4+2+blobTemp.blobLen);
				}
				else if(Params[i].aValue as XRLNullParam != null)
				{
					this.searchParams[i] = new XRLAttribParam(Constants.X_ATTRIBUTE_DATATYPE_NULL,new XRLNullParam());
					if( i != (dwNumParams-1))
						this.searchParamsOffsets[i+1] = this.searchParamsOffsets[i]+4;
					// update total message length
					this.baseSearchSession.dwMessageLength += 4;
				}
			}
		}
		/// <summary>
		/// send searchSession http request to match front door and get response
		/// This one assumes nothing about search results. i.e. it works for both
		/// returned session with and without attributes.
		/// So it can be used by both functional and stress tests
		/// </summary>
		/// <param name="sServer">matchmaking front door</param>
		/// <param name="Response">search result</param>
		/// <returns></returns>
		public bool Execute(IPEndPoint sServer, out XRLSearchResults Response)
		{
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool uRet = false;
			bool bRet=InternalExecute(sServer,reqStream);

			Response = null;
			if( bRet )
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
				{
					Response = new XRLSearchResults();
					MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
					// searchResults could be zero
					if(xAct.ResponseContents.Length != 0)
						Response.ReadStream(respBuff);
					else
						Response = null;
					uRet = true;
				}
			}
			return uRet;
		}
		/// <summary>
		/// For stress test, we don't care what's being returned in the search results
		/// </summary>
		/// <param name="sServer"></param>
		/// <param name="Response"></param>
		/// <returns></returns>
		public bool Execute(bool stress, IPEndPoint sServer, out XRLSearchResults Response)
		{
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool uRet = false;
			bool bRet=InternalExecute(sServer,reqStream);

			Response = null;
			if( bRet )
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
				{
					uRet = true;
					if(stress == false)
					{
						Response = new XRLSearchResults();
						MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
						// searchResults could be zero
						if(xAct.ResponseContents.Length != 0)
							Response.ReadStream(respBuff);
						else
							Response = null;
					}
				}
			}
			return uRet;
		}
		/// <summary>
		/// send searchSession http request to matchmaking front door and get results back
		/// This one is used by functional test to check search results' details.
		/// </summary>
		/// <param name="sServer">matchmaking front door</param>
		/// <param name="dwExpectedNumResults">expected number of sessions in the searchResults</param>
		/// <param name="ExpectedAttribs">expected number of attributes in the returned session</param>
		/// <param name="Response">actual response got back from match servers</param>
		/// <returns></returns>
		public bool Execute(IPEndPoint sServer, uint dwExpectedNumResults,WireData []ExpectedAttribs, out XRLSearchResults Response)
		{
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool uRet = false;
			bool bRet=InternalExecute(sServer,reqStream);

			Response = null;
			if( bRet )
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
				{
					Response = new XRLSearchResults();
					Response.results = new XRLSingleSearchResult[dwExpectedNumResults];
					MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
					// searchResults could be zero
					if(xAct.ResponseContents.Length != 0)
					{
						for(int j = 0; j < Response.results.Length; j++)
						{
							Response.results[j] = new XRLSingleSearchResult();
							Response.results[j].Attribs = new XRLAttribParam[ExpectedAttribs.Length];
							for(int i = 0; i < ExpectedAttribs.Length; i++)
							{
								if((ExpectedAttribs[i] as XRLIntParam) != null)
								{
									Response.results[j].Attribs[i] = new XRLAttribParam(Constants.X_ATTRIBUTE_DATATYPE_INTEGER,
																						new XRLIntParam());
								}
								else if((ExpectedAttribs[i] as XRLStringParam) != null)
								{
									Response.results[j].Attribs[i] = new XRLAttribParam(Constants.X_ATTRIBUTE_DATATYPE_STRING,
																						new XRLStringParam());
								}
								else if((ExpectedAttribs[i] as XRLBlobParam) != null)
								{
									Response.results[j].Attribs[i] = new XRLAttribParam(Constants.X_ATTRIBUTE_DATATYPE_BLOB,
																						new XRLBlobParam());
								}
								else if((ExpectedAttribs[i] as XRLNullParam) != null)
								{
									Response.results[j].Attribs[i] = new XRLAttribParam(Constants.X_ATTRIBUTE_DATATYPE_NULL,
																						new XRLNullParam());
								}
							}
						}
						Response.ReadStream(respBuff);
					}
					else
						Response = null;
					uRet = true;
				}
			}
			return uRet;
		}
	}

	/// <summary>
	/// counterPart of XMATCH_SEARCH_RESULT
	/// </summary>
	public class XRLSingleSearchResult : WireData
	{
		public	uint		dwResultLength;
		[XRLPayloadFld(ArraySize=8)]
		public	byte[]		SessionID;
		public	XRLxnaddr	HostAddress;
		[XRLPayloadFld(ArraySize=16)]
		public	byte[]		KeyExchangeKey;
		public	uint		dwPublicOpen;
		public	uint		dwPrivateOpen;
		public	uint		dwPublicFilled;
		public	uint		dwPrivateFilled;
		public	uint		AttribOffsetsLen;	// dwNumAttributes
		public	uint[]		AttribOffsets;
		[WireInfo(SizeParam="AttribOffsetsLen")]
		public  XRLAttribParam[] Attribs;
	}

	/// <summary>
	/// XMATCH_SEARCHRESULT_HEADER + sessions returned
	/// </summary>
	public class XRLSearchResults : XRLPayload
	{
		public	uint				dwMessageLength;
		public	ushort				resultsLen;	// nNumSearchResults
		public	ushort				fFlags;
		public	uint				dwLoggingThreshold;
		public	XRLSingleSearchResult[]	results;
	}
}
