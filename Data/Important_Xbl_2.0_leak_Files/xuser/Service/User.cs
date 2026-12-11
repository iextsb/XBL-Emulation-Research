using System;
using System.Collections.Generic;

using xonline.common.config;
using xonline.common.exceptions;
using xonline.common.service;
using xonline.common.sql.webstore;

using Microsoft.Webstore.WstClient;

namespace xonline.xuser.service
{
    public class User
    {
        public User(ulong userPuid) 
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.StoredProc = "p_xuser_user_get";
                ws.SetHashVal(userPuid);

                ws.AddParameter("@bi_user_puid", userPuid);

                using (WstDataReader reader = ws.Execute())
                {
                    if (reader.HasRows)
                    {
                        if (!reader.Read())
                        {
                            throw new Exception("Error loading user from database, " + ((Puid)userPuid).ToString());
                        }

                        Xuid = WSClient.GetPuid(reader, "bi_user_puid");
                        Puid = WSClient.GetPuid(reader, "bi_user_passport_puid");
                        Gamertag = WSClient.GetString(reader, "vc_gamertag");
                        Birthdate = WSClient.GetDateTime(reader, "dt_birthdate");
                        Country = WSClient.GetByte(reader, "ti_country_id");
                        Language = WSClient.GetInt32(reader, "i_language_id");
                    }
                }
            }
        }

        public void Reset() 
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                // yeah, yeah.  we are using someone elses
                // sproc. hotfixes can be like that.  sigh.
                
                ws.StoredProc = "p_xuacs_set_reset_date";
                ws.SetHashVal(Xuid);

                ws.AddParameter("@userpuid", Xuid);
                ws.AddParameter(ParamType.RETVAL, "@hr", 0);

                ws.ExecuteScalar();
                HResult hr = (uint) ws.GetIntParameter("@hr");

                if (hr.IsFailure())
                {
                    throw new XblException(hr, "Error saving user to database, {0}", (Puid) Xuid);
                }
            }
        }
        
        public ulong Xuid         { get; private set; }
        public ulong Puid         { get; private set; }
        public string Gamertag    { get; private set; }
        public DateTime Birthdate { get; private set; }
        public int Country        { get; private set; }
        public int Language       { get; private set; }
    }
    
}
