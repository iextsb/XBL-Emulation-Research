//------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
//------------------------------------------------------------

using System;

using xonline.common.service;

namespace xonline.common.protocol.useraccount
{
    public class PreviewSwitchUserCountryResponse : XRLObject2
    {
        [WireInfo(HexString = true)]
        public HResult expectedHResult;

        public ushort subscriptionsToMigrateLength;

        [WireInfo(SizeParam="subscriptionsToMigrateLength")]
        public PreviewSubscriptionInfo[] subscriptionsToMigrate;

        public ushort subscriptionsToCancelLength;

        [WireInfo(SizeParam="subscriptionsToCancelLength")]
        public PreviewSubscriptionInfo[] subscriptionsToCancel;
    }
}
