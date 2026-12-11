//------------------------------------------------------------ 
// Copyright (c) Microsoft Corporation. All rights reserved. 
//------------------------------------------------------------ 

using xonline.common.service;

namespace xonline.common.protocol.passport
{
    public class PassportAddProofRequest : XRLObject2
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

        /// <summary>
        /// Standard Xbox protocol element to state that this operation should be
        /// password verified.  It represents the signed passport puid of the account
        /// being accessed.
        /// </summary>
        public PassportToken sessionToken;

        /// <summary>
        /// The strong proof data
        /// </summary>
        public ProofData proofData;

        public override string Xrl
        {
            get
            {
                return "/xuacs/PassportAddProof.ashx";
            }
        }
    }
}