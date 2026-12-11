using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Billing
{
    public class XRLXeEnumerateGenres : XRLPayload
    {
        public byte CountryId;
        public ushort LanguageId;
        public uint StartIndex;
        public uint MaxCount;
        public ushort GameRating;
        public byte TierRequired;
        public uint OfferType = 0;
        public int ParentGenreId = 0;

        // set all default values
        public XRLXeEnumerateGenres()
        {
            this.CountryId = 103;       // US
            this.LanguageId = 1;        // English
            this.StartIndex = 0;        // zero based
            this.MaxCount = 36;         // client uses this value
            this.GameRating = 0x00ff;   // US, Allow all games
            this.TierRequired = 3;      // silver
            this.OfferType = 0xffffffff;// all offer types
            this.ParentGenreId = 0;     // root genres, across all product type ids (product type id = 0)
        }

        protected override string GetServiceName()
        {
            return "/xbos/XeEnumerateGenres.ashx";
        }

        public bool Execute(out XRLXeEnumerateGenresResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeEnumerateGenresResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeEnumerateGenresResponse Response)
        {
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            // to support schema version
            if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";
            
            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            Response=null;
            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRLXeEnumerateGenresResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeEnumerateGenresResponse : XRLPayload
    {
        public ushort GenresReturned = 0;
        [WireInfo(SizeParam="GenresReturned")]
        public EnumeratedGenreInfo [] Genres;
        public uint TotalGenreCount = 0;
    }

    public class EnumeratedGenreInfo : XRLPayload
    {
        public int GenreId = 0;
        public ushort LocalizedGenreLength = 0;
        [WireInfo(SizeParam="LocalizedGenreLength")]
        public string LocalizedGenreName = "";
    }
}
