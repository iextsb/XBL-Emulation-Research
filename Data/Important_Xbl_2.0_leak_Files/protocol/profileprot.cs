/*==========================================================================
 *
 *  xqrywire.cs -- This module defines the wire protocol for query service apis
 *
 *  Copyright (C) Microsoft Corporation.  All Rights Reserved.
 *
 ***************************************************************************/

using xonline.common.service;

namespace xonline.common.protocol 
{
    public class ProfileProperty : WireData
    {
        public ushort Id;
        public ushort ValueLen;
        
        [WireInfo(SizeParam="ValueLen")]        
        public byte[] Value;
    }
    
    public class ProfileReadRequest : XRLObject2
    {
        public uint titleId;
        public ulong userId;
        
        //[WireInfo(Max=XOn.XONLINE_MAX_PROFILE_PROPERTY_COUNT)]
        public ushort propertyCount;
        
        [WireInfo(SizeParam="propertyCount")]        
        public ushort[] propertyIds;
    }
    
    
    public class ProfileReadResponse : XRLObject2
    {
        //[WireInfo(Max=XOn.XONLINE_MAX_PROFILE_PROPERTY_COUNT)]
        public ushort propertyCount;
        
        [WireInfo(SizeParam="propertyCount")]        
        public ProfileProperty[] properties;
    
    }    
    
    
    public class ProfileWriteRequest : XRLObject2
    {
        public uint titleId;
        public ulong userId;
        
        //[WireInfo(Max=XOn.XONLINE_MAX_PROFILE_PROPERTY_COUNT)]
        public ushort propertyCount;
        
        [WireInfo(SizeParam="propertyCount")]        
        public ProfileProperty[] properties;
        
    }

}


