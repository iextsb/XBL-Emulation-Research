using ServerTestFramework.LiveService.Auth.Asn;

namespace ServerTestFramework.LiveService.Auth
{
    /// <summary> Holds a passport ticket and associated session key (if any) </summary>
    public class PassportTicket
    {
        public byte []Bytes; //Bytes of the passport ticket
        public byte []Key;   //Session key for the passport ticket

        public PassportTicket()
        {
        }

        public PassportTicket(byte []ticketBytes, byte []ticketSessionKey)
        {
            Bytes=ticketBytes;
            Key=ticketSessionKey;
        }

        public PassportTicket Clone()
        {
            PassportTicket copy=new PassportTicket();

            copy.Bytes=(byte[])Bytes.Clone();
            copy.Key=(byte[])Key.Clone();

            return copy;
        }
    };

    /// <summary> Utility to create a passport user and/or get a passport ticket. </summary>
    public class PassportAuth
    {
        public string UserName;     //Passport user name
        public string Password;     //Passport user password
        public ulong  Puid;         //passport puid

        public bool   EncryptForPanoramaByDefault=false; //TODO: After panorama switches to using the new preauth, we should change this to true.

        private System.Collections.Generic.Dictionary<string, PassportTicket> tickets=new System.Collections.Generic.Dictionary<string, PassportTicket>();

        /// <summary> Creates a passport user through uacs and populates the UserName and Password fields. </summary>
        public void CreateUser()
        {
            ServerTestFramework.LiveService.UserAccount.UacsCommon uc=new ServerTestFramework.LiveService.UserAccount.UacsCommon();
            ServerTestFramework.LiveService.UserAccount.UacsCommon.PassportUser ppu=null;
            for (int i=0; i<10; ++i)
            {
                try
                {
                    ppu=uc.CreatePassportUser();
                    break;
                }
                catch (System.Exception e)
                {
                    if (i==9) throw;
                    Global.RO.Debug("CreatePassportUser failed(will retry) on try "+(i+1)+" of 10 :"+e.Message);
                }
            }

            UserName=ppu.MemberName;
            Password=ppu.Password;
            Puid=ppu.PassportPuid;
        }

        /// <summary> Clears all cached passport tickets. </summary>
        public void ClearTickets()
        {
            tickets=new System.Collections.Generic.Dictionary<string, PassportTicket>();
        }

        /// <summary> Retrieves a passport ticket for the specific policy (from cache if able, else hits passport).  If no username/password has been set a user will be created. </summary>
        public PassportTicket GetTicket(string policy, AuthClientBase.PassportSite rpsSiteToUse)
        {
            return GetTicket(policy, AuthClientBase.GetPassportSite(rpsSiteToUse));
        }

        /// <summary> Retrieves a passport ticket for the specific policy (from cache if able, else hits passport).  If no username/password has been set a user will be created. </summary>
        public PassportTicket GetTicket(string policy, string rpsSite)
        {
            if (UserName==null || Password==null)
            {
                CreateUser();
            }

            string key=MakeKeyFromParams(policy, rpsSite);

            if (tickets.ContainsKey(key))
            {
                return tickets[key];
            }

            PassportTicket newTicket=new PassportTicket();
            AuthClientBase.GetPassportTicket(UserName, Password, out newTicket.Bytes, out newTicket.Key, policy, rpsSite);
            tickets[key]=newTicket;
            return newTicket;
        }

        /// <summary> Returns a cached ticket if there is one, without preference for which ticket type it is. </summary>
        public PassportTicket GetRandomCachedTicket()
        {
            foreach (System.Collections.Generic.KeyValuePair<string, PassportTicket> pairs in tickets)
            {
                return pairs.Value;
            }

            return null;
        }

        /// <summary> Returns whether there is a cached ticket for the specific policy. </summary>
        public bool HasCachedTicket(string policy, AuthClientBase.PassportSite rpsSiteToUse)
        {
            return HasCachedTicket(policy, AuthClientBase.GetPassportSite(rpsSiteToUse));
        }

        /// <summary> Returns whether there is a cached ticket for the specific policy. </summary>
        public bool HasCachedTicket(string policy, string rpsSite)
        {
            string key=MakeKeyFromParams(policy, rpsSite);

            foreach (System.Collections.Generic.KeyValuePair<string, PassportTicket> pairs in tickets)
            {
                if (pairs.Key==key)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary> Stores a ticket in the cache for a user for a policy. </summary>
        public void SetTicket(string policy, AuthClientBase.PassportSite rpsSiteToUse, PassportTicket ticket)
        {
            SetTicket(policy, AuthClientBase.GetPassportSite(rpsSiteToUse), ticket);
        }

        /// <summary> Stores a ticket in the cache for a user for a policy. </summary>
        public void SetTicket(string policy, string rpsSite, PassportTicket ticket)
        {
            string key=MakeKeyFromParams(policy, rpsSite);
            tickets[key]=ticket;
        }

        /*
        Our KDC isn't accepting these tickets for some reason.  Additionally they have a different size than real tickets, so aren't suitable for most KDC testing.  Perhaps someday we will revisit this.
        /// <summary> Populates the class with fields from ticket parameters and synthesizes a passport ticket.  If ticketParams is null a default will be generated. </summary>
        public void LoadAndSynthesizeTicket(ServerTestFramework.LiveService.Auth.RPSTicketGen.TicketParameters ticketParams)
        {
            if (ticketParams==null)
            {
                ticketParams=new ServerTestFramework.LiveService.Auth.RPSTicketGen.TicketParameters();
                ticketParams.Puid=unchecked((long)ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.NextUlong());
            }

            UserName=ticketParams.MemberName;
            Password="NotReal";
            Puid=unchecked((ulong)ticketParams.Puid);

            ServerTestFramework.LiveService.Auth.RPSTicketGen.TicketGen.GenerateTicketBytes(ticketParams, out Ticket, out TicketKey);
        }*/

        private static string MakeKeyFromParams(string policy, string rpsSite)
        {
            return policy+"\0"+rpsSite;
        }

        private static void MakeParamsFromKey(string key, out string policy, out string rpsSite)
        {
            int splitter=key.IndexOf("\0");
            policy=key.Substring(0, splitter);
            rpsSite=key.Substring(splitter+1);
        }

        public PassportAuth Clone()
        {
            PassportAuth copy=new PassportAuth();

            copy.UserName=UserName;
            copy.Password=Password;
            copy.Puid=Puid;
            copy.EncryptForPanoramaByDefault=EncryptForPanoramaByDefault;

            foreach (string key in tickets.Keys)
            {
                string policy, rpsSite;
                MakeParamsFromKey(key, out policy, out rpsSite);

                copy.SetTicket(policy, rpsSite, tickets[key].Clone());
            }

            return copy;
        }
    };

    /// <summary> Minimal amount of information needed to authenticate a user with the KDC. </summary>
    public class KdcUser
    {
        public ulong         UserID;
        public string        Gamertag;
        public byte        []XenonKey; //Xbox360 users require this. 16 bytes
        public byte        []XboxKey;  //Xbox1 users require this. 16 bytes
        public PassportAuth  Passport; //PC users require this

        /// <summary> Creates an xbox user and creates a passport and links them. </summary>
        public void CreateUser()
        {
            CreateUser(false);
        }

        /// <summary> Creates a user with a specific name, and optionally creates a passport for them. </summary>
        public void CreateOrUseExisting(string gamertag, bool hasPassport)
        {
            //create xbox user
            ServerTestFramework.Database.UserEditor xbu=ServerTestFramework.Database.UserEditor.CreateOrUseExistingGamerTag(gamertag);
            UserID=xbu.Puid;
            Gamertag=xbu.Gamertag;
            XboxKey=xbu.XboxKey;
            XenonKey=xbu.XenonKey;

            //create and link passport
            if (hasPassport)
            {
                LinkPassport(null);
            }
        }

        /// <summary> Uses an existing user with a specific name. </summary>
        public void UseExisting(string gamertag)
        {
            ServerTestFramework.Database.UserEditor xbu=ServerTestFramework.Database.UserEditor.FromGamerTag(gamertag);
            UserID=xbu.Puid;
            Gamertag=xbu.Gamertag;
            XboxKey=xbu.XboxKey;
            XenonKey=xbu.XenonKey;
        }

        /// <summary> Uses an existing user with a specific name. </summary>
        public void UseExisting(ulong puid)
        {
            ServerTestFramework.Database.UserEditor xbu = ServerTestFramework.Database.UserEditor.FromPuid(puid);
            UserID = xbu.Puid;
            Gamertag = xbu.Gamertag;
            XboxKey = xbu.XboxKey;
            XenonKey = xbu.XenonKey;
        }

        /// <summary> Creates an xbox user with a random name, and optionally creates a passport and links them. </summary>
        public void CreateUser(bool hasPassport)
        {
            //create xbox user
            ServerTestFramework.Database.UserEditor xbu=ServerTestFramework.Database.UserEditor.CreateNew();
            UserID=xbu.Puid;
            Gamertag=xbu.Gamertag;
            XboxKey=xbu.XboxKey;
            XenonKey=xbu.XenonKey;

            //create and link passport
            if (hasPassport)
            {
                LinkPassport(null);
            }
        }

        /// <summary> </summary>
        public void SetFakeUser(string gamertag, bool genPassport)
        {
            UserID=1;
            Gamertag=gamertag;
            XenonKey=new byte[16];
            XboxKey=XenonKey;

            if (genPassport)
            {
                Passport=new PassportAuth();
                Passport.CreateUser();
            }
        }

        /// <summary> Links this user to a passport.  If pp is null, a new one will be created. </summary>
        public void LinkPassport(PassportAuth pp)
        {
            if (pp==null)
            {
                pp=new PassportAuth();
                pp.CreateUser();
            }

            Passport=pp;

            ServerTestFramework.Database.UserEditor xbu=ServerTestFramework.Database.UserEditor.FromPuid(UserID);
            xbu.LinkPassport(Passport.Puid);
        }

        /*
        Our KDC isn't accepting these tickets for some reason.  Additionally they have a different size than real tickets, so aren't suitable for most KDC testing.  Perhaps someday we will revisit this.
        /// <summary> Generates a synthesized passport ticket and links the user to that passport.  If ticketParams is null a default will be created. </summary>
        public void LinkSynthesizedTicket(ServerTestFramework.LiveService.Auth.RPSTicketGen.TicketParameters ticketParams)
        {
            if (Passport==null)
            {
                Passport=new PassportAuth();
            }

            Passport.LoadAndSynthesizeTicket(ticketParams);

            ServerTestFramework.Database.UserEditor xbu=ServerTestFramework.Database.UserEditor.FromPuid(UserID);
            xbu.LinkPassport(Passport.Puid);
        }*/

        public KdcUser Clone()
        {
            KdcUser copy=new KdcUser();
            copy.UserID=UserID;
            copy.Gamertag=Gamertag;
            copy.XenonKey=(byte[])XenonKey.Clone();
            copy.XboxKey=(byte[])XboxKey.Clone();
            copy.Passport=Passport.Clone();
            return copy;
        }
    };
}
