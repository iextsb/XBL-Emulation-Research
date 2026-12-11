//------------------------------------------------------------ 
// Copyright (c) Microsoft Corporation. All rights reserved. 
//------------------------------------------------------------ 

using xonline.common.service;

namespace xonline.common.protocol
{
    public class ProofData : WireData
    {
        /// <summary>
        /// Enumeration detailing the type of the strong proof
        /// </summary>
        public ProofTypeEnum proofType;

        /// <summary>
        /// Protocol element to hold the length of the string
        /// </summary>
        [WireInfo(Max = XOn.XONLINE_PASSPORT_MEMBER_NAME_MAX_LEN)]
        public ushort proofDataLength;

        /// <summary>
        /// The actual data of the strong proof.
        /// </summary>
        [WireInfo(SizeParam = "proofDataLength")]
        public string proofData;
    }

    public class ProofStatus : ProofData
    {
        /// <summary>
        /// Flag to state if the strong proof has already been confirmed
        /// </summary>
        public bool isConfirmed;
    }
}