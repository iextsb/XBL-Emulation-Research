using System;
using System.IO;
using System.Net;
using System.Text;
using System.Diagnostics;
using System.Collections;
using System.Collections.Generic;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.STFLive.Reporting;
using System.Data.SqlClient;


//using xonline.common.mgmt;
//using xonline.common.config;
//using xonline.common.sql.sqlclient;
using xonline.common.config;


namespace ServerTestFramework.STFLive.Reporting
{


    public enum ServiceComponentType
    {
        Unknown = 3,     //placeholder for unknown component in generic messaging
        xcbk = 5,       //xonline.common.config.xbck
        xbos = 6,       //xonline.common.config.xbos
        xuacs = 7,      //xonline.common.config.xuacs
        stringsvr = 8,  // xonline.server.stringsvr
        xstatsfd = 9,   //xonline.server.xstatsfd
        presence = 17,  //xonline.common.config.xpserver
        sg = 23         //xonline.server.sgsvc

    }


    /// <summary>
    /// All currently known messages types fro npdb t_messages table as of 2/25/08
    /// </summary>
    public enum MessageType : int
    {
        CONTENTREF = 3,
        SND = 4,
        CREATEACCOUNT = 5,
        CREATELIVEACCOUNT = 6,
        CREATEXBOXCOMACCOUNT = 7,
        XeOfferPurchase = 8,
        XeContentReferral = 9,
        TITLESTART = 10,
        TITLEND = 11,
        SESSTART = 12,
        SESEND = 13,
        GUESTCHG = 14,
        MIGRATEXBOX1USER = 15,
        MigrateXboxComUser = 16,
        PROVISIONSERVICE = 17,
        DEPROVISIONSERVICE = 18,
        LS_BAN_VW = 19,
        LSA_BAN_VW = 20,
        LS_BAN_CL = 21,
        LSA_BAN_CL = 22,
        LS_MP_P = 23,
        LSA_MP_P = 24,
        LS_FU = 25,
        LSA_FU = 26,
        ARGOLICENSE = 27,
        GeoFenceOfferPurchase = 28,
        GeoFenceContentReferral = 29,
        GeoFenceVideoPurchase = 30,
        GeoFenceVideoAcquireURL = 31,
        GeoFenceVideoAcquireLicense = 32,
        LS_DHW = 33,
        LICTRANSFER = 34,
        GENERICMSG = 35,
        SGADDM = 36,
        SGUCHG = 37,
        SGTCHG = 38,
        SGDELM = 39,
        SGHASH = 40,
        PurchaseOffersReporting = 41,
        USAGE_STORE = 42,
        LICENSE_REQUEST = 43,
        SGAUTH = 44,
        SGDISK = 45,
        SGDMI = 46,
        SGGPR2 = 47,
        SGHRMOR = 48,
        SGFAIL = 49
    }


    /// <summary>
    /// Creates messages for all supported types in the current cleanser.
    /// These messages are generated from a combination of looking at service source code, 
    /// the old verification tests, and logs from various production servers.
    /// </summary>
    public class MessageGenerator
    {
        private delegate string ConstructMessage(ulong puid);

        private Dictionary<MessageType, ConstructMessage> m_messageMakers = new Dictionary<MessageType, ConstructMessage>();
        private Dictionary<MessageType, ServiceComponentType> m_message_component_map = new Dictionary<MessageType, ServiceComponentType>();

        #region Singleton Pattern Impl

        private static volatile MessageGenerator m_instance = null;
        private static object SyncRoot = new object();
        private static volatile bool m_initialized = false;

        public static MessageGenerator Instance
        {
            get
            {
                // only create a new instance if one doesn't already exist.
                if (m_instance == null)
                {
                    // use this lock to ensure that only one thread is access
                    // this block of code at once.
                    lock (SyncRoot)
                    {
                        if (m_instance == null)
                        {
                            m_instance = new MessageGenerator();
                            m_initialized = true;

                        }
                    }
                }
                // return instance where it was just created or already existed.
                return m_instance;
            }
        }

        #endregion


        private MessageGenerator()
        {
            if (m_initialized == true)
            {
                Debug.Assert(false, "Initialize somehow called twice!");
                return;
            }


            //stuff the MessageMakerMap. Basically stuff the right function pointer for each message type
            m_messageMakers.Add(MessageType.CONTENTREF, new ConstructMessage(BuildContentRefMessage));
            m_messageMakers.Add(MessageType.SND, new ConstructMessage(BuildSNDMessage));
            m_messageMakers.Add(MessageType.CREATEACCOUNT, new ConstructMessage(BuildCreateAccountMsg));
            m_messageMakers.Add(MessageType.CREATELIVEACCOUNT, new ConstructMessage(BuildCreateLiveAccountMsg));
            m_messageMakers.Add(MessageType.CREATEXBOXCOMACCOUNT, new ConstructMessage(BuildCreateXboxComAccountMsg));
            m_messageMakers.Add(MessageType.XeOfferPurchase, new ConstructMessage(BuildXeOfferPurchaseMsg));
            m_messageMakers.Add(MessageType.XeContentReferral, new ConstructMessage(BuildXeContentReferralMsg));
            m_messageMakers.Add(MessageType.TITLESTART, new ConstructMessage(BuildTitleStartMsg));
            m_messageMakers.Add(MessageType.TITLEND, new ConstructMessage(BuildTitleEndMsg));
            m_messageMakers.Add(MessageType.SESSTART, new ConstructMessage(BuildSessionStartMsg));
            m_messageMakers.Add(MessageType.SESEND, new ConstructMessage(BuildSessionEndMsg));
            m_messageMakers.Add(MessageType.GUESTCHG, new ConstructMessage(BuildGuestChgMsg));
            m_messageMakers.Add(MessageType.MIGRATEXBOX1USER, new ConstructMessage(BuildMigrateXbox1UserMsg));
            m_messageMakers.Add(MessageType.MigrateXboxComUser, new ConstructMessage(BuildMigrateXboxComUserMsg));
            m_messageMakers.Add(MessageType.PROVISIONSERVICE, new ConstructMessage(BuildProvisionServiceMsg));
            m_messageMakers.Add(MessageType.DEPROVISIONSERVICE, new ConstructMessage(BuildDeProvisionServiceMsg));
            m_messageMakers.Add(MessageType.LS_BAN_VW, new ConstructMessage(BuildLS_BAN_VWMsg));
            m_messageMakers.Add(MessageType.LSA_BAN_VW, new ConstructMessage(BuildLSA_BAN_VWMsg));
            m_messageMakers.Add(MessageType.LS_BAN_CL, new ConstructMessage(BuildLS_BAN_CLMsg));
            m_messageMakers.Add(MessageType.LSA_BAN_CL, new ConstructMessage(BuildLSA_BAN_CLMsg));
            m_messageMakers.Add(MessageType.LS_MP_P, new ConstructMessage(BuildLS_MP_PMsg));
            m_messageMakers.Add(MessageType.LSA_MP_P, new ConstructMessage(BuildLSA_MP_PMsg));
            m_messageMakers.Add(MessageType.LS_FU, new ConstructMessage(BuildLS_FUMsg));
            m_messageMakers.Add(MessageType.LSA_FU, new ConstructMessage(BuildLSA_FUMsg));
            m_messageMakers.Add(MessageType.ARGOLICENSE, new ConstructMessage(BuildArgoLicenseMsg));

            //geofencing messages
            m_messageMakers.Add(MessageType.GeoFenceOfferPurchase, new ConstructMessage(BuildGeoFenceOfferPurchaseMsg));
            m_messageMakers.Add(MessageType.GeoFenceContentReferral, new ConstructMessage(BuildGeoFenceContentReferralMsg));
            m_messageMakers.Add(MessageType.GeoFenceVideoPurchase, new ConstructMessage(BuildGeoFenceVideoPurchaseMsg));
            m_messageMakers.Add(MessageType.GeoFenceVideoAcquireURL, new ConstructMessage(BuildGeoFenceVideoAcquireURLMsg));
            m_messageMakers.Add(MessageType.GeoFenceVideoAcquireLicense, new ConstructMessage(BuildGeoFenceVideoAcquireLicenseMsg));

            m_messageMakers.Add(MessageType.GENERICMSG, new ConstructMessage(BuildGenericMsg));
            m_messageMakers.Add(MessageType.LS_DHW, new ConstructMessage(BuildLS_DHWMsg));
            m_messageMakers.Add(MessageType.LICTRANSFER, new ConstructMessage(BuildLicenseTransferMsg));
            m_messageMakers.Add(MessageType.PurchaseOffersReporting, new ConstructMessage(BuildPurchaseOffersReportingMsg));
            m_messageMakers.Add(MessageType.USAGE_STORE, new ConstructMessage(BuildUseageStoreLicenseMsg));
            m_messageMakers.Add(MessageType.LICENSE_REQUEST, new ConstructMessage(BuildLicenseRequestMsg));

            //SG
            m_messageMakers.Add(MessageType.SGADDM, new ConstructMessage(BuildSGADDMMsg));
            m_messageMakers.Add(MessageType.SGUCHG, new ConstructMessage(BuildSGUCHGMsg));
            m_messageMakers.Add(MessageType.SGTCHG, new ConstructMessage(BuildSGTCHGMsg));
            m_messageMakers.Add(MessageType.SGDELM, new ConstructMessage(BuildSGDELMMsg));
            m_messageMakers.Add(MessageType.SGHASH, new ConstructMessage(BuildSGHASHMsg));
            m_messageMakers.Add(MessageType.SGAUTH, new ConstructMessage(BuildSGAUTHMsg));
            m_messageMakers.Add(MessageType.SGDISK, new ConstructMessage(BuildSGDISKMsg));
            m_messageMakers.Add(MessageType.SGDMI, new ConstructMessage(BuildSGDMIMsg));
            m_messageMakers.Add(MessageType.SGGPR2, new ConstructMessage(BuildSGGPR2Msg));
            m_messageMakers.Add(MessageType.SGHRMOR, new ConstructMessage(BuildSGHRMORMsg));
            m_messageMakers.Add(MessageType.SGFAIL, new ConstructMessage(BuildSGFAILMsg));


            //load the dictionary of messages to service component
            LoadComponentToServiceMap();

        }

        /// <summary>
        /// Connects to NPDB and loads the componentID for each messageid. This is needed so that when 
        /// messages are sent to the cleanser we are sending them from the right component (spoofed). If this
        /// is not done, the cleanser is designed to reject the message.
        /// Note that this function is only ever called once per instance of the singleton (aka once per process)
        /// </summary>
        private void LoadComponentToServiceMap()
        {
            m_message_component_map.Clear();

            SqlConnection con = null;
            Report rpt = new Report("Component-Service Map:");

            try
            {

                string connect = Config.NpdbConnectionString;

                con = new SqlConnection(connect);
                con.Open();

                SqlCommand cmd = new SqlCommand("select si_message_id,si_component_id,vc_source_prefix from dbo.t_messages with (NOLOCK)", con);
                SqlDataReader rdr = cmd.ExecuteReader();

                while (rdr.Read())
                {
                    MessageType mid = (MessageType)rdr.GetInt16(0);
                    ServiceComponentType sct = (ServiceComponentType)rdr.GetInt16(1);
                    m_message_component_map.Add(mid, sct);
                }
                rdr.Close();

            }
            catch (Exception e)
            {
                rpt.Fatal("Failed to load message and component type maps from NPDB: " + e.ToString());
                throw;
            }

            finally
            {
                con.Close();
            }



        }


        public string BuildMessage(MessageType type, ulong puid)
        {

            return m_messageMakers[type](puid);
        }

        /// <summary>
        /// Allows a client to resolve the correct component that a message should come from
        /// </summary>
        /// <param name="mt"></param>
        /// <returns></returns>
        public ServiceComponentType MessageToServiceComponentType(MessageType mt)
        {
            return m_message_component_map[mt];
        }


        #region MESSAGE BUILDERS

        /// <summary>
        /// Build a CONTENTREF Message
        /////From private\server\billing\offering\fd\Contentreferral.cs -> ProcessRequest
        ///CONTENTREF|MachineID|UserID0|UserID1|UserID2|UserID3|TitleID|OfferingID|ReferralNonce|hr
        /// 
        ///Note: The code does not seem to match the above spec. According the code, the messages look like this:
        ///CONTENTREF|MachineID|UserID0|UserID1|UserID2|UserID3|TitleID|OfferingID|hr|ReferralNonce|sginfo.current.nonce
        ///
        /// generated at: server\billing\offering\fd\contentreferral.cs
        /// 
        /// </summary>
        /// <param name="puid"></param>
        /// <returns></returns>
        /// //tested
        private static string BuildContentRefMessage(ulong puid)
        {

            StringBuilder b = new StringBuilder();

            b.Append("CONTENTREF|");
            b.Append("4d53006400000001");
            b.Append("|");
            b.Append(puid.ToString("X")); // PUID 0
            b.Append("|");
            b.Append(0); // PUID 1
            b.Append("|");
            b.Append(0); // PUID 2
            b.Append("|");
            b.Append(0); // PUID 3
            b.Append("|");
            b.Append("53450031"); // Add Title ID
            b.Append("|");
            b.Append("FFFE07D18000000A"); // Add Offer ID
            b.Append("|");
            b.Append("0"); // Hresult
            b.Append("|");
            b.Append("123123"); // Add referralNonce
            b.Append("|");
            b.Append("123123123123123"); // Add Nonce

            return b.ToString();
        }

        /// <summary>
        /// Build an SND message from a prototype found in production logs
        /// </summary>
        /// <param name="puid"></param>
        /// <returns></returns>
        /// //Tested
        private static string BuildSNDMessage(ulong puid)
        {
            StringBuilder b = new StringBuilder();

            // TimeStamp|SND|IP:port|SenderPUID|SenderContext|SenderTitleId|messageFlags|ExpireMin|Details|MessageType|RecipientsList|hr
            b.Append("SND|A14CA34:9EE|");
            b.Append(puid.ToString("X"));
            b.Append("|67300000135|673|80|5|3A|5|9FFFFFFFFFDE0;9FFFFFFFFFDE2|0");

            return b.ToString();
        }


        //Tested
        private static string BuildCreateAccountMsg(ulong puid)
        {
            StringBuilder b = new StringBuilder();

            //TimeStamp|CREATEACCOUNT|UserPUID|hresult|gamertag|email|countryId|postalCode|languageId|machinePUID|titleID|OfferID|Voucher

            b.Append("CREATEACCOUNT|");

            b.Append(puid.ToString("X"));
            b.Append("|0|StfPN93i55au672|xboxstress@winisp.net|103|98014|1|9400000000000|0|FFFE000080000008|460d1abd933833bad54f47bc83b04226e9c96223");


            return b.ToString();
        }

        //Tested
        private static string BuildCreateLiveAccountMsg(ulong puid)
        {
            StringBuilder b = new StringBuilder();

            //CREATELIVEACCOUNT|machinePuid|userPassportPuid|ownerPassportPuid|userPuid|hresult|GamerTag|Email|PostalCode|countryId|languageId|cultureId|titleId|offerId|voucher
            b.Append("CREATELIVEACCOUNT|9400000000000|9000000001A07|9000000001A08|");
            b.Append(puid.ToString("X"));
            b.Append("|0|superawesomegamertag|test@test.com|98014|103|1|5|11111|FFFE000080000008|460d1abd933833bad54f47bc83b04226e9c96223|DEADBEEFFFFA");


            return b.ToString();
        }


        //Tested
        private static string BuildCreateXboxComAccountMsg(ulong puid)
        {
            StringBuilder b = new StringBuilder();

            //CREATEXBOXCOMACCOUNT|userPassportPuid|ownerPassportPuid|machinePuid|userPuid|hresult|gamerTag|Email|PostalCode|countryId|languageId|cultureId
            b.Append("CREATEXBOXCOMACCOUNT|37FFF8154041A|37FFF8154041A|9400000000000|");
            b.Append(puid.ToString("X"));
            b.Append("|0|XEN4uua3ua88a76|test@test.com|98052|103|1|1033");


            return b.ToString();
        }

        //tested
        private static string BuildXeOfferPurchaseMsg(ulong puid)
        {
            StringBuilder b = new StringBuilder();

            //XeOfferPurchase|machinePUID|userPUID|country|lang|tier| offerID|paymentType|priceW|priceF|payInstr|hr|Nonce
            b.Append("XeOfferPurchase|9400000000000|");
            b.Append(puid.ToString("X"));
            b.Append("|103|1|3|FFFE000080000008|1|4|99|123123|0|12123123123");

            return b.ToString();
        }

        //Tested
        private static string BuildXeContentReferralMsg(ulong puid)
        {
            //Timestamp|XeContentReferral|owner_machinePuid|userPuid|MachinePuid|contentId|packageSize|installSize|locations|hresult|Nonce

            StringBuilder b = new StringBuilder();

            b.Append("XeContentReferral|9E8D68D68F420|");
            b.Append(puid.ToString("X"));
            b.Append("|9E8D68D68F422|5345003120050111|12|34|1234|0|123123123");

            return b.ToString();
        }

        //Tested
        private static string BuildTitleStartMsg(ulong puid)
        {

            //TITLESTART|FA0000000083B3C9|4156880B|9000000996317|1001|A876C818|6FF8|48370715        
            StringBuilder b = new StringBuilder();

            b.Append("TITLESTART|FA0000000083B3C9|4156880B|");
            b.Append(puid.ToString("X"));
            b.Append("|1001|A876C818|6FF8|48370715");

            return b.ToString();

        }

        //Tested
        private static string BuildTitleEndMsg(ulong puid)
        {
            //TITLEND|FA00000000970000|FFFE0001|9000000080304|11001|C23EB000|20C|8600074D|240058|5|E
            //TITLEND|FA0000000083B3C9|FFFE07D1|123ABC|1001|A876C818|6FF8|48369DFB|691A|2|0
            StringBuilder b = new StringBuilder();

            b.Append("TITLEND|FA00000000970000|FFFE0001|");
            b.Append(puid.ToString("X"));
            b.Append("|11001|C23EB000|20C|8600074D|240058|5|E");

            return b.ToString();

        }

        //Tested
        private static string BuildSessionStartMsg(ulong puid)
        {

            //SESSTART|FA00000000B28DBF|4D5307E6|900000192DE5B|1003|6D271151270D0180
            StringBuilder b = new StringBuilder();

            b.Append("SESSTART|");
            b.Append(puid.ToString("X"));
            b.Append("|4D5307E6|900000192DE5B|1003|6D271151270D0180");

            return b.ToString();

        }

        //tested
        private static string BuildSessionEndMsg(ulong puid)
        {

            //SESEND|FA000000009BEB79|415607E6|9000001611623|1003|83EABA6CBC4C0181|635D
            StringBuilder b = new StringBuilder();

            b.Append("SESEND|");
            b.Append(puid.ToString("X"));
            b.Append("|415607E6|9000001611623|1003|83EABA6CBC4C0181|635D");

            return b.ToString();

        }

        //tested
        private static string BuildGuestChgMsg(ulong puid)
        {
            //TimeStamp|GUESTCHG|MachinePUID|TitleID|UserPUID|State|OldGuests|NewGuests

            Random rnd = new Random();

            StringBuilder b = new StringBuilder();

            b.Append("GUESTCHG|9F46B46B4A4F1|100E90A|");
            b.Append(puid.ToString("X"));
            b.Append("|123|");
            b.Append(rnd.Next(6));
            b.Append("|");
            b.Append(rnd.Next(6));

            return b.ToString();

        }

        //tested
        private static string BuildMigrateXbox1UserMsg(ulong puid)
        {
            //MIGRATEXBOX1USER|userPassportPuid|userPuid|hr
            /*"MIGRATEXBOX1USER|" +
                    (req == null ? "" : userPassportPuid.ToString("X")) + "|" +
                    (u == null ? "" : u.Puid.ToString("X")) + "|" +
                    (u == null ? "" : u.ParentalControlGroupId.ToString()) + "|" +
                    (u == null ? "" : u.CultureId.ToString()) + "|" +
                    hr.ToString("X");
            */

            StringBuilder b = new StringBuilder();

            b.Append("MIGRATEXBOX1USER|9E8D68D68F420|");
            b.Append(puid.ToString("X"));
            b.Append("|1|101|0");

            return b.ToString();

        }

        //tested
        private static string BuildMigrateXboxComUserMsg(ulong puid)
        {

            //MigrateXboxComUser|67FFE8BCE2815|900000059C02A|0
            StringBuilder b = new StringBuilder();

            b.Append("MigrateXboxComUser|67FFE8BCE2815|");
            b.Append(puid.ToString("X"));
            b.Append("|0");

            return b.ToString();

        }

        //tested
        private static string BuildProvisionServiceMsg(ulong puid)
        {

            //PROVISIONSERVICE|aPuid|userPuid|serviceInstanceId|oldXboxOfferId|oldTierId|newXboxOfferId|newTierId

            StringBuilder b = new StringBuilder();

            b.Append("PROVISIONSERVICE|9000000000409|");
            b.Append(puid.ToString("X"));
            b.Append("|irMAAAAAAAABAAEA|FFFE000080000008|6|FFFE000080000008|6|1");

            return b.ToString();

        }

        //tested
        private static string BuildDeProvisionServiceMsg(ulong puid)
        {


            //DEPROVISIONSERVICE|9000000000A1C|9000000000A1B|tsMCAAAAAAABAAEA|FFFE000080000008|6|FFFE000080000008|6|0

            StringBuilder b = new StringBuilder();

            b.Append("DEPROVISIONSERVICE|9000000000A1C|");
            b.Append(puid.ToString("X"));
            b.Append("|tsMCAAAAAAABAAEA|FFFE000080000008|6|FFFE000080000008|6|0");

            return b.ToString();

        }

        //tested
        private static string BuildLS_BAN_VWMsg(ulong puid)
        {
            RandomEx rnd = new RandomEx();
            UInt64 newInt;
            StringBuilder b = new StringBuilder();

            b.Append("LS-BAN_VW|F213421180449836|");
            b.Append(puid.ToString("X"));
            b.Append("|");

            newInt = (UInt64)rnd.Next(Int32.MaxValue);
            newInt = newInt >> 32;
            newInt += (UInt64)rnd.Next(Int32.MaxValue);

            b.Append(newInt.ToString("X"));
            b.Append("|0");

            return b.ToString();

        }

        //Tested
        private static string BuildLSA_BAN_VWMsg(ulong puid)
        {

            return "LSA-BAN_VW|537422EA0EC69934|2";

        }

        //tested
        private static string BuildLS_BAN_CLMsg(ulong puid)
        {
            return "LS-BAN_CL|537422EA0EC69934|" + puid.ToString("X") + "|2|1";
        }

        //tested
        private static string BuildLSA_BAN_CLMsg(ulong puid)
        {

            return "LSA-BAN_CL|537422EA0EC69934|2";
        }


        //tested
        private static string BuildLS_MP_PMsg(ulong puid)
        {
            //Banner purchase message

            RandomEx rnd = new RandomEx();
            UInt64 newInt;
            StringBuilder b = new StringBuilder();

            b.Append("LS-MP_P|001B921B594DF660|FFFE07D18000001B|");
            b.Append(puid.ToString("X"));
            b.Append("|");

            newInt = (UInt64)rnd.Next(Int32.MaxValue);
            newInt = newInt >> 32;
            newInt += (UInt64)rnd.Next(Int32.MaxValue);

            b.Append(newInt.ToString("X"));

            return b.ToString();
        }


        //tested
        private static string BuildLSA_MP_PMsg(ulong puid)
        {
            //LSA-MP_P|bannerID|offerID|count
            return "LSA-MP_P|537422EA0EC69934|10|2";
        }



        //tested
        private static string BuildLS_FUMsg(ulong puid)
        {
            //fusion message - Test code taken from stringsvr logtarget test (ReportingTargetTestBVT.cs)
            //FU|TITLEID|ERRORCODE~PUID|TIMESTAMP
            
            StringBuilder b = new StringBuilder();

            //Example - LS-FU|100|0|9000000000A1B|2

            b.Append("LS-FU|100|0");

            b.Append(puid.ToString("X"));
            b.Append("|2");

            return b.ToString();
        }

        //tested
        private static string BuildLSA_FUMsg(ulong puid)
        {
            //LSA-FU|TitleID|hr|count 
            return "LSA-FU|FFFF0004|0|42";

        }

        /// <summary>
        /// Builds an ARGOLICENSE MESSAGE
        /// Results in a call to p_add_video_license on FilterDB that inserts into t_video_license_fact
        /// </summary>
        /// <param name="puid"></param>
        /// <returns></returns>
        /// //Tested
        private static string BuildArgoLicenseMsg(ulong puid)
        {
            //ARGOLICENSE|clientTimestamp|wmid|ownerMachinePUID|currentMachinePUID|userPUID

            RandomEx rnd = new RandomEx();

            StringBuilder b = new StringBuilder();

            UInt64 newInt = (UInt64)rnd.Next(Int32.MaxValue);
            newInt = newInt >> 32;
            newInt += (UInt64)rnd.Next(Int32.MaxValue);

            b.Append("ARGOLICENSE|0|6286EA85-62E9-48D7-963B-F7BEAE00846E|");
            b.Append(newInt.ToString("X"));
            b.Append("|");
            b.Append(newInt.ToString("X"));
            b.Append("|");
            b.Append(puid.ToString("X"));
            b.Append("|1");

            return b.ToString();
        }



        /// <summary>
        /// Builds an SGADDM Message
        /// </summary>
        /// <param name="puid"></param>
        /// <returns></returns>
        private static string BuildSGADDMMsg(ulong puid)
        {
            StringBuilder sb = new StringBuilder();
            RandomEx rnd = new RandomEx();
            UInt64 machid = rnd.GenerateRandomMachineId(ServerTestFramework.LiveService.FakeSG.CSGInfo.ClientType.XenonBackCompat);
            
            //SGADDM|XB2|<Machine PUID>|ADDM|<Title ID>|<Title Version>|<Title Region>|<IP Address>|<IP Port>|<OS Major>|<OS Minor>|<OS Build>|<OS Qfe>
            sb.Append("SGADDM");
                    sb.Append("|");
                    sb.Append("XB2"); // 
                    sb.Append("|");
                    sb.Append(machid.ToString("X"));
                    sb.Append("|");
                    sb.Append("ADDM"); // 
                    sb.Append("|");
                    sb.Append("12345"); // Title ID
                    sb.Append("|");
                    sb.Append("1"); // 
                    sb.Append("|");
                    sb.Append("4"); // 
                    sb.Append("|");
                    sb.Append("125.124.123.121"); //
                    sb.Append("|");
                    sb.Append("334"); // 
                    sb.Append("|");
                    sb.Append("12"); // 
                    sb.Append("|");
                    sb.Append("20"); // 
                    sb.Append("|");
                    sb.Append("1"); // 
                    sb.Append("|");
                    sb.Append("2"); 

            return sb.ToString();

        }

        private static string BuildSGAUTHMsg(ulong puid)
        {
            StringBuilder sb = new StringBuilder();
            RandomEx rnd = new RandomEx();
            UInt64 machid = rnd.GenerateRandomMachineId(ServerTestFramework.LiveService.FakeSG.CSGInfo.ClientType.XenonBackCompat);

            //SGAUTH|XB2|<Machine PUID>|AUTH|<Title ID>|<Title Version>|<Title Region>|<Auth Speed>
            sb.Append("SGAUTH");
            sb.Append("|");
            sb.Append("XB2"); //
            sb.Append("|");
            sb.Append(machid.ToString("X"));
            sb.Append("|");
            sb.Append("AUTH"); // 
            sb.Append("|");
            sb.Append("12345"); //
            sb.Append("|");
            sb.Append("1"); // 
            sb.Append("|");
            sb.Append("4"); // 
            sb.Append("|");
            sb.Append("1200"); // 

            return sb.ToString();

        }

        private static string BuildSGDELMMsg(ulong puid)
        {
            StringBuilder sb = new StringBuilder();
            RandomEx rnd = new RandomEx();
            UInt64 machid = rnd.GenerateRandomMachineId(ServerTestFramework.LiveService.FakeSG.CSGInfo.ClientType.XenonBackCompat);

            //SGDELM|XB2|<Machine PUID>|DELM|<Reason>|<Challenge ID>|<Challenge Hash>
            sb.Append("SGDELM");
            sb.Append("|");
            sb.Append("XB2"); // 
            sb.Append("|");
            sb.Append(machid.ToString("X")); //
            sb.Append("|");
            sb.Append("DELM"); // 
            sb.Append("|");
            sb.Append("1"); // 
            sb.Append("|");
            sb.Append("4"); // 
            sb.Append("|");
            sb.Append("1234"); //

            return sb.ToString();

        }


        private static string BuildSGDISKMsg(ulong puid)
        {
            StringBuilder sb = new StringBuilder();
            RandomEx rnd = new RandomEx();
            UInt64 machid = rnd.GenerateRandomMachineId(ServerTestFramework.LiveService.FakeSG.CSGInfo.ClientType.XenonBackCompat);

            //SGDISK|XB2|<Machine PUID>|DISK|<Title ID>|<Title Version>|<Title Region>|<DVD Size>|<Game Size>|<Flags>
            sb.Append("SGDISK");
            sb.Append("|");
            sb.Append("XB2"); // 
            sb.Append("|");
            sb.Append(machid.ToString("X")); // 
            sb.Append("|");
            sb.Append("DISK"); // 
            sb.Append("|");
            sb.Append("12345"); // 
            sb.Append("|");
            sb.Append("1"); // 
            sb.Append("|");
            sb.Append("4"); // 
            sb.Append("|");
            sb.Append("4096"); // 
            sb.Append("|");
            sb.Append("1024"); // 
            sb.Append("|");
            sb.Append("1101"); // 

            return sb.ToString();
        }


        private static string BuildSGDMIMsg(ulong puid)
        {
            StringBuilder sb = new StringBuilder();
            RandomEx rnd = new RandomEx();
            UInt64 machid = rnd.GenerateRandomMachineId(ServerTestFramework.LiveService.FakeSG.CSGInfo.ClientType.XenonBackCompat);

            //SGDMI|XB2|<Machine PUID>|DMI|<Title ID>|<Title Version>|<Title Region>|<Disk DMI>|<Game DMI>|<Disk Num>|<Disk Timestamp>|<XMID>|<Flags>
            sb.Append("SGDMI");
            sb.Append("|");
            sb.Append("XB2"); // 
            sb.Append("|");
            sb.Append(machid.ToString("X")); //
            sb.Append("|");
            sb.Append("DMI"); // 
            sb.Append("|");
            sb.Append("12345"); // 
            sb.Append("|");
            sb.Append("1"); // 
            sb.Append("|");
            sb.Append("4"); //
            sb.Append("|");
            sb.Append("123123"); // 
            sb.Append("|");
            sb.Append("123123"); //
            sb.Append("|");
            sb.Append("1"); // 
            sb.Append("|");
            sb.Append("12345"); // 
            sb.Append("|");
            sb.Append("12345"); // 
            sb.Append("|");
            sb.Append("1101"); // 

            return sb.ToString();
        }

        private static string BuildSGFAILMsg(ulong puid)
        {
            StringBuilder sb = new StringBuilder();
            RandomEx rnd = new RandomEx();
            UInt64 machid = rnd.GenerateRandomMachineId(ServerTestFramework.LiveService.FakeSG.CSGInfo.ClientType.XenonBackCompat);

            //SGFAIL|XB2|<Machine PUID>|FAIL|<Chal Id>|<Hash Id>|<Result>
            sb.Append("SGFAIL");
            sb.Append("|");
            sb.Append("XB2"); // 
            sb.Append("|");
            sb.Append(machid.ToString("X")); //
            sb.Append("|");
            sb.Append("FAIL"); // 
            sb.Append("|");
            sb.Append("1"); // 
            sb.Append("|");
            sb.Append("1"); //
            sb.Append("|");
            sb.Append("0"); //

            return sb.ToString();
        }


        private static string BuildSGGPR2Msg(ulong puid)
        {
            StringBuilder sb = new StringBuilder();
            RandomEx rnd = new RandomEx();
            UInt64 machid = rnd.GenerateRandomMachineId(ServerTestFramework.LiveService.FakeSG.CSGInfo.ClientType.XenonBackCompat);

            //SGGPR2|XB2|<Machine PUID>|GPR2|<GPR2 Value>
            sb.Append("SGGPR2");
            sb.Append("|");
            sb.Append("XB2"); // 
            sb.Append("|");
            sb.Append(machid.ToString("X")); // 
            sb.Append("|");
            sb.Append("GPR2"); // 
            sb.Append("|");
            sb.Append("12345"); // 

            return sb.ToString();
        }

        private static string BuildSGHASHMsg(ulong puid)
        {
            StringBuilder sb = new StringBuilder();
            RandomEx rnd = new RandomEx();
            UInt64 machid = rnd.GenerateRandomMachineId(ServerTestFramework.LiveService.FakeSG.CSGInfo.ClientType.XenonBackCompat);

            //SGHASH|XB2|<Machine PUID>|HASH|<Kernel Type>|<Hash Type>|<Hash Id>|<OS Major>|<OS Minor>|<OS Build>|<OS Qfe>|<Hash>
            sb.Append("SGHASH");
            sb.Append("|");
            sb.Append("XB2"); //
            sb.Append("|");
            sb.Append(machid.ToString("X")); //
            sb.Append("|");
            sb.Append("HASH"); //
            sb.Append("|");
            sb.Append("1"); //
            sb.Append("|");
            sb.Append("1"); //
            sb.Append("|");
            sb.Append("1234"); //
            sb.Append("|");
            sb.Append("1234"); // 
            sb.Append("|");
            sb.Append("3"); // 
            sb.Append("|");
            sb.Append("333"); //
            sb.Append("|");
            sb.Append("2"); // 
            sb.Append("|");
            sb.Append("1234"); //  

            return sb.ToString();
        }


        private static string BuildSGHRMORMsg(ulong puid)
        {
            StringBuilder sb = new StringBuilder();
            RandomEx rnd = new RandomEx();
            UInt64 machid = rnd.GenerateRandomMachineId(ServerTestFramework.LiveService.FakeSG.CSGInfo.ClientType.XenonBackCompat);

            //SGHRMOR|XB2|<Machine PUID>|HRMOR|<HRMOR Value>
            sb.Append("SGHRMOR");
            sb.Append("|");
            sb.Append("XB2"); // 
            sb.Append("|");
            sb.Append(machid.ToString("X")); //
            sb.Append("|");
            sb.Append("HRMOR"); //
            sb.Append("|");
            sb.Append("1101"); // 

            return sb.ToString();
        }

        private static string BuildSGTCHGMsg(ulong puid)
        {
            StringBuilder sb = new StringBuilder();
            RandomEx rnd = new RandomEx();
            UInt64 machid = rnd.GenerateRandomMachineId(ServerTestFramework.LiveService.FakeSG.CSGInfo.ClientType.XenonBackCompat);

            //SGTCHG|XB2|<Machine PUID>|TCHG|<Title Id>|<Title Version>|<Title Region>
            sb.Append("SGTCHG");
            sb.Append("|");
            sb.Append("XB2"); // 
            sb.Append("|");
            sb.Append(machid.ToString("X")); // 
            sb.Append("|");
            sb.Append("TCHG"); // 
            sb.Append("|");
            sb.Append("4444"); // 
            sb.Append("|");
            sb.Append("2"); // 
            sb.Append("|");
            sb.Append("2"); // 

            return sb.ToString();
        }

        private static string BuildSGUCHGMsg(ulong puid)
        {
            StringBuilder sb = new StringBuilder();
            RandomEx rnd = new RandomEx();
            UInt64 machid = rnd.GenerateRandomMachineId(ServerTestFramework.LiveService.FakeSG.CSGInfo.ClientType.XenonBackCompat);

            //SGUCHG|XB2|<Machine PUID>|UCHG|<User #1 PUID>|<User #2 PUID>|<User #3 PUID>|<User #4 PUID> 
            sb.Append("SGUCHG");
            sb.Append("|");
            sb.Append("XB2"); //
            sb.Append("|");
            sb.Append(machid.ToString("X")); // 
            sb.Append("|");
            sb.Append("UCHG"); // 
            sb.Append("|");
            sb.Append(puid.ToString("X")); // 
            sb.Append("|");
            sb.Append(puid.ToString("X")); // 
            sb.Append("|");
            sb.Append(puid.ToString("X")); // 
            sb.Append("|");
            sb.Append(puid.ToString("X")); // 

            return sb.ToString();
        }

#region deprecated
        /*
        //deprecated function
        /// <summary>
        /// Taken from the old stress code to handle SG related messages. 
        /// </summary>
        /// <returns></returns>
        private static string BuildSecurityMsg(ulong puid)
        {
            RandomEx rnd = new RandomEx();
            const int NumSecurityLoglines = 11;

            StringBuilder sb = new StringBuilder();

            int rndInt = rnd.Next(Int32.MaxValue);
            UInt64 machid = rnd.GenerateRandomMachineId(ServerTestFramework.LiveService.FakeSG.CSGInfo.ClientType.Xbox);

            // Grab Randome ex and switch
            // 

            int msg = rndInt % NumSecurityLoglines;

            switch (msg)
            {
                
                case 0:
                    // GOOD
                    //SGADDM|XB2|<Machine PUID>|ADDM|<Title ID>|<Title Version>|<Title Region>|<IP Address>|<IP Port>|<OS Major>|<OS Minor>|<OS Build>|<OS Qfe>
                    sb.Append("SGADDM");
                    sb.Append("|");
                    sb.Append("XB2"); // 
                    sb.Append("|");
                    sb.Append(machid);
                    sb.Append("|");
                    sb.Append("ADDM"); // 
                    sb.Append("|");
                    sb.Append("12345"); // Title ID
                    sb.Append("|");
                    sb.Append("1"); // 
                    sb.Append("|");
                    sb.Append("4"); // 
                    sb.Append("|");
                    sb.Append("125.124.123.121"); //
                    sb.Append("|");
                    sb.Append("334"); // 
                    sb.Append("|");
                    sb.Append("12"); // 
                    sb.Append("|");
                    sb.Append("20"); // 
                    sb.Append("|");
                    sb.Append("1"); // 
                    sb.Append("|");
                    sb.Append("2"); // 
                    break;
                case 1:
                    // GOOD
                    //SGAUTH|XB2|<Machine PUID>|AUTH|<Title ID>|<Title Version>|<Title Region>|<Auth Speed>
                    sb.Append("SGAUTH");
                    sb.Append("|");
                    sb.Append("XB2"); //
                    sb.Append("|");
                    sb.Append(machid);
                    sb.Append("|");
                    sb.Append("AUTH"); // 
                    sb.Append("|");
                    sb.Append("12345"); //
                    sb.Append("|");
                    sb.Append("1"); // 
                    sb.Append("|");
                    sb.Append("4"); // 
                    sb.Append("|");
                    sb.Append("1200"); // 
                    break;
                case 2:
                    // GOOD
                    //SGDELM|XB2|<Machine PUID>|DELM|<Reason>|<Challenge ID>|<Challenge Hash>
                    sb.Append("SGDELM");
                    sb.Append("|");
                    sb.Append("XB2"); // 
                    sb.Append("|");
                    sb.Append(machid); //
                    sb.Append("|");
                    sb.Append("DELM"); // 
                    sb.Append("|");
                    sb.Append("1"); // 
                    sb.Append("|");
                    sb.Append("4"); // 
                    sb.Append("|");
                    sb.Append("1234"); //
                    break;
                case 3:
                    // GOOD
                    //SGDISK|XB2|<Machine PUID>|DISK|<Title ID>|<Title Version>|<Title Region>|<DVD Size>|<Game Size>|<Flags>
                    sb.Append("SGDISK");
                    sb.Append("|");
                    sb.Append("XB2"); // 
                    sb.Append("|");
                    sb.Append(machid); // 
                    sb.Append("|");
                    sb.Append("DISK"); // 
                    sb.Append("|");
                    sb.Append("12345"); // 
                    sb.Append("|");
                    sb.Append("1"); // 
                    sb.Append("|");
                    sb.Append("4"); // 
                    sb.Append("|");
                    sb.Append("4096"); // 
                    sb.Append("|");
                    sb.Append("1024"); // 
                    sb.Append("|");
                    sb.Append("1101"); // 
                    break;
                case 4:
                    // GOOD
                    //SGDMI|XB2|<Machine PUID>|DMI|<Title ID>|<Title Version>|<Title Region>|<Disk DMI>|<Game DMI>|<Disk Num>|<Disk Timestamp>|<XMID>|<Flags>
                    sb.Append("SGDMI");
                    sb.Append("|");
                    sb.Append("XB2"); // 
                    sb.Append("|");
                    sb.Append(machid); //
                    sb.Append("|");
                    sb.Append("DMI"); // 
                    sb.Append("|");
                    sb.Append("12345"); // 
                    sb.Append("|");
                    sb.Append("1"); // 
                    sb.Append("|");
                    sb.Append("4"); //
                    sb.Append("|");
                    sb.Append("123123"); // 
                    sb.Append("|");
                    sb.Append("123123"); //
                    sb.Append("|");
                    sb.Append("1"); // 
                    sb.Append("|");
                    sb.Append("12345"); // 
                    sb.Append("|");
                    sb.Append("12345"); // 
                    sb.Append("|");
                    sb.Append("1101"); // 
                    break;
                case 5:
                    // GOOD
                    //SGFAIL|XB2|<Machine PUID>|FAIL|<Chal Id>|<Hash Id>|<Result>
                    sb.Append("SGFAIL");
                    sb.Append("|");
                    sb.Append("XB2"); // 
                    sb.Append("|");
                    sb.Append(machid); //
                    sb.Append("|");
                    sb.Append("FAIL"); // 
                    sb.Append("|");
                    sb.Append("1"); // 
                    sb.Append("|");
                    sb.Append("1"); //
                    sb.Append("|");
                    sb.Append("0"); //
                    break;
                case 6:
                    // GOOD
                    //SGGPR2|XB2|<Machine PUID>|GPR2|<GPR2 Value>
                    sb.Append("SGGPR2");
                    sb.Append("|");
                    sb.Append("XB2"); // 
                    sb.Append("|");
                    sb.Append(machid); // 
                    sb.Append("|");
                    sb.Append("GPR2"); // 
                    sb.Append("|");
                    sb.Append("12345"); // 
                    break;
                case 7: // BROKEN
                    //SGHASH|XB2|<Machine PUID>|HASH|<Kernel Type>|<Hash Type>|<Hash Id>|<OS Major>|<OS Minor>|<OS Build>|<OS Qfe>|<Hash>
                    sb.Append("SGHASH");
                    sb.Append("|");
                    sb.Append("XB2"); //
                    sb.Append("|");
                    sb.Append(machid); //
                    sb.Append("|");
                    sb.Append("HASH"); //
                    sb.Append("|");
                    sb.Append("1"); //
                    sb.Append("|");
                    sb.Append("1"); //
                    sb.Append("|");
                    sb.Append("1234"); //
                    sb.Append("|");
                    sb.Append("1234"); // 
                    sb.Append("|");
                    sb.Append("3"); // 
                    sb.Append("|");
                    sb.Append("333"); //
                    sb.Append("|");
                    sb.Append("2"); // 
                    sb.Append("|");
                    sb.Append("1234"); // 
                    break;
                case 8:
                    // GOOD
                    //SGHRMOR|XB2|<Machine PUID>|HRMOR|<HRMOR Value>
                    sb.Append("SGHRMOR");
                    sb.Append("|");
                    sb.Append("XB2"); // 
                    sb.Append("|");
                    sb.Append(machid); //
                    sb.Append("|");
                    sb.Append("HRMOR"); //
                    sb.Append("|");
                    sb.Append("1101"); // 
                    break;
                case 9:
                    // GOOD
                    //SGTCHG|XB2|<Machine PUID>|TCHG|<Title Id>|<Title Version>|<Title Region>
                    sb.Append("SGTCHG");
                    sb.Append("|");
                    sb.Append("XB2"); // 
                    sb.Append("|");
                    sb.Append(machid); // 
                    sb.Append("|");
                    sb.Append("TCHG"); // 
                    sb.Append("|");
                    sb.Append("4444"); // 
                    sb.Append("|");
                    sb.Append("2"); // 
                    sb.Append("|");
                    sb.Append("2"); // 
                    break;
                case 10:
                default:
                    // GOOD
                    //SGUCHG|XB2|<Machine PUID>|UCHG|<User #1 PUID>|<User #2 PUID>|<User #3 PUID>|<User #4 PUID> 
                    sb.Append("SGUCHG");
                    sb.Append("|");
                    sb.Append("XB2"); //
                    sb.Append("|");
                    sb.Append(machid); // 
                    sb.Append("|");
                    sb.Append("UCHG"); // 
                    sb.Append("|");
                    sb.Append(puid.ToString("X")); // 
                    sb.Append("|");
                    sb.Append(puid.ToString("X")); // 
                    sb.Append("|");
                    sb.Append(puid.ToString("X")); // 
                    sb.Append("|");
                    sb.Append(puid.ToString("X")); // 
                    break;
            }

            return sb.ToString();
        }
*/
#endregion

        //Tested
        private static string BuildGeoFenceOfferPurchaseMsg(ulong puid)
        {
            return string.Format("GeoFenceOfferPurchase|Filter|{0}|9E8D68D68F420|127.0.0.1|USA|12341234", puid.ToString("X"));
        }

        //Tested
        private static string BuildGeoFenceContentReferralMsg(ulong puid)
        {
            return string.Format("GeoFenceContentReferral|Filter|{0}|9F46B46B4A4A4|127.0.0.2|CAN|12341235", puid.ToString("X"));
        }

        //Tested
        private static string BuildGeoFenceVideoPurchaseMsg(ulong puid)
        {
            return string.Format("GeoFenceVideoPurchase|Filter|{0}|9F46B46B4A4A3|127.0.0.4|USA|1286EA85-62E9-48D7-963B-F7BEAE00846C|1", puid.ToString("X"));
        }

        //Tested
        private static string BuildGeoFenceVideoAcquireURLMsg(ulong puid)
        {
            return string.Format("GeoFenceVideoAcquireURL|Filter|{0}|9F46B46B4A4A6|127.0.0.5|CAN|1286EA85-62E9-48D7-963B-F7BEAE00846D|2", puid.ToString("X"));
        }

        //Tested
        private static string BuildGeoFenceVideoAcquireLicenseMsg(ulong puid)
        {
            return string.Format("GeoFenceVideoAcquireLicense|Filter|{0}|9F46B46B4A4A5|127.0.0.6|CAN|1286EA85-62E9-48D7-963B-F7BEAE00846E|3", puid.ToString("X"));
        }


        //Tested
        private static string BuildLS_DHWMsg(ulong puid)
        {

            //though the argon_fact table is supposed to want a machine puid, we will use the puid generated as a 
            //fake to satisfy the referential integrity constraints on the fact table in filterDB

            //also, for stress, we are sending the max data - 250 chars
            //LS-DHW|<machine_puid>|<MSGDATA_ASCIITEXT>
            return string.Format("LS-DHW|{0}|AAAAABBBBBCCCCCDDDDDEEEEEAAAAABBBBBCCCCCDDDDDEEEEEAAAAABBBBBCCCCCDDDDDEEEEEAAAAABBBBBCCCCCDDDDDEEEEEAAAAABBBBBCCCCCDDDDDEEEEEAAAAABBBBBCCCCCDDDDDEEEEEAAAAABBBBBCCCCCDDDDDEEEEEAAAAABBBBBCCCCCDDDDDEEEEEAAAAABBBBBCCCCCDDDDDEEEEE", puid.ToString("X"));

        }


        //Tesed
        private static string BuildLicenseTransferMsg(ulong puid)
        {
            //LICTRANSFER|SGNonce|UserPUID|OldMachineID|NewMachineID|UserLicenses|MachineLicenses|hr
            return string.Format("LICTRANSFER|111168D68F420|{0}|9E8D68D68F433|9E8D68D68F444|1|2|BAADBEEF", puid.ToString("X"));
        }


        //Tested
        private static string BuildGenericMsg(ulong unused)
        {
            RandomEx rnd = new RandomEx();

            int iNumColumn = rnd.Next(Int32.MaxValue) % 20;

            if (iNumColumn == 0)
            {
                iNumColumn = 1; //at least one column of data
            }

            int iNumChar;
            string sz250 = "0123456789abcdefghij0123456789abcdefghij0123456789abcdefghij0123456789abcdefghij0123456789abcdefghij0123456789abcdefghij0123456789abcdefghij0123456789abcdefghij0123456789abcdefghij0123456789abcdefghij0123456789abcdefghij0123456789abcdefghij0123456789abcdefghij";

            //  Random
            string logLine = string.Format("GenericHeader");
            for (int ii = 0; ii < iNumColumn; ii++)
            {
                iNumChar = rnd.Next(Int32.MaxValue) % 25;
                logLine += string.Format("|{0}", sz250.Substring(0, iNumChar));
            }

            return logLine;
        }


        //Tested
        private static string BuildPurchaseOffersReportingMsg(ulong puid)
        {

            //PurchaseOffersReporting|USERPUID|MACHINEPUID|IP|PAYMENTTYPE|OFFERINSTANCEID|MEDIATYPEID|RETAILPRICEPOINTS|RETAILPRICE|RETAILCURRENCY|WHOLESALEPRICE|WHOLESALECURRENCY|PROMOTIONID|PRINCINGRULEID|STOREID
            return string.Format("PurchaseOffersReporting|{0}|211168D68F422|127.0.0.1|1|1286EA85-62E9-48D7-963B-F7BEAE00846C|1|2|3.14|USD|10.20|ESD|1286EA85-62E9-48D7-963B-F7BEAE00846D|1|1", puid.ToString("X"));

        }

        //tested
        private static string BuildUseageStoreLicenseMsg(ulong puid)
        {
            //There are 3 cases here. ad percentage viewed, ad supported, and non ad supported. Pick a random case here
            //with the percentage viewed, data is only inserted if the data is within the last week too. This is not a functional test
            //but we do want to simlate all types of inserts, so we will generate 1 of the 3 valid cases each pass

            RandomEx rnd = new RandomEx();

            int k = rnd.Next(3);

            string logLine = null;

            switch (k)
            {
                case 0:
                    {
                        //Tested
                        //percentage viewed
                        //the A(10) means ad percentage viewed. Also, we have to use the current date so that the data will not be discarded
                        logLine = string.Format("USAGE_STORE|{0}|01234567-0123-0123-0123-0123456789ab|01234567-0123-0123-0123-0123456789aC|1|A|5|{1}", puid.ToString("X"), DateTime.Now.AddDays(-1.0).ToString());
                        break;
                    }
                case 1:
                    {
                        //Tested
                        //ad supported
                        //note: The 9 in this logline indicates ad supported video
                        logLine = string.Format("USAGE_STORE|{0}|01234567-0123-0123-0123-0123456789ab|01234567-0123-0123-0123-0123456789aC|1|9|5|6/20/2007 2:10:08 PM", puid.ToString("X"));
                        break;
                    }
                case 2:
                    {
                        //Tested
                        //non ad supported
                        logLine = string.Format("USAGE_STORE|{0}|01234567-0123-0123-0123-0123456789ab|||1|5|6/20/2007 2:10:08 PM|1", puid.ToString("X"));
                        break;
                    }
                default:
                    {
                        Debug.Assert(false, "Invalid case found in BuildUseageStoreLicenseMsg");
                        throw new ApplicationException("Invalid case in useagestore message generation");

                    }

            }

            return logLine;
        }

        //Tested
        private static string BuildLicenseRequestMsg(ulong puid)
        {
            //example of FD log. Code from server\signature\fd\LicenseImpl.cs
            return string.Format("LICENSE_REQUEST|8000009a-f02d-4dfc-82a7-fb446d09da05|64e98845-44e8-4b5c-8276-2875cfd00009|fa00000000000b27|fa0000000000ab27|{0}|0|1|2000097|B3Ft9f6+0000hSdvi8ReVQ==|", puid.ToString("X"));
        }
        #endregion


    }
}



