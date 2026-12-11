//------------------------------------------------------------ 
// Copyright (c) Microsoft Corporation. All rights reserved. 
//------------------------------------------------------------ 

using xonline.common.service;

namespace xonline.common.protocol.passport
{

    public class PassportGetProofTypesRequest : XRLObject2
    {
        /// <summary>
        /// The Xuid of the account that is attempting to perform the operation.
        /// Since the console can have multiple users attached, need to distinguish
        /// which user is making the request.
        /// </summary>
        public Puid userPuid;

        /// <summary>
        /// The console where the user make the request.
        /// </summary>
        public Puid machinePuid;

        public override string Xrl
        {
            get
            {
                return "/xuacs/PassportGetProofTypes.ashx";
            }
        }
    }
}