//------------------------------------------------------------ 
// Copyright (c) Microsoft Corporation. All rights reserved. 
//------------------------------------------------------------ 

using xonline.common.service;

namespace xonline.common.protocol.passport
{
    public class PassportAddProofResponse : XRLObject2
    {
        /// <summary>
        /// Flag to state if the strong proof has already been confirmed
        /// </summary>
        public bool isConfirmed;
    }
}