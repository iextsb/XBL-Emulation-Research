/*
 * Copyright (c) 2008 Microsoft Corporation
 *
 * protocol\LiveInfo.cs
 *
 * Protocol Definition for LiveInfo
 *
 */

using xonline.common.service;
using System;

namespace xonline.common.protocol
{
    // GetLiveConfigRequest
    // GetLiveConfig request packet
    public class GetLiveConfigRequest : XRLObject2
    {
        [WireInfoAttribute(Min=1, Max=XOn.XONLINE_MAX_LIVEINFO_CONFIG_NAME_LENGTH)]
        public ushort confignameLen;

        [WireInfoAttribute(SizeParam="confignameLen", Min=1, Max=XOn.XONLINE_MAX_LIVEINFO_CONFIG_NAME_LENGTH)]
        public string configname;

        public override string Xrl
        {
            get { return "/liveinfo/getliveconfig.ashx"; }
        }
    }

    // GetLiveConfigResponse
    public class GetLiveConfigResponse: XRLObject2
    {
        public const int CONFIG_BLOCK_MAX_COUNT = 10;

        [WireInfo(Max=CONFIG_BLOCK_MAX_COUNT * XeGenericBlock.BLOCK_MAX_LEN)]
        public uint configLen;

        [WireInfo(Max=CONFIG_BLOCK_MAX_COUNT)]
        public ushort configBlockCount;

        [WireInfo(SizeParam="configBlockCount")]
        public XeGenericBlock[] configBlocks;

        [WireInfo(Serialize=false)]
        public string config;
    }

    // GetLiveConfigIntRequest
    // This is a request to get the live config for an internal call, where we're not coming
    // from a user or have SG Info.  This is used by the liveinfoclient class for the cross
    // datacenter call.
    public class GetLiveConfigIntRequest : XRLObject2
    {
        [WireInfoAttribute(Min=1, Max=XOn.XONLINE_MAX_LIVEINFO_CONFIG_NAME_LENGTH)]
        public ushort confignameLen;

        [WireInfoAttribute(SizeParam="confignameLen", Min=1, Max=XOn.XONLINE_MAX_LIVEINFO_CONFIG_NAME_LENGTH)]
        public string configname;

        public override string Xrl
        {
            get { return "/liveinfo/getliveconfigint.ashx"; }
        }
    }

    // GetLiveConfigResponse
    public class GetLiveConfigIntResponse : XRLObject2
    {
        public uint settingCount;

        [WireInfo(SizeParam="settingCount")]
        public LiveConfigSetting[] settings;
    }

    public class LiveConfigSetting : WireData
    {
        [WireInfoAttribute(Min=1, Max=XOn.XONLINE_MAX_LIVEINFO_CONFIG_NAME_LENGTH)]
        public ushort confignameLen;

        [WireInfoAttribute(SizeParam="confignameLen", Min=1, Max=XOn.XONLINE_MAX_LIVEINFO_CONFIG_NAME_LENGTH)]
        public string configname;

        [WireInfoAttribute(Min=1)]
        public ushort nameLen;

        [WireInfoAttribute(SizeParam="nameLen")]
        public string name;

        public ushort valueLen;

        [WireInfoAttribute(SizeParam="valueLen")]
        public string value;
    }

    // GetNetworkAuthorizationListRequest
    // GetNetworkAuthorizationList request packet
    public class GetNetworkAuthorizationListRequest : XRLObject2
    {
        public override string Xrl
        {
            get { return "/liveinfo/getnetworkauthorizationlist.ashx"; }
        }
    }

    public class NetworkAuthorizationListItem : WireData
    {
        public ushort protocol;

        public ushort port; // can be 0, optional.

        public ushort serverLen;

        [WireInfoAttribute(SizeParam="serverLen")]
        public string server;

        // Path is optional.  Could just be a hostname or IP address.
        public ushort pathLen;

        [WireInfoAttribute(SizeParam="pathLen")]
        public string path;

        // IP Address range.  Optional.  0 if not used.
        // If it's one address, from = to.  If multiple, it's all the addresses
        // in between.
        public uint fromIP;

        public uint toIP;

        // Applies To is optional.
        public ushort appliesToLen;

        [WireInfoAttribute(SizeParam="appliesToLen")]
        public string appliesTo; // URI that it applies to?

    }

    // GetNetworkAuthorizationListResponse
    public class GetNetworkAuthorizationListResponse: XRLObject2
    {
        public ushort authorizationListCount;

        [WireInfo(SizeParam="authorizationListCount")]
        public NetworkAuthorizationListItem[] authorizationList;
    }

}
