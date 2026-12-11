using System;
using System.Collections.Generic;
using Microsoft.Webstore.WstClient;

using xonline.common.config;
using xonline.common.exceptions;
using xonline.common.service;
using xonline.common.user;
using xonline.common.sql.webstore;
using xonline.common.crypto;
using xonline.xuser.contract;
using xonline.common.mgmt;

namespace xonline.xuser.service
{
    public static class HeuristicExtensions
    {
        #region HeuristicChecks
        public static void ThresholdCheck(this Puid hashVal, HistoryParams historyParams, HistorySummary historySummary)
        {
            if (historySummary.Unique > historyParams.Threshold)
            {
                string message = string.Format(historyParams.Message, hashVal, historyParams.Threshold, historyParams.Interval);
                Xom.NtEvent(historyParams.EventId, message);
            }
        }

        public static void HijackingCheck(this HistorySummary hs, HistoryDetails hd)
        {
            // check to see if we are enabled to check  for
            // hijacking attempts. if not then just get out

            int hijackingIntervalHours = Config.GetIntSetting(Setting.xuacs_hijackingIntervalHours);
            if (hijackingIntervalHours <= 0) return;

            DateTime since = DateTime.UtcNow.AddHours(-hijackingIntervalHours);
            UserHistory userHistory = new UserHistory(hd.UserPuid, since, true);
            if (userHistory == null) return;

            HistoryEvent historyEvent = userHistory.Check();
            if (historyEvent != null) historyEvent.Log();
        }
        #endregion
    }
}
