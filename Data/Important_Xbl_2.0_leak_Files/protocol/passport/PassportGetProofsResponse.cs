//------------------------------------------------------------ 
// Copyright (c) Microsoft Corporation. All rights reserved. 
//------------------------------------------------------------ 

using xonline.common.service;

namespace xonline.common.protocol.passport
{
    public class PassportGetProofsResponse : XRLObject2
    {
        /// <summary>
        /// Protocol element to hold the array length.
        /// </summary>
        public ushort proofsLength;

        /// <summary>
        /// The list of strong proofs returned from passport
        /// </summary>
        [WireInfo(SizeParam = "proofsLength")]
        public ProofStatus[] proofs;
    }
}