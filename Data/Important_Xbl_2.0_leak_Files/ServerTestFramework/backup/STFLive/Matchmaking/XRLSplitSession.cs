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
    /// XRL for splitting a session during host migration
    /// </summary>
    public class XRLSplitSession : XRLPayload
    {
        public uint                 dwMessageLength;

        // default is to create "online xbox hosted session"
        // the NAT type of the host is "open" 1001
        [XRLPayloadFld(ArraySize=8)]
        public byte[]               SessionID = {0x90,0,0,0,0,0,0,0};

        [XRLPayloadFld(ArraySize=8)]
        public byte[]               SplitSessionID = new byte[8];
        public uint                 dwTitleID;
        public XRLxnaddr            HostAddress;

        public uint                 AttribOffsetsLen = 0;           //dwNumAttributes
        public uint[]               AttribOffsets = new uint[0];    // an array of attributes offset

        [WireInfo(SizeParam="AttribOffsetsLen")]
        public XRLXeAttribParam[]   Attribs = new XRLXeAttribParam[0];

        [WireInfo(Serialize=false)]
        public bool WriteStreamCalculatesOffsetsLen = true;

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            binaryWriter.Write(dwMessageLength);
            if (SessionID != null)
            {
                binaryWriter.Write(SessionID);
            }
            if (SplitSessionID != null)
            {
                binaryWriter.Write(SplitSessionID);
            }
            binaryWriter.Write(dwTitleID);
            if (HostAddress != null)
            {
                HostAddress.WriteStream(binaryWriter);
            }
            if (WriteStreamCalculatesOffsetsLen)
            {
                AttribOffsetsLen = (uint)AttribOffsets.Length;
            }
            binaryWriter.Write(AttribOffsetsLen);
            if (AttribOffsets != null)
            {
                for (int i = 0; i < AttribOffsets.Length; i++)
                {
                    binaryWriter.Write(AttribOffsets[i]);
                }
            }
            if (Attribs != null)
            {
                for (int i = 0; i < Attribs.Length; i++)
                {
                    Attribs[i].WriteStream(binaryWriter);
                }
            }
        }

        protected override string GetServiceName()
        {
            return "/xmatch/xmatchsplit.ashx";
        }

        public XRLSplitSession()
        {
            ServiceId = XOService.Matchmaking;
        }

        /// <summary>
        /// create session with 9 mandatory session attributes.
        /// </summary>
        public XRLSplitSession(byte[] origSessionID, uint titleID, XRLxnaddr hostAddress, WireData[] attribs)
        {
            SplitSessionID = origSessionID;
            dwTitleID = titleID;
            HostAddress = hostAddress;

            ArrayList createAttrs = new ArrayList();
            for(int i = 0; i < Constants.BaseSessionAttributes.Length; ++i)
            {
                WireData attr = MatchUtil.GetAttributeById(attribs, Constants.BaseSessionAttributes[i]);
                if(null != attr)
                {
                    createAttrs.Add(attr);
                }
            }

            Attribs = ((XRLXeAttribParam[])createAttrs.ToArray(typeof(XRLXeAttribParam)));
            AttribOffsetsLen = (uint)Attribs.Length;
            AttribOffsets = new uint[Attribs.Length];
            
            // Calculate offsets
            uint dwTotalMessageLen = Constants.SIZESPLIT;
            for(uint i = 0; i < Attribs.Length; ++i)
            {
                AttribOffsets[i] = dwTotalMessageLen;
                dwTotalMessageLen += (uint)Attribs[i].Size();
            }

            dwMessageLength = dwTotalMessageLen;
            this.ServiceId = XOService.Matchmaking;
        }

        /// <summary>
        /// create session with 9 mandatory session attributes.
        /// </summary>
        public XRLSplitSession(XRL2CreateUpdateSession createUpdate)
        {
            SplitSessionID = createUpdate.baseCreateUpdate.baseSession.SessionID;
            dwTitleID = createUpdate.baseCreateUpdate.baseSession.dwTitleID;

            ArrayList createAttrs = new ArrayList();

            for(int i = 0; i < Constants.BaseSessionAttributes.Length; ++i)
            {
                WireData attr = createUpdate.baseCreateUpdate.GetAttribute(Constants.BaseSessionAttributes[i]);
                if(null != attr)
                {
                    createAttrs.Add((XRLXeAttribParam)attr);
                }
            }

            Attribs = ((XRLXeAttribParam[])createAttrs.ToArray(typeof(XRLXeAttribParam)));
            AttribOffsetsLen = (uint)Attribs.Length;

            MatchUtil.CalculateOffsets(
                    Constants.SIZESPLIT, 
                    Attribs, 
                    out AttribOffsets, 
                    out dwMessageLength);
            
            this.ServiceId = XOService.Matchmaking;
        }

        /// <summary>
        /// Send SplitSession request
        /// </summary>
        /// <param name="sServer"></param>
        /// <param name="Response"></param>
        /// <returns></returns>
        public bool Execute(IPEndPoint sServer, out XRL2SingleSearchResult Response)
        {
            MatchUtil.SetSGInfo(this, CSGInfo.ClientType.Xenon, dwTitleID, HostAddress);
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(sServer,reqStream);

            Response = null;
            if( bRet )
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRL2SingleSearchResult();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);
                    uRet = true;
                }
            }
            return uRet;
        }

        /// <summary>
        /// Send SplitSession request asynchronously
        /// </summary>
        /// <param name="sServer"></param>
        /// <param name="callback"></param>
        /// <returns></returns>
        public void BeginExecute(IPEndPoint sServer, AsyncCallback callback)
        {
            MatchUtil.SetSGInfo(this, CSGInfo.ClientType.Xenon, dwTitleID, HostAddress);
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            BeginInternalExecute(sServer, reqStream, callback);
        }
        
        public bool EndExecute(IAsyncResult ar, out XRL2SingleSearchResult Response) {
            bool bRet = EndInternalExecute(ar);
            bool uRet = false;
            Response = null;
            if( bRet )
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRL2SingleSearchResult();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);
                    uRet = true;
                }
            }
            return uRet;
        }
    }
}
