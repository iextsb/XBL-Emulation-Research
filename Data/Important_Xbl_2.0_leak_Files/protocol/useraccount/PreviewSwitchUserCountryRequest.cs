//------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
//------------------------------------------------------------

using System;

using xonline.common.service;

namespace xonline.common.protocol.useraccount
{
    public class PreviewSwitchUserCountryRequest : XRLObject2
    {
        [WireInfo(HexString = true)]
        public Puid userPuid;

        public byte countryId;

        public int cultureId;

        public override string Xrl
        {
            get { return "/xuacs/PreviewSwitchUserCountry.ashx"; }
        }
    }
}
