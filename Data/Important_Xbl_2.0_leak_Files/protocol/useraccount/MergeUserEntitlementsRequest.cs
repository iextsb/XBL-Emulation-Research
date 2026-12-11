//------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
//------------------------------------------------------------

using System;
using xonline.common.service;

namespace xonline.common.protocol.useraccount
{
    public class MergeUserEntitlementsRequest : XRLObject2
    {
        public Puid srcUserPuid;
        public Puid destUserPuid;

        public PassportToken signedUserPassportPuidToDrop;
        public PassportToken signedUserPassportPuidToKeep;

        public bool transferPoints;

        public Guid trackingGuid;

        public override string Xrl
        {
            get { return "/xuacs/MergeUserEntitlements.ashx"; }
        }
    }
}