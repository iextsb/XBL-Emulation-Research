using System;
using xonline.common.service;

namespace xonline.common.protocol 
{
    /// <summary>
    /// Wire Data Rate Media Request class
    /// </summary>
    public class RateMediaRequest : XRLObject2
    {
        public Guid mediaId;
        
        public int ratingValue;

        [WireInfo(HexString=true)]
        public ulong userXuid;

        public byte userCountryId;
       
        //TODO: url subjected to change
        public override string Xrl
        {
            get { return "/ratings/submitrating.ashx"; }
        }
    }

    public class GetRatingRequest : XRLObject2
    {
        public Guid mediaId;

        [WireInfo(HexString=true)]
        public ulong userXuid;

        public byte userCountryId;
        
        //TODO: url subjected to change
        public override string Xrl
        {
            get { return "/ratings/getrating.ashx"; }
        }
    }
    
    public class GetRatingResponse : XRLObject2
    {
        public int userValue;
        
        public double ratingsAverage;
        
        public int ratingsCount;
    }
}



