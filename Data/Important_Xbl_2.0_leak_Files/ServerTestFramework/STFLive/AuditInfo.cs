/*
 *  AuditInfo.cs
 *  Copyright (c) Microsoft Corporation.  All Rights Reserved.
 *
 *  The AuditInfo class contains data for a single audit point.
 *  AuditInfo is typically buffered on an AuditStream until it
 *  is written to the AuditLog.
 * 
 */

using System;
using System.Collections.Generic;
using System.Text;

using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService
{
    public class AuditInfo
    {
        private ulong userPuid = 0;
        private Guid correlationId = Guid.Empty;
        private string subsystem;
        private string apiName;
        private string auditMessage;
        private string auditParams;
        private DateTime timestamp = DateTime.UtcNow;
        private bool optional =  false;

        public AuditInfo()
        {
        }

        public AuditInfo(
            ulong userPuid,
            Guid correlationId,
            string subsystem,
            string apiName,
            string auditMessage,
            string auditParams
        )
        {
            this.userPuid = userPuid;
            this.correlationId = correlationId;
            this.subsystem = subsystem;
            this.apiName = apiName;
            this.auditMessage = auditMessage;
            this.auditParams = auditParams;
        }

        public AuditInfo(
            ulong userPuid,
            Guid correlationId,
            string subsystem,
            string apiName,
            string auditMessage,
            string auditParams,
            DateTime timestamp,
            bool optional
        )
        {
            this.userPuid = userPuid;
            this.correlationId = correlationId;
            this.subsystem = subsystem;
            this.apiName = apiName;
            this.auditMessage = auditMessage;
            this.auditParams = auditParams;
            this.timestamp = timestamp;
            this.optional = optional;
        }

        public ulong UserPuid
        {
            get { return userPuid; }
        }

        public Guid CorrelationId
        {
            get { return correlationId; }
            set { correlationId = value; }
        }

        public string ApiName
        {
            get { return apiName; }
        }

        public string Message
        {
            get { return auditMessage; }
        }

        public bool Optional
        {
            get { return optional; }
        }

        public string Subsystem
        {
            get { return subsystem; }
        }

        public string AuditParams
        {
            get { return auditParams; }
        }

        public DateTime Timestamp
        {
            get { return timestamp; }
        }

        private void PrintAuditInfo()
        {
            Global.RO.Info("");
            Global.RO.Info("UserPuid:                 0x{0:X}", UserPuid);
            Global.RO.Info("CorrelationId:           {0}", CorrelationId);
            Global.RO.Info("SubSystem:              {0}", Subsystem);
            Global.RO.Info("Api:                          {0}", ApiName);
            Global.RO.Info("Audit Message:          {0}", Message);
            Global.RO.Info("Xml:                         {0}", AuditParams);
            Global.RO.Info("");
        }

        public static void VerifyAuditInfo(AuditInfo expectInfo, AuditInfo info)
        {
            ValueCheck.Test("UserPuid", expectInfo.UserPuid, info.UserPuid);
            ValueCheck.Test("Correlation id", expectInfo.CorrelationId.ToString(), info.CorrelationId.ToString());
            ValueCheck.Test("SubSystem", expectInfo.Subsystem, info.Subsystem);
            ValueCheck.Test("Api", expectInfo.ApiName, info.ApiName);
            ValueCheck.Test("Audit Message", expectInfo.Message, info.Message);

            if (!string.IsNullOrEmpty(expectInfo.AuditParams))
                ValueCheck.Test("Xml", expectInfo.AuditParams, info.AuditParams);
        }

        public static void VerifyAuditInfoArray(AuditInfo[] expectAuditInfos, AuditInfo[] auditInfos)
        {
            ValueCheck.Test("Audit info array size", expectAuditInfos.GetLength(0), auditInfos.GetLength(0));

            Guid lastGuid = Guid.Empty;
            for (int i = 0; i < expectAuditInfos.GetLength(0); i++)
            {
                Global.RO.Info("Compare audit info # " + i);
                expectAuditInfos[i].PrintAuditInfo();
                auditInfos[i].PrintAuditInfo();

                // verify the correlation ids are in correct order, even we don't know what exactly the correlation ids are.
                if (expectAuditInfos[i].CorrelationId != lastGuid)
                {
                    lastGuid = expectAuditInfos[i].CorrelationId;
                    expectAuditInfos[i].CorrelationId = auditInfos[i].CorrelationId;
                }
                else
                {
                    expectAuditInfos[i].CorrelationId = expectAuditInfos[i - 1].CorrelationId;
                }

                VerifyAuditInfo(expectAuditInfos[i], auditInfos[i]);
            }
        }

    }
}
