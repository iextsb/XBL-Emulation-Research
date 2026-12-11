using xonline.common.sql.webstore;
using xonline.common.service;
using xonline.common.config;
using xonline.common.utilities;

using Microsoft.Webstore.WstClient;

using System;
using System.Collections.Generic;

using ServerTestFramework.Utilities;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Type of user to create.
    /// </summary>
    public enum UserCreationType
    {
        Xbox1,
        Xbox360
    }

    /// <summary>
    /// Utility for altering or creating users directly in the database.
    /// By default gold users are created; you can alter their subscriptions afterwards to change that.
    /// </summary>
    public class UserEditor: EditorCommon
    {
        /// <summary>
        /// Passport User ID.  This is the only non-cached information we store about the user.
        /// </summary>
        public ulong Puid
        {
            get { return puid; }
        }

        private ulong puid=0;

        // --
        #region Create an instance of UserEditor

        /// <summary>
        /// Construct from a puid.
        /// </summary>
        public static UserEditor FromPuid(ulong userPuid)
        {
            UserEditor user=new UserEditor();
            user.puid=userPuid;
            return user;
        }

        /// <summary>
        /// Construct from a passport puid.
        /// </summary>
        public static UserEditor FromPassportPuid(long userPassportPuid)
        {
            UserEditor user = new UserEditor();
            ulong xuid;            
            UodbWS.GetUserByPassport((ulong)userPassportPuid, out xuid);
            user.puid = xuid;            
            return user;
        }

        /// <summary>
        /// Construct from a gamertag.
        /// </summary>
        public static UserEditor FromGamerTag(string userGamerTag)
        {
            UserEditor user=new UserEditor();
            user.puid=UodbWS.DoesUserExist(userGamerTag.ToLower());
            return user;
        }

        /// <summary>
        /// Creates a new xbox360 user with a random name.
        /// </summary>
        public static UserEditor CreateNew()
        {
            return CreateNew(UserCreationType.Xbox360);
        }

        /// <summary>
        /// Creates a new user with a random name.
        /// </summary>
        public static UserEditor CreateNew(UserCreationType type)
        {
            return CreateOrUseExistingGamerTag(GenerateRandomGamertag(), type);
        }

        /// <summary>
        /// Creates a new xbox360 user or uses an exsting user with a specific name.
        /// </summary>
        public static UserEditor CreateOrUseExistingGamerTag(string userGamerTag)
        {
            return CreateOrUseExistingGamerTag(userGamerTag, UserCreationType.Xbox360);
        }

        /// <summary>
        /// Creates a new user or uses an existing user with a specific name.
        /// </summary>
        public static UserEditor CreateOrUseExistingGamerTag (string userGamerTag, UserCreationType userTypeIfCreating)
        {
            return CreateOrUseExistingGamerTag(userGamerTag, userTypeIfCreating, 0);
        }

        /// <summary>
        /// Allocate a new user puid.
        /// </summary>
        public static ulong AllocatePuid ()
        {
            Npdb npdb = new Npdb();
            npdb.ConnectToServer();
            ulong newPuid = npdb.AllocatePuids(0, 1, null);
            npdb.Close();

            return newPuid;
        }

        /// <summary>
        /// Creates a new user or uses an existing user with a specific name.
        /// </summary>
        public static UserEditor CreateOrUseExistingGamerTag (string userGamerTag, UserCreationType userTypeIfCreating, ulong passportPuid)
        {
            return CreateOrUseExistingGamerTag(userGamerTag, userTypeIfCreating, passportPuid, 0);
        }

        /// <summary>
        /// Creates a new user or uses an existing user with a specific name.
        /// </summary>
        public static UserEditor CreateOrUseExistingGamerTag(string userGamerTag, UserCreationType userTypeIfCreating, ulong passportPuid, ulong xboxPuid)
        {
            UserEditor user=new UserEditor();
            user.puid=UodbWS.DoesUserExist(userGamerTag.ToLower());

            if (user.puid==0) //need to create it
            {
                //get a puid to use
                ulong newPuid = (xboxPuid == 0 ? AllocatePuid() : xboxPuid);

                user.puid=newPuid;

                if (passportPuid == 0)
                {
                    passportPuid = newPuid;
                }

                //make them (use kek since most people don't have crypto stuff set up correctly)
                byte []testKek=ServerTestFramework.LiveService.Auth.ServiceKeys.GetServiceKey(ServerTestFramework.LiveService.Auth.ServiceKeys.Key_KEK);
                ulong offerID;
                System.Guid offerInstanceGuid;
                System.Guid offerGuid;

                if (userTypeIfCreating==UserCreationType.Xbox360)
                {
                    offerID=0xFFFE07D18000000A; //xbox360 12 month gold
                    offerInstanceGuid=new System.Guid("8000000A-0067-4003-8000-0000FFFE07D1");
                    offerGuid=new System.Guid("8000000A-0000-4000-8000-0000FFFE07D1");

                    UodbWS.ReserveName(userGamerTag, newPuid, 0xfa00000000000000, testKek, 1, true);
                    UodbWS.CreateXeUserDirectExt(newPuid, passportPuid, 0xfa00000000000000, 103, userGamerTag, offerID, 0, offerInstanceGuid, offerGuid);
                }
                else //xbox1
                {
                    offerID=0xFFFE000080000008; //xbox1 12 month online
                    offerInstanceGuid=new System.Guid("80000018-0005-4002-8000-0000FFFE07D1"); //this is NOT a matching offer guid... but it should behave equivilently in the new subscription family system
                    offerGuid=new System.Guid("80000018-0000-4000-8000-0000FFFE07D1");

                    UodbWS.ReserveName(userGamerTag, newPuid, 0x0009000000000000, testKek, 1, true);
                    UodbWS.CreateUserDirectExt(userGamerTag, newPuid, 0x0009000000000000, offerID, 103, 0, offerInstanceGuid, offerGuid);

                    //fixup some properties to be more like "old xbox1"
                    user.CreatedDate=null;
                    //user.RemoveXenonKey();
                }
                user.LinkPassport(passportPuid);

            }

            return user;
        }

        //constructor is not for public consumption.
        private UserEditor()
        {
        }

        /// <summary>
        /// Generates a random gamertag.
        /// </summary>
        public static string GenerateRandomGamertag ()
        {
            //create a random 15 character gamertag starting with STFU
            string gamerTag = "STFU";
            gamerTag += ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomUpperAlphaNumericString(11);
            return gamerTag;
        }

        #endregion

        // --
        #region Lookup or alter properties of the user

        /// <summary>
        /// Whether the user actually exists in the db.
        /// </summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists=puid!=0 && (puid==UodbWS.DoesUserExist(puid));
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary>
        /// Hash bucket the user lives in.
        /// </summary>
        public short HashBucket
        {
            get
            {
                return GetGenericUserProperty<short>("t_users", "si_hash_bucket", "hashbucket");
            }
        }

        /// <summary>
        /// Gamertag.
        /// </summary>
        public string Gamertag
        {
            get
            {
                return GetGenericUserProperty<string>("t_users", "vc_gamertag", "gamertag");
            }

            //TODO: Implementing set for gamertag may be non-trivial, as it may involve moving rows between partitions.
            //set {}
        }

        /// <summary>
        /// User's owner's puid.
        /// </summary>
        public long OwnerPuid
        {
            get
            {
                return GetGenericUserProperty<long>("t_users", "bi_owner_puid", "userowner");
            }

            set
            {
                SetGenericUserProperty("t_users", "bi_owner_puid", "userowner", value);
            }
        }

        /// <summary>
        /// Machine puid user was created on.
        /// </summary>
        public long MachinePuid
        {
            get
            {
                return GetGenericUserProperty<long>("t_users", "bi_machine_puid", "machinepuid");
            }

            set
            {
                SetGenericUserProperty("t_users", "bi_machine_puid", "machinepuid", value);
            }
        }

        /// <summary>
        /// User's offline xuid.
        /// </summary>
        public long OfflineXuid
        {
            get
            {
                return GetGenericUserProperty<long>("t_users", "bi_offline_xuid", "offlinexuid");
            }

            set
            {
                SetGenericUserProperty("t_users", "bi_offline_xuid", "offlinexuid", value);
            }
        }

        /// <summary>
        /// Date of birth.
        /// </summary>
        public System.DateTime Birthdate
        {
            get
            {
                return GetGenericUserProperty<System.DateTime>("t_users", "dt_birthdate", "birthdate");
            }

            set
            {
                SetGenericUserProperty("t_users", "dt_birthdate", "birthdate", value);
            }
        }

        /// <summary>
        /// Country Id.
        /// </summary>
        public byte CountryId
        {
            get
            {
                return GetGenericUserProperty<byte>("t_users", "ti_country_id", "countryid");
            }

            set
            {
                SetGenericUserProperty("t_users", "ti_country_id", "countryid", value);
            }
        }

        /// <summary>
        /// Language Id.
        /// </summary>
        public int LanguageId
        {
            get
            {
                return GetGenericUserProperty<int>("t_users", "i_language_id", "languageid");
            }

            set
            {
                SetGenericUserProperty("t_users", "i_language_id", "languageid", value);
            }
        }

        /// <summary>
        /// Culture Id.
        /// </summary>
        public int CultureId
        {
            get
            {
                return GetGenericUserProperty<int>("t_users", "i_culture_id", "cultureid");
            }

            set
            {
                SetGenericUserProperty("t_users", "i_culture_id", "cultureid", value);
            }
        }

        /// <summary>
        /// Extra kdc ticket flags for the user.  Supposedly not currently used.
        /// </summary>
        public short ExtraTicketFlags
        {
            get
            {
                return GetGenericUserProperty<short>("t_users", "si_ticket_flags", "extraticketflags");
            }

            set
            {
                SetGenericUserProperty("t_users", "si_ticket_flags", "extraticketflags", value);
            }
        }

        /// <summary>
        /// If the current date is before this date, the user is considered banned.
        /// </summary>
        public System.DateTime BannedUntilDate
        {
            get
            {
                return GetGenericUserProperty<System.DateTime>("t_users", "dt_acct_resume_date", "banneduntildate"); //TODO: will we switch to using the per_service data?
                //return GetGenericUserProperty<System.DateTime>("t_user_per_service_type_data", "dt_suspended_until", "banneduntildate");
            }

            set
            {
                SetGenericUserProperty("t_users", "dt_acct_resume_date", "banneduntildate", value); //TODO: will we switch to using the per_service data?
                //SetGenericUserProperty("t_user_per_service_type_data", "dt_suspended_until", "banneduntildate", value);
            }
        }

        /// <summary>
        /// If the current date is before this date, the user is considered banned (per service).
        /// </summary>
        /// <remarks>
        /// This won't work properly if the user has multiple per service entries.
        /// Cross that bridge when its needed though.
        /// </remarks>
        public System.DateTime PerServiceBannedUntilDate
        {
            get
            {
                return GetGenericUserProperty<System.DateTime>("t_user_per_service_type_data", "dt_suspended_until", "perservicebanneduntildate");
            }

            set
            {
                SetGenericUserProperty("t_user_per_service_type_data", "dt_suspended_until", "perservicebanneduntildate", value);
            }
        }

        /// <summary>
        /// If the current date is before this date, the user is not allowed to use voice communications.
        /// </summary>
        public System.DateTime VoiceBannedUntilDate
        {
            get
            {
                return GetGenericUserProperty<System.DateTime>("t_users", "dt_voice_resume_date", "voicebanneduntildate");
            }

            set
            {
                SetGenericUserProperty("t_users", "dt_voice_resume_date", "voicebanneduntildate", value);
            }
        }

        /// <summary>
        /// Connects a user to Live using a machine puid.
        /// </summary>
        /// <param name="userPuid"></param>
        /// <param name="machinePuid"></param>
        /// <param name="lastSeen">Last time this console was seen.  </param>
        public void ConnectToLive(ulong machinePuid, DateTime lastSeen)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                int hash = ws.SetHashVal(Puid);
                ws.Command.CommandType = System.Data.CommandType.Text;
                ws.PartitionType = WstPartitionType.Logical;
                
                string query = QueryGenerator.GenerateUpdateOrInsert("t_user_machine_history",
                                                                  new string[]{"bi_user_puid", "bi_machine_puid", "d_first_seen",    "d_last_seen", "i_days_seen", "dt_change_datetime", "si_hash_bucket", /*"ti_console_trust_level", "bi_owner_label_puid", "i_user_pin", "dt_user_pin_expiration", */"vc_ip_address"},
                                                                  new object[]{Puid,           machinePuid,       DateTime.Now.Date, lastSeen     ,  1,             DateTime.Now,         hash,            /*4,                        0,                     0,            DateTime.Now.AddYears(1),*/           null},
                                                                  new string[]{"bi_user_puid", "bi_machine_puid"});

                ws.ExecuteScalar(query);
            }
        }

        /// <summary>
        /// Whether the user is required to change their name on the next login.
        /// </summary>
        public byte NameChangeRequired
        {
            get
            {
                return GetGenericUserProperty<byte>("t_users", "ti_name_change_required", "namechangerequired");
            }

            set
            {
                SetGenericUserProperty("t_users", "ti_name_change_required", "namechangerequired", value);
            }
        }

        /// <summary>
        /// Whether the user's WLID is invalid and user must be prompted to change WLID at logon.
        /// </summary>
        public byte OwnerWLIDInvalid
        {
            get
            {
                return GetGenericUserProperty<byte>("t_users", "ti_invalid_owner_passport", "ownerwlidinvalid");
            }

            set
            {
                SetGenericUserProperty("t_users", "ti_invalid_owner_passport", "ownerwlidinvalid", value);
            }
        }

        /// <summary>
        /// Whether the user's owner WLID is invalid and user must be prompted to change WLID at logon.
        /// </summary>
        public byte UserWLIDInvalid
        {
            get
            {
                return GetGenericUserProperty<byte>("t_users", "ti_invalid_user_passport", "userwlidinvalid");
            }

            set
            {
                SetGenericUserProperty("t_users", "ti_invalid_user_passport", "userwlidinvalid", value);
            }
        }
        
        /// <summary>
        /// Date the user was created.  Users created on an older version of the service may have null in this field.
        /// </summary>
        public System.Nullable<System.DateTime> CreatedDate
        {
            get
            {
                return GetGenericNullableUserProperty<System.DateTime>("t_users", "dt_created", "createddate");
            }

            set
            {
                SetGenericNullableUserProperty("t_users", "dt_created", "createddate", value);
            }
        }

        /// <summary>
        /// Type of account the user was originally created as (0=Xbox1, 1=Xbox.com, 2=Xbox 360)
        /// </summary>
        public byte CreatedAccountType
        {
            get
            {
                return GetGenericUserProperty<byte>("t_users", "ti_created_account_type", "createdaccounttype");
            }

            set
            {
                SetGenericUserProperty("t_users", "ti_created_account_type", "createdaccounttype", value);
            }
        }

        /// <summary>
        /// Current type of the account (0=Xbox1, 1=Xbox.com, 2=Xbox 360)
        /// </summary>
        public byte CurrentAccountType
        {
            get
            {
                return GetGenericUserProperty<byte>("t_users", "ti_account_type", "accounttype");
            }

            set
            {
                SetGenericUserProperty("t_users", "ti_account_type", "accounttype", value);
            }
        }

        /// <summary>
        /// Date the account key was last reset.
        /// </summary>
        public System.DateTime ResetDate
        {
            get
            {
                return GetGenericUserProperty<System.DateTime>("t_users", "dt_reset_date", "resetdate");
            }

            set
            {
                SetGenericUserProperty("t_users", "dt_reset_date", "resetdate", value);
            }
        }

        /// <summary>
        /// The date the user last accepted the terms of service.
        /// </summary>
        public System.DateTime AcceptedTOSDate
        {
            get
            {
                //return GetGenericUserProperty<System.DateTime>("t_users", "dt_accepted_tos", "accepttosdate"); //TODO: the t_users entry is going to be removed some day?
                return GetGenericUserProperty<System.DateTime>("t_user_per_service_type_data", "dt_accepted_tos", "accepttosdate");
            }

            set
            {
                //SetGenericUserProperty("t_users", "dt_accepted_tos", "accepttosdate", value); //TODO: the t_users entry is going to be removed some day?
                SetGenericUserProperty("t_user_per_service_type_data", "dt_accepted_tos", "accepttosdate", value);
            }
        }

        /// <summary>
        /// The date that the user was provisioned.
        /// </summary>
        public System.DateTime ProvisionedDate
        {
            get
            {
                return GetGenericUserProperty<System.DateTime>("t_user_per_service_type_data", "dt_provisioned", "provisioneddate");
            }

            set
            {
                SetGenericUserProperty("t_user_per_service_type_data", "dt_provisioned", "provisioneddate", value);
            }
        }

        /// <summary>
        /// Billing account status.
        /// </summary>
        public int BillingAccountStatus
        {
            get
            {
                return GetGenericUserProperty<int>("t_users", "i_billing_account_status", "billingstatus");
            }

            set
            {
                SetGenericUserProperty("t_users", "i_billing_account_status", "billingstatus", value);
            }
        }

        /// <summary>
        /// Date that the user migrated from xbox1 to xbox360.
        /// </summary>
        public System.Nullable<System.DateTime> XenonMigrationDate
        {
            get
            {
                return GetGenericNullableUserProperty<System.DateTime>("t_users", "dt_xenon_migration", "xenonmigrationdate");
            }

            set
            {
                SetGenericNullableUserProperty("t_users", "dt_xenon_migration", "xenonmigrationdate", value);
            }
        }

        /// <summary>
        /// Part of parental controls.  Whether the user is allowed to play xbox1 games online.
        /// </summary>
        public byte AllowXbox1Login
        {
            get
            {
                return GetGenericUserProperty<byte>("t_users", "f_allow_xbox1_logon", "allowxbox1login");
            }

            set
            {
                SetGenericUserProperty("t_users", "f_allow_xbox1_logon", "allowxbox1login", value);
            }
        }

        /// <summary>
        /// Part of parental controls.  (0=open, 1=medium, 2=restricted)
        /// </summary>
        public int ParentalControlGroup
        {
            get
            {
                return GetGenericUserProperty<int>("t_users", "i_parental_control_group_id", "parentalcontrolgroup");
            }

            set
            {
                SetGenericUserProperty("t_users", "i_parental_control_group_id", "parentalcontrolgroup", value);
            }
        }

        /// <summary>
        /// User's passport puid.
        /// </summary>
        public long UserPassportPuid
        {
            get
            {
                return GetGenericUserProperty<long>("t_users", "bi_user_passport_puid", "userpassport");
            }

            set
            {
                SetGenericUserProperty("t_users", "bi_user_passport_puid", "userpassport", value);
            }
        }

        /// <summary>
        /// Owner's passport puid (compared against the user's to determine if they are an adult).
        /// </summary>
        public long OwnerPassportPuid
        {
            get
            {
                return GetGenericUserProperty<long>("t_users", "bi_owner_passport_puid", "ownerpassport");
            }

            set
            {
                SetGenericUserProperty("t_users", "bi_owner_passport_puid", "ownerpassport", value);
            }
        }

        /// <summary>
        /// Users Key version from t_xenon_user_keys.
        /// </summary>
        public int XenonEncKeyVersion
        {
            get
            {
                return GetGenericGamerTagProperty<int>("t_xenon_user_keys", "i_key_enc_key_version", "xenonenckeyversion");
            }
            set
            {
                SetGenericGamerTagProperty("t_xenon_user_keys", "i_key_enc_key_version", "xenonenckeyversion", value);
            }
        }

        /// <summary>
        /// Users Key version from t_xenon_user_keys.
        /// </summary>
        public int XenonKeyVersion
        {
            get
            {
                return GetGenericGamerTagProperty<int>("t_xenon_user_keys", "i_key_version", "xenonkeyversion");
            }
            set
            {
                SetGenericGamerTagProperty("t_xenon_user_keys", "i_key_version", "xenonkeyversion", value);
            }
        }

        /// <summary>
        /// Users IV from t_xenon_user_keys.
        /// </summary>
        public byte[] XenonIv
        {
            get
            {
                return GetGenericGamerTagProperty<byte[]>("t_xenon_user_keys", "bin_iv", "xenoniv");
            }
            set
            {
                SetByteGamerTagProperty("t_xenon_user_keys", "bin_iv", "xenoniv", value);
            }
        }

        /// <summary>
        /// Users Encrypted Key from t_xenon_user_keys.
        /// </summary>
        public byte[] XenonEncKey
        {
            get
            {
                return GetGenericGamerTagProperty<byte[]>("t_xenon_user_keys", "bin_key", "xenonenckey");
            }
            set
            {
                SetByteGamerTagProperty("t_xenon_user_keys", "bin_key", "xenonenckey", value);
            }
        }

        /// <summary>
        /// Users PPA2 data from t_xenon_user_keys.
        /// </summary>
        public byte[] XenonPpa2
        {
            get
            {
                return GetGenericGamerTagProperty<byte[]>("t_xenon_user_keys", "bin_ppa2", "xenonppa2");

            }
            set
            {
                //UodbWS.ExecuteSQLNonQuery("update t_xenon_user_keys set bin_ppa2=0x" + Hexer.tohex(value) + " where vc_gamertag='" + EscapeString(Gamertag) + "'", Gamertag);
                SetByteGamerTagProperty("t_xenon_user_keys", "bin_ppa2", "xenonppa2", value);
            }

        }

        /// <summary>
        /// Users PPA2 data from t_xenon_user_keys.
        /// </summary>
        public byte[] XenonSppa1
        {
            get
            {
                return GetGenericGamerTagProperty<byte[]>("t_xenon_user_keys", "bin_sppa1", "xenonsppa1");
            }
            set
            {
                SetByteGamerTagProperty("t_xenon_user_keys", "bin_sppa1", "xenonsppa1", value);
            }
        }

        /// <summary>
        /// Users Hash Bucket data from t_xenon_user_keys.
        /// </summary>
        public short XenonHashBucket
        {
            get
            {
                return GetGenericGamerTagProperty<short>("t_xenon_user_keys", "si_hash_bucket", "xenonhashbucked");
            }
        }

        /// <summary>
        /// Users Hash Bucket data from t_xenon_user_keys.
        /// </summary>
        public DateTime XenonLastChanged
        {
            get
            {
                return GetGenericGamerTagProperty<DateTime>("t_xenon_user_keys", "dt_Change_datetime", "xenondatetimechange");
            }
        }

        /// <summary>
        /// User's xenon key, decrypted with the environment's kek.
        /// </summary>
        public byte[] XenonKey
        {
            get
            {
                return Ppa.DecryptKeyWithKek(XenonIv, XenonEncKey);
            }
        }

        /// <summary>
        /// Users Key version from t_user_keys.
        /// </summary>
        public int XboxEncKeyVersion
        {
            get
            {
                return GetGenericGamerTagProperty<int>("t_user_keys", "i_key_enc_key_version", "xboxenckeyversion");
            }
            set
            {
                SetGenericGamerTagProperty("t_user_keys", "i_key_enc_key_version", "xboxenckeyversion", value);
            }
        }

        /// <summary>
        /// Users Key version from t_user_keys.
        /// </summary>
        public int XboxKeyVersion
        {
            get
            {
                return GetGenericGamerTagProperty<int>("t_user_keys", "i_key_version", "xboxkeyversion");
            }
            set
            {
                SetGenericGamerTagProperty("t_user_keys", "i_key_version", "xboxkeyversion", value);
            }
        }

        /// <summary>
        /// Users IV from t_user_keys.
        /// </summary>
        public byte[] XboxIv
        {
            get
            {
                return GetGenericGamerTagProperty<byte[]>("t_user_keys", "bin_iv", "xboxiv");
            }
            set
            {
                SetByteGamerTagProperty("t_user_keys", "bin_iv", "xboxiv", value);
            }
        }

        /// <summary>
        /// Users Encrypted Key from t_user_keys.
        /// </summary>
        public byte[] XboxEncKey
        {
            get
            {
                return GetGenericGamerTagProperty<byte[]>("t_user_keys", "bin_key", "xboxenckey");
            }
            set
            {
                SetByteGamerTagProperty("t_user_keys", "bin_key", "xboxenckey", value);
            }
        }

        /// <summary>
        /// Users PPA2 data from t_user_keys.
        /// </summary>
        public byte[] XboxPpa2
        {
            get
            {
                return GetGenericGamerTagProperty<byte[]>("t_user_keys", "bin_ppa2", "xboxppa2");

            }
            set
            {
                SetByteGamerTagProperty("t_user_keys", "bin_ppa2", "xboxppa2", value);
            }

        }

        /// <summary>
        /// Users PPA2 data from t_user_keys.
        /// </summary>
        public byte[] XboxSppa1
        {
            get
            {
                return GetGenericGamerTagProperty<byte[]>("t_user_keys", "bin_sppa1", "xboxsppa1");
            }
            set
            {
                SetByteGamerTagProperty("t_user_keys", "bin_sppa1", "xboxsppa1", value);
            }
        }

        /// <summary>
        /// Users Hash Bucket data from t_user_keys.
        /// </summary>
        public short XboxHashBucket
        {
            get
            {
                return GetGenericGamerTagProperty<short>("t_user_keys", "si_hash_bucket", "xboxhashbucked");
            }
        }

        /// <summary>
        /// Users Hash Bucket data from t_user_keys.
        /// </summary>
        public DateTime XboxLastChanged
        {
            get
            {
                return GetGenericGamerTagProperty<DateTime>("t_user_keys", "dt_Change_datetime", "xboxdatetimechange");
            }
        }

        /// <summary>
        /// User's xbox1 key, decrypted with the environment's kek.
        /// </summary>
        public byte[] XboxKey
        {
            get
            {
                return Ppa.DecryptKeyWithKek(XboxIv, XboxEncKey);
            }
        }

        /// <summary>
        /// Generic implementation of returning a property from a table hashed on puid (or cache if able).
        /// </summary>
        private TypeOfProperty GetGenericUserProperty<TypeOfProperty>(string tableName, string columnName, string cacheName)
        {
            if (HasCachedEntry(cacheName))
            {
                return (TypeOfProperty)cache[cacheName];
            }

            object ret=UodbWS.ExecuteSQLScalar("select "+columnName+" from "+tableName+" where bi_user_puid="+(long)puid, puid);
            if (ret!=null)
            {
                TypeOfProperty val=(TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(cacheName, val);
                return val;
            }

            throw new RowDoesNotExistException(tableName, "bi_user_puid", puid.ToString());
        }

        /// <summary>
        /// Generic implementation of returning a property from a table hashed on GamerTag (or cache if able).
        /// </summary>
        private TypeOfProperty GetGenericGamerTagProperty<TypeOfProperty>(string tableName, string columnName, string cacheName)
        {
            if (HasCachedEntry(cacheName))
            {
                return (TypeOfProperty)cache[cacheName];
            }

            object ret = UodbWS.ExecuteSQLScalar("select " + columnName + " from " + tableName + " where vc_gamertag='" + EscapeString(Gamertag) + "'", Gamertag);
            if (ret != null)
            {
                TypeOfProperty val = (TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(cacheName, val);
                return val;
            }

            throw new RowDoesNotExistException(tableName, "vc_gamertag", Gamertag);
        }

        /// <summary>
        /// Generic implementation of returning a property from a table hashed on GamerTag (or cache if able), for columns that may be null.
        /// </summary>
        private System.Nullable<TypeOfProperty> GetGenericNullableGamerTagProperty<TypeOfProperty>(string tableName, string columnName, string cacheName)
            where TypeOfProperty : struct
        {
            if (HasCachedEntry(cacheName))
            {
                return (TypeOfProperty)cache[cacheName];
            }
            object ret = UodbWS.ExecuteSQLScalar("select " + columnName + " from " + tableName + " where vc_gamertag='" + EscapeString(Gamertag) + "'", Gamertag);
            if (ret != null)
            {
                if (ret == System.DBNull.Value)
                {
                    return null;
                }

                TypeOfProperty val = (TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(cacheName, val);
                return val;
            }

            throw new RowDoesNotExistException(tableName, columnName, Gamertag);
        }

        /// <summary>
        /// Generic implementation of returning a property from a table hashed on puid (or cache if able), for columns that may be null.
        /// </summary>
        private System.Nullable<TypeOfProperty> GetGenericNullableUserProperty<TypeOfProperty>(string tableName, string columnName, string cacheName)
            where TypeOfProperty:struct
        {
            if (HasCachedEntry(cacheName))
            {
                return (TypeOfProperty)cache[cacheName];
            }

            object ret=UodbWS.ExecuteSQLScalar("select "+columnName+" from "+tableName+" where bi_user_puid="+(long)puid, puid);
            if (ret!=null)
            {
                if (ret==System.DBNull.Value)
                {
                    return null;
                }

                TypeOfProperty val=(TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(cacheName, val);
                return val;
            }

            throw new RowDoesNotExistException(tableName, "bi_user_puid", puid.ToString());
        }

        /// <summary>
        /// Generic implementation of setting a property in a table hashed on GamerTag.  The value must be convertible to a string in a way that SQL understands.
        /// </summary>
        private void SetByteGamerTagProperty(string tableName, string columnName, string cacheName, byte[] value)
        {
            UodbWS.ExecuteSQLNonQuery("update " + tableName + " set " + columnName + "=0x" + Hexer.tohex(value) + " where vc_gamertag='" + EscapeString(Gamertag) + "'", Gamertag);
            SetCacheEntry(cacheName, value);
        }

        /// <summary>
        /// Generic implementation of setting a property in a table hashed on GamerTag for columns that may be null.  The value must be convertible to a string in a way that SQL understands, or null.
        /// </summary>
        private void SetByteNullableGamerTagProperty(string tableName, string columnName, string cacheName, byte[] value)
        {
            if (value == null)
            {
                UodbWS.ExecuteSQLNonQuery("update " + tableName + " set " + columnName + "=null where vc_gamertag='" + EscapeString(Gamertag) + "'", Gamertag);
            }
            else
            {
                UodbWS.ExecuteSQLNonQuery("update " + tableName + " set " + columnName + "=0x" + Hexer.tohex(value) + " where vc_gamertag='" + EscapeString(Gamertag) + "'", Gamertag);
            }

            SetCacheEntry(cacheName, value);
        }

        /// <summary>
        /// Generic implementation of setting a property in a table hashed on GamerTag.  The value must be convertible to a string in a way that SQL understands.
        /// </summary>
        private void SetGenericGamerTagProperty<TypeOfProperty>(string tableName, string columnName, string cacheName, TypeOfProperty value)
        {
            UodbWS.ExecuteSQLNonQuery("update " + tableName + " set " + columnName + "='" + EscapeString(value.ToString()) + "' where vc_gamertag='" + EscapeString(Gamertag) + "'", Gamertag);
            SetCacheEntry(cacheName, value);
        }

        /// <summary>
        /// Generic implementation of setting a property in a table hashed on GamerTag for columns that may be null.  The value must be convertible to a string in a way that SQL understands, or null.
        /// </summary>
        private void SetGenericNullableGamerTagProperty<TypeOfProperty>(string tableName, string columnName, string cacheName, System.Nullable<TypeOfProperty> value)
            where TypeOfProperty : struct
        {
            if (value == null)
            {
                UodbWS.ExecuteSQLNonQuery("update " + tableName + " set " + columnName + "=null where vc_gamertag='" + EscapeString(Gamertag) + "'", Gamertag);
            }
            else
            {
                UodbWS.ExecuteSQLNonQuery("update " + tableName + " set " + columnName + "='" + EscapeString(value.ToString()) + "' where vc_gamertag='" + EscapeString(Gamertag) + "'", Gamertag);
            }

            SetCacheEntry(cacheName, value);
        }

        /// <summary>
        /// Generic implementation of setting a property in a table hashed on puid.  The value must be convertible to a string in a way that SQL understands.
        /// </summary>
        private void SetGenericUserProperty<TypeOfProperty>(string tableName, string columnName, string cacheName, TypeOfProperty value)
        {
            UodbWS.ExecuteSQLNonQuery("update "+tableName+" set "+columnName+"='"+EscapeString(value.ToString())+"' where bi_user_puid="+(long)puid, puid);
            SetCacheEntry(cacheName, value);
        }

        /// <summary>
        /// Generic implementation of setting a property in a table hashed on puid for columns that may be null.  The value must be convertible to a string in a way that SQL understands, or null.
        /// </summary>
        private void SetGenericNullableUserProperty<TypeOfProperty>(string tableName, string columnName, string cacheName, System.Nullable<TypeOfProperty> value)
            where TypeOfProperty:struct
        {
            if (value==null)
            {
                UodbWS.ExecuteSQLNonQuery("update "+tableName+" set "+columnName+"=null where bi_user_puid="+(long)puid, puid);
            }
            else
            {
                UodbWS.ExecuteSQLNonQuery("update "+tableName+" set "+columnName+"='"+EscapeString(value.ToString())+"' where bi_user_puid="+(long)puid, puid);
            }

            SetCacheEntry(cacheName, value);
        }

        #endregion

        private static int ComputeAge(DateTime birthdate)
        {
            DateTime now = DateTime.UtcNow;
            int age = now.Year - birthdate.Year;

            if ((birthdate.Month > now.Month) ||
                (birthdate.Month == now.Month) &&
                (birthdate.Day > now.Day))
            {
                age--;
            }

            return age;
        }

        public int AgeGroupId
        {
            get
            {
                int age = ComputeAge(Birthdate);

                MinAge minAge = CountryDictionary.MinAge(CountryId);

                if (age < minAge.User)
                {
                    return XOn.PARENTAL_CONTROL_GROUP_RESTRICTED;
                }
                else if (age < minAge.Billing)
                {
                    return XOn.PARENTAL_CONTROL_GROUP_MEDIUM;
                }
                else
                {
                    return XOn.PARENTAL_CONTROL_GROUP_OPEN;
                }
            }
        }

        //Short descriptive useful string that doesn't require db hits
        public override string ToString()
        {
            if (puid==0)
            {
                return "Nonexistant User (puid=0)";
            }
            else
            {
                return string.Format("User 0x{0:X}", puid);
            }
        }

        //Long string containing every field of the user.  This call is expensive, as it makes many db hits.
        public string FullDescription
        {
            get
            {
                if (puid==0)
                {
                    return "Nonexistant User (puid=0)";
                }
                else
                {
                    if (!Exists)
                    {
                        return string.Format("Nonexistant User (puid=0x{0:X})", puid);
                    }
                    else
                    {
                        string ret;
                        ret=string.Format("User Puid=0x{0:X}", puid);
                        ret+="\nGamertag="+Gamertag;
                        ret+="\nBirthdate="+Birthdate;
                        ret+="\nCountryId="+CountryId;
                        ret+="\nLanguageId="+LanguageId;
                        ret+="\nCultureId="+CultureId;
                        ret+="\nBannedUntilDate="+BannedUntilDate;
                        ret+="\nExtraTicketFlags="+ExtraTicketFlags;
                        ret+="\nVoiceBannedUntilDate="+VoiceBannedUntilDate;
                        ret+="\nNameChangeRequired="+NameChangeRequired;
                        ret+="\nCreatedDate="+CreatedDate;
                        ret+="\nCreatedAccountType="+CreatedAccountType;
                        ret+="\nCurrentAccountType="+CurrentAccountType;
                        ret+="\nResetDate="+ResetDate;
                        ret+="\nXenonMigrationDate="+XenonMigrationDate;
                        ret+="\nAllowXbox1Login="+AllowXbox1Login;
                        ret+="\nParentalControlGroup="+ParentalControlGroup;
                        ret+="\nPrivilege Grants: "+StringUtils.MakeCommaSeparatedList(GetAllPrivilegeGrants());
                        ret+="\nPrivilige Restrictions: "+StringUtils.MakeCommaSeparatedList(GetAllPrivilegeRestrictions());
                        return ret;
                    }
                }
            }
        }

        // --
        #region Add or remove "assets" for the user

        /// <summary>
        /// Completely removes a user from UODB.
        /// </summary>
        public void CompletelyRemoveUser()
        {
            const int timeoutInS=120; //2 minutes since some of these make take an abnormal amount of time to execute

            string query="delete from t_achievements where bi_puid="+(long)puid+"\n";
            query+="delete from t_user_feedback_v1 where bi_user_puid="+(long)puid+" or bi_target_puid="+(long)puid+"\n";
            query+="delete from t_user_review where bi_user_puid="+(long)puid+" or bi_target_puid="+(long)puid+"\n";
            query+="delete from t_user_review_aggregates where bi_user_puid="+(long)puid+"\n";
            query+="delete from t_user_rating_data where bi_user_puid="+(long)puid+"\n";
            query+="delete from t_user_complaint where bi_user_puid="+(long)puid+" or bi_target_puid="+(long)puid+"\n";
            query+="delete from t_user_privilege_grants where bi_user_puid="+(long)puid+"\n";
            query+="delete from t_user_privilege_restrictions where bi_user_puid="+(long)puid+"\n";
            query+="delete from t_user_settings where bi_user_puid="+(long)puid+"\n";
            query+="delete from t_user_title_enumeration_times where bi_user_puid="+(long)puid+"\n";
            query+="delete from t_user_trust_ratings where bi_user_puid="+(long)puid+"\n";
            query+="delete from t_user_title_activations where bi_user_puid="+(long)puid+"\n";
            UodbWS.ExecuteSQLNonQuery(query, null, timeoutInS);

            query = "delete from t_user_assets where bi_user_puid=" + (long)puid + "\n";
            query +="delete from t_dmp_purchase_transactions where bi_user_puid="+(long)puid+"\n";
            query += "delete from t_user_license_pending_dmp_reporting where bi_xuid=" + (long)puid + "\n";
            query += "delete from t_user_license_transfer where bi_xuid=" + (long)puid + "\n";
            query += "delete from t_user_media_instance_license_state where bi_user_puid=" + (long)puid + "\n";
            query += "delete from t_user_offer_instance_purchases where bi_user_puid=" + (long)puid + "\n";
            UserCommercedbWS.ExecuteSQLNonQuery(query, null);

            query="delete from t_user_audit_info where bi_user_puid="+(long)puid+"\n";
            query+="delete from t_subscription_history where bi_user_puid="+(long)puid+"\n";
            query+="delete from t_subscriptions where bi_primary_puid="+(long)puid+"\n";
            query+="delete from t_user_billing_queue where bi_user_puid="+(long)puid+"\n";
            query+="delete from t_user_billing_queue_error where bi_user_puid="+(long)puid+"\n";
            query+="delete from t_user_gamertag_history where bi_user_puid="+(long)puid+"\n";
            query+="delete from t_user_licenses where bi_user_id="+(long)puid+"\n";
            query+="delete from t_user_per_client_type_data where bi_user_puid="+(long)puid+"\n";
            query+="delete from t_user_per_service_type_data where bi_user_puid="+(long)puid+"\n";
            query+="delete from t_user_ppv_licenses where bi_user_puid="+(long)puid+"\n";
            query+="delete from t_user_video_licenses_console where bi_user_puid="+(long)puid+"\n";
            query+="delete from t_user_video_licenses_pc where bi_user_puid="+(long)puid+"\n";
            query+="delete from t_user_web_mapping where bi_user_puid="+(long)puid+"\n";
            query+="delete from t_users_domains where bi_xuid="+(long)puid+"\n";
            UodbWS.ExecuteSQLNonQuery(query, null, timeoutInS);

            query="delete from t_user_machine_history where bi_user_puid="+(long)puid+"\n";
            UodbWS.ExecuteSQLNonQuery(query, null, timeoutInS);

            if (Exists)
            {
                query="delete from t_user_keys where vc_gamertag='"+Gamertag+"'\n";
                query+="delete from t_xenon_user_keys where vc_gamertag='"+Gamertag+"'\n";
                query+="delete from t_user_names where vc_gamertag='"+Gamertag+"'\n";
                UodbWS.ExecuteSQLNonQuery(query, null, timeoutInS);
            }
            else
            {
                query="delete from t_user_keys where vc_gamertag in (select vc_gamertag from t_user_names where bi_user_puid="+(long)puid+")\n";
                query+="delete from t_xenon_user_keys where vc_gamertag in (select vc_gamertag from t_user_names where bi_user_puid="+(long)puid+")\n";
                query+="delete from t_user_names where vc_gamertag in (select vc_gamertag from t_user_names where bi_user_puid="+(long)puid+")\n";
                UodbWS.ExecuteSQLNonQuery(query, null, timeoutInS);
            }

            UodbWS.ExecuteSQLNonQuery("delete from t_users where bi_user_puid="+(long)puid, null, timeoutInS);
        }

        /// <summary>
        /// Completely deletes the user's Xbox360 key entry.
        /// </summary>
        public void RemoveXenonKey()
        {
            if (Exists)
            {
                UodbWS.ExecuteSQLNonQuery("delete from t_xenon_user_keys where vc_gamertag='"+EscapeString(Gamertag)+"'", null);
            }
        }

        //
        // Todo: All of these Sets should be depricated
        //
        /// <summary>
        /// Set's the users xenon key, which is 16 bytes long.
        /// </summary>
        public void SetXenonPassword(byte[] password)
        {
            UodbWS.ExecuteSQLNonQuery("update t_xenon_user_keys set bin_key=0x" + Hexer.tohex(password) + " where vc_gamertag='" + EscapeString(Gamertag) + "'", Gamertag);
        }

        /// <summary>
        /// Set's the user's xenon key's ppa2 entry, which is 8 bytes long.
        /// </summary>
        public void SetXenonPPA2(byte[] ppa2)
        {
            UodbWS.ExecuteSQLNonQuery("update t_xenon_user_keys set bin_ppa2=0x" + Hexer.tohex(ppa2) + " where vc_gamertag='" + EscapeString(Gamertag) + "'", Gamertag);
        }

        /// <summary>
        /// Set's the user's xenon key's sppa1 entry, which is 20 bytes long.
        /// </summary>
        public void SetXenonSPPA1(byte[] sppa1)
        {
            UodbWS.ExecuteSQLNonQuery("update t_xenon_user_keys set bin_sppa1=0x" + Hexer.tohex(sppa1) + " where vc_gamertag='" + EscapeString(Gamertag) + "'", Gamertag);
        }

        /// <summary>
        /// Completely deletes the user's Xbox1 key entry.
        /// </summary>
        public void RemoveXbox1Key()
        {
            if (Exists)
            {
                UodbWS.ExecuteSQLNonQuery("delete from t_user_keys where vc_gamertag='"+EscapeString(Gamertag)+"'", null);
            }
        }

        /// <summary>
        /// Set's the users xbox1 key, which is 16 bytes long.
        /// </summary>
        public void SetXbox1Password(byte[] password)
        {
            UodbWS.ExecuteSQLNonQuery("update t_user_keys set bin_key=0x" + Hexer.tohex(password) + " where vc_gamertag='" + EscapeString(Gamertag) + "'", Gamertag);
        }

        /// <summary>
        /// Set's the user's xbox1 key's ppa2 entry, which is 8 bytes long.
        /// </summary>
        public void SetXbox1PPA2(byte[] ppa2)
        {
            UodbWS.ExecuteSQLNonQuery("update t_user_keys set bin_ppa2=0x" + Hexer.tohex(ppa2) + " where vc_gamertag='" + EscapeString(Gamertag) + "'", Gamertag);
        }

        /// <summary>
        /// Set's the user's xbox1 key's sppa1 entry, which is 20 bytes long.
        /// </summary>
        public void SetXbox1SPPA1(byte[] sppa1)
        {
            UodbWS.ExecuteSQLNonQuery("update t_user_keys set bin_sppa1=0x" + Hexer.tohex(sppa1) + " where vc_gamertag='" + EscapeString(Gamertag) + "'", Gamertag);
        }

        /// <summary>
        /// Removes all passports that are linked to this user.
        /// </summary>
        public void UnlinkAllPassports()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_user_passport_puids where bi_user_puid="+(long)puid, null);
        }

        /// <summary>
        /// Links a passport puid to this user (if not already linked).
        /// This is required before a user can be used for the Askdc's Panorama authentication.
        /// </summary>
        public void LinkPassport(ulong passportPuid)
        {
            if (IsLinkedToPassport(passportPuid))
            {
                return;
            }

            OwnerPassportPuid = (long)passportPuid;
            UserPassportPuid = (long)passportPuid;         

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                ws.SetHashVal(passportPuid);
                int bucket=UodbWS.GetHashBucket(passportPuid);
                ws.CommandSql="insert into t_user_passport_puids (bi_user_passport_puid, bi_user_puid, si_hash_bucket) values ("+(long)passportPuid+", "+(long)puid+", "+bucket+")";
                ws.ExecuteNonQuery();
            }            
        }

        /// <summary>
        /// Returns whether the user is currently linked to a specific passport.
        /// </summary>
        public bool IsLinkedToPassport(ulong passportPuid)
        {
            object ret=UodbWS.ExecuteSQLScalar("select count(*) from t_user_passport_puids where bi_user_passport_puid="+(long)passportPuid+" and bi_user_puid="+(long)puid, passportPuid);
            int count=(int)ret;
            return count!=0;
        }

        /// <summary>
        /// Retrieves all privileges specially granted to a user.
        /// </summary>
        public byte[] GetAllPrivilegeGrants()
        {
            List<byte> privs=new List<byte>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                ws.SetHashVal(puid);
                ws.CommandSql="select ti_privilege_id from t_user_privilege_grants where bi_user_puid="+(long)puid;

                using (WstDataReader myDataReader=ws.Execute())
                {
                    while (myDataReader.Read())
                    {
                        privs.Add((byte)myDataReader[0]);
                    }
                }
            }

            return privs.ToArray();
        }

        /// <summary>
        /// Removes all privilege grants from a user.
        /// </summary>
        public void RemoveAllPrivilegeGrants()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_user_privilege_grants where bi_user_puid="+(long)puid, puid);
        }

        /// <summary>
        /// Adds a special privilege grant to a user, if they do not already have it.
        /// </summary>
        public void AddPrivilegeGrant(byte privilegeId)
        {
            string query="if (0=(select count(ti_privilege_id) from t_user_privilege_grants where bi_user_puid="+(long)puid+" and ti_privilege_id="+privilegeId+")) ";
            query+="begin insert into t_user_privilege_grants (bi_user_puid, ti_privilege_id, vc_grantor, si_hash_bucket) values ("+(long)puid+", "+(int)privilegeId+", 'STF Test', "+(int)HashBucket+") end";
            UodbWS.ExecuteSQLNonQuery(query, puid);
        }

        /// <summary>
        /// Adds a lost of special privilege grants to a user, if they do not already have them.
        /// </summary>
        public void AddPrivilegeGrants(byte []privilegeIds)
        {
            foreach (byte b in privilegeIds)
            {
                AddPrivilegeGrant(b);
            }
        }

        /// <summary>
        /// Retrieves a list of all privileges that a user is specially restricted from.
        /// </summary>
        public byte[] GetAllPrivilegeRestrictions()
        {
            List<byte> privs=new List<byte>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                ws.SetHashVal(puid);
                ws.CommandSql="select ti_privilege_id from t_user_privilege_restrictions where bi_user_puid="+(long)puid;

                using (WstDataReader myDataReader=ws.Execute())
                {
                    while (myDataReader.Read())
                    {
                        privs.Add((byte)myDataReader[0]);
                    }
                }
            }

            return privs.ToArray();
        }

        /// <summary>
        /// Removes all privilege restrictions from a user.
        /// </summary>
        public void RemoveAllPrivilegeRestrictions()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_user_privilege_restrictions where bi_user_puid="+(long)puid, puid);
        }

        /// <summary>
        /// Adds a special privilege restriction to a user, if they do not already have it.
        /// </summary>
        public void AddPrivilegeRestriction(byte privilegeId)
        {
            string query="if (0=(select count(ti_privilege_id) from t_user_privilege_restrictions where bi_user_puid="+(long)puid+" and ti_privilege_id="+privilegeId+")) ";
            query+="begin insert into t_user_privilege_restrictions (bi_user_puid, ti_privilege_id, vc_restrictor, si_hash_bucket) values ("+(long)puid+", "+(int)privilegeId+", 'STF Test', "+(int)HashBucket+") end";
            UodbWS.ExecuteSQLNonQuery(query, puid);
        }

        /// <summary>
        /// Adds a list of special privilege restrictions to a user, if they do not already have them.
        /// </summary>
        public void AddPrivilegeRestrictions(byte []privilegeIds)
        {
            foreach (byte b in privilegeIds)
            {
                AddPrivilegeRestriction(b);
            }
        }

        /// <summary>
        /// Adds a purchased license to a user.  TODO: If they already have the license this will throw.
        /// </summary>
        public void AddPurchasedLicense(ulong offerId, ulong machineId)
        {
            UodbWS.ExecuteSQLNonQuery("insert into t_user_licenses (bi_user_id,    bi_offer_id,      bi_machine_id,      si_hash_bucket) values ("
                                                                   +(long)puid+","+(long)offerId+","+(long)machineId+","+HashBucket+")", puid);

            //TODO: we should be looking up the real guid here... not using random ones.
            UserCommercedbWS.ExecuteSQLNonQuery("insert into t_dmp_purchase_transactions (bi_user_puid,  bi_machine_puid,    uid_tracking_guid,        i_status_id, vc_confirmation_id, " +
                                       "i_hresult, vc_error_code, vc_error_xml, dt_transaction_start, dt_transaction_end, vc_alternate_url, si_hash_bucket, "+
                                       "i_purchase_type_id, vc_ip_address, ti_purchase_origin, i_purchasing_title_id ) values ("+
                                                                                (long)puid+","+(long)machineId+",'"+System.Guid.NewGuid()+"',2,           '12345',"+
                                       "0,         '0',           ' ',          getutcdate(),         getutcdate(),       '/',            "+HashBucket+","+
                                       "1,                  '1.2.3.4',     1,  0" +
                                       ")", puid);

            UserCommercedbWS.ExecuteSQLNonQuery("insert into t_user_offer_instance_purchases (bi_user_puid,  bi_machine_puid, uid_offer_instance_id, " +
                                       "uid_offer_id,                i_offer_media_type_id, dt_purchased,   si_hash_bucket, i_store_id, dt_Change_datetime) values ("+
                                                                                    (long)puid+","+(long)machineId+",'"+System.Guid.NewGuid()+"', "+
                                       "'"+System.Guid.NewGuid()+"', 23,                    getutcdate(), "+HashBucket+",   1,          getutcdate())", puid);

        }

        /// <summary>
        /// Removes all subscriptions from a user, optionally not removing base subscriptions (which are required to sign in)
        /// </summary>
        public void RemoveAllSubscriptions(bool removeBaseSubscriptions)
        {
            if (removeBaseSubscriptions)
            {
                UodbWS.ExecuteSQLNonQuery("delete from t_subscriptions where bi_primary_puid="+(long)puid, puid);
            }
            else
            {
                //TODO: Remove checking bi_offer_id once we switch over to the new guid family mapping system by default
                UodbWS.ExecuteSQLNonQuery("delete from t_subscriptions where bi_primary_puid="+(long)puid+" and uid_catalog_offerinstance_id not in (select distinct guid_offer_instance from t_subscription_family_mapping as tsfm inner join t_subscription_family as tsf on tsfm.guid_subscription_family=tsf.guid_subscription_family where si_subscription_type!=1) and bi_offer_id not in (select bi_offer_id from t_base_offers)", puid);
            }
        }

        /// <summary>
        /// Adds a subscription to a user.  Obsolete.
        /// </summary>
        public void AddSubscription(ulong offerId, uint instance, string serviceInstance, System.DateTime startDate, System.DateTime endDate, uint status, uint flags)
        {
            Global.RO.Warn("UserEditor.AddSubscription using only a 64-bit offerId will be obsolete soon and will no longer work correctly after the subscription family changes.  Call the version that takes the offer guid instead.");
            UodbWS.ExecuteSQLNonQuery("insert into t_subscriptions (bi_primary_puid, bi_offer_id, i_instances, vc_svc_instance_id, i_puid_is_machine, dt_start_date, dt_end_date, i_subscription_status_id, i_transaction_flags, si_hash_bucket) values"+
                "("+(long)puid+", "+(long)offerId+", "+(int)instance+", '"+EscapeString(serviceInstance)+"', 0, '"+startDate+"', '"+endDate+"', "+(int)status+", "+(int)flags+", "+(int)HashBucket+")",
                puid);
        }

        /// <summary>
        /// Adds a valid non-expired subscription to a user using some sane defaults.  If they already have an exact pk match, this will throw.  Obsolete.
        /// </summary>
        public void AddSubscription(ulong offerId)
        {
            Global.RO.Warn("UserEditor.AddSubscription using only a 64-bit offerId will be obsolete soon and will no longer work correctly after the subscription family changes.  Call the version that takes the offer guid instead.");
            AddSubscription(offerId, 1, "StfTest", System.DateTime.UtcNow, new System.DateTime(9999, 12, 30), 1, 1);
        }

        /// <summary> Adds or updates a subscription to a user. </summary>
        public void AddSubscription(System.Guid offerInstanceGuid, System.Guid offerGuid, ulong oldOfferId, uint instance, string serviceInstance, System.DateTime startDate, System.DateTime endDate, uint status, uint flags, System.Nullable<ulong> subscriptionOwnerPuid)
        {
            string query=QueryGenerator.GenerateUpdateOrInsert("t_subscriptions",
                                                               new string[]{"bi_primary_puid", "bi_offer_id", "i_instances", "vc_svc_instance_id", "i_puid_is_machine", "dt_start_date", "dt_end_date", "i_subscription_status_id", "i_transaction_flags", "si_hash_bucket",  "uid_catalog_offerinstance_id", "uid_catalog_offerid", "bi_subscription_owner_puid"},
                                                               new object[]{puid,              oldOfferId,    instance,      serviceInstance,      0,                   startDate,       endDate,       status,                     flags,                 (short)HashBucket, offerInstanceGuid,              offerGuid,             subscriptionOwnerPuid},
                                                               new string[]{"bi_primary_puid", "bi_offer_id", "i_instances", "vc_svc_instance_id", "dt_start_date"}
                                                               );
            UodbWS.ExecuteSQLNonQuery(query, puid);
        }

        /// <summary> Adds or updates a valid non-expired subscription to a user using some sane defaults. </summary>
        public void AddSubscription(System.Guid offerInstanceGuid, System.Guid offerGuid, ulong oldOfferId)
        {
            AddSubscription(offerInstanceGuid, offerGuid, oldOfferId, 1, "StfTest", System.DateTime.UtcNow, new System.DateTime(9999, 12, 30), 1, 1, null);
        }

        /// <summary> Adds a base subscription to a user for a specific type.  This is no different than AddSubscription, except you don't need to know the offer id </summary>
        public void AddBaseSubscription(BaseSubscriptions subType)
        {
            AddBaseSubscription(subType, 1, "StfTest", System.DateTime.UtcNow-new System.TimeSpan(0, 5, 0), new System.DateTime(9999, 12, 30), 1, 1, null);
        }

        /// <summary> Adds a base subscription to a user for a specific type.  This is no different than AddSubscription, except you don't need to know the offer id </summary>
        public void AddBaseSubscription(BaseSubscriptions subType, uint instance, string serviceInstance, System.DateTime startDate, System.DateTime endDate, uint status, uint flags, System.Nullable<ulong> subscriptionOwnerPuid)
        {
            switch (subType)
            {
                case BaseSubscriptions.Xbox1Online:
                    AddSubscription(new System.Guid("80000018-0005-4002-8000-0000FFFE07D1"), new System.Guid("80000018-0000-4000-8000-0000FFFE07D1"), 0xFFFE000080000008, instance, serviceInstance, startDate, endDate, status, flags, subscriptionOwnerPuid); //this is NOT a matching offer guid... but it should behave equivilently in the new subscription family system
                    break;

                case BaseSubscriptions.Xbox360New:
                    // don't actually add one, as New is supposed to be base subscriptionless
                    break;

                case BaseSubscriptions.Xbox360Silver:
                    AddSubscription(new System.Guid("80000011-0067-4003-8000-0000FFFE07D1"), new System.Guid("80000011-0000-4000-8000-0000FFFE07D1"), 0xFFFE07D180000011, instance, serviceInstance, startDate, endDate, status, flags, subscriptionOwnerPuid);
                    break;

                case BaseSubscriptions.Xbox360Gold:
                    AddSubscription(new System.Guid("8000000A-0067-4003-8000-0000FFFE07D1"), new System.Guid("8000000A-0000-4000-8000-0000FFFE07D1"), 0xFFFE07D18000000A, instance, serviceInstance, startDate, endDate, status, flags, subscriptionOwnerPuid);
                    break;

                case BaseSubscriptions.Xbox360FamilyGold:
                    AddSubscription(new System.Guid("8000004A-0067-4003-8000-0000FFFE07D1"), new System.Guid("8000004A-0000-4000-8000-0000FFFE07D1"), 0xFFFE07D18000004A, instance, serviceInstance, startDate, endDate, status, flags, subscriptionOwnerPuid);
                    break;

                default:
                    throw new System.Exception("Unhandled BaseSubscriptions type: "+subType);
            }
        }

        /// <summary>
        /// Set's the users trust rating stats for a specific title.
        /// </summary>
        public void SetUserTitleTrustRating(uint titleId, float c1, float c2, float c3, float c4, float c5, float c6, float c7, float c8, float c9,
                                            uint sessionsTotal, uint sessionsDisconnect, uint compsTotal, uint compsNoShow,
                                            uint sessionBase, uint sessionXbox, uint sessionSeconds, uint sessionFFA)
        {
            string query="delete from t_user_trust_ratings where bi_user_puid="+(long)puid+" and i_title_id="+(int)titleId+" \n";
            query+="insert into t_user_trust_ratings (bi_user_puid, i_title_id, "+
                "f_C1_SuccessfulSessionCount, f_C2_MinoritySessionCount, f_C3_FailedSessionCount, f_C4_ProblematicSessionCount, f_C5_UDPReportSessionCount, "+
                "f_C6_DisconnectCount, f_C7_Type1SuspiciousCount, f_C8_Type2SuspiciousCount, f_C9_Type3SuspiciousCount, "+
                "i_TotalSessions, i_TotalSessionDisconnects, i_TotalCompetitions, i_TotalCompetitionNoShows, i_SessionBase, "+
                "i_SessionXboxCount, i_SessionSeconds, i_SessionFreeForAll, si_hash_bucket) values\n ("+
                (long)puid+", "+(int)titleId+", "+
                c1+", "+c2+", "+c3+", "+c4+", "+c5+", "+c6+", "+c7+", "+c8+", "+c9+", "+
                (int)sessionsTotal+", "+(int)sessionsDisconnect+", "+(int)compsTotal+", "+(int)compsNoShow+", "+(int)sessionBase+", "+
                (int)sessionXbox+", "+(int)sessionSeconds+", "+(int)sessionFFA+", "+(int)HashBucket+
                  ")";
            UodbWS.ExecuteSQLNonQuery(query, puid);
        }

        /// <summary>
        /// Removes all privilege grants from a user.
        /// </summary>
        public void RemoveAllPerServiceTypeData ()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_user_per_service_type_data where bi_user_puid=" + (long)puid, puid);
        }

        /// <summary>
        /// Adds per service type data to a user.
        /// </summary>
        public void AddPerServiceTypeDate (byte serviceType, DateTime acceptedTOS, DateTime provisioned, DateTime suspendedUntil, 
            DateTime? lastSuspended, int timesSuspended, DateTime? lastWebActivity)
        {
            string query = String.Format(@"
Insert into t_user_per_service_type_data
([bi_user_puid],[ti_service_type],[dt_accepted_tos],[dt_provisioned],
[dt_suspended_until],[dt_last_suspended],[i_times_suspended],[dt_last_web_activity],
[si_hash_bucket])
values
({0},{1},'{2}','{3}','{4}',{5},{6},{7},{8})
",
                (long)puid, serviceType, acceptedTOS, provisioned,
                suspendedUntil, (lastSuspended == null ? "NULL" : "'" + lastSuspended.Value.ToString() + "'"),
                timesSuspended, (lastWebActivity == null ? "NULL" : "'" + lastWebActivity.Value.ToString() + "'"),
                HashBucket);
            UodbWS.ExecuteSQLNonQuery(query, puid);
        }

        #endregion
    };

    /// <summary>
    /// Types to be passed to UserEditor's AddBaseSubscription.
    /// </summary>
    public enum BaseSubscriptions
    {
        Xbox1Online,       //tier 6 renewal?
        Xbox360New,        //tier 0
        Xbox360Silver,     //tier 3
        Xbox360Gold,       //tier 6
        Xbox360FamilyGold  //tier 9
    };
}
