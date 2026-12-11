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
    public static class HistoryExtensions
    {
        public static void Read(this HistorySummary hs, WstDataReader reader, bool readFirst)
        {
            if (readFirst)
            {
                if (!reader.Read())
                {
                    throw new XRLException(
                        HResult.XONLINE_E_DATABASE_RESULT_ERROR,
                        XEvent.Id.ACCOUNTS_HISTORY_GET_ERROR,
                        "Error reading history summary information"
                    );
                }
            }

            hs.Unique = WSClient.IsDBNull(reader, "i_unique") ? 0 : WSClient.GetInt32(reader, "i_unique");
            hs.Total = WSClient.IsDBNull(reader, "i_total") ? 0 : WSClient.GetInt32(reader, "i_total");
            hs.First = WSClient.IsDBNull(reader, "dt_first") ? (DateTime?)null : WSClient.GetDateTime(reader, "dt_first");
            hs.Last = WSClient.IsDBNull(reader, "dt_last") ? (DateTime?)null : WSClient.GetDateTime(reader, "dt_last");
        }
    }
}
