using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;
using xonline.common.service;



namespace ServerTestFramework.LiveService.Ratings
{

    public class RateMediaRequestTest : XRLObject2
    {
        public Guid mediaId;
        
        public int ratingValue;

        [XRLPayloadFld(IsUPuid = true)]
        public ulong userXuid;

        [XRLPayloadFld(IsCountryId = true)]
        public byte userCountryId;
       
        public override string Xrl
        {
            get { return "/ratings/submitrating.ashx"; }
        }
    }

    public class GetRatingRequestTest : XRLObject2
    {
        public Guid mediaId;

        [XRLPayloadFld(IsUPuid = true)]
        public ulong userXuid;

        [XRLPayloadFld(IsCountryId = true)]
        public byte userCountryId;
        
        //TODO: url subjected to change
        public override string Xrl
        {
            get { return "/ratings/getrating.ashx"; }
        }
    }
    
    public class GetRatingResponseTest : XRLObject2
    {
        public int userValue;
        
        public double ratingsAverage;
        
        public int ratingsCount;
    }

    public class XRLMsnGetRating : XRLPayload<GetRatingRequestTest, GetRatingResponseTest>
    {
       
        public XRLMsnGetRating()
        {
            SetDefaults();
        }

        public XRLMsnGetRating(uint schemaVersion, bool useHttpAuth)
        {
            SetDefaults();
            this.SchemaVersion = schemaVersion;
            this.UseHttpAuth = useHttpAuth;
        }

        public void SetDefaults()
        {
            // default values:
            //This is for testing purpose only, actual test would pick the media from Catalog
            this.Request.mediaId = new Guid("ED43B32F-8C3D-4B7B-90B7-085B87D75804");
            this.Request.userXuid = ulong.MinValue;
            this.Request.userCountryId = 103;
        }

        public override bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.ratings));
        }
    }

    public class XRLMsnSubmitRating : XRLPayload<RateMediaRequestTest>
    {
    
        public XRLMsnSubmitRating()
        {
            SetDefaults();
        }

        public XRLMsnSubmitRating(uint schemaVersion, bool useHttpAuth)
        {
            SetDefaults();
            this.SchemaVersion = schemaVersion;
            this.UseHttpAuth = useHttpAuth;
        }

        public void SetDefaults()
        {
            // default values:
            //This is for testing purpose only, actual test would pick the media from Catalog
            this.Request.mediaId = new Guid("ED43B32F-8C3D-4B7B-90B7-085B87D75804");
            this.Request.ratingValue = 1;
            this.Request.userXuid = ulong.MinValue;
            this.Request.userCountryId = 103;
        }

        public override bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.ratings));
        }
    }
}
