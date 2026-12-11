using System;
using System.Net;
using System.Data.SqlClient;
using System.IO;
using System.Text;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.FakeSG;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Matchmaking
{
    public abstract class XrlAttributeBase : WireData
    {
        public abstract uint CalculateSize();
    }

	/// <summary>
	/// int attribute when creating or updating a session
	/// </summary>
    public class XRLIntAttribute : XrlAttributeBase
	{
		public uint		AttributeID;
		public long		intValue;
		/// <summary>
		/// XRLIntAttribute constructor
		/// </summary>
		/// <param name="attribID"></param>
		/// <param name="attribValue"></param>
		public XRLIntAttribute(uint attribID, long attribValue)
		{
			AttributeID = attribID;
			intValue = attribValue;
		}

        public override uint CalculateSize()
        {
            return (uint)4 + 8;
        }
	}
	/// <summary>
	/// string attribute when creating or updateing a session
	/// </summary>
    public class XRLStringAttribute : XrlAttributeBase
	{
		public uint		AttributeID;
		public ushort	strValueLen;
		public string	strValue;
		/// <summary>
		/// XRLStringAttribute constructor
		/// </summary>
		/// <param name="attribID"></param>
		/// <param name="attribValue"></param>
		public XRLStringAttribute(uint attribID, string	attribValue)
		{
			AttributeID = attribID;
			strValue = attribValue;
			strValueLen = (ushort)attribValue.Length;
		}

        public override uint CalculateSize()
        {
            return (uint)4 + 2 + strValueLen;
        }
	}
	/// <summary>
	/// blob attribute when creating or updating a session
	/// </summary>
    public class XRLBlobAttribute : XrlAttributeBase
	{
		public uint		AttributeID;
		public ushort	blobLen;
		public byte[]	blob;
		/// <summary>
		/// XRLBlobAttribute constructor
		/// </summary>
		/// <param name="attribID"></param>
		/// <param name="attribValue"></param>
		public XRLBlobAttribute(uint attribID, byte[] attribValue)
		{
			AttributeID = attribID;
			blobLen = (ushort)attribValue.Length;
			blob = new byte[blobLen];
			Array.Copy(attribValue,blob,blobLen);
		}

        public override uint CalculateSize()
        {
            return (uint)4 + 2 + blobLen;
        }
	}

	/// <summary>
	/// basic fields of createSession request
	/// </summary>
	public class XRLBaseSession : WireData, IDeepCloneable
	{
		public uint			dwMessageLength;
		// default is to create "online xbox hosted session"
		// the NAT type of the host is "open" 1001
		[XRLPayloadFld(ArraySize=8)]
		public byte[]		SessionID = {0x90,0,0,0,0,0,0,0};
		public uint			dwTitleID;
		public XRLxnaddr	HostAddress;
		public uint			dwPublicOpen;
		public uint			dwPrivateOpen;
		public uint			dwPublicFilled;
		public uint			dwPrivateFilled;

		public override void WriteStream(BinaryWriter binaryWriter)
		{
			binaryWriter.Write(dwMessageLength);
			binaryWriter.Write(SessionID);
			binaryWriter.Write(dwTitleID);
			HostAddress.WriteStream(binaryWriter);
			binaryWriter.Write(dwPublicOpen);
			binaryWriter.Write(dwPrivateOpen);
			binaryWriter.Write(dwPublicFilled);
			binaryWriter.Write(dwPrivateFilled);
		}

		public object DeepClone()
		{
			// Start with a shallow clone to avoid WireData::.ctor
			XRLBaseSession clone = (XRLBaseSession)this.MemberwiseClone();
			// Array of value types, built-in shallow clone is fine
			clone.SessionID = (byte[])this.SessionID.Clone();
			clone.HostAddress = (XRLxnaddr)this.HostAddress.DeepClone();
			return(clone);
		}
	}

	/// <summary>
	/// counterPart of XMATCH_SESSION
	/// </summary>
    public class XRLCreateUpdateSession : XRLPayload
	{
		public XRLBaseSession		baseSession;
		public uint					AttribOffsetsLen = 0;			//dwNumAttributes
		public uint[]				AttribOffsets = new uint[0];	// an array of attributes offset
		[WireInfo(SizeParam="AttribOffsetsLen")]
        public XrlAttributeBase[] Attribs = new XrlAttributeBase[0];	// attrib can be XRLIntAttribute/XRLStringAttribute/XRLBlobAttribute

		public override void WriteStream(BinaryWriter binaryWriter)
		{
			baseSession.WriteStream(binaryWriter);
			if (AttribOffsets != null)
			{
                //Removed: this breaks negative testing
				//AttribOffsetsLen = (uint)AttribOffsets.Length;
				binaryWriter.Write(AttribOffsetsLen);
                for (int i = 0; i < AttribOffsets.Length; i++)
				{
					binaryWriter.Write(AttribOffsets[i]);
				}
				for (int i = 0; i < Attribs.Length; i++)
				{
					Attribs[i].WriteStream(binaryWriter);
				}
			}
			else
			{
				binaryWriter.Write(AttribOffsetsLen);
			}
		}

		protected override string GetServiceName()
		{
			return "/xmatch/xmatchhost.srf";
		}

		/// <summary>
		/// default constructor
		/// </summary>
		public XRLCreateUpdateSession()
		{
			baseSession = new XRLBaseSession();
			baseSession.dwMessageLength = Constants.SIZEBASESESSION;
			baseSession.dwPrivateFilled = 0;
			baseSession.dwPrivateOpen = 8;
			baseSession.dwPublicFilled = 0;
			baseSession.dwPublicOpen = 8;
			baseSession.dwTitleID = Constants.TITLE_ID;
			baseSession.HostAddress = new XRLxnaddr();
			baseSession.HostAddress.ina = new byte[4]{0,0,0,0};
			baseSession.HostAddress.inaOnline = new byte[4]{0x01,0x02,0x03,0x04};
			baseSession.HostAddress.wPortOnline = 0x0506;
			baseSession.HostAddress.abEnet = new byte[6]{0x01,0x02,0x03,0x04,0x05,0x06};
                        //set to an Xbox1 session
//                        baseSession.HostAddress.abOnline = new SGADDR(CSGInfo.ClientType.Xbox).toByteArray();
                        //for now, create Xenon sessions.  Later, don't set the hostaddress at all,
                        //because we will never create this except if it's under an XRL2CreateUpdateSession.
                        baseSession.HostAddress.abOnline = new SGADDR(CSGInfo.ClientType.Xenon).toByteArray();
			this.ServiceId = XOService.Matchmaking;
		}

		public override byte[] GenerateHttpHeader(IPEndPoint sServer, MemoryStream reqStream)
		{
			if(this.CustomHeader == String.Empty)
				return base.GenerateHttpHeader(sServer, reqStream);
			else    // there is PUserAgent test case
			{
				byte[]			header;
				StringBuilder	sbURL;
				string			temp;
				sbURL = new StringBuilder();
				sbURL.Append( "POST " );
				sbURL.Append( GetServiceName() );
				sbURL.Append( " HTTP/1.0\r\n" );
				sbURL.Append( "Relja: true\r\n");  // This header was requested by SLamb to differentiate tools/tests and real clients
				sbURL.Append( "Host: "+sServer.ToString()+"\r\n");
				temp = sbURL.ToString();

				sbURL=new StringBuilder(temp);
				sbURL.Append( "Content-Type: xon/" + ((int)ServiceId).ToString("x")+"\r\n");
				sbURL.Append( CustomHeader );
				sbURL.Append( "Content-Length: " +  reqStream.Length+"\r\n\r\n");

				System.Text.ASCIIEncoding	AE=new System.Text.ASCIIEncoding();

				header=AE.GetBytes(sbURL.ToString());
				return header;
			}
		}

		/// <summary>
		/// send CreateSession requests to matchmaking front door
		/// </summary>
		/// <param name="sServer">matchmaking front door</param>
		/// <param name="Response">createSession response</param>
		/// <returns></returns>
		public bool Execute(IPEndPoint sServer, out XRLSessionInfo Response)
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
					Response = new XRLSessionInfo();
					MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
					Response.ReadStream(respBuff);
					uRet = true;
				}
			}
			return uRet;
		}
		/// <summary>
		/// send updateSession request to matchmaking front door
		/// </summary>
		/// <param name="sServer">matchmaking front door</param>
		/// <returns></returns>
		public override bool Execute(IPEndPoint sServer)
		{
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool uRet = false;
			bool bRet=InternalExecute(sServer,reqStream);

			if( bRet )
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
				{
					uRet = true;
				}
			}
			return uRet;
		}

        public void CopySGInfoFrom(XRLCreateUpdateSession src)
        {
            ManualPopulateSlot();
            Slot = src.Slot.ShallowClone();
            baseSession.HostAddress = (XRLxnaddr)src.baseSession.HostAddress.DeepClone();
        }

		/// <summary>
		/// append title attributes at the end of create/updateSession requests
		/// </summary>
		/// <param name="attribs"></param>
		public void AddAttribs(WireData[] attribs)
		{
			// update total message length first;
			this.baseSession.dwMessageLength += (uint)attribs.Length*4;

			// then add attributes
			XRLIntAttribute		intTemp;
			XRLStringAttribute	stringTemp;
			XRLBlobAttribute	blobTemp;
			uint	dwNumAttribs = (uint)attribs.Length;
			this.AttribOffsetsLen = dwNumAttribs;
			this.AttribOffsets = new uint[dwNumAttribs];
            this.Attribs = new XrlAttributeBase[dwNumAttribs];
			this.AttribOffsets[0] = Constants.SIZEBASESESSION + dwNumAttribs * 4;
			for(int i = 0; i < dwNumAttribs; i++)
			{
				if((intTemp = attribs[i] as XRLIntAttribute) != null)
				{
					this.baseSession.dwMessageLength += 4+8;
					this.Attribs[i] = new XRLIntAttribute(intTemp.AttributeID,intTemp.intValue);
					if(i != (dwNumAttribs-1))
						this.AttribOffsets[i+1] = this.AttribOffsets[i]+4+8;
				}
				else if((stringTemp = attribs[i] as XRLStringAttribute) != null)
				{
					this.Attribs[i] = new XRLStringAttribute(stringTemp.AttributeID,stringTemp.strValue);
					if(i != (dwNumAttribs-1))
						this.AttribOffsets[i+1] = this.AttribOffsets[i]+4+2+stringTemp.strValueLen;
					// update total message length
					this.baseSession.dwMessageLength += (uint)(4+2+stringTemp.strValueLen);
				}
				else if((blobTemp = attribs[i] as XRLBlobAttribute) != null)
				{
					this.Attribs[i] = new XRLBlobAttribute(blobTemp.AttributeID, blobTemp.blob);
					if(i != (dwNumAttribs-1))
						this.AttribOffsets[i+1] = this.AttribOffsets[i]+4+2+blobTemp.blobLen;
					// update total message length
					this.baseSession.dwMessageLength += (uint)(4+2+blobTemp.blobLen);
				}
			}
		}

        /// <summary>
		/// Change the attributes of a session object
		/// </summary>
		/// <param name="attribs"></param>
		public void SetAttribs(WireData[] attribs)
		{
            if(null == attribs)
            {
                return;
            }

			// Set the base message length
			this.baseSession.dwMessageLength = (uint)attribs.Length*4;

			// Then add attributes
			XRLIntAttribute		intTemp;
			XRLStringAttribute	stringTemp;
			XRLBlobAttribute	blobTemp;

			uint	dwNumAttribs = (uint)attribs.Length;
			this.AttribOffsetsLen = dwNumAttribs;
			this.AttribOffsets = new uint[dwNumAttribs];
            this.Attribs = new XrlAttributeBase[dwNumAttribs];
			this.AttribOffsets[0] = Constants.SIZEBASESESSION + dwNumAttribs * 4;

			for(int i = 0; i < dwNumAttribs; i++)
			{
				if((intTemp = attribs[i] as XRLIntAttribute) != null)
				{
					this.baseSession.dwMessageLength += 4+8;
					this.Attribs[i] = new XRLIntAttribute(intTemp.AttributeID,intTemp.intValue);
					if(i != (dwNumAttribs-1))
						this.AttribOffsets[i+1] = this.AttribOffsets[i]+4+8;
				}
				else if((stringTemp = attribs[i] as XRLStringAttribute) != null)
				{
					this.Attribs[i] = new XRLStringAttribute(stringTemp.AttributeID,stringTemp.strValue);
					if(i != (dwNumAttribs-1))
						this.AttribOffsets[i+1] = this.AttribOffsets[i]+4+2+stringTemp.strValueLen;
					// update total message length
					this.baseSession.dwMessageLength += (uint)(4+2+stringTemp.strValueLen);
				}
				else if((blobTemp = attribs[i] as XRLBlobAttribute) != null)
				{
					this.Attribs[i] = new XRLBlobAttribute(blobTemp.AttributeID, blobTemp.blob);
					if(i != (dwNumAttribs-1))
						this.AttribOffsets[i+1] = this.AttribOffsets[i]+4+2+blobTemp.blobLen;
					// update total message length
					this.baseSession.dwMessageLength += (uint)(4+2+blobTemp.blobLen);
				}
			}
        }

        /// <summary>
        /// append title attributes at the end of create/updateSession requests
        /// </summary>
        /// <param name="attribs"></param>
        public void AppendAttribs(XrlAttributeBase[] appendAttribs)
        {
            int attribCount = Attribs.Length + appendAttribs.Length;
            XrlAttributeBase[] combinedAttribs = new XrlAttributeBase[attribCount];

            for (int i = 0; i < Attribs.Length; i++)
            {
                combinedAttribs[i] = Attribs[i];
            }
            for (int i = 0; i < appendAttribs.Length; i++)
            {
                combinedAttribs[i + Attribs.Length] = appendAttribs[i];
            }
            Attribs = combinedAttribs;

            // Update the rest of the attribute related fields
            MatchUtil.CalculateOffsets(Constants.SIZEBASESESSION,
                Attribs,
                out AttribOffsets,
                out baseSession.dwMessageLength);
            AttribOffsetsLen = (uint)AttribOffsets.Length;
        }
	
        /// <summary> 
        /// Retrieve an attribute wiredata based on the ID
        /// </summary>
        /// <param name='attributeId'>Match AttributeID to retrieve</param>
        /// <returns>Attribute wiredata object or null if none exists</returns>
		public WireData GetAttribute(uint attributeId)
        {
            return MatchUtil.GetAttributeById(Attribs, attributeId);
        }

		// this function assumes that 1. only one session returned
		// 2. no addtional attributes returned along with the session
		public bool Verify(XRLSearchResults searchRes)
		{
			long	expDate = DateTime.UtcNow.AddHours(24).ToFileTime();
			byte	expected_isavailable = 0;
			if(this.baseSession.dwPublicOpen > 0)
				expected_isavailable = 1;
			/*******************************************************************
			 * The following checks columns that are returned in searchResults
			 *******************************************************************/
			uint expectedResultsLen = Constants.SIZEBASESEARCHRESULT+Constants.SIZESEARCHHEADER;
			if(searchRes.dwMessageLength != expectedResultsLen)
			{
				Global.RO.Warn("dwMessageLength in search Results is not wrong:"+searchRes.dwMessageLength);
				return false;
			}
			if(searchRes.resultsLen != 1)
			{
				Global.RO.Warn("resultsLen (nNumSearchResults) is not 1:"+searchRes.resultsLen);
				return false;
			}
			if(searchRes.results[0].dwResultLength != Constants.SIZEBASESEARCHRESULT)
			{
				Global.RO.Warn("dwResultLength in the searchResult is wrong:"+searchRes.results[0].dwResultLength);
				return false;
			}
			if(!searchRes.results[0].HostAddress.compare(this.baseSession.HostAddress))
			{
				Global.RO.Warn("hostAddress in the searchResult is not the one sent in the create Request");
				return false;
			}
			if(searchRes.results[0].dwPrivateOpen != this.baseSession.dwPrivateOpen)
			{
				Global.RO.Warn("dwPrivateOpen in the searchResult is not the one sent in the createSession request");
				return false;
			}
			if(searchRes.results[0].dwPrivateFilled != this.baseSession.dwPrivateFilled)
			{
				Global.RO.Warn("dwPrivateFilled in the searchResult is not the one sent in the createSession request");
				return false;
			}
			if(searchRes.results[0].dwPublicFilled != this.baseSession.dwPublicFilled)
			{
				Global.RO.Warn("dwPublicFilled in the searchResult is not the one sent in the createSession request");
				return false;
			}
			if(searchRes.results[0].dwPublicOpen != this.baseSession.dwPublicOpen)
			{
				Global.RO.Warn("dwPublicOpen in the searchResult is not the one sent in the createSession request");
				return false;
			}
			if(searchRes.results[0].AttribOffsetsLen != 0)
			{
				Global.RO.Warn("dwNumAttributes in the searchResult is not 0:"+searchRes.results[0].AttribOffsetsLen);
				return false;
			}
			/**************************************************************************
			 * The following send inquiries to db directly to check additional columns
			 * i_sg_ip,b_box_id,dt_session_expiration;ti_is_available
			 **************************************************************************/
			uint	titleID = this.baseSession.dwTitleID;
			bool	found = false;
			long	lSessID = 0;
			for(int i = 7; i >= 0; i--)
			{
				lSessID <<=8;
				lSessID += searchRes.results[0].SessionID[i];
			}
			int				r_sgip = 0, expectedSgIp = 0;
			byte[]			r_boxid = new byte[8], expectedBoxID = new byte[8];
			long			r_ExpirationDate = 0;
			byte			r_isavailable = 0;
			foreach (IPEndPoint server in Global.XEnv.GetInterface(Interface.xmatch))
			{
				found = false;
				// connect to the db
				string myConnStr = "Data Source=" +server.Address.ToString()+ @";Database=xmatch;" +
					"Trusted_Connection=true";
				SqlConnection	mySqlConn;
				mySqlConn =  new SqlConnection(myConnStr);
				// get the row according to bi_session_id
				string			myQuery = @"SELECT s.i_sg_ip, s.b_box_id, s.dt_session_expiration,
											s.ti_is_available
											FROM t_match_sessions_"+titleID+@" s
											WHERE s.bi_session_id=" + lSessID;
				SqlCommand		myCommand = new SqlCommand(myQuery, mySqlConn);
				myCommand.Connection.Open();
				SqlDataReader	myReader = myCommand.ExecuteReader();
				while (myReader.Read())
				{
					found = true;
					r_sgip = IPAddress.NetworkToHostOrder(myReader.GetInt32(0));
					myReader.GetBytes(1,0,r_boxid,0,8);
					r_ExpirationDate = myReader.GetDateTime(2).ToFileTime(); // The time is already in UTC, using ToFileTimeUtc would do a 2nd conversion
					r_isavailable = myReader.GetByte(3);
				}
				myReader.Close();
				myCommand.Connection.Close();
				if(found)
					break;
			}
			for(int i = 3; i >= 0 ; i--)
			{
				expectedSgIp <<= 8;
				expectedSgIp += this.baseSession.HostAddress.abOnline[i];
			}
			for(int i = 4; i < 12; i++)
				expectedBoxID[i-4] = this.baseSession.HostAddress.abOnline[i];
			if(found)
			{
				for(int i = 0; i < r_boxid.Length; i++)
					if(r_boxid[i] != expectedBoxID[i])
					{
						Global.RO.Warn("b_box_id is not set correctly");
						return false;
					}
				if(expectedSgIp != r_sgip)
				{
					Global.RO.Warn("i_sg_ip is not set correctly:"+r_sgip);
					return false;
				}
				if(r_isavailable != expected_isavailable)
				{
					Global.RO.Warn("ti_is_available is not set correctly:"+r_isavailable);
					return false;
				}
				// time difference is within 5 minute(300s) is tolerable
				if(((r_ExpirationDate > expDate) && ((r_ExpirationDate-expDate)/10000000>300)) // TODO: Allowing an additional hour of time skew until Testnet clocks are fixed, then should be 300
					||((r_ExpirationDate < expDate) && ((expDate-r_ExpirationDate)/10000000>300)))
				{
					Global.RO.Warn("The dt_expiration_time is not set correctly: (" + r_ExpirationDate.ToString() + ", " + expDate.ToString() + ")!");
					return false;
				}
			}
			return true;
		}
	}
	/// <summary>
	/// counterPart for XMATCH_SESSIONINFO
	/// </summary>
	public class XRLSessionInfo : XRLPayload
	{
		[XRLPayloadFld(ArraySize=8)]
		public byte[]		SessionID;
		[XRLPayloadFld(ArraySize=16)]
		public byte[]		KeyExchangeKey;
	}
}
