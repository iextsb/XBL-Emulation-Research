// HistoryDetails.cs
// Copyright (c) Microsoft Corporation.  All Rights Reserved.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

using xonline.common.config;
using xonline.common.mgmt;
using xonline.common.service;
using xonline.common.sql.webstore;
using System.Xml.Serialization;

namespace xonline.server.xmachine.fd
{
    [Serializable]
    public class HistoryParams
    {
        public string StoredProc;
        public string ThresholdSetting;
        public string IntervalSetting;
        public XEvent.Id EventId;
        public string Message;
        public byte[] Reasons;
        public bool UseHash;

        public HistoryParams(string storedProcIn, string thresholdSettingIn, string intervalSettingIn, XEvent.Id eventIdIn, string messageIn, params byte[] reasonsIn)
        {
            StoredProc = storedProcIn;
            ThresholdSetting = thresholdSettingIn;
            IntervalSetting = intervalSettingIn;
            EventId = eventIdIn;
            Message = messageIn;
            Reasons = reasonsIn;
            UseHash = true;
        }

        public HistoryParams(string storedProcIn, string thresholdSettingIn, string intervalSettingIn, XEvent.Id eventIdIn, string messageIn, bool useHash, params byte[] reasonsIn)
        {
            StoredProc = storedProcIn;
            ThresholdSetting = thresholdSettingIn;
            IntervalSetting = intervalSettingIn;
            EventId = eventIdIn;
            Message = messageIn;
            Reasons = reasonsIn;
            UseHash = useHash;
        }

        public int Threshold { get { return Config.GetIntSetting(ThresholdSetting); } }
        public int Interval { get { return Config.GetIntSetting(IntervalSetting); } }
    }

    public abstract class HistoryDetails
    {
        public Puid  UserPuid;
        public Puid  MachinePuid;
        public string IpAddress;
        public DateTime Timestamp;
        public HResult HResult;
        public byte Reason;
        [XmlIgnore]
        public string Details;

        public HistoryDetails()
        {
        }
 
        public HistoryDetails(Puid userPuidIn, Puid machinePuidIn, string ipAddressIn, HResult hrIn, byte reasonIn)
        {
            UserPuid    = userPuidIn;

            MachinePuid = (Puid)machinePuidIn;
            IpAddress   = ipAddressIn;

            Timestamp   = DateTime.UtcNow;
            HResult     = hrIn;
            Reason      = reasonIn;
        }
    }

    public class HistorySummary
    {
        public DateTime? First { get; set; }
        public DateTime? Last { get; set; }
        public int Total { get; set; }
        public int Unique { get; set; }

        public HistorySummary()
        {
        }

        public HistorySummary(HistoryDetails[] historyDetails)
        {
            Unique = Total = historyDetails.Length;

            foreach (HistoryDetails historyDetail in historyDetails)
            {
                if ((First == null) || (historyDetail.Timestamp < First))
                {
                    First = historyDetail.Timestamp;
                }

                if ((Last == null) || (historyDetail.Timestamp > Last))
                {
                    Last = historyDetail.Timestamp;
                }
            }
        }

    }

}
