//------------------------------------------------------------ 
// Copyright (c) Microsoft Corporation. All rights reserved. 
//------------------------------------------------------------ 

namespace xonline.common.protocol
{
    public enum ProofTypeEnum : byte
    {
        /// <summary>
        /// A telephone number capable of accepting text messages.
        /// </summary>
        SMS = 1,

        /// <summary>
        /// This proof is an alternative email address to the membername
        /// </summary>
        Email = 2

    }
}