//------------------------------------------------------------ 
// Copyright (c) Microsoft Corporation. All rights reserved. 
//------------------------------------------------------------ 

using xonline.common.protocol;
using xonline.common.service;

namespace xonline.common.protocol.passport
{
    public class PassportGetProofTypesResponse : XRLObject2
    {
        /// <summary>
        /// Protocol element to hold the array length
        /// </summary>
        public int proofTypesLength;

        /// <summary>
        /// Array of proof types that are tied to the account that can be
        /// queried without knowledge of the password.
        /// </summary>
        [WireInfo(SizeParam = "proofTypesLength")]
        public ProofTypeEnum[] proofTypes;
    }
}