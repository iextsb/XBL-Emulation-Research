using System;
using System.Text;
using System.IO;
using System.Threading;
using System.Reflection;
using ServerTestFramework;
using System.Collections;
using System.DirectoryServices;
using System.Security.Cryptography;

using Microsoft.Webstore.WstClient;
using xonline.common.sql.webstore;
using xonline.common.config;

using ServerTestFramework.WebWidget;
using ServerTestFramework.Utilities;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService.UserAccount.WebService2;
using ServerTestFramework.LiveService.Billing;


namespace ServerTestFramework.LiveService.UserAccount
{
    /// <summary>
    /// This class will be aggregated into TestBase to provide common UACS functionality
    /// </summary>
    public partial class UacsCommon
    {
        private const int MAX_XEUSER_THREAD_COUNT = 3;
        private const int NUM_PASSPORT_CREATION_RETRIES = 10;

        public static readonly uint DashTitleId_Xbox = 0xFFFE0000;
        public static readonly uint DashTitleId_Xenon = 0xFFFE07D1;
                public static readonly uint WM_TitleId = 0x584D07D6;

        public RandomEx Random;
        private static PassportTestClient m_passportClient = new PassportTestClient();

        class CreatePrivateUsersThread : ThreadBase
        {
            public int            MaxEntries;
            public string        Prefix;
            public CPUIDList    PuidList;
            public bool            Link;

            protected override void ThreadBody()
            {
                UacsCommon ua=new UacsCommon();
                WCUserAccount wcua=null;
                if( Link )
                {
                    wcua = new WCUserAccount();
                }

                while (PuidList.GetSize()<MaxEntries)
                {
                    ulong l=0;
                    Owner ownr=ua.GenerateOwner();
                    ownr.gamertag=Prefix+ua.Random.GenerateRandomNameString(6);
                    try
                    {
                        l=ownr.Create();
                    }
                    catch (System.IO.IOException e)
                    {
                        Global.RO.Warn("UACSCommon.CreatePrivateUsers, failed to create an account with:" + e.ToString());
                        continue;
                    }
                    if (l!=0)
                    {
                        byte[] webId = null;

                        if( Link )
                        {
                            webId = ua.GenerateWebId( l );
                            wcua.LinkUser( webId, true, ownr );
                        }
                        PuidList.Add( l, ownr.gamertag, webId );
                    }
                    else
                        ownr.Dump();
                }
            }
        }

        public CPUIDList CreatePrivateUsers(string prefix, int count )
        {
            return( CreatePrivateUsers( prefix, count, false ) );
        }
        public CPUIDList CreatePrivateUsers(string prefix, int count, bool linked )
        {
            CPUIDList myList=new CPUIDList(count);
            int i;
            int maxThreads=10;

            if(prefix.Length>7)
                throw new ArgumentException("Prefix length must be at most 7 characters");

            // First get all the users in the UODB that match this prefix
            UodbWS.PopulatePuidList(prefix,ref myList);

            // Then Get their webID's if we want them linked
            if( linked )
            {
                WCUserAccount wcua = new WCUserAccount();

                for( i = 0; i < myList.GetSize(); ++i )
                {
                    UserWebMappingList linkList = UodbWS.GetUserWebMapping( myList[i].Puid );

                    if( linkList.Length == 1 )
                    {
                        if( linkList[0].Puid != myList[i].Puid  )
                            throw new Exception( "Puid doesn't match linked user" );

                        myList[i].WebId = linkList[0].GamerWebId;
                    }
                    else if( linkList.Length == 0 )
                    {
                        Owner ownerReloaded = new Owner( myList[i].GamerTag );
                        byte[] webId = GenerateWebId( myList[i].Puid );
                        wcua.LinkUser( webId, true, ownerReloaded );
                        myList[i].WebId = webId;
                    }
                    else
                    {
                        throw new Exception( "WTF" );
                    }
                }
            }

            if (myList.GetSize()!=count)
            {
                // Ok, we need some more. Spawn threads!
                CreatePrivateUsersThread []threads=new CreatePrivateUsersThread[maxThreads];
                try
                {
                    for (i=0; i<maxThreads; i++)
                    {
                        threads[i]=new CreatePrivateUsersThread();
                        threads[i].MaxEntries=count;
                        threads[i].Prefix=prefix;
                        threads[i].PuidList=myList;
                        threads[i].Link = linked;
                        threads[i].Go();    // fly! fly my pretties!
                    }

                    Global.RO.Info("Creating "+count+" users with prefix ["+prefix+"]");

                    ProgressInfo progress = new ProgressInfo("Creating user", (uint)count, 1);

                    // Ok, now let's just wait for the list to be filled up
                    while (myList.GetSize()<count)
                    {
                        progress.SetValue((uint)myList.GetSize());
                        Thread.Sleep(250);
                    }

                    progress.SetValue((uint)count);

                    // Make sure  everyones done with puidlist
                    for( i=0; i < maxThreads; i++ )
                    {
                        while( threads[i].TaskThread.IsAlive )
                        {
                            Thread.Sleep( 10 );
                        }
                    }
                }
                catch (System.Threading.ThreadAbortException) //if our thread is being aborted, abort our little children too
                {
                    for(i=0; i<maxThreads; ++i)
                    {
                        if (threads[i]!=null && threads[i].TaskThread!=null)
                            threads[i].TaskThread.Abort();
                    }
                }
            }

            Global.RO.Info("Created "+(linked?"and linked ":"")+myList.GetSize()+" users, prefix ["+prefix+"]");
            return myList;
        }

        public byte[] GenerateWebId()
        {
            return GenerateWebId((ulong)Random.Next());
        }

        public UacsCommon()
        {
            this.Random = new RandomEx();
        }

        public byte[] GenerateWebId(ulong puid)
        {
            return WCUserAccount.PuidToWebID( puid );
        }

        public ulong CreateUser()
        {
            return CreateUser(GenerateOwner());
        }

        public ulong CreateUser(Owner.Country country)
        {
            return CreateUser(GenerateOwner(country));
        }

        public ulong CreateUser(byte country)
        {
            return CreateUser(GenerateOwner(country));
        }

        public ulong CreateUser(Owner ownr)
        {

            ulong puid=ownr.Create();
            if (puid==0)
                throw new UnexpectedTestResultException("Puid returned from CreateUser was 0");
            Global.RO.Info("Created user: "+ownr.gamertag+", PUID: " + puid + " (" + puid.ToString("x") + ")");

            return puid;
        }

        /// <summary>
        /// Generates and creates a user.
        /// </summary>
        /// <param name="ownr"></param>
        /// <returns></returns>
        public ulong CreateUser(out Owner ownr)
        {
            ownr=GenerateOwner();
            return CreateUser(ownr);
        }

        public Owner GenerateOwner()
        {
            Owner NewOwner=new Owner(Random.GenerateRandomString(15));
            return NewOwner;
        }

        public Owner GenerateOwner(Owner.Country cc)
        {
            return GenerateOwner((byte) cc);
        }

        public Owner GenerateOwner(byte CountryCode)
        {
            Owner NewOwner=new Owner(Random.GenerateRandomString(15));
            NewOwner.SetAddress(CountryCode);
            return NewOwner;
        }

        public void GenerateVisaCard(ulong userPuid)
        {
            XRLXeAddPaymentInstrument request = new XRLXeAddPaymentInstrument();

            request.UserPuid = userPuid;
            request.MachinePuid = 0x00ff00ff00ff00ff;    // this can be any number
            request.PaymentInstrumentType = (byte)XRLXeAddPaymentInstrument.PaymentInstrumentTypeEnum.CreditCard;

            // address info
            request.AddressInfo = new AddressInfoData();
            request.AddressInfo.Street1       = "4455 148th Ave NE";
            request.AddressInfo.Street2       = "";
            request.AddressInfo.City          = "Bellevue";
            request.AddressInfo.District      = "";
            request.AddressInfo.State         = "WA";
            request.AddressInfo.PostalCode    = "98007";

            request.PhoneInfo = new PhoneInfoData();
            request.PhoneInfo.PhonePrefix     = "425";
            request.PhoneInfo.PhoneNumber     = "861-6245";
            request.PhoneInfo.PhoneExtension  = "";

            request.CreditCardInfo = new CreditCardInfoData();
            request.CreditCardInfo.AccountHolderName  = "Mike Martinsen";
            request.CreditCardInfo.AccountNumber      = ServerTestFramework.Utilities.CreditCardRandomizer.GetRandomAccountNumber("visa");
            request.CreditCardInfo.CardType           = (byte)CreditCardInfoData.CreditCardType.Visa;
            request.CreditCardInfo.CcvNumber          = "123";
            request.CreditCardInfo.ExpirationDate     = DateTime.UtcNow.AddYears(2);

            request.DirectDebitInfo = new DirectDebitInfoData();
            // no need to populate the dd info since we won't be using this.

            XRLXeAddPaymentInstrumentResponse response = new XRLXeAddPaymentInstrumentResponse();

            if (!request.Execute(out response))
            {
                throw new Exception("GenerateVisaCard failed: " + request.GetDumpString());
            }
        }

        public XRLXeGetPaymentInstrumentsResponse GetPaymentInstruments(ulong userPuid)
        {
            XRLXeGetPaymentInstruments request = new XRLXeGetPaymentInstruments();
            request.UserPuid = userPuid;
            request.MachinePuid = 0x9000000000000000;    // random value
            request.MaxResults = 999;

            XRLXeGetPaymentInstrumentsResponse response = new XRLXeGetPaymentInstrumentsResponse();
            if (!request.Execute(out response))
            {
                throw new Exception("GetPaymentInstruments failed: " + response.GetDumpString());
            }

            return response;
        }

        public static void XePassportGetEncryptedProxyParameters(int serviceId, out uint publicKeyPublicExponent,
            out byte[] publicKeyModulus, out byte[] publicKeyDigest, out string loginTokenRequest)
        {
            XRLXePassportGetEncryptedProxyParameters request = new XRLXePassportGetEncryptedProxyParameters();
            XRLXePassportGetEncryptedProxyParametersResponse response = new XRLXePassportGetEncryptedProxyParametersResponse();

            request.EPLServiceId = serviceId;
            if (!request.Execute(out response))
                throw new UnexpectedTestResultException("XRLXePassportGetEncryptedProxyParameters failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLXePassportGetEncryptedProxyParameters returned XErr=0x{0:x}", request.XErr));

            if (response.LoginTokenRequestLength == 0 || response.PublicKeyModulusLength == 0)
                throw new UnexpectedTestResultException("Expected non null LoginToken and PublicKeyModulus.");

            loginTokenRequest = response.LoginTokenRequest;
            publicKeyDigest = response.PublicKeyDigest;
            publicKeyModulus = response.PublicKeyModulus;
            publicKeyPublicExponent = response.PublicKeyPublicExponent;
        }

        public static byte[] XePassportLogin(string memberName, string password)
        {
            XRLXePassportLogin request = new XRLXePassportLogin();
            XRLXePassportLoginResponse response = new XRLXePassportLoginResponse();

            byte[] encryptedSessionKey = null;
            byte[] encryptedPassword = null;
            byte[] encryptedToken = null;

            // encrypt the parts we need for login.
            PassportTestClient passportTestClient = new PassportTestClient();
            passportTestClient.Init();
            passportTestClient.GenerateEncryptedLoginParts(password, out encryptedSessionKey, out encryptedPassword, out encryptedToken);

            // login with the member name
            request.PassportMemberName = memberName;
            request.EncryptedSessionKey = encryptedSessionKey;
            request.EncryptedPassword = encryptedPassword;
            request.EncryptedTokenRequest = encryptedToken;

            // try login.
            if (!request.Execute(out response)) return null;
            if (request.XErr != HResult.S_OK) return null;

            return response.SessionToken;
        }

        public PassportUser CreatePassportUser()
        {
            return CreatePassportUser((byte)XeUser.Country.US);
        }

        public PassportUser CreatePassportUser(byte countryId)
        {
            return CreatePassportUser(null, countryId);
		}
        public bool GetPassportMembernameExists(string memberName)
        {
            XRLXePassportGetPuidFromMemberName req = new XRLXePassportGetPuidFromMemberName();
            XRLXePassportGetPuidFromMemberNameResponse resp = new XRLXePassportGetPuidFromMemberNameResponse();
            req.memberName = memberName;
            req.memberNameLength = (ushort)memberName.Length;

            if (!req.Execute(out resp)) throw new Exception("XePassportGetPuidFromMemberName failed for user " + memberName + ": " + req.GetDumpString());
            if (req.XErr != HResult.S_OK)
                throw new Exception(String.Format("XePassportGetPuidFromMemberName failed (XErr={0}): {1}", req.XErr, req.GetDumpString()));

            if (resp.passportPuid != 0x0)
                return true;
            else
                return false;
        }

        public PassportUser CreatePassportUser(string memberName, byte countryId)
        {
            string password = "supersecret";

            if (string.IsNullOrEmpty(memberName))
            {
                for (int i = 0; i < NUM_PASSPORT_CREATION_RETRIES; i++)
                {
                    memberName = "xbltest-" + Guid.NewGuid().ToString() + Global.PassportMemberDomain;
                    if (!GetPassportMembernameExists(memberName))
                    {
                        break;
                    }
                    Global.RO.Info("Passport " + memberName + " already exists. retrying...");
                }
            }

            // create the passport user here.
            PassportUser ppu = new PassportUser();
            ppu.MemberName = memberName;
            ppu.Password = password;
            ppu.SecretQuestion = "Does your dog bite?";
            ppu.SecretAnswer = "It's not my dog.";

            XRLXePassportCreate request = new XRLXePassportCreate();
            XRLXePassportCreateResponse response = new XRLXePassportCreateResponse();

            request.PassportMemberName = ppu.MemberName;
            request.SecretQuestion = ppu.SecretQuestion;
            request.countryId = countryId;

            PassportTestClient passport = new PassportTestClient();
            passport.Init();
            passport.GenerateEncryptedCredentials("", ppu.Password, ppu.SecretAnswer, out request.EncryptedPassword);

            if (!request.Execute(out response)) throw new Exception("CreatePassportUser failed for user "+memberName + ": " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new Exception(String.Format("CreatePassportUser failed (XErr={0}): {1}", request.XErr, request.GetDumpString()));

            ppu.SessionToken = response.SessionToken;

            return ppu;
        }

        public enum CatalogStoreTypeEnum : int
        {
            Xbox360 = 1,
            Zune,
            GamesForWindows,
            Zest,   // the new Zune store for video
            TestStaticOfferStore = 100,
            TestDynamicOfferStore = 101,
            TestVideoStore = 10000
        }

        public enum MediaTypeEnum : uint
        {
            Game360 = 1,
            Movie = 2,
            TVShow = 3,
            MusicVideo = 4,
            ArcadeDemo = 5,
            ViralVideo = 7,
            TVEpisode = 8,
            TVSeason = 9,
            TVSeries = 10,
            TVNetwork = 11,
            Poster = 12,
            Podcast = 13,
            Image = 14,
            BoxArt = 15,
            ArtistPicture = 16,
            ScreenShot = 17,
            InGameContent = 18,
            GameDemo = 19,
            Theme360 = 20,
            Xbox1Game = 21,
            GamerTile = 22,
            ArcadeGame = 23,
            InGameConsumable = 24,
            Track = 25,
            Album = 26,
            AlbumDisc = 27,
            AlbumArt = 28,
            Music = 29,
            GameVideo = 30,
            BackgroundArt = 31,
            Playlist = 32,
            TVTrailer = 33,
            GameTrailer = 34,
            VideoShort = 35,
            Bundle = 36,
            CommunityGame = 37,
            Promotional = 39,
            MovieTrailer = 40,
            GamePackagedVideo = 42,
            AvatarItem = 47,
            PointsBundle = 49,
            GamerTagChange = 48,
            GameSubscription = 50,
            LiveSubscription = 51,
            AddonSubscription = 52,
            MobileGame = 58,
            MobilePDLC = 59,
            MobileConsumable = 60
        };
        public class PassportUser
        {
            public string MemberName;
            public string SecretQuestion;
            public byte[] SessionToken;

            private string m_password = "";
            private string m_secretAnswer = "";
            private byte[] m_encryptedPassword = null;

            public string Password
            {
                get { return m_password; }
                set
                {
                    m_encryptedPassword = null;    // reset the encrypted password
                    m_password = value;
                }
            }

            public string SecretAnswer
            {
                get { return m_secretAnswer; }
                set
                {
                    m_encryptedPassword = null;    // reset the encrypted password
                    m_secretAnswer = value;
                }
            }

            public byte[] EncryptedPassword
            {
                get
                {
                    // get the encrypted password here.
                    if (m_encryptedPassword == null)
                    {
                        m_passportClient.GenerateEncryptedCredentials("", Password, SecretAnswer, out m_encryptedPassword);
                    }
                    return m_encryptedPassword;
                }
            }

            public ulong PassportPuid
            {
                get
                {
                    if (this.SessionToken == null) throw new Exception("The passport puid can not be retrieved if the session token is null.");
                    if (this.SessionToken.Length < 28) throw new Exception("The session token is an unexpected length.");

                    // The puid is contained within the first 8 bytes of the session token.
                    // Extract the first 8 bytes and return it.
                    return (ulong)BitConverter.ToInt64(SessionToken, 0);
                }
            }
        }

        public class XeUserList : System.Collections.ArrayList
        {
            public XeUserList()
            {
            }

            public XeUserList(int Capacity)
            {
                base.Capacity = Capacity;
            }

            public new XeUser this[int index]
            {
                get
                {
                    return (XeUser)base[index];
                }
                set
                {
                    base[index] = value;
                }
            }
        }

        private static UserConfig config;
        private class UserConfig
        {
            public string Prefix;
            public bool UseRealPassport;
            public XeUserList UserList;

            public UserConfig(string Prefix, bool UseRealPassport, XeUserList UserList)
            {
                this.Prefix = Prefix;
                this.UseRealPassport = UseRealPassport;
                this.UserList = UserList;
            }
        }

        private void CreateXeUserThreadProc()
        {
            XeUser user;
            ulong xePuid = 0;
            int attempts = 0;
            int TotalAttempts = 10;

            do
            {
                attempts++;
                string gamerTag = Random.GenerateRandomString(config.Prefix, 15);
                user = new XeUser(config.UseRealPassport, gamerTag);

                try
                {
                    xePuid = user.Create();
                }
                catch (System.Exception)
                {
                    if (attempts == TotalAttempts)
                    {
                        throw;
                    }
                    Thread.Sleep(100);
                }
            } while (xePuid == 0 && attempts < TotalAttempts);

            if (xePuid == 0)
            {
                throw new ServerTestFramework.UnexpectedTestResultException("Unable to create Xenon users");
            }

            config.UserList.Add(user);
        }

        public XeUserList CreateXeUsers(string Prefix, int Count)
        {
            return (CreateXeUsers(Prefix, Count, false));
        }

        public XeUserList CreateXeUsers(string Prefix, int Count, bool UseRealPassport)
        {
            XeUserList xeUserList = new XeUserList(Count);
            config = new UserConfig(Prefix, UseRealPassport, xeUserList);

            uint currentCount = 0;
            uint threadCount = 0;
            Thread[] createXeUserThreads = new Thread[MAX_XEUSER_THREAD_COUNT];

            while (currentCount <= Count)
            {
                if (threadCount == MAX_XEUSER_THREAD_COUNT)
                {
                    bool finished = false;
                    while (!finished)
                    {
                        for (int index = 0; index < createXeUserThreads.Length; index++)
                        {
                            Thread thread = createXeUserThreads[index];
                            if ((thread.ThreadState & ThreadState.Stopped) == ThreadState.Stopped)
                            {
                                createXeUserThreads[index] = ThreadMaker.CreateThread(CreateXeUserThreadProc);
                                createXeUserThreads[index].Start();
                                currentCount++;
                                finished = true;
                            }
                        }
                        if (!finished)
                        {
                            Thread.Sleep(100);
                        }
                    }
                }
                else
                {
                    createXeUserThreads[threadCount] = ThreadMaker.CreateThread(CreateXeUserThreadProc);
                    createXeUserThreads[threadCount].Start();
                    threadCount++;
                    currentCount++;
                }
            }
            foreach (Thread thread in createXeUserThreads)
            {
                thread.Join();
            }
            return (xeUserList);
        }

        public static ulong RandomXenonMachineUid()
        {
            return ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.NextUlong() & 0x0000ffffffffffff | 0xfa00000000000000;
        }

        public static ulong CreateXenonMachineUid()
        {
            ulong puid = RandomXenonMachineUid() ;
            string sn = ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomAlphaNumericString(10,14);

            string sqlCmd = String.Format("insert into t_machines (bi_machine_puid,vc_serial_num,dt_blocked_date,dt_reset_date,ti_beta_user,si_hash_bucket,dt_change_datetime,i_beta_title_id) values ({0},'{1}','9999-12-31 00:00:00.000',getutcdate(),0,0,getutcdate(),null)", (long)puid, sn);
			UodbWS.ExecuteSQLNonQuery(sqlCmd, puid);

            return puid;
        }


        public static ulong RandomWM7MachineUid()
        {
            return ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.NextUlong() & 0x0000ffffffffffff | 0xfc00000000000000;
        }

        public static ulong CreateWM7MachineUid()
        {
            ulong puid = RandomWM7MachineUid() ;
            string sn = ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomAlphaNumericString(10,14);

            string sqlCmd = String.Format("insert into t_machines (bi_machine_puid,vc_serial_num,dt_blocked_date,dt_reset_date,ti_beta_user,si_hash_bucket,dt_change_datetime,i_beta_title_id) values ({0},'{1}','9999-12-31 00:00:00.000',getutcdate(),0,0,getutcdate(),null)", (long)puid, sn);
			UodbWS.ExecuteSQLNonQuery(sqlCmd, puid);

            return puid;
        }

        public static ulong RandomXboxcomMachineUid()
        {
            return ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.NextUlong() & 0x0000ffffffffffff | 0xFFED000000000000;
        }

        public static ulong CreateXboxcomMachineUid()
        {
            ulong puid = RandomXboxcomMachineUid() ;
            string sn = ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomAlphaNumericString(10,14);

            string sqlCmd = String.Format("insert into t_machines (bi_machine_puid,vc_serial_num,dt_blocked_date,dt_reset_date,ti_beta_user,si_hash_bucket,dt_change_datetime,i_beta_title_id) values ({0},'{1}','9999-12-31 00:00:00.000',getutcdate(),0,0,getutcdate(),null)", (long)puid, sn);
            UodbWS.ExecuteSQLNonQuery(sqlCmd, puid);

            return puid;
        }

        public static ulong GetXuidFromPuid(ulong puid)
        {
            ulong xuid;

            string sqlCmd = String.Format("SELECT bi_user_puid FROM t_user_passport_puids where bi_user_passport_puid = {0} and bi_user_puid <> 0xFFFFFFFFFFFFFFFF", puid);

            object obj = UodbWS.ExecuteSQLScalar(sqlCmd, puid);
            if(obj == null)
            {
                xuid = 0;
            }
            else
            {
                xuid = (ulong)(long) obj;
            }

            Global.RO.Info("xuid = 0x{0:X} for puid = 0x{1:X} .", xuid ,puid);

            return xuid;
        }

        public static bool IsFreeGamerEligibleFlagSet(ulong xuid)
        {
            string flag;

            flag = UodbWS.GetUserProperty(xuid, "f_free_gamertag_eligible");

            return(flag == "1");

        }

        public static ulong CreateMobileAccountGeneral()
        {
            ulong xuid;
            byte[] ownerPassportToken;

            xuid = CreateMobileAccountGeneral(out ownerPassportToken) ;

            return xuid;
        }

        public static ulong CreateMobileAccountGeneral(out byte[] ownerPassportToken)
        {
            UacsCommon UACS = new UacsCommon();

            ulong machinePuid = CreateWM7MachineUid();

            // Create Passport
            UacsCommon.PassportUser passportUser = UACS.CreatePassportUser();
            ulong userPassportPuid = passportUser.PassportPuid;
            ownerPassportToken = passportUser.SessionToken;

            Global.RO.Info("userPassportPuid : 0x{0:X}", userPassportPuid);

            ServerTestFramework.LiveService.UserAccount.WebService2.SvcProviderWrapper Provider= new ServerTestFramework.LiveService.UserAccount.WebService2.SvcProviderWrapper(userPassportPuid, 0, machinePuid, 0x584D07D6);

            // Generate gamer tag

            RandomEx rnd = new RandomEx();
            string seed = rnd.GenerateRandomString(5);

            string gamertag  = Provider.GenerateGamertag(seed, machinePuid, GamertagSuggestionType.SeedSuggestion);
            Global.RO.Info("GenerateGamertag is called with seed {0} and returned gamertag : {1}", seed, gamertag);

            // Create Mobile Account
            ushort LanguageId = 1;              // English
            byte CountryId = 103;             // US
            DateTime Birthdate = DateTime.Now.AddYears(-23);

            Provider.CreateMobileAccount(userPassportPuid, ownerPassportToken, machinePuid, gamertag, CountryId, LanguageId, Birthdate);

            Global.RO.Info("WM7 account for {0} created.", gamertag);


            // Get xuid
            ulong xuid = GetXuidFromPuid(userPassportPuid);

            return xuid;
        }

        public static XeUser CreateGoldXeUserwCCOffer()
        {
            return CreateXeUserWCCOffer(Offers.BaseOffers.GoldCC1Month, false);
        }

        public static XeUser CreateXeUserWCCOffer(Offers.BaseOffers offer, bool bWaitForTransactionFlag)
        {
            return CreateXeUserWCCOffer(offer, bWaitForTransactionFlag, XeUser.Country.US, false, 1, false);
        }

        public static XeUser CreateXeUserWCCOffer(Offers.BaseOffers offer, bool bWaitForTransactionFlag, XeUser.Country countryId, bool createPassport, ushort languageId, bool waitForCsat)
        {
            return CreateXeUser(true, false, offer, countryId, createPassport, bWaitForTransactionFlag, languageId, waitForCsat);
        }

        public static XeUser CreateGoldXeUserWTokenOffer()
        {
            return CreateXeUserWTokenOffer(Offers.BaseOffers.GoldPP1Year, false);
        }

        public static XeUser CreateXeUserWTokenOffer(Offers.BaseOffers offer, bool bWaitForTransactionFlag)
        {
            return CreateXeUserWTokenOffer(offer, bWaitForTransactionFlag, XeUser.Country.US, false, 1, false);
        }

        public static XeUser CreateXeUserWTokenOffer(Offers.BaseOffers offer, bool bWaitForTransactionFlag, XeUser.Country countryId, bool createPassport, ushort languageId, bool waitForCsat)
        {
            return CreateXeUser(false, true, offer, countryId, createPassport, bWaitForTransactionFlag, languageId, waitForCsat);
        }

        public static XeUser CreateXeUser(bool useCreditCard, bool useVoucher, Offers.BaseOffers offer, XeUser.Country countryId, bool createPassport, bool bWaitForTransactionFlag, ushort languageId, bool waitForCsat)
        {
            ulong offerid = Offers.GetBaseOfferId(offer);

            //Global.RO.Info("\n>>>>>>>>>>>>>>>>>>>>>>>>>Creating a user using offer 0x" + offerid.ToString("X"));

            XeUser user = new XeUser(createPassport, countryId);

            user.OfferId = offerid;
            user.CountryId = (byte)countryId;
            user.LanguageId = languageId;

            if (useCreditCard)
            {
                user.BillingToken = "";
                user.PaymentInstrumentType = PaymentInstrumentInfoEx.PaymentInstrumentTypeEnum.CreditCard;
                user.CreditCardInfo = new CreditCardInfoData();
                user.CreditCardInfo.CardType = (byte)CreditCardInfoData.CreditCardType.Visa;
                user.CreditCardInfo.AccountNumber = CreditCardRandomizer.GetRandomAccountNumber("visa");
                user.CreditCardInfo.AccountHolderName = user.FirstName + " " + user.LastName;
                user.CreditCardInfo.CcvNumber = "123";
                user.CreditCardInfo.ExpirationDate = DateTime.UtcNow.AddYears(3);
            }

            if (useVoucher)
            {
                string voucher = Offers.GetBaseOfferPrepaidVoucherCode(offer);
                if (voucher == "")
                {
                    throw new UnexpectedTestResultException(" does not have a voucher code.");
                }
                user.BillingToken = voucher;
            }

            if (user.Create() == 0)
            {
                throw new UnexpectedTestResultException("User creation choked on offer id 0x" + offerid.ToString("X") + "\n" + user.GetDumpString());
            }

            Global.RO.Info("User 0x{0:x} created.", user.UserPuid);

            if (waitForCsat)
            {
                WaitForCSAT(user.UserPuid, bWaitForTransactionFlag);
            }

            return user;
        }

        public static void CreateFamily(int numChildren, out XeUser parent, out XeUser[] children)
        {
            CreateFamily(numChildren, out parent, out children, true);
        }

        public static void CreateFamily(int numChildren, out XeUser parent, out XeUser[] children, bool restricted)
        {
            // Create the parent
            parent = new XeUser(true);
            if(parent.Create() == 0) {
                throw new UnexpectedTestResultException("XeUser.Create() failed: " + parent.GetDumpString());
            }
            Global.RO.Info("Parent user 0x{0:X} ({1}) created.", parent.UserPuid, parent.Gamertag);

            // Create some children (dependent accounts)
            children = new XeUser[numChildren];
            for(int i = 0; i < numChildren; i++) {
                XeUser child = new XeUser(true);
                if(child.CreateMinor(parent, restricted) == 0) {
                    throw new UnexpectedTestResultException("XeUser.Create() failed: " + child.GetDumpString());
                }
                Global.RO.Info("Child[{0}] user 0x{1:X} ({2}) created.", i, child.UserPuid, child.Gamertag);
                children[i] = child;
            }
        }

		public static XeUser CreateXenonUser(byte tier)
		{
			if (tier != 3 && tier != 6)
				throw new UnexpectedTestResultException("Tier can either be 3 or 6.");
		
			XeUser user = new XeUser(true);
			if (tier == 6) user.CreateAsGold = true;
			if (user.Create() == 0) throw new UnexpectedTestResultException("XeUser.Create() failed: " + user.GetDumpString());
            Global.RO.Info("User 0x{0:x} created.", user.UserPuid);

			if(tier == 6)
			{
				UacsCommon.WaitForCSAT(user.UserPuid, false);
			}
		
			return user;
		}
		

        public static ulong CreateXboxComUser(bool UseRealPassport, byte CountryId, out string GamerTag, out PassportUser ppUser)
        {
            UacsCommon uc = new UacsCommon();
            UacsCommon2 uc2 = new UacsCommon2();
                
            ulong UserPuid;
            
            XRLXeCreateXboxComAccount request = new XRLXeCreateXboxComAccount();
            XRLXeCreateXboxComAccountResponse response = new XRLXeCreateXboxComAccountResponse();
            request.CountryId = (byte)CountryId;

            // Create a Passport account
            ppUser = null;
            if (UseRealPassport)
            {
                ppUser = uc.CreatePassportUser(request.Gamertag + Global.PassportMemberDomain, CountryId);
                request.UserPassportPuid = ppUser.PassportPuid;
                request.OwnerPassportPuid = request.UserPassportPuid;
                //UserPassportPuid = request.UserPassportPuid;
            }
            else
            {
                request.UserPassportPuid = PassportUtilities.GenerateRandomULong();
                request.OwnerPassportPuid = request.UserPassportPuid;
                //UserPassportPuid = request.UserPassportPuid;
            }

            // Create an Xbox.Com user
            if (!request.Execute(out response))
                throw new UnexpectedTestResultException("XeCreateXboxComAccount failed: " + request.GetDumpString());

            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XeCreateXboxComAccount returned XErr=0x{0:x}", request.XErr));

            if (response.UserPuid == 0)
                throw new UnexpectedTestResultException("User puid returned was 0.");

            UserPuid = response.UserPuid;
            GamerTag = uc2.GetGamertagFromPuid(UserPuid);

            return UserPuid;
        }

        public static void WaitForCSAT(ulong puid, bool bWaitForTransactionFlag)
        {
            int c = 0;
            while (UodbWS.IsUserQueued(puid) && c < 100)
            {
                c++;
                System.Threading.Thread.Sleep(100);
            }

            if (UodbWS.IsUserQueued(puid))
                throw new UnexpectedTestResultException("User never left queued state.");

            if (bWaitForTransactionFlag)
            {
                if (!WaitForTransactionFlag(puid))
                    throw new UnexpectedTestResultException("Provision never came. Can't continue.");
            }
        }


        // waits until the flag is set to zero. This is usually the case when we're waiting for a provision/deprovision 
        // from callback
        public static bool WaitForTransactionFlag(ulong userPuid)
        {
            int c = 0;

            Database.SubscriptionInfo[] si = UodbWS.GetUserServiceIDs(userPuid);
            while (si[0].transactionFlag != 0 && c < 120)
            {
                c++;
                si = UodbWS.GetUserServiceIDs(userPuid);
                Global.RO.Info("Waiting for callback to set the transactionFlag to 0. Currently at {0}", si[0].transactionFlag);
                System.Threading.Thread.Sleep(500);
            }

            return (si[0].transactionFlag == 0);
        }

        public static bool VerifyFlags(Database.SubscriptionInfo si, int expectedTransaction, int expectedStatus)
        {
            Global.RO.Info("Verifying flags:");
            Global.RO.Info("\tsi.transactionFlag = {0}    expectedTransaction = {1}", si.transactionFlag, expectedTransaction);
            Global.RO.Info("\tsi.statusId        = {0}    expectedStatus      = {1}", si.statusId, expectedStatus);

            if (si.transactionFlag != expectedTransaction || si.statusId != expectedStatus)
            {
                Global.RO.Info("Flags don't match!");
                return false;
            }
            
            if (((TimeSpan)(si.changeTime-DateTime.Now)).TotalHours>9)
            {
                Global.RO.Info("Date " + si.changeTime + ", expected " + DateTime.Now);
                return false;
            }

            return true;
        }

        public static void CallProvisionService(Database.SubscriptionInfo si)
        {
            ServerTestFramework.LiveService.Callback.SvcProviderWrapper.Initialize();
            ServerTestFramework.LiveService.Callback.SvcProviderWrapper provider = new ServerTestFramework.LiveService.Callback.SvcProviderWrapper();

            if (!provider.ProvisionService(ref si))
            {
                throw new UnexpectedTestResultException("ProvisionService failed!");
            }
        }

        public static void CallDeProvisionService(Database.SubscriptionInfo si)
        {
            ServerTestFramework.LiveService.Callback.SvcProviderWrapper.Initialize();
            ServerTestFramework.LiveService.Callback.SvcProviderWrapper provider = new ServerTestFramework.LiveService.Callback.SvcProviderWrapper();

            if (!provider.DeprovisionService(ref si))
            {
                throw new UnexpectedTestResultException("DeprovisionService failed!");
            }
        }

        public static void CallDisableService(Database.SubscriptionInfo si)
        {
            ServerTestFramework.LiveService.Callback.SvcProviderWrapper.Initialize();
            ServerTestFramework.LiveService.Callback.SvcProviderWrapper provider = new ServerTestFramework.LiveService.Callback.SvcProviderWrapper();

            if (!provider.DisableService(ref si, null))
            {
                throw new UnexpectedTestResultException("DisableService failed!");
            }
        }

        public static void CallEnableService(Database.SubscriptionInfo si)
        {
            ServerTestFramework.LiveService.Callback.SvcProviderWrapper.Initialize();
            ServerTestFramework.LiveService.Callback.SvcProviderWrapper provider = new ServerTestFramework.LiveService.Callback.SvcProviderWrapper();

            if (!provider.EnableService(ref si))
            {
                throw new UnexpectedTestResultException("EnableService failed!");
            }
        }

        public static void MigrateWM7UserGeneral( byte[] SessionToken)
        {
            UacsCommon UACS = new UacsCommon();

            // Migrate Xboxcom user
            XRLXeMigrateXboxComUser request = new XRLXeMigrateXboxComUser();
            XRLXeMigrateXboxComUserResponse response = new XRLXeMigrateXboxComUserResponse();

            request.SignedPassportPuid = SessionToken;
            request.OfflineXuid = 0;

            if (!request.Execute(out response))
                throw new UnexpectedTestResultException("XRLXeMigrateXboxComUser failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLXeMigrateXboxComUser returned XErr=0x{0:x}", request.XErr));

            Global.RO.Info("Migrate Xboxcom succeeded.");

            // recover the account
            XRLXeRecoverAccount recover = new XRLXeRecoverAccount();

            recover.Request.signedPuid  = SessionToken;
            recover.Request.machinePuid = MachineEditor.CreateNew(MachineType.Xbox360).Id;;

            if (!recover.Execute())
                throw new UnexpectedTestResultException("XRLXeRecoverAccount failed: " + recover.GetDumpString());

            Global.RO.Info("Recover account succeeded.");
        }


        public static string[] GetXuacsServerNames()
        {
            System.Net.IPEndPoint[] eps = ManagementListener.GetXmgmtEndPoints(xonline.common.config.Interface.xuacs);
            if (eps.Length == 0)
            {
                throw new System.Exception("GetXmgmtEndPoints returned 0 entries for " + xonline.common.config.Interface.xuacs);
            }

            string[] serverNames = new string[eps.Length];
            for (int i = 0; i < eps.Length; ++i)
            {
                string ips = eps[i].Address.ToString();
                System.Net.IPHostEntry hostInfo = System.Net.Dns.GetHostEntry(ips);
                string[] names = hostInfo.HostName.Split(new char[] { '.' });
                serverNames[i] = names[0];
            }

            return serverNames;
        }


        public static void DeleteEmulators()
        {
            string strIISPath   = "IIS://"+System.Net.Dns.GetHostName()+"/W3SVC/1/Root";

            DirectoryEntry objDirectoryEntry = new DirectoryEntry(strIISPath);

            objDirectoryEntry.Invoke("Delete", new string[] {"IIsWebVirtualDir", "MusicNetEmulator" });

            objDirectoryEntry.CommitChanges();

            objDirectoryEntry.Close();
        }

        public static void InstallEmulators()
        {
            string strIISPath   = "IIS://"+System.Net.Dns.GetHostName()+"/W3SVC/1/Root";

            DirectoryEntry objRootDirectoryEntry = new DirectoryEntry(strIISPath);
            objRootDirectoryEntry.RefreshCache();

            DirectoryEntry objNewDirectory = objRootDirectoryEntry.Children.Add("MusicNetEmulator","IIsWebVirtualDir");

            string currDir = Directory.GetCurrentDirectory();
            string emulPath = currDir + @"\emulators\emulator";
            objNewDirectory.Properties["Path"].Insert(0, emulPath);

            objNewDirectory.Invoke("AppCreate", true);

            objNewDirectory.Properties["EnableDirBrowsing"][0] = true;
            objNewDirectory.Properties["AccessExecute"][0] = true;
            objNewDirectory.Properties["AccessRead"][0] = true;
            objNewDirectory.Properties["AccessWrite"][0] = false;
            objNewDirectory.Properties["AuthAnonymous"][0] = true;
            objNewDirectory.Properties["AuthBasic"][0] = false;
            objNewDirectory.Properties["AuthNTLM"][0] = false;

            objNewDirectory.CommitChanges();
            objRootDirectoryEntry.CommitChanges();

            objNewDirectory.Close();
            objRootDirectoryEntry.Close();

            System.Threading.Thread.Sleep(3000);
        }

        public static void AddDependent(XeUser parent, XeUser dependent)
        {
            XRLXeAddDependentRequest addReq = new XRLXeAddDependentRequest();

            addReq.userPuid = dependent.UserPuid;

            ulong oldOwnerPassportPuid = UodbWS.GetUserPassportOwnerPuid(dependent.UserPuid);
            byte[] sessTok = PassportUtilities.GenerateSessionToken(oldOwnerPassportPuid, addReq.Slot.Key);
            addReq.signedOldOwnerPassportPuid = sessTok;

            addReq.ownerPuid = parent.UserPuid;

            if (!addReq.Execute())
            {
                throw new UnexpectedTestResultException(string.Format("AddDependent failed: {0}", addReq.GetDumpString()));
            }
            if (addReq.XErr != HResult.S_OK)
            {
                throw new UnexpectedTestResultException(string.Format("AddDependent didnot return S_OK: {0}", addReq.GetDumpString()));
            }
        }

        public static void RemoveDependent(XeUser parent, XeUser dependent)
        {
            XRLXeRemoveDependentRequest removeReq = new XRLXeRemoveDependentRequest();
            
            removeReq.userPuid = dependent.UserPuid;
            removeReq.ownerPuid = parent.UserPuid;

            if (!removeReq.Execute())
            {
                throw new UnexpectedTestResultException(string.Format("RemoveDependent failed: {0}", removeReq.GetDumpString()));
            }
            if (removeReq.XErr != HResult.S_OK)
            {
                throw new UnexpectedTestResultException(string.Format("RemoveDependent didnot return S_OK: {0}", removeReq.GetDumpString()));
            }
        }
        
		public static void PurchaseFamilyGold(XeUser user)
		{
			string paymentInstrumentId = user.AddPaymentInstrumentVisa();

			// Purchasing regular offer
			XRLXeOfferPurchase purchaseRequest = new XRLXeOfferPurchase();

			purchaseRequest.UserPuid = user.UserPuid;
			purchaseRequest.OfferID = Offers.GetBaseOfferId(Offers.BaseOffers.FamilyGoldCC1Year);	// 12month regular cc offer
			purchaseRequest.LanguageID = user.LanguageId;
			purchaseRequest.CountryID = user.CountryId;
			purchaseRequest.Tier = (byte)UodbWS.GetUserTier(user.UserPuid);
			purchaseRequest.PaymentType = (uint)PaymentTypeEnum.CreditCard;
			purchaseRequest.PaymentInstrumentID = paymentInstrumentId; //paymentInstrumentId;

			if (!purchaseRequest.Execute())
				throw new UnexpectedTestResultException("XRLXeOfferPurchase failed: " + purchaseRequest.GetDumpString());
			if (purchaseRequest.XErr != HResult.S_OK)
				throw new UnexpectedTestResultException(String.Format("XRLXeOfferPurchase returned XErr=0x{0:x}", purchaseRequest.XErr));

			user.OfferId = Offers.GetBaseOfferId(Offers.BaseOffers.FamilyGoldCC1Year);
			user.MachinePuid = RandomXenonMachineUid();
		}

        public static void PurchaseFamilyGoldPMO(XeUser user)
        {
            string paymentInstrumentId = user.AddPaymentInstrumentVisa();

            XRLPreviewProductPurchase pppRequest = new XRLPreviewProductPurchase();
            OfferProductInfo[] offers = new OfferProductInfo[1];
            offers[0] = new OfferProductInfo();
            offers[0].offerId = Offers.GetLiveSubCatalogOfferGuid(Offers.BaseOffers.FamilyGoldCC1Year);
            offers[0].productTypeId = 51;

            pppRequest.offers = offers;
            pppRequest.paymentType = (uint)PaymentTypeEnum.CreditCard;
            pppRequest.paymentInstrumentID = paymentInstrumentId;
            pppRequest.billingToken = "";
            pppRequest.userPuid = user.UserPuid;

            XRLXePreviewProductPurchaseResponse response = new XRLXePreviewProductPurchaseResponse();
            if (!pppRequest.Execute(out response))
                throw new UnexpectedTestResultException("XRLPreviewProductPurchase failed: " + pppRequest.GetDumpString());
            if (pppRequest.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLPreviewProductPurchase returned XErr=0x{0:x}", pppRequest.XErr));

            string[] price = response.previewSubscriptionInfo.netPrice.ToString().Split('.'); 

            OfferMediaTypeExpectedPrice[] offer = new OfferMediaTypeExpectedPrice[1];
            offer[0] = new OfferMediaTypeExpectedPrice();
            offer[0].ExpectedPriceWhole = Convert.ToUInt32(price[0]);
            offer[0].ExpectedPriceFractional = Convert.ToUInt32(price[1]);
            offer[0].MediaTypeId = 51;
            offer[0].OfferId = Offers.GetLiveSubCatalogOfferGuid((Offers.BaseOffers.FamilyGoldCC1Year));

            // Purchasing regular offer
            XRLPurchaseMediaOffers purchaseRequest = new XRLPurchaseMediaOffers();

            purchaseRequest.UserPuid = user.UserPuid;
            purchaseRequest.Offers = offer;
            purchaseRequest.PaymentType = (uint)PaymentTypeEnum.CreditCard;
            purchaseRequest.PaymentInstrumentID = paymentInstrumentId; //paymentInstrumentId;
            purchaseRequest.SubscriptionPurchaseInfo = new SubscriptionPurchaseInfo();
            purchaseRequest.SubscriptionPurchaseInfo.subscriptionTimeExtendedInMonths = (uint)response.previewSubscriptionInfo.timeExtendedinMonths;

            if (!purchaseRequest.Execute())
                throw new UnexpectedTestResultException("XRLPurchaseMediaOffers failed: " + purchaseRequest.GetDumpString());
            if (purchaseRequest.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLPurchaseMediaOffers returned XErr=0x{0:x}", purchaseRequest.XErr));

            user.OfferId = Offers.GetBaseOfferId(Offers.BaseOffers.FamilyGoldCC1Year);
            user.MachinePuid = RandomXenonMachineUid();
        }

        public static XRLXeGetUserSubscriptionDetailsResponse GetUserSubscriptionDetails(ulong userPuid, ulong offerId) 
        {
                XRLXeGetUserSubscriptionDetails request = new XRLXeGetUserSubscriptionDetails();
                XRLXeGetUserSubscriptionDetailsResponse response = new XRLXeGetUserSubscriptionDetailsResponse();

                request.UserPuid = userPuid;
                request.OfferId = offerId;
                request.InstanceId = "";

                if (!request.Execute(out response))
                    throw new UnexpectedTestResultException("XRLXeGetUserSubscriptionDetails failed: " + request.GetDumpString());
                if (request.XErr != HResult.S_OK)
                    throw new UnexpectedTestResultException(String.Format("XRLXeGetUserSubscriptionDetails returned XErr=0x{0:x}", request.XErr));
                return  response;
        }

        public static void PrintUserSubscriptionDetails(ulong userPuid, XRLXeGetUserSubscriptionDetailsResponse response)
        {
            Global.RO.Info("User 0x{0:X}'s subscription details:", userPuid);
            Global.RO.Info("\tSubscriptionId        : {0}", response.SubscriptionId);
            Global.RO.Info("\tDescription           : {0}", response.Description);
            Global.RO.Info("\tCurrentOfferStatus    : {0}", response.CurrentOfferStatus);
            Global.RO.Info("\tFriendlyName          : {0}", response.FriendlyName);
            Global.RO.Info("\tAnniversaryDate       : {0}", response.AnniversaryDate);
            Global.RO.Info("\tPurchaseDate          : {0}", response.PurchaseDate);
            Global.RO.Info("\tActivationDate        : {0}", response.ActivationDate);
            Global.RO.Info("\tEndDate               : {0}", response.EndDate);
            Global.RO.Info("\tHasViolations         : {0}", response.HasViolations);
            Global.RO.Info("\tRenewalGracePeriod    : {0}", response.RenewalGracePeriod);
            Global.RO.Info("\tRenewalOfferStatus    : {0}", response.RenewalOfferStatus);
            Global.RO.Info("\tRenewalOfferId        : 0x{0:X}", response.RenewalOfferId);
            Global.RO.Info("\tDelayedCancel        : {0}", response.delayedCancel.ToString());
            Global.RO.Info("\t--- Current Subscription Details ---");
            Global.RO.Info("\tCurrentOfferDetails.WholePart        : {0}", response.CurrentOfferDetails.WholePart);
            Global.RO.Info("\tCurrentOfferDetails.FractionalPart   : {0}", response.CurrentOfferDetails.FractionalPart);
            Global.RO.Info("\tCurrentOfferDetails.CurrencyFormat   : {0}", response.CurrentOfferDetails.CurrencyFormat);
            Global.RO.Info("\tCurrentOfferDetails.IsoCode          : {0}", response.CurrentOfferDetails.IsoCode);
            Global.RO.Info("\tCurrentOfferDetails.FormattedPrice   : {0}", response.CurrentOfferDetails.FormattedPrice);
            Global.RO.Info("\tCurrentOfferDetails.OfferingDetails  : {0}", response.CurrentOfferDetails.OfferingDetails);
            Global.RO.Info("\t--- Renewal Subscription Details ---");
            Global.RO.Info("\tRenewalOfferDetails.WholePart        : {0}", response.RenewalOfferDetails.WholePart);
            Global.RO.Info("\tRenewalOfferDetails.FractionalPart   : {0}", response.RenewalOfferDetails.FractionalPart);
            Global.RO.Info("\tRenewalOfferDetails.CurrencyFormat   : {0}", response.RenewalOfferDetails.CurrencyFormat);
            Global.RO.Info("\tRenewalOfferDetails.IsoCode          : {0}", response.RenewalOfferDetails.IsoCode);
            Global.RO.Info("\tRenewalOfferDetails.FormattedPrice   : {0}", response.RenewalOfferDetails.FormattedPrice);
            Global.RO.Info("\tRenewalOfferDetails.OfferingDetails  : {0}", response.RenewalOfferDetails.OfferingDetails);
            Global.RO.Info("\t--- Payment Instrument ---");
            Global.RO.Info("\tPaymentInstrument.PaymentInstrumentId      : {0}", response.PaymentInstrument.PaymentInstrumentId);
            Global.RO.Info("\tPaymentInstrument.AddressInfo.Street1      : {0}", response.PaymentInstrument.AddressInfo.Street1);
            Global.RO.Info("\tPaymentInstrument.AddressInfo.Street2      : {0}", response.PaymentInstrument.AddressInfo.Street2);
            Global.RO.Info("\tPaymentInstrument.AddressInfo.City         : {0}", response.PaymentInstrument.AddressInfo.City);
            Global.RO.Info("\tPaymentInstrument.AddressInfo.District     : {0}", response.PaymentInstrument.AddressInfo.District);
            Global.RO.Info("\tPaymentInstrument.AddressInfo.State        : {0}", response.PaymentInstrument.AddressInfo.State);
            Global.RO.Info("\tPaymentInstrument.AddressInfo.PostalCode   : {0}", response.PaymentInstrument.AddressInfo.PostalCode);
            Global.RO.Info("\tPaymentInstrument.PhoneInfo.PhonePrefix    : {0}", response.PaymentInstrument.PhoneInfo.PhonePrefix);
            Global.RO.Info("\tPaymentInstrument.PhoneInfo.PhoneNumber    : {0}", response.PaymentInstrument.PhoneInfo.PhoneNumber);
            Global.RO.Info("\tPaymentInstrument.PhoneInfo.PhoneExtension : {0}", response.PaymentInstrument.PhoneInfo.PhoneExtension);
            Global.RO.Info("\tPaymentInstrument.CreditCardInfo.CardType           : {0}", response.PaymentInstrument.CreditCardInfo.CardType);
            Global.RO.Info("\tPaymentInstrument.CreditCardInfo.AccountHolderName  : {0}", response.PaymentInstrument.CreditCardInfo.AccountHolderName);
            Global.RO.Info("\tPaymentInstrument.CreditCardInfo.AccountNumber      : {0}", response.PaymentInstrument.CreditCardInfo.AccountNumber);
            Global.RO.Info("\tPaymentInstrument.CreditCardInfo.CcvNumber          : {0}", response.PaymentInstrument.CreditCardInfo.CcvNumber);
            Global.RO.Info("\tPaymentInstrument.DirectDebitInfo.AccountHolderName : {0}", response.PaymentInstrument.DirectDebitInfo.AccountHolderName);
            Global.RO.Info("\tPaymentInstrument.DirectDebitInfo.AccountNumber     : {0}", response.PaymentInstrument.DirectDebitInfo.AccountNumber);
            Global.RO.Info("\tPaymentInstrument.DirectDebitInfo.BankCode          : {0}", response.PaymentInstrument.DirectDebitInfo.BankCode);
            Global.RO.Info("\tPaymentInstrument.DirectDebitInfo.BranchCode        : {0}", response.PaymentInstrument.DirectDebitInfo.BranchCode);
            Global.RO.Info("\tPaymentInstrument.DirectDebitInfo.CheckDigits       : {0}", response.PaymentInstrument.DirectDebitInfo.CheckDigits); 
        }

		public static void AssignGoldUser(XeUser parent, XeUser dependent, uint expectedHR)
		{
			XRLXeFamilySubscriptionAssignGoldUser req = new XRLXeFamilySubscriptionAssignGoldUser();
			req.ownerPuid = parent.UserPuid;
			req.userPuid = dependent.UserPuid;
			if (!req.Execute() && expectedHR == HResult.S_OK)
				throw new UnexpectedTestResultException("XRLXeFamilySubscriptionAssignGoldUserRequest failed: " + req.GetDumpString());
			if (req.XErr != expectedHR)
				throw new UnexpectedTestResultException(String.Format("XRLXeFamilySubscriptionAssignGoldUserRequest returned XErr=0x{0:x}", req.XErr));
		}

		public static void AssignGoldUser(XeUser parent, XeUser dependent)
		{
			AssignGoldUser(parent, dependent, HResult.S_OK);
		}

		public static void RemoveGoldUser(XeUser parent, XeUser dependent)
		{
			XRLXeFamilySubscriptionRemoveGoldUser req = new XRLXeFamilySubscriptionRemoveGoldUser();
			req.ownerPuid = parent.UserPuid;
			req.userPuid = dependent.UserPuid;
			if (!req.Execute())
				throw new UnexpectedTestResultException("XRLXeFamilySubscriptionRemoveGoldUserRequest failed: " + req.GetDumpString());
			if (req.XErr != HResult.S_OK)
				throw new UnexpectedTestResultException(String.Format("XRLXeFamilySubscriptionRemoveGoldUserRequest returned XErr=0x{0:x}", req.XErr));
		}

        

        public static void WaitForXCache()
        {
            int wait = Config.GetIntSetting(Setting.xcache_db_pollingInterval);
            Global.RO.Debug("Sleeping " + wait.ToString() + "s (for Xcache)");
            Thread.Sleep(wait * 1000);
        }

        public enum XCache
        {
            Wait,
            NoWait
        }


		public static void ValidateEnumFamilyMembers(ulong requestorPuid, FamilyMember[] expectedFamilyMembers, XCache wait)
		{
			if (wait == XCache.Wait)
				WaitForXCache();

			XRLXeEnumFamilyMembersRequest req = new XRLXeEnumFamilyMembersRequest();
			req.requestorPuid = requestorPuid;

			XRLXeEnumFamilyMembersResponse resp;
			if (!req.Execute(out resp)) {
				throw new UnexpectedTestResultException(string.Format("EnumFamilyMembers failed: {0}", req.GetDumpString()));
			}
			if (req.XErr != 0) {
				throw new UnexpectedTestResultException(string.Format("EnumFamilyMembers returned XErr=0x{0:x}", req.XErr));
			}

            Global.RO.Info("Response shows there are {0} members for user 0x{1:X}.", resp.numFamilyMembers, req.requestorPuid);
            for (ushort idx = 0; idx < resp.numFamilyMembers; idx++)
                Global.RO.Info("The {0}th member in Enum: Puid 0x{1:X}, Flags {2}, Gamertag {3}", idx,
                                resp.familyMembers[idx].userPuid,
                                resp.familyMembers[idx].userFlags,
                                resp.familyMembers[idx].gamertag);


			// 
			if (resp.numFamilyMembers != expectedFamilyMembers.Length)
			{
				throw new UnexpectedTestResultException(string.Format("resp.numFamilyMembers({0}) != expectedFamilyMembers.Length({1})", resp.numFamilyMembers, expectedFamilyMembers.Length));
			}

			// Scan results for each member
			foreach (FamilyMember member in expectedFamilyMembers)
			{
				int idx = Array.FindIndex(resp.familyMembers, c => c.userPuid == member.userPuid);
				if (idx == -1)
				{
					throw new UnexpectedTestResultException(string.Format("EnumFamilyMembersResponse: user 0x{0:X} is missing from response", member.userPuid));
				}
				else 
				{	
					Global.RO.Info("user 0x{0:X} has a flag 0x{1:X}", resp.familyMembers[idx].userPuid, resp.familyMembers[idx].userFlags);
					
					if (resp.familyMembers[idx].userFlags != member.userFlags)
						throw new UnexpectedTestResultException(string.Format("resp.familyMembers[idx].userFlags({0}) != member.userFlags({1})", resp.familyMembers[idx].userFlags, member.userFlags));
					
					if (resp.familyMembers[idx].gamertag != member.gamertag)
						throw new UnexpectedTestResultException(string.Format("resp.familyMembers[idx].gamertag({0}) != member.gamertag({1})", resp.familyMembers[idx].gamertag, member.gamertag));
				}
			}
		}

		public static void VerifyFamilyHistory(ulong PassportOwnerPuid, ulong UserPuid, int hr, bool bGold, byte reason)
		{
            string sql = "SELECT top 1 i_hr, b_family_subscription_gold_user, ti_reason, dt_timestamp " +
                    " FROM dbo.t_family_membership_history WHERE bi_owner_passport_puid = " + (long)PassportOwnerPuid +
					" And bi_dependent_puid = " + (long)UserPuid +
                    //" And ti_reason = " + reason +
					" order by dt_timestamp desc";

			int hrRet=-1;
			bool bGoldRet=false;
			byte reasonRet=98;
			DateTime timeStampRet = DateTime.Today;
			

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(PassportOwnerPuid);
                ws.CommandSql = sql;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    if (myDataReader.Read())
                    {
                        hrRet = (int)myDataReader.GetInt32(0);
                        bGoldRet = (bool)myDataReader.GetBoolean(1);
                        reasonRet = (byte)myDataReader.GetByte(2);
                        timeStampRet = (DateTime)myDataReader.GetDateTime(3);
                    }

                    myDataReader.Close();
                }
            }

			Global.RO.Info("Family History table has bi_owner_passport_puid=0x{0:X}, bi_dependent_puid=0x{1:X}, i_hr=0x{2:X}, bGold={3}, reason={4}, timestamp={5}", 
				PassportOwnerPuid, UserPuid, hrRet, bGoldRet, reasonRet, timeStampRet);

			if(hr != hrRet)
				throw new UnexpectedTestResultException(string.Format("hr(0x{0:X}) != hrRet(0x{1:X})", hr, hrRet));
			if(bGold != bGoldRet)
				throw new UnexpectedTestResultException(string.Format("bGold(0x{0:X}) != bGoldRet(0x{1:X})", bGold, bGoldRet));
			if(reason != reasonRet)
				throw new UnexpectedTestResultException(string.Format("reason(0x{0:X}) != reasonRet(0x{1:X})", reason, reasonRet));
		}

		public static bool HasFamilyGoldSubscription(ulong xuid)
		{
            ServerTestFramework.Database.SubscriptionInfo[] sis = UodbWS.GetUserServiceIDs(xuid, (long) Offers.GetBaseOfferId(Offers.BaseOffers.FamilyGoldCC1Year));

            if(sis.Length == 0)
            {
 			    Global.RO.Info("user 0x{0:X} doesn't have FamilyGoldSubscription", xuid);
                return false;
            }

            if(sis[sis.Length-1].statusId == 1)
            {
 			    Global.RO.Info("user 0x{0:X} has FamilyGoldSubscription", xuid);
                return true;
            }

 			    Global.RO.Info("user 0x{0:X} doesn't have FamilyGoldSubscription currently. Current status is {1}", xuid, sis[sis.Length-1].statusId);
            return false;


		}

		public static bool HasFamilyGoldSubscriptionCanceled(ulong xuid)
		{
            ServerTestFramework.Database.SubscriptionInfo[] sis = UodbWS.GetUserServiceIDs(xuid, (long) Offers.GetBaseOfferId(Offers.BaseOffers.FamilyGoldCC1Year));

            if(sis.Length == 0)
            {
 			    Global.RO.Info("user 0x{0:X} doesn't have FamilyGoldSubscription", xuid);
                return false;
            }

            if(sis[sis.Length-1].statusId == 4)
            {
 			    Global.RO.Info("user 0x{0:X} FamilyGoldSubscription has canceled", xuid);
                return true;
            }

 			    Global.RO.Info("user 0x{0:X} FamilyGoldSubscription was not canceled. Current status is {1}", xuid, sis[sis.Length-1].statusId);
            return false;


		}

        public static string ByteArrayToString(byte[] bin)
        {
            StringBuilder str = new StringBuilder(bin.Length * 2 + 1);
            for (int i = 0; i < bin.Length; i++)
            {
                str.Append(bin[i].ToString("x2"));
            }

            return str.ToString();
        }

        public static XRLXeTroubleshootAccountResponse TroubleshootAccount(ulong  xuid)
        {
            XRLXeTroubleshootAccount req = new XRLXeTroubleshootAccount();
            XRLXeTroubleshootAccountResponse response;

            req.UserPuid = xuid;

            if (!req.Execute(out response))
            {
                throw new UnexpectedTestResultException(
                    "XRLXeTroubleshootAccount failed: " +
                    req.GetDumpString());
            }

            if (req.XErr != HResult.S_OK)
            {
                throw new UnexpectedTestResultException(
                    String.Format(
                        "XRLXeTroubleshootAccount returned XErr=0x{0:x}",
                        req.XErr));
            }

            return response;
        }

        public static void AcknowledgeDownGrade(ulong xuid)
        {
            XRLXeAcknowledgeDowngrade request = new XRLXeAcknowledgeDowngrade();

            request.UserId = xuid;

            if (!request.Execute())
                throw new UnexpectedTestResultException("XRLXeAcknowledgeDowngrade failed: " + request.GetDumpString());

            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLXeAcknowledgeDowngrade returned XErr=0x{0:x}", request.XErr));
        }

        public static void PurchaseTokenOffer(XeUser user, Offers.BaseOffers offer)
        {
            PurchaseTokenOffer(user, offer, Offers.GetBaseOfferPrepaidVoucherCode(offer));
        }

        public static void PurchaseTokenOffer(XeUser user, Offers.BaseOffers offer, string voucherCode)
        {
            PurchaseTokenOffer(user, Offers.GetBaseOfferId(offer), voucherCode);
        }

        public static void PurchaseTokenOffer(XeUser user, ulong offerId, string voucherCode)
        {
            XRLXeOfferPurchase request = new XRLXeOfferPurchase();

            request.UserPuid = user.UserPuid;
            request.OfferID = offerId;   
            request.LanguageID = user.LanguageId;
            request.CountryID = user.CountryId;
            request.Tier = (byte)UodbWS.GetUserTier(user.UserPuid);
            request.PaymentType = (uint)PaymentTypeEnum.Token;
            request.BillingToken = voucherCode;

            if (!request.Execute())
                throw new UnexpectedTestResultException("XRLXeOfferPurchase failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLXeOfferPurchase returned XErr=0x{0:x}", request.XErr));
        }

        public static void PurchaseCCOffer(XeUser user, Offers.BaseOffers offer)
        {
            string paymentInstrumentId = user.AddPaymentInstrumentVisa();

            XRLXeOfferPurchase request = new XRLXeOfferPurchase();

            request.UserPuid = user.UserPuid;
            request.OfferID = Offers.GetBaseOfferId(offer);   
            request.LanguageID = user.LanguageId;
            request.CountryID = user.CountryId;
            request.Tier = (byte)UodbWS.GetUserTier(user.UserPuid);
            request.PaymentType = (uint)PaymentTypeEnum.CreditCard;
            request.PaymentInstrumentID = paymentInstrumentId; //paymentInstrumentId;

            if (!request.Execute())
                throw new UnexpectedTestResultException("XRLXeOfferPurchase failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLXeOfferPurchase returned XErr=0x{0:x}", request.XErr));
        }

        public static void PurchaseCCOffer(XeUser user, ulong offerId)
        {
            string paymentInstrumentId = user.AddPaymentInstrumentVisa();

            XRLXeOfferPurchase request = new XRLXeOfferPurchase();

            request.UserPuid = user.UserPuid;
            request.OfferID = offerId;
            request.LanguageID = user.LanguageId;
            request.CountryID = user.CountryId;
            request.Tier = (byte)UodbWS.GetUserTier(user.UserPuid);
            request.PaymentType = (uint)PaymentTypeEnum.CreditCard;
            request.PaymentInstrumentID = paymentInstrumentId; //paymentInstrumentId;

            if (!request.Execute())
                throw new UnexpectedTestResultException("XRLXeOfferPurchase failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLXeOfferPurchase returned XErr=0x{0:x}", request.XErr));
        }

        public static void PurchaseCCOfferPMO(XeUser user, Offers.BaseOffers baseOffer)
        {
            string paymentInstrumentId = user.AddPaymentInstrumentVisa();

            XRLPreviewProductPurchase pppRequest = new XRLPreviewProductPurchase();
            OfferProductInfo[] offers = new OfferProductInfo[1];
            offers[0] = new OfferProductInfo();
            offers[0].offerId = Offers.GetLiveSubCatalogOfferGuid(baseOffer);
            offers[0].productTypeId = 51;

            pppRequest.offers = offers;
            pppRequest.paymentType = (uint)PaymentTypeEnum.CreditCard;
            pppRequest.paymentInstrumentID = paymentInstrumentId;
            pppRequest.billingToken = "";
            pppRequest.userPuid = user.UserPuid;

            XRLXePreviewProductPurchaseResponse response = new XRLXePreviewProductPurchaseResponse();
            if (!pppRequest.Execute(out response))
                throw new UnexpectedTestResultException("XRLPreviewProductPurchase failed: " + pppRequest.GetDumpString());
            if (pppRequest.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLPreviewProductPurchase returned XErr=0x{0:x}", pppRequest.XErr));

            string[] price = response.previewSubscriptionInfo.netPrice.ToString().Split('.');

            OfferMediaTypeExpectedPrice[] offer = new OfferMediaTypeExpectedPrice[1];
            offer[0] = new OfferMediaTypeExpectedPrice();
            offer[0].ExpectedPriceWhole = Convert.ToUInt32(price[0]);
            if (price.Length > 1)
            {
                offer[0].ExpectedPriceFractional = Convert.ToUInt32(price[1]);
            }
            offer[0].MediaTypeId = 51;
            offer[0].OfferId = Offers.GetLiveSubCatalogOfferGuid((baseOffer));

            // Purchasing regular offer
            XRLPurchaseMediaOffers purchaseRequest = new XRLPurchaseMediaOffers();

            purchaseRequest.UserPuid = user.UserPuid;
            purchaseRequest.Offers = offer;
            purchaseRequest.PaymentType = (uint)PaymentTypeEnum.CreditCard;
            purchaseRequest.PaymentInstrumentID = paymentInstrumentId; //paymentInstrumentId;
            purchaseRequest.SubscriptionPurchaseInfo = new SubscriptionPurchaseInfo();
            purchaseRequest.SubscriptionPurchaseInfo.subscriptionTimeExtendedInMonths = (uint)response.previewSubscriptionInfo.timeExtendedinMonths;

            if (!purchaseRequest.Execute())
                throw new UnexpectedTestResultException("XRLPurchaseMediaOffers failed: " + purchaseRequest.GetDumpString());
            if (purchaseRequest.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLPurchaseMediaOffers returned XErr=0x{0:x}", purchaseRequest.XErr));

            user.OfferId = Offers.GetBaseOfferId(Offers.BaseOffers.FamilyGoldCC1Year);
            user.MachinePuid = RandomXenonMachineUid();
        }

        public static ulong GenerateUniqueOfflineXuid()
        {            
            int i = 0;
            ulong offlineXuid = 0;
            uint hr = HResult.S_OK;
            do
            {
                offlineXuid = GenerateOfflineXuid();
                hr = UodbWS.CheckOfflineXuid(offlineXuid);
                i++;
            } while (HResult.XONLINE_E_ACCOUNTS_OFFLINE_XUID_ALREADY_USED == hr && i < 100);

            return offlineXuid;
        }

        public static ulong GenerateOfflineXuid()
        {
            RandomNumberGenerator rng = RandomNumberGenerator.Create();

            // start with 8 random bytes
            byte[] offlineXuidBytes = new byte[8];
            rng.GetBytes(offlineXuidBytes);

            // the high nibble should be 0xE
            offlineXuidBytes[7] = (byte)((offlineXuidBytes[7] | 0xE0) & 0xEF);

            // the high bit of the second nibble should be 1
            offlineXuidBytes[7] |= 0x08;

            ulong offlineXuid = BitConverter.ToUInt64(offlineXuidBytes, 0);

            return offlineXuid;
        }

        public static ServerTestFramework.Database.SubscriptionInfo GetUserServiceID(ulong puid, ulong offerId)
        {
            ServerTestFramework.Database.SubscriptionInfo[] si = UodbWS.GetUserServiceIDs(puid);
            Global.RO.Info("GetUserServiceID for Puid: {0}", puid);
            for (int i = 0; i < si.Length; i++)
            {
                Global.RO.Info("\tServiceInstanceId : {0}", si[i].serviceInstanceId);
                Global.RO.Info("\tOfferId			: 0x{0}", si[i].offerId.ToString("X"));
            }
            for (int i = 0; i < si.Length; i++)
            {
                if ((ulong)si[i].offerId == offerId)
                {
                    return si[i];
                }
            }
            throw new UnexpectedTestResultException("We didn't find user service id for expected offer: 0x" + offerId.ToString("X"));
        }

        public static void SetPrivilege(XeUser user, int ii)
        {
            XRLXeUpdateParentalControls request = new XRLXeUpdateParentalControls();
            request.UserPuid = user.UserPuid;
            request.Source = "UacsCommon";
            
            UserPrivileges grantPrivs = new UserPrivileges();
            grantPrivs.SetPrivilege(ii,true);
            request.UserGrantPrivileges = grantPrivs.ToArray();

            UserPrivileges restrictPrivs = new UserPrivileges();
            restrictPrivs.SetAllPrivs(false);
            request.UserRestrictPrivileges = restrictPrivs.ToArray();

            PassportToken pst = new PassportToken();
            pst.signedPuid = user.PassportOwnerSessionToken;
            request.Tokens = new PassportToken[] { pst };

            if (!request.Execute())
            {
                throw new UnexpectedTestResultException(string.Format("XeUpdateParentalControls failed: {0}", request.GetDumpString()));
            }
            if (request.XErr != 0)
            {
                throw new UnexpectedTestResultException(string.Format("XeUpdateParentalControls returned XErr=0x{0:x}", request.XErr));
            }
        }

        public static void ResetPrivilege(XeUser user, int ii)
        {
            XRLXeUpdateParentalControls request = new XRLXeUpdateParentalControls();
            request.UserPuid = user.UserPuid;
            request.Source = "UacsCommon";
            
            UserPrivileges grantPrivs = new UserPrivileges();
            grantPrivs.SetAllPrivs(false);
            request.UserGrantPrivileges = grantPrivs.ToArray();

            UserPrivileges restrictPrivs = new UserPrivileges();
            restrictPrivs.SetPrivilege(ii,true);
            request.UserRestrictPrivileges = restrictPrivs.ToArray();

            PassportToken pst = new PassportToken();
            pst.signedPuid = user.PassportOwnerSessionToken;
            request.Tokens = new PassportToken[] { pst };

            if (!request.Execute())
            {
                throw new UnexpectedTestResultException(string.Format("XeUpdateParentalControls failed: {0}", request.GetDumpString()));
            }
            if (request.XErr != 0)
            {
                throw new UnexpectedTestResultException(string.Format("XeUpdateParentalControls returned XErr=0x{0:x}", request.XErr));
            }
        }

        public static void SwitchUserDateOfBirthGeneral(ulong xuid, DateTime newBirthday)
        {
            XRLSwitchUserDateOfBirth request = new XRLSwitchUserDateOfBirth();
            request.UserPuid = xuid;
            request.newDateOfBirth = newBirthday;
            request.UseHttpAuth = true;                

            if (!request.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs_int)))
            {
                throw new UnexpectedTestResultException(string.Format("SwitchUserDateOfBirth failed: {0}", request.GetDumpString()));
            }
            if (request.XErr != 0)
            {
                throw new UnexpectedTestResultException(string.Format("SwitchUserDateOfBirth returned XErr=0x{0:x}", request.XErr));
            }
        }

        public static string GetLocalIpAddress()
        {
            string ip = null;
            System.Net.IPHostEntry iphostentry = System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName());
            foreach (System.Net.IPAddress ipaddress in iphostentry.AddressList)
            {
                if (ipaddress.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                {
                    ip = ipaddress.ToString();
                    break;
                }
            }
            return ip;
        }

        public static void VerifyGamertagChange(ulong userPuid, string oldGamertag, string newGamertag, bool wasPurchased)
        {            
            GamerTagChange[] changes = UodbWS.GetGamerTagChanges(userPuid);            
            ValueCheck.Test("Old gamertag value recorded", oldGamertag, changes[0].OldGamerTag);
            ValueCheck.Test("New gamertag value recorded", newGamertag, changes[0].NewGamerTag);
            ValueCheck.Test("IPAddress value recorded", GetLocalIpAddress(), changes[0].IpAddress);
            ValueCheck.Test("WasPurchased value recorder", wasPurchased, changes[0].WasPurchased);
        }

        public static void VerifyPassportChange(ulong userPuid, ulong oldPassport, ulong newPassport, byte reason)
        {
            PassportChange[] changes = UodbWS.GetPassportChanges(userPuid);
            ValueCheck.Test("Old passport value recorded", oldPassport, changes[0].OldPassportPuid);
            ValueCheck.Test("New passport value recorded", newPassport, changes[0].NewPassportPuid);
            ValueCheck.Test("IPAddress value recorded", GetLocalIpAddress(), changes[0].IpAddress);
            ValueCheck.Test("Reason value recorder", reason, changes[0].Reason);
        }    

        public static void LiveCacheResetInitializedClientType()
        {
            Assembly a = Assembly.LoadFrom("xonline.common.webplatform.livecache.dll");
            Type myType = a.GetType("xonline.common.webplatform.livecache.LcserviceInfo");
            MethodInfo mi = myType.GetMethod("ResetInitializedClientType", BindingFlags.NonPublic|BindingFlags.Static);
            mi.Invoke(null,null);
        }

        //New API to purchase;
        public static void UserPurchaseOfferWithCreditCard(XeUser user, Offers.BaseOffers offer, uint priceWhole, uint priceFractional)
        {
            string paymentInstrumentId = user.AddPaymentInstrumentVisa();
            
            XRLPurchaseMediaOffers request = new XRLPurchaseMediaOffers();
            request.UserPuid = user.UserPuid;
            request.PaymentType = (uint)PaymentTypeEnum.CreditCard;
            request.PaymentInstrumentID = paymentInstrumentId;
            request.StoreId = (uint)CatalogStoreTypeEnum.Xbox360;

            request.Offers = new OfferMediaTypeExpectedPrice[1];
            request.Offers[0] = new OfferMediaTypeExpectedPrice();
            request.Offers[0].ExpectedPriceFractional = priceFractional;
            request.Offers[0].ExpectedPriceWhole = priceWhole;
            request.Offers[0].OfferId = Offers.GetLiveSubCatalogOfferGuid(offer); ;
            request.Offers[0].MediaTypeId = (int)MediaTypeEnum.LiveSubscription;

            if (!request.Execute())
                throw new UnexpectedTestResultException("XRLPurchaseMediaOffers failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLPurchaseMediaOffers returned XErr=0x{0:x}", request.XErr));

            UodbWS.WaitForQueueRemoval(user.UserPuid, true);
        }

        public static void UserPurchaseFamilyGold(XeUser user)
        {
            uint FamilyGold12MonthCC_PriceWhole = 99;
            uint FamilyGold12MonthCC_PriceFactional = 99;
            UserPurchaseOfferWithCreditCard(user, Offers.BaseOffers.FamilyGoldCC1Year,
                                FamilyGold12MonthCC_PriceWhole,
                                FamilyGold12MonthCC_PriceFactional);
        }

        public static void UserPurchaseGold(XeUser user)
        {
            // puchase a gold offer
            PurchaseTokenOffer(user, Offers.BaseOffers.GoldPP3Month);
        }

        public static void ShowServerID(ulong userPuid)
        {
            if (userPuid == 0)
                Global.RO.Info("User 0x{0:x} puid is 0, not able to show server ID.", userPuid);
            else
            {
                string server = "";
                try
                {
                    server = UodbWS.WhatServerIsTheUserOn(userPuid);
                }
                catch (Exception exc)
                {
                    // It's not the end of the world if we can't figure out the server
                    server = "(error retreiving server: " + exc.Message + ")";
                }
                Global.RO.Info("User 0x{0:x} created on partition {1}", userPuid, server);
            }
        }

        public static void WaitForValidBillingAccountId(ulong userPuid)
        {
            Global.RO.Info("Check user 0x{0:x} billing account id ...", userPuid);
            const string DUMMY_ID_PREFIX       = "$XBOX!";
            uint retryTimes = 6;
            uint i = 0;
            while (i++ < retryTimes)
            {
                string acctId = UodbWS.GetUserProperty(userPuid, "vc_billing_account_id");
                if (acctId.StartsWith(DUMMY_ID_PREFIX))
                {
                    Global.RO.Info("User 0x{0:x} billing account id is dummy id, wait for 10 seconds ...", userPuid);
                    Thread.Sleep(10000);
                }
                else
                {
                    return;
                }
            }
            string accountId = UodbWS.GetUserProperty(userPuid, "vc_billing_account_id");
            if (accountId.StartsWith(DUMMY_ID_PREFIX))
            {
                Global.RO.Error(String.Format("User 0x{0:x} billing account ID keeps as a dummy account ID.", userPuid));
            }
        }
    }
}
