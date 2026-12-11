using System;
using System.Collections;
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
    /// <summary>
    /// Since WireData doesn't support inheritance (it doesn't serialize parent class's fields),
    /// Instead of inheriting from XRLCreateUpdateSession, we create a wrapper of that
    /// </summary>
    public class XRL2CreateUpdateSession : XRLPayload
    {
        public XRLCreateUpdateSession	baseCreateUpdate;
        [WireInfo(Serialize = false)]
        private CSGInfo.ClientType _clientType = CSGInfo.ClientType.Xenon;
        public CSGInfo.ClientType ClientType
        {
            get
            {
                return _clientType;
            }
        }

        protected override string GetServiceName()
        {
            return "/xmatch/xmatchhost2.ashx";
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            baseCreateUpdate.WriteStream(binaryWriter);
        }

        //set the underlying baseCreateUpdate requests to have some good basic structures.
        private void InitializeXenonBaseCreateUpdate() {
            baseCreateUpdate = new XRLCreateUpdateSession();
            baseCreateUpdate.baseSession.HostAddress.abOnline = new SGADDR(CSGInfo.ClientType.Xenon).toByteArray();  
            baseCreateUpdate.baseSession.dwTitleID = Constants.XENON_TITLE;
        }

        /// <summary>
        /// create session with 9 mandatory session attributes.
        /// </summary>
        public XRL2CreateUpdateSession()
        {
            InitializeXenonBaseCreateUpdate();

            XRLXeAttribParam	[]		Attribs = new XRLXeAttribParam[9];
            Attribs[0] = new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAME_TYPE,new XRLXeIntValue(Constants.X_ATTRIBUTE_GAME_TYPE_RANKED));
            Attribs[1] = new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAME_MODE, new XRLXeIntValue(Constants.CONTEXT_GAME_MODE_MODEA));
            Attribs[2] = new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAMER_ZONE,new XRLXeIntValue(Constants.XENON_TEST_DEFAULT_GAMER_ZONE));
            Attribs[3] = new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAMER_COUNTRY, new XRLXeIntValue(Constants.XENON_TEST_DEFAULT_GAMER_COUNTRY));
            Attribs[4] = new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAMER_LANGUAGE,new XRLXeIntValue(Constants.XENON_TEST_DEFAULT_GAMER_LANG));
            Attribs[5] = new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAMER_RATING, new XRLXeFloatValue(Constants.XENON_TEST_DEFAULT_GAMER_RATING));
            Attribs[6] = new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAMER_MU,new XRLXeDoubleValue(Constants.XENON_TEST_DEFAULT_GAMER_MU));
            Attribs[7] = new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAMER_SIGMA, new XRLXeDoubleValue(Constants.XENON_TEST_DEFAULT_GAMER_SIGMA));
            Attribs[8] = new XRLXeAttribParam(Constants.X_ATTRIBUTE_HOST_NAME, new XRLXeStringValue("newmom\0"));
//            Attribs[9] = new XRLXeAttribParam(Constants.X_ATTRIBUTE_PLATFORM_TYPE, new XRLXeIntValue(1)); //1==Xenon
//            Attribs[10] = new XRLXeAttribParam(Constants.X_ATTRIBUTE_PLATFORM_LOCK, new XRLXeIntValue(0)); //0==can
                                                                                                          //be crossplatform

            this.AddAttribs(Attribs);

            this.ServiceId = XOService.Matchmaking;
        }

        /// <summary>
        /// create session with provided attributes: this might or might not have the above 8 default attribs
        /// </summary>
        public XRL2CreateUpdateSession(XRLXeAttribParam[] Attribs)
        {
            InitializeXenonBaseCreateUpdate();

            this.AddAttribs(Attribs);

            this.ServiceId = XOService.Matchmaking;
        }

        /// <summary>
        /// update session constructor
        /// </summary>
        public XRL2CreateUpdateSession(byte [] sessID)
        {
            InitializeXenonBaseCreateUpdate();

            Array.Copy(sessID,baseCreateUpdate.baseSession.SessionID,8);

            this.ServiceId = XOService.Matchmaking;
        }

        //Change this create so it appears to come from a different platform.
        public void SetToPlatform(CSGInfo.ClientType platformType) {
            baseCreateUpdate.baseSession.HostAddress.abOnline = new SGADDR(platformType).toByteArray();
        }

        public void AddAttrib(XRLXeAttribParam attrib)
        {
            XRLXeAttribParam[] attribs = new XRLXeAttribParam[1];
            attribs[0] = attrib;
            AddAttribs(attribs);
        }

        public void AddAttribs(XRLXeAttribParam[] attribs)
        {
            if ((attribs == null) || (attribs.Length == 0))
            {
                return;
            }

            uint	dwExistingAttribs = this.baseCreateUpdate.AttribOffsetsLen;
            uint	dwNewAttribs = (uint)attribs.Length;

            uint	dwTotalAttribs = this.baseCreateUpdate.AttribOffsetsLen = dwNewAttribs + dwExistingAttribs;
	
            XRLXeAttribParam [] fullAttribs = new XRLXeAttribParam[dwTotalAttribs];
            for (uint i = 0; i < dwExistingAttribs; i++)
            {
                fullAttribs[i] = (XRLXeAttribParam)this.baseCreateUpdate.Attribs[i];
            }
            for (uint i = dwExistingAttribs, j = 0; i < dwTotalAttribs; i++, j++)
            {
                fullAttribs[i] = attribs[j];
            }
            this.baseCreateUpdate.AttribOffsets = new uint[dwTotalAttribs];
            this.baseCreateUpdate.Attribs = new XrlAttributeBase[dwTotalAttribs];
            this.baseCreateUpdate.AttribOffsets[0] = Constants.SIZEBASESESSION + dwTotalAttribs * 4;
            this.baseCreateUpdate.baseSession.dwMessageLength = Constants.SIZEBASESESSION + dwTotalAttribs*4;

            XRLXeIntValue		intTemp;
            XRLXeFloatValue		fTemp;
            XRLXeDoubleValue	doubleTemp;
            XRLXeDateTimeValue	dateTemp;
            XRLXeStringValue	stringTemp;
            XRLXeNullValue		nullTemp;

            for(uint i = 0; i < dwTotalAttribs; i++)
            {
                if((nullTemp = fullAttribs[i].aValue as XRLXeNullValue) != null)
                {
                    this.baseCreateUpdate.baseSession.dwMessageLength += 4;
                    this.baseCreateUpdate.Attribs[i] = new XRLXeAttribParam(fullAttribs[i].attribParamID,nullTemp);
                    if(i != (dwTotalAttribs-1))
                        this.baseCreateUpdate.AttribOffsets[i+1] = this.baseCreateUpdate.AttribOffsets[i]+4;
                }
                if((intTemp = fullAttribs[i].aValue as XRLXeIntValue) != null)
                {
                    this.baseCreateUpdate.baseSession.dwMessageLength += 4+8;
                    this.baseCreateUpdate.Attribs[i] = new XRLXeAttribParam(fullAttribs[i].attribParamID,intTemp);
                    if(i != (dwTotalAttribs-1))
                        this.baseCreateUpdate.AttribOffsets[i+1] = this.baseCreateUpdate.AttribOffsets[i]+4+8;
                }
                else if((stringTemp = fullAttribs[i].aValue as XRLXeStringValue) != null)
                {
                    this.baseCreateUpdate.Attribs[i] = new XRLXeAttribParam(fullAttribs[i].attribParamID,stringTemp);
                    if(i != (dwTotalAttribs-1))
                        this.baseCreateUpdate.AttribOffsets[i+1] = this.baseCreateUpdate.AttribOffsets[i]+4+2+stringTemp.strValueLen;
                    // update total message length
                    this.baseCreateUpdate.baseSession.dwMessageLength += (uint)(4+2+stringTemp.strValueLen);
                }
                else if ((fTemp = fullAttribs[i].aValue as XRLXeFloatValue) != null)
                {
                    this.baseCreateUpdate.baseSession.dwMessageLength += 4+8;
                    this.baseCreateUpdate.Attribs[i] = new XRLXeAttribParam(fullAttribs[i].attribParamID,fTemp);
                    if(i != (dwTotalAttribs-1))
                        this.baseCreateUpdate.AttribOffsets[i+1] = this.baseCreateUpdate.AttribOffsets[i]+4+8;
                }
                else if ((doubleTemp = fullAttribs[i].aValue as XRLXeDoubleValue) != null)
                {
                    this.baseCreateUpdate.baseSession.dwMessageLength += 4+8;
                    this.baseCreateUpdate.Attribs[i] = new XRLXeAttribParam(fullAttribs[i].attribParamID,doubleTemp);
                    if(i != (dwTotalAttribs-1))
                        this.baseCreateUpdate.AttribOffsets[i+1] = this.baseCreateUpdate.AttribOffsets[i]+4+8;
                }
                else if ((dateTemp = fullAttribs[i].aValue as XRLXeDateTimeValue) != null)
                {
                    this.baseCreateUpdate.baseSession.dwMessageLength += 4+8;
                    this.baseCreateUpdate.Attribs[i] = new XRLXeAttribParam(fullAttribs[i].attribParamID,dateTemp);
                    if(i != (dwTotalAttribs-1))
                        this.baseCreateUpdate.AttribOffsets[i+1] = this.baseCreateUpdate.AttribOffsets[i]+4+8;
                }
            }
        }

            
        /// <summary>
        /// Fills in the given XRLXeAttribParam with the value of the current one, if it exists.
        /// Leaves it unchanged otherwise.
        /// </summary>
        /// <param name="attribToFind">An XRLXeAttribParam to look for, and fill with the value.</param>
        public void RetrieveCurrentValue(XRLXeAttribParam attribToFill) {
            XRLXeAttribParam currentAttrib = FindAttrib(attribToFill);
            if (currentAttrib != null) {
                attribToFill.aValue = (XRLXeAttribParamValue)currentAttrib.aValue.DeepClone();
            }
        }

        /// <summary>
        /// Find a single attribute with the given parameter.  Does not use the passed-in value of
        /// that attribute.
        /// </summary>
        /// <param name="attribToFind">An XRLXeAttribParam to look for</param>
        /// <returns>A handle to the XRLXeAttribParam that currently exists and matches the name of the
        /// passed-in attribute.  Think before assigning to this!  Returns null if none is found.</returns>
        private XRLXeAttribParam FindAttrib(XRLXeAttribParam attribToFind) {
            foreach (XRLXeAttribParam currentAttrib in baseCreateUpdate.Attribs) {
                if (attribToFind.attribParamID == currentAttrib.attribParamID) {
                    if (attribToFind.GetType() != currentAttrib.GetType()) {
                        throw new Exception("AttributeID: " + attribToFind.attribParamID.ToString("x") +
                                            " does not match type in input: " + currentAttrib.GetType().Name);
                    }
                    return currentAttrib;
                }
            }
            return null;
        }
            
        /// <summary>
        /// Updates a single attribute.  Unlike UpdateAttribs(), the attribute must be found in the
        /// base attribs array
        /// </summary>
        /// <param name="updateAttrib"></param>
        public void UpdateAttrib(XRLXeAttribParam targetAttrib)
        {
            if (targetAttrib == null)
            {
                return;
            }

            XRLXeAttribParam currentAttrib = FindAttrib(targetAttrib);
            if (currentAttrib != null) 
            {
                currentAttrib.aValue = (XRLXeAttribParamValue)targetAttrib.aValue.DeepClone();
            } 
            else 
            {
                throw new ArgumentException("Attribute ID 0x" + targetAttrib.attribParamID.ToString("X") +
                                            " not found.", "targetAttrib");
            }
            
            MatchUtil.CalculateOffsets(
                Constants.SIZEBASESESSION,
                baseCreateUpdate.Attribs,
                out baseCreateUpdate.AttribOffsets,
                out baseCreateUpdate.baseSession.dwMessageLength);
        }
            
        public void UpdateAttribs(XRLXeAttribParam[] attribs)
        {
            if(attribs == null)
            {
                return;
            }

            ArrayList newAttribs = new ArrayList();
            XRLXeAttribParam addParam;

            foreach(XRLXeAttribParam attr in attribs)
            {
                addParam = attr;

                // Look for an existing parameter to use (update its value if found first)
                foreach(XRLXeAttribParam current in baseCreateUpdate.Attribs)
                {
                    if(attr.attribParamID == current.attribParamID)
                    {
                        if(attr.GetType() != current.GetType())
                        {
                            throw new Exception("AttributeID: " + current.attribParamID.ToString("x") + 
                                                " does not match type in input: " + attr.GetType().Name);
                        }
                        current.aValue = (XRLXeAttribParamValue)attr.aValue.DeepClone();
                        addParam = current;
                        break;
                    }
                }

                newAttribs.Add(addParam);
            }

            XRLXeAttribParam []attrs = (XRLXeAttribParam[])newAttribs.ToArray(typeof(XRLXeAttribParam));
            MatchUtil.CalculateOffsets(
                Constants.SIZEBASESESSION, 
                attrs, 
                out baseCreateUpdate.AttribOffsets, 
                out baseCreateUpdate.baseSession.dwMessageLength);
            baseCreateUpdate.AttribOffsetsLen = (uint)baseCreateUpdate.AttribOffsets.Length;
            baseCreateUpdate.Attribs = attrs;
        }

        public void RemoveAttrib(XRLXeAttribParam targetAttrib)
        {
            if (targetAttrib == null)
            {
                return;
            }

            ArrayList newAttribs = new ArrayList();
            XRLXeAttribParam addParam;

            bool found = false;
            // Look for an existing parameter to use (update it's value if found first)
            foreach (XRLXeAttribParam currentAttrib in baseCreateUpdate.Attribs)
            {
                addParam = currentAttrib;
                if (targetAttrib.attribParamID == currentAttrib.attribParamID)
                {
                    if (targetAttrib.GetType() != currentAttrib.GetType())
                    {
                        throw new Exception("AttributeID: " + currentAttrib.attribParamID.ToString("x") +
                                            " does not match type in input: " + targetAttrib.GetType().Name);
                    }
                    found = true;
                    continue;
                }
                newAttribs.Add(addParam);
            }
            if (!found)
            {
                throw new ArgumentException("Attribute ID 0x" + targetAttrib.attribParamID.ToString("X") +
                                            " not found.", "targetAttrib");
            }

            XRLXeAttribParam[] attrs = (XRLXeAttribParam[])newAttribs.ToArray(typeof(XRLXeAttribParam));
            MatchUtil.CalculateOffsets(
                Constants.SIZEBASESESSION,
                attrs,
                out baseCreateUpdate.AttribOffsets,
                out baseCreateUpdate.baseSession.dwMessageLength);
            baseCreateUpdate.AttribOffsetsLen = (uint)baseCreateUpdate.AttribOffsets.Length;
            baseCreateUpdate.Attribs = attrs;
        }

        public void CopySGInfoFrom(XRL2CreateUpdateSession src)
        {
            ManualPopulateSlot();
            Slot = src.Slot.ShallowClone();
            baseCreateUpdate.baseSession.HostAddress =
                (XRLxnaddr)src.baseCreateUpdate.baseSession.HostAddress.DeepClone();
        }

        public void SetClientType(CSGInfo.ClientType clientType)
        {
            _clientType = clientType;
            SGADDR sgAddr = new SGADDR(baseCreateUpdate.baseSession.HostAddress.abOnline);
            sgAddr.qwXboxID = MatchUtil.RandomGen.GenerateRandomMachineId(clientType);
            baseCreateUpdate.baseSession.HostAddress.abOnline = sgAddr.toByteArray();
        }

        /// <summary>
        /// send createSession requests
        /// </summary>
        /// <param name="sServer"></param>
        /// <param name="Response"></param>
        /// <returns></returns>
        public bool Execute(IPEndPoint sServer, out XRLSessionInfo Response)
        {
            MatchUtil.SetSGInfo(this, _clientType, baseCreateUpdate.baseSession.dwTitleID, 
                                baseCreateUpdate.baseSession.HostAddress);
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
        /// Send CreateSession requests asynchronously.
        /// </summary>
        /// <param name="sServer"></param>
        /// <returns></returns>
        public IAsyncResult BeginExecute(IPEndPoint sServer, AsyncCallback callback)
        {
            MatchUtil.SetSGInfo(this, _clientType, baseCreateUpdate.baseSession.dwTitleID, 
                                baseCreateUpdate.baseSession.HostAddress);
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            return BeginInternalExecute(sServer,reqStream, callback);
        }

        //For creates, read the XRLSessionInfo out of the response buffer.
        public bool EndExecute(IAsyncResult ar, out XRLSessionInfo Response)
        {
            bool uRet = false;
            Response = null;
            bool bRet = EndInternalExecute(ar);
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

        //For updates, and callers that don't care about responses, read nothing back.
        public bool EndExecute(IAsyncResult ar)
        {
            bool uRet = false;
            bool bRet = EndInternalExecute(ar);
            if( bRet )
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    uRet = true;
                }
            }
            return uRet;
        }


        /// <summary>
        /// send updateSession requests
        /// </summary>
        /// <param name="sServer"></param>
        /// <returns></returns>
        public override bool Execute(IPEndPoint sServer)
        {
            MatchUtil.SetSGInfo(this, _clientType, baseCreateUpdate.baseSession.dwTitleID,
                                baseCreateUpdate.baseSession.HostAddress);
            MemoryStream reqStream = new MemoryStream(512);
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

        // this function assumes that 1. only one session returned
        // 2. no addtional attributes returned along with the session and
        // 3. this is called relatively soon after a create/update(it may advance closer to expiration date)
        public bool Verify(XRL2SearchResults searchRes, bool ranked)
        {
            long	expDate = DateTime.UtcNow.AddHours(24).ToFileTime();
            byte	expected_isavailable = 0;
            if(this.baseCreateUpdate.baseSession.dwPublicOpen > 0)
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
            if(!searchRes.results[0].HostAddress.compare(this.baseCreateUpdate.baseSession.HostAddress))
            {
                Global.RO.Warn("hostAddress in the searchResult is not the one sent in the create Request");
                return false;
            }
            if(searchRes.results[0].dwPrivateOpen != this.baseCreateUpdate.baseSession.dwPrivateOpen)
            {
                Global.RO.Warn("dwPrivateOpen in the searchResult is not the one sent in the createSession request");
                return false;
            }
            if(searchRes.results[0].dwPrivateFilled != this.baseCreateUpdate.baseSession.dwPrivateFilled)
            {
                Global.RO.Warn("dwPrivateFilled in the searchResult is not the one sent in the createSession request");
                return false;
            }
            if(searchRes.results[0].dwPublicFilled != this.baseCreateUpdate.baseSession.dwPublicFilled)
            {
                Global.RO.Warn("dwPublicFilled in the searchResult is not the one sent in the createSession request");
                return false;
            }
            if(searchRes.results[0].dwPublicOpen != this.baseCreateUpdate.baseSession.dwPublicOpen)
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
            uint	titleID = this.baseCreateUpdate.baseSession.dwTitleID;
            string	hexTitleID = "0x"+titleID.ToString("X");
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
            // in xenon, we might not have title tables created across all servers, 
            // instead, we will only have title tables created in the actual servers that they live
//            string		[]	dbList = Constants.getDBListForTitle(titleID);
            //no attributes returned, so we can only check on the server that the ID points o.
            string dbList = MatchUtil.FindServerForSession(new MatchSession(titleID, searchRes.results[0]), true);
            if(dbList == "")
            {
                Global.RO.Warn("Can't find the title in the npdb");
                return false;
            }

            string myQuery = "Query not set";

            string server = dbList;
            { //connect to server
                found = false;
                // connect to the db
                string myConnStr = "Data Source=" + server + ";Database=xmatch;Trusted_Connection=true";
                SqlConnection	mySqlConn;
                mySqlConn =  new SqlConnection(myConnStr);
                // get the row according to bi_session_id
                if(ranked)
                    myQuery = @"SELECT s.i_sg_ip, s.b_box_id, s.dt_session_expiration,s.ti_is_available
    FROM dbo.t_match_sessions_" + hexTitleID + @"_ranked s
    WHERE s.bi_session_id=" + lSessID;
                else //standard
                    myQuery = @"SELECT s.i_sg_ip, s.b_box_id, s.dt_session_expiration,s.ti_is_available
    FROM dbo.t_match_sessions_" + hexTitleID + @"_standard s
    WHERE s.bi_session_id=" + lSessID;

                SqlCommand		myCommand = new SqlCommand(myQuery, mySqlConn);
                myCommand.Connection.Open();
                SqlDataReader	myReader = myCommand.ExecuteReader();
                while (myReader.Read())
                {
                    found = true;
                    r_sgip = IPAddress.NetworkToHostOrder(myReader.GetInt32(0));
                    myReader.GetBytes(1,0,r_boxid,0,8);
                    // The datetime we get back from the DB is UTC, regardless of whether the DB server thinks it's in that timezone.
                    // ToFileTime() assumes that it's a local time, which screws things up.  ToFileTimeUtc() assumes that it's
                    // a UTC time, which is correct... but I'd rather explictly set the kind.
                    r_ExpirationDate = DateTime.SpecifyKind(myReader.GetDateTime(2), DateTimeKind.Utc).ToFileTimeUtc();
                    r_isavailable = myReader.GetByte(3);
                }
                myReader.Close();
                myCommand.Connection.Close();
            }

            if (!found)
            {
                Global.RO.Warn("Did not find session using query:\r\n" + myQuery);
                return false;
            }
            for(int i = 3; i >= 0 ; i--)
            {
                expectedSgIp <<= 8;
                expectedSgIp += this.baseCreateUpdate.baseSession.HostAddress.abOnline[i];
            }
            for(int i = 4; i < 12; i++)
                expectedBoxID[i-4] = this.baseCreateUpdate.baseSession.HostAddress.abOnline[i];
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
}
 
