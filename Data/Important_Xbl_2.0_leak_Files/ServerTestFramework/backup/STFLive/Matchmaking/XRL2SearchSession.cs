using System;
using System.IO;
using System.Net;
using System.Text;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.FakeSG;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Matchmaking
{
    public class XRL2SearchSession : XRLPayload, IDeepCloneable
    {
        public	XRLBaseSearchSession	baseSearchSession;
        public	uint					searchParamsOffsetsLen;	//dwNumParameters
        public	uint[]					searchParamsOffsets;
        [WireInfo(SizeParam="searchParamsOffsetsLen")]
        public	XRLXeAttribParam[]		searchParams;

        //Weighted search params, which are not always used.
        //If before Geneva(Spring 2009), the weightedSearchParamsLen does not exist, nor
        //does the array.  After Geneva, it may or may not exist, depending on wFlags.
        public uint weightedSearchParamsOffsetsLen;
        public	uint[] weightedSearchParamsOffsets;
        [WireInfo(SizeParam="weightedSearchParamsOffsetsLen")]
        public XRLXeAttribParamWeighted[] weightedSearchParams;


        /// <summary>
        /// This is being used for stress test: redirect queryAffiliate call to presence emulator
        /// </summary>
        [XRLPayloadFld(Serialize=false)]
        public IPEndPoint AlternatePresenceUrl = null;

        /// <summary>
        /// This allows you to specify a version to write into the custom header.  This is separate from the
        /// version that it actually is, allowing you to advertise as this version, but send
        /// data as a different one.
        /// </summary>
        [XRLPayloadFld(Serialize=false)]
        public uint spoofSchemaVersionNumber = 0xFFFFFFFF;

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

            //if schema-version >= Geneva, then write out the weighted search params as
            //well.
            if (this.SchemaVersion >= MakeSchemaVersion(5,1)) 
            {
                if (weightedSearchParamsOffsets != null) {
                    weightedSearchParamsOffsetsLen = (uint)weightedSearchParamsOffsets.Length;
                    binaryWriter.Write(weightedSearchParamsOffsetsLen);
                    for (int i = 0; i < weightedSearchParamsOffsetsLen; i++)
                    {
                        binaryWriter.Write(weightedSearchParamsOffsets[i]);
                    }
                    for (int i=0; i<weightedSearchParams.Length; i++) 
                    {
                        weightedSearchParams[i].WriteStream(binaryWriter);
                    }
                }
                else 
                {
                    binaryWriter.Write(weightedSearchParamsOffsetsLen);                               
                }

            }
        }

        public object DeepClone()
        {
            // Start with a shallow clone to avoid WireData::.ctor
            XRL2SearchSession clone = (XRL2SearchSession)this.MemberwiseClone();
            // Clone XRLPayload objects
            XRLPayload clonePayload = (XRLPayload)clone;
            base.DeepCloneTo(ref clonePayload);

            // Clone XRL2SearchSession properties
            clone.baseSearchSession = (XRLBaseSearchSession)this.baseSearchSession.DeepClone();
            clone.searchParamsOffsetsLen = this.searchParamsOffsetsLen;
            if (this.searchParamsOffsets != null)
            {
                // Array of value types, built-in shallow clone is fine
                clone.searchParamsOffsets = (uint[])this.searchParamsOffsets.Clone();
            }
            if (this.searchParams != null)
            {
                clone.searchParams = new XRLXeAttribParam[this.searchParams.Length];
                for (int i = 0; i < this.searchParams.Length; i++)
                {
                    clone.searchParams[i] = (XRLXeAttribParam)this.searchParams[i].DeepClone();
                }
            }
            if (this.AlternatePresenceUrl != null)
            {
                clone.AlternatePresenceUrl = (IPEndPoint)this.AlternatePresenceUrl.Create(
                    this.AlternatePresenceUrl.Serialize()
                    );
            }

            clone.weightedSearchParamsOffsetsLen = this.weightedSearchParamsOffsetsLen;
            if (this.weightedSearchParamsOffsets != null)
            {
                // Array of value types, built-in shallow clone is fine
                clone.searchParamsOffsets = (uint[])this.searchParamsOffsets.Clone();
            }
            if (this.weightedSearchParams != null)
            {
                for (int i = 0; i < this.weightedSearchParams.Length; i++)
                {
                    clone.weightedSearchParams[i] = (XRLXeAttribParamWeighted)this.weightedSearchParams[i].DeepClone();
                }

            }
            return(clone);
        }

        protected override string GetServiceName()
        {
            return "/xmatch/xmatchClient2.ashx";
        }

        // Used only by DeepClone()
        private XRL2SearchSession()
        {
            this.ServiceId = XOService.Matchmaking;
        }
        private void InitializeBaseSearchSession(uint spIndex) {
            baseSearchSession = new XRLBaseSearchSession();
            baseSearchSession.dwMessageLength = Constants.SIZEBASESEARCH;
            baseSearchSession.wNumUsers = 4;	// required slots
            baseSearchSession.wFlags = (ushort)Constants.XONLINE_NAT_TYPE.XONLINE_NAT_OPEN;
            baseSearchSession.dwTitleID = Constants.XENON_TITLE;
            baseSearchSession.dwProcedureIndex = spIndex;
            baseSearchSession.ClientAddress = new XRLxnaddr();
            baseSearchSession.ClientAddress.ina = new byte[4]{0,0,0,0};
            baseSearchSession.ClientAddress.inaOnline = new byte[4]{0x07,0x08,0x09,0x0a};
            baseSearchSession.ClientAddress.wPortOnline = 0x0506;
            baseSearchSession.ClientAddress.abEnet = new byte[6]{0x01,0x02,0x03,0x04,0x05,0x06};

            //default to Xenon search
            baseSearchSession.ClientAddress.abOnline = new SGADDR(CSGInfo.ClientType.Xenon).toByteArray();

            RecalculateOffsets();
        }
        public XRL2SearchSession(bool defaultSearchParams, uint spIndex)
        {
            InitializeBaseSearchSession(spIndex);
            // for xenon search: game_mode/game_type/gamer_zone/country/lang/rating/mu/sigma are added as search parameters for every 
            // customized query, except X_SSINDEX_GET_SESSION
            if(spIndex != Constants.X_SSINDEX_GET_SESSION && defaultSearchParams)
            {
                XRLXeAttribParam []	searchParams = new XRLXeAttribParam[10];
                searchParams[0] = new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAME_TYPE,new XRLXeIntValue(Constants.X_ATTRIBUTE_GAME_TYPE_RANKED));
                searchParams[1] = new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAME_MODE, new XRLXeIntValue(Constants.CONTEXT_GAME_MODE_MODEA));
                searchParams[2] = new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAMER_ZONE,new XRLXeIntValue(Constants.XENON_TEST_DEFAULT_GAMER_ZONE));
                searchParams[3] = new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAMER_COUNTRY, new XRLXeIntValue(Constants.XENON_TEST_DEFAULT_GAMER_COUNTRY));
                searchParams[4] = new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAMER_LANGUAGE,new XRLXeIntValue(Constants.XENON_TEST_DEFAULT_GAMER_LANG));
                searchParams[5] = new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAMER_RATING, new XRLXeFloatValue(Constants.XENON_TEST_DEFAULT_GAMER_RATING));
                searchParams[6] = new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAMER_MU,new XRLXeDoubleValue(Constants.XENON_TEST_DEFAULT_GAMER_MU));
                searchParams[7] = new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAMER_SIGMA, new XRLXeDoubleValue(Constants.XENON_TEST_DEFAULT_GAMER_SIGMA));
                searchParams[8] = new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAMER_PUID, new XRLXeIntValue(Constants.XENON_TEST_DEFAULT_GAMER_PUID));
                searchParams[9] = new XRLXeAttribParam(Constants.X_ATTRIBUTE_HOST_NAME, new XRLXeStringValue("newmom\0"));

                this.AddParams(searchParams);
            }

            this.ServiceId = XOService.Matchmaking;
        }

        public XRL2SearchSession(XRLXeAttribParam [] searchParams, uint spIndex)
        {
            InitializeBaseSearchSession(spIndex);
            this.AddParams(searchParams);
            this.ServiceId = XOService.Matchmaking;
        }

        public XRL2SearchSession(bool defaultSearchParams,
                                 XRLXeAttribParamWeighted [] weightedSearchParams, uint spIndex) : this(defaultSearchParams, spIndex) {
            this.SetWeightedFlag(true);
            this.SetSchemaVersion(5,3);  //assume if we construct in this manner, we want the
            //version that has the weights.
            this.AddWeightedParams(weightedSearchParams);
        }

        public XRL2SearchSession(XRLXeAttribParam [] searchParams,
                                 XRLXeAttribParamWeighted [] weightedSearchParams, uint spIndex) : this(searchParams, spIndex) {
            this.SetWeightedFlag(true);
            this.SetSchemaVersion(5,3);  //assume if we construct in this manner, we want the
            //version that has the weights.
            this.AddWeightedParams(weightedSearchParams);
        }

        //If you ever change a parmeter, you'll need to call this, so that the sizes match.
        public void RecalculateOffsets() {
            if (this.SchemaVersion >= MakeSchemaVersion(5,3)) 
            {
                MatchUtil.CalculateSearchOffsets(
                    Constants.SIZEBASESEARCH,
                    searchParams, weightedSearchParams, 
                    out searchParamsOffsets, out weightedSearchParamsOffsets, 
                    out baseSearchSession.dwMessageLength);

            } else {
                MatchUtil.CalculateOffsets(
                    Constants.SIZEBASESEARCH,
                    searchParams,
                    out searchParamsOffsets,
                    out baseSearchSession.dwMessageLength);
            }
        }

        //Change this search so it appears to come from a different platform.
        public void SetToPlatform(CSGInfo.ClientType platformType) {
            baseSearchSession.ClientAddress.abOnline = new SGADDR(platformType).toByteArray();
        }

        public void SetWeightedFlag(bool flag) {
            if (flag) {
                baseSearchSession.wFlags |= Constants.XONLINE_MATCH_SEARCH_WEIGHTED;
            } else {
                baseSearchSession.wFlags &= (0xFFFF ^ Constants.XONLINE_MATCH_SEARCH_WEIGHTED);
            }
        }

        //Force the request to be of a certain schema version.  When set in this manner the
        //request advertises and uses the protocol of this schema version.
        public void SetSchemaVersion(ushort major, ushort minor) {
            this.SchemaVersion = MakeSchemaVersion(major, minor);
        }

        //clone an XRLXeAttribParamWeighted array.
        private XRLXeAttribParamWeighted[] CloneWeightedArray(XRLXeAttribParamWeighted[] source, 
                                                              out XRLXeAttribParamWeighted[] dest) {
            dest = new XRLXeAttribParamWeighted[source.Length];
            for (int i=0; i<source.Length; i++) {
                dest[i] = ((XRLXeAttribParamWeighted) source[i].DeepClone());
            }
            return dest;
        }

        //append a weighted search param.
        public void AddWeightedParams(XRLXeAttribParamWeighted[] paramArray) {
            //Merge the two handles into a larger array.
            XRLXeAttribParamWeighted[] tempArray = new XRLXeAttribParamWeighted[weightedSearchParamsOffsetsLen + 
                                                                                paramArray.Length];
            for (int i=0; i<weightedSearchParamsOffsetsLen; i++) {
                tempArray[i] = (XRLXeAttribParamWeighted) weightedSearchParams[i];
            }
            for (int i=0; i<paramArray.Length; i++) {
                tempArray[i+weightedSearchParamsOffsetsLen] = (XRLXeAttribParamWeighted) paramArray[i];
            }
            //Clone this array, so nobody has any handles onto the data.  Technically we
            //shouldn't need this for the oldparams, but this is just to be safe.
            CloneWeightedArray(tempArray, out weightedSearchParams);

            RecalculateOffsets();
        }
            
        //Remove a param from the normal param list.
        public void RemoveParam(uint paramID) {
            int paramToRemoveIndex = -1;
            for (int i=0; i< searchParamsOffsetsLen; i++) {
                if (paramID == ((XRLXeAttribParam) this.searchParams[i]).attribParamID) {
                    paramToRemoveIndex = i;
                }
            }
            if (paramToRemoveIndex == -1) {
                throw new Exception("Attribute ID " + paramID + " cannot be removed from this XRL2SearchSession because it is " + 
                                    "not in the filter params array!");
            }
            XRLXeAttribParam [] newParamList = new XRLXeAttribParam[this.searchParamsOffsetsLen - 1];
            //copy up to the param we want to remove
            for(int i=0; i<paramToRemoveIndex; i++) {
                newParamList[i] = this.searchParams[i];
            }
            //copy after the param we want to remove
            for (int i=paramToRemoveIndex+1; i<this.searchParamsOffsetsLen; i++) {
                newParamList[i-1] = this.searchParams[i];
            }
            this.searchParamsOffsetsLen --;
            this.searchParams = newParamList;
            RecalculateOffsets();
        }


        /// <summary>
        /// append search parameters at the end of search requests
        /// </summary>
        /// <param name="Params"></param>
        public void AddParams(XRLXeAttribParam[] Params)
        {
            if(Params == null)
                return;
            uint	dwExistingParams = this.searchParamsOffsetsLen;
            uint	dwNewParams = (uint)Params.Length;

            uint	dwTotalParams = this.searchParamsOffsetsLen = dwExistingParams + dwNewParams;
	
            XRLXeAttribParam [] fullParams = new XRLXeAttribParam[dwTotalParams];
            for (uint i = 0; i < dwExistingParams; i++)
            {
                fullParams[i] = (XRLXeAttribParam)this.searchParams[i];
            }
            for (uint i = dwExistingParams, j = 0; i < dwTotalParams; i++, j++)
            {
                fullParams[i] = Params[j];
            }
            this.searchParamsOffsets = new uint[dwTotalParams];
            this.searchParams = new XRLXeAttribParam[dwTotalParams];
            this.searchParamsOffsets[0] = Constants.SIZEBASESEARCH + dwTotalParams * 4;
            this.baseSearchSession.dwMessageLength = Constants.SIZEBASESEARCH + dwTotalParams*4;

            // then add additional search parameters
            XRLXeIntValue		intTemp;
            XRLXeStringValue	stringTemp;
            XRLXeFloatValue		fTemp;
            XRLXeDoubleValue	doubleTemp;
            XRLXeDateTimeValue	dateTemp;
            XRLXeNullValue		nullTemp;
            XRLXeBlobValue          blobTemp;   //this is for FindSessionByIDs

            for(int i = 0; i < dwTotalParams; i++)
            {
                if((nullTemp = fullParams[i].aValue as XRLXeNullValue) != null)
                {
                    this.searchParams[i] = new XRLXeAttribParam(fullParams[i].attribParamID,new XRLXeNullValue());
                }
                if((intTemp = fullParams[i].aValue as XRLXeIntValue) != null)
                {
                    this.searchParams[i] = new XRLXeAttribParam(fullParams[i].attribParamID,
                                                                new XRLXeIntValue(intTemp.intValue));
                }
                else if((fTemp = fullParams[i].aValue as XRLXeFloatValue) != null)
                {
                    this.searchParams[i] = new XRLXeAttribParam(fullParams[i].attribParamID,
                                                                new XRLXeFloatValue(fTemp.fValue));
                }
                else if((doubleTemp = fullParams[i].aValue as XRLXeDoubleValue) != null)
                {
                    this.searchParams[i] = new XRLXeAttribParam(fullParams[i].attribParamID,
                                                                new XRLXeDoubleValue(doubleTemp.dValue));
                }
                else if((dateTemp = fullParams[i].aValue as XRLXeDateTimeValue) != null)
                {
                    this.searchParams[i] = new XRLXeAttribParam(fullParams[i].attribParamID,
                                                                new XRLXeDateTimeValue(dateTemp.dateValue));
                }
                else if((stringTemp = fullParams[i].aValue as XRLXeStringValue) != null)
                {
                    this.searchParams[i] = new XRLXeAttribParam(fullParams[i].attribParamID,
                                                                new XRLXeStringValue(stringTemp.strValue));
                }
                else if((blobTemp = fullParams[i].aValue as XRLXeBlobValue) != null)
                {
                    this.searchParams[i] = new XRLXeAttribParam(fullParams[i].attribParamID,
                                                                new XRLXeBlobValue(blobTemp.blob));
                }
            }
            RecalculateOffsets();
        }

        /// <summary>
        /// Find a single attribute with the given parameter.  Does not use the passed-in value of
        /// that attribute.
        /// </summary>
        /// <param name="attribToFind">An XRLXeAttribParam to look for</param>
        /// <returns>A handle to the XRLXeAttribParam that currently exists and matches the name of the
        /// passed-in attribute.  Think before assigning to this!  Returns null if none is found.</returns>
        private XRLXeAttribParam FindAttrib(XRLXeAttribParam attribToFind) {
            foreach (XRLXeAttribParam currentAttrib in searchParams) {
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

        //Updates an existing attribute.  If not found, throw an exception.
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

            RecalculateOffsets();
        }

        public override byte[] GenerateHttpHeader(IPEndPoint endPoint, MemoryStream reqStream)
        {
            //make sure we fill in the schema-version for this API.  Use the spoof number if
            //it's set.
            if (!this.CustomHeader.Contains("X-Schema-Ver:")) {
                if (this.spoofSchemaVersionNumber == 0xFFFFFFFF) {
                    this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";
                } else {
                    this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(spoofSchemaVersionNumber) + "\r\n";
                } 
            }


            if (AlternatePresenceUrl == null)
            {
                return base.GenerateHttpHeader(endPoint,reqStream);
            }

            byte[]			completeHeader;
            ASCIIEncoding	AE = new ASCIIEncoding();
            string			sURL = AE.GetString(base.GenerateHttpHeader(endPoint,reqStream));
            StringBuilder	sbURL = new StringBuilder(sURL);
            if(sbURL.Length >= 2)
            {
                sbURL.Remove(sbURL.Length-2,2);  //remove last /r/n
            }
            if(AlternatePresenceUrl != null) 
            {
                sbURL.Append("AlternatePresenceDestination: http://"+AlternatePresenceUrl.Address.ToString()+
                             ":"+AlternatePresenceUrl.Port.ToString()+ "/xmatch/xmatchClient2.ashx\r\n\r\n");
            }

            completeHeader = AE.GetBytes(sbURL.ToString());

            return completeHeader;
        }

        public bool Execute(IPEndPoint sServer, out XRL2SearchResults Response)
        {
            MatchUtil.SetSGInfo(this, CSGInfo.ClientType.Xenon, baseSearchSession.dwTitleID, 
                                baseSearchSession.ClientAddress);
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(sServer,reqStream);

            Response = null;
            if( bRet )
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRL2SearchResults();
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
        /// For stress testing, we don't care what's being returned in the results
        /// </summary>
        /// <param name="stress"></param>
        /// <param name="sServer"></param>
        /// <param name="Response"></param>
        /// <returns></returns>
        public bool Execute(bool stress, IPEndPoint sServer, out XRL2SearchResults Response)
        {
            MatchUtil.SetSGInfo(this, CSGInfo.ClientType.Xenon, baseSearchSession.dwTitleID,
                                baseSearchSession.ClientAddress);
            MemoryStream reqStream = new MemoryStream(512);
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
                        Response = new XRL2SearchResults();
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
        /// For stress testing, we don't care what's being returned in the results.  This version is
        /// async, so we can send requests even more aggressively.
        /// </summary>
        /// <param name="stress"></param>
        /// <param name="sServer"></param>
        /// <param name="callback"></param>
        /// <returns></returns>
        public void BeginExecute(IPEndPoint sServer, AsyncCallback callback)
        {
            MatchUtil.SetSGInfo(this, CSGInfo.ClientType.Xenon, baseSearchSession.dwTitleID,
                                baseSearchSession.ClientAddress);
            MemoryStream reqStream = new MemoryStream(512);
            WriteStream( reqStream );

            BeginInternalExecute(sServer,reqStream, callback);
        }

        /// <summary>
        /// Tha matching EndExecute for the BeginExecute.  Call this to complete a request started
        /// via BeginExecute.
        /// </summary>
        /// <param name="ar"></param>
        /// <param name="Response"></param>
        /// <returns></returns>
        public bool EndExecute(IAsyncResult ar, out XRL2SearchResults Response) {
            bool bRet = EndInternalExecute(ar);
            bool uRet = false;
            Response = null;
            if( bRet )
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRL2SearchResults();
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
        /// send searchSession http request to matchmaking front door and get results back
        /// This one is used by functional test to check search results' details.
        /// </summary>
        /// <param name="sServer">matchmaking front door</param>
        /// <param name="dwExpectedNumResults">expected number of sessions in the searchResults</param>
        /// <param name="ExpectedAttribs">expected number of attributes in the returned session</param>
        /// <param name="Response">actual response got back from match servers</param>
        /// <returns></returns>
        public bool Execute(IPEndPoint sServer, uint dwExpectedNumResults,
                            XRLXeAttribParam []ExpectedAttribs, out XRL2SearchResults Response)
        {
            MatchUtil.SetSGInfo(this, CSGInfo.ClientType.Xenon, baseSearchSession.dwTitleID,
                                baseSearchSession.ClientAddress);
            MemoryStream reqStream = new MemoryStream(512);
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(sServer,reqStream);
            Response = null;
            if( bRet )
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRL2SearchResults();
                    Response.results = new XRL2SingleSearchResult[dwExpectedNumResults];
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    // searchResults could be zero
                    if(xAct.ResponseContents.Length != 0)
                    {
                        for(int j = 0; j < Response.results.Length; j++)
                        {
                            Response.results[j] = new XRL2SingleSearchResult();
                            Response.results[j].Attribs = new XRLXeAttribParam[ExpectedAttribs.Length];
                            for(int i = 0; i < ExpectedAttribs.Length; i++)
                            {
                                if((ExpectedAttribs[i].aValue as XRLXeIntValue) != null)
                                {
                                    Response.results[j].Attribs[i] = new XRLXeAttribParam(
                                        ExpectedAttribs[i].attribParamID,
                                        new XRLXeIntValue());
                                }
                                else if((ExpectedAttribs[i].aValue as XRLXeDoubleValue) != null)
                                {
                                    Response.results[j].Attribs[i] = new XRLXeAttribParam(
                                        ExpectedAttribs[i].attribParamID,
                                        new XRLXeDoubleValue());
                                }
                                else if((ExpectedAttribs[i].aValue as XRLXeDateTimeValue) != null)
                                {
                                    Response.results[j].Attribs[i] = new XRLXeAttribParam(
                                        ExpectedAttribs[i].attribParamID,
                                        new XRLXeDateTimeValue());
                                }
                                else if((ExpectedAttribs[i].aValue as XRLXeStringValue) != null)
                                {
                                    Response.results[j].Attribs[i] = new XRLXeAttribParam(
                                        ExpectedAttribs[i].attribParamID,
                                        new XRLXeStringValue());
                                }
                                else if((ExpectedAttribs[i].aValue as XRLXeNullValue) != null)
                                {
                                    Response.results[j].Attribs[i] = new XRLXeAttribParam(
                                        Constants.X_ATTRIBUTE_DATATYPE_NULL,
                                        new XRLXeNullValue());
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

    public class XRL2SingleSearchResult : WireData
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
        public  XRLXeAttribParam[] Attribs;

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            long startPos = binaryReader.BaseStream.Position;
            base.ReadStream(binaryReader);
            long endPos = binaryReader.BaseStream.Position;

            int numPadding = (int)(dwResultLength -(endPos - startPos));

            binaryReader.ReadBytes(numPadding);
            return this;
        }
    }

    public class XRL2SearchResults : XRLPayload
    {
        public	uint				dwMessageLength;
        public	ushort				resultsLen;	// nNumSearchResults
        public	ushort				fFlags;
        public	uint				dwLoggingThreshold;
        public	XRL2SingleSearchResult[]	results;
    }
}
