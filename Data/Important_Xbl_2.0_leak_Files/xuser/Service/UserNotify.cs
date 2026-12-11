using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Web;

using xonline.common.config;
using xonline.common.exceptions;
using xonline.common.feapp;
using xonline.common.service;
using xonline.common.sql.webstore;
using xonline.xuser.contract;

namespace xonline.xuser.service
{
    public class UserNotifyEntry : WireData
    {
        public  string SgAddress;
        public  int    Id;
        public  Puid   MachinePuid;
        public  string IpAddress;
        public  Puid[] UserPuids;
        public  bool   SignIn;

        public override WireData ReadStream(BinaryReader reader)
        {
            reader.ReadInt16(); // notification type   - don't need;
            reader.ReadInt16(); // notification length - don't need;

            SgAddress   = new IPAddress(reader.ReadUInt32()).ToString();
            Id          = reader.ReadInt32();
            MachinePuid = (Puid) reader.ReadInt64();

            reader.ReadBytes(4); // reserved bytes - don't need

            // simplify the logic further down by filtering out all
            // of the invalid user puids here (those set  to  zero)

            List<Puid> userPuids = new List<Puid>();

            for (int i = 0; i < 4; i++) {
                Puid userPuid = (Puid) reader.ReadInt64();
                if (userPuid != 0) userPuids.Add(userPuid);
            }

            // make our puids easy to access (an array) and read in
            // the  notification type  (SignIn == 0,  Signout == 1)

            UserPuids = userPuids.ToArray();
            IpAddress = new IPAddress(reader.ReadUInt32()).ToString();
            SignIn    = reader.ReadInt32() == 0;

            return this;
        }
    }


    public class UserNotifyRequest : XRLObject2
    {
        public UserNotifyEntry[] UserNotifyEntries = new UserNotifyEntry[0];

        public override WireData ReadStream(BinaryReader binaryReader)
        {
            List<UserNotifyEntry> userNotifyEntries = new List<UserNotifyEntry>();

            while (binaryReader.BaseStream.Position < binaryReader.BaseStream.Length)
            {
                UserNotifyEntry userNotifyEntry = new UserNotifyEntry();
                userNotifyEntry.ReadStream(binaryReader);
                userNotifyEntries.Add(userNotifyEntry);
            }

            UserNotifyEntries = userNotifyEntries.ToArray();
            return this;
        }
    }
    

    
    public class UserNotifyResponse : XRLObject2 {
    }

    public class UserNotify : FrontEndHandler<UserNotifyRequest, UserNotifyResponse>
    {
        public override HResult ProcessRequest(
            HttpContext              context,
            UserNotifyRequest      request,
            out UserNotifyResponse response
        )
        {
            HResult hr = HResult.S_OK;
            Exception savedException = null;
            response = new UserNotifyResponse();

            try
            {
                using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE)) {
                    for (int i = 0; i < request.UserNotifyEntries.Length; i++) {
                        try {
                            ProcessEntry(ws, request.UserNotifyEntries[i]);
                        }

                        catch (Exception e) {
                            if (hr == HResult.S_OK) hr = XblException.GetHResult(e);
                            if (savedException == null) savedException = e;
                        }
                    }
                }
            }

            finally {
                if (savedException != null) throw savedException;
            }

            return hr;
        }


        public void ProcessEntry(WSClient ws, UserNotifyEntry entry)
        {
            HResult hr = HResult.S_OK;
            Exception savedException = null;

            try {
                for (int i = 0; i < entry.UserPuids.Length; i++)
                {
                    // write a separate record for each user in the entry
                    // each one will be on a different database partition

                    try {
                        ws.Parameters.Clear();
                        ws.StoredProc = "p_xuser_machine_signinout";
                        ws.SetHashVal(entry.UserPuids[i]);

                        ws.AddParameter("@bi_user_puid",    entry.UserPuids[i]);
                        ws.AddParameter("@bi_machine_puid", entry.MachinePuid);
                        ws.AddParameter("@vc_ip_address",   entry.IpAddress);
                        ws.AddParameter("@b_is_signin",     entry.SignIn ? 1 : 0);

                        ws.ExecuteNonQuery();
                    }

                    // keep going if we run into an exception,  but  keep
                    // the status around so we can properly log the error

                    catch (Exception e) {
                        if (savedException == null) savedException = e;
                        if (hr == HResult.S_OK) hr = XblException.GetHResult(e);
                    }
                }
            }

            // log a single row for each entry (containing all the users)
            // UserNotify|hr|id|machinePuid|IpAddress|SignIn|User0|......

            finally
            {
                string s = string.Format(
                    "UserNotify|{0}|{1}|0x{2}|{3}|{4}|{5}", hr, entry.SgAddress, entry.Id.ToString("X8"),
                    entry.MachinePuid, entry.IpAddress, entry.SignIn
                );

                for (int i = 0; i < entry.UserPuids.Length; i++) {
                    s += "|" + entry.UserPuids[i].ToString();
                }

                Logging.Log(s);
            }

            if (savedException != null) throw savedException;
        }
    }
}
