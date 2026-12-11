// 
// MessagingHealthBlock.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Health check for messaging Front Door
// Xbox Online Service
// 
// Author: dberke
//
using xonline.common.health;
using System.Collections.Specialized;

namespace xonline.server.messaging.fd
{
    public class MessagingHealthBlock : IHealthBlock
    {
        public ResourceTypeEnum ResourceType
        {
            get { return(ResourceTypeEnum.Local); }
        }

        public void DoCheck(HealthBlockManager blockManager, NameValueCollection blockParams, HealthReport report)
        {
            // if we made it this far, things are good to go
            report.HealthStatus = HealthStatusEnum.Green;
        }
    }
}






