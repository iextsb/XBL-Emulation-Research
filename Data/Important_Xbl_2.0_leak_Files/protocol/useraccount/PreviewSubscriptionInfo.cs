//------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
//------------------------------------------------------------

using System;

using xonline.common.service;

namespace xonline.common.protocol.useraccount
{
    public class PreviewSubscriptionInfo : XRLObject2
    {
        public Guid offerId;

        [WireInfo(HexString = true)]
        public ulong liveOfferId;

        public ushort instanceIdLength;

        [WireInfo(SizeParam="instanceIdLength")]
        public string instanceId;
    }
}
