using System;
using System.Collections;
using System.Text;

using ServerTestFramework.LiveService.UserAccount;

namespace ServerTestFramework.Database
{
    public class ReservationInfo
    {
        public DateTime reservationExpires = DateTime.MinValue;
        public ulong puid = 0;
        public double expiresIn
        {
            get
            {
                TimeSpan t = reservationExpires - DateTime.Now;
                return t.TotalSeconds;
            }
        }
    };

    public class SubscriptionInfo
    {
        public SubscriptionInfo()
        { }
        public SubscriptionInfo(SubscriptionInfo other)
        {
            userPuid = other.userPuid;
            offerId = other.offerId;
            serviceInstanceId = other.serviceInstanceId;
            isMPuid = other.isMPuid;
            statusId = other.statusId;
            transactionFlag = other.transactionFlag;
            changeTime = other.changeTime;
            server = other.server;
        }
        public ulong userPuid = 0;
        public long offerId = 0;
        public string serviceInstanceId = "";
        public DateTime startDate = DateTime.Now.AddDays(-1);
        public DateTime endDate = DateTime.Now.AddYears(+2);
        public int isMPuid = 0;
        public int statusId = 0;
        public int transactionFlag = 0;
        public DateTime changeTime = DateTime.Now;
        public string server = null;

        public override string ToString()
        {
            return String.Format("\nuserPuid=0x{0:x}\nofferId={1:x}\nserviceInstanceId={2}\n" +
                                 "startDate={3}\nendDate={4}\nisMPuid={5}\nstatusId={6}({9})\n" +
                                 "transactionFilag={7}\nchangeTime={8}",
                                 userPuid, offerId, serviceInstanceId,
                                 startDate, endDate, isMPuid, statusId, transactionFlag,
                                 changeTime, Enum.Format(typeof(SubscriptionStatus), (uint)statusId, "g"));

        }
    }

    public class SubscriptionHistoryInfo
    {
        public SubscriptionHistoryInfo()         { }
        
        public SubscriptionHistoryInfo(SubscriptionHistoryInfo other)
        {
            userPuid = other.userPuid;
            offerId = other.offerId;
            startDate = other.startDate;
            endDate = other.endDate;
            statusId = other.statusId;
            changeTime = other.changeTime;
            server = other.server;
        }
        
        public ulong userPuid = 0;
        public long offerId = 0;
        public DateTime startDate = DateTime.Now.AddDays(-1);
        public DateTime endDate = DateTime.Now.AddYears(+2);
        public int statusId = 0;
        public DateTime changeTime = DateTime.Now;
        public string server = null;
        public Guid catalogOfferId;
        public Guid catalogOfferInstanceId;

        public override string ToString()
        {
            return String.Format("\nuserPuid=0x{0:x}\nofferId={1:x}\n" +
                                 "startDate={2}\nendDate={3}\nstatusId={4}\n" +
                                 "changeTime={5}\nOfferId={6}\nOfferInstanceId={7}\n",
                                 userPuid, offerId, startDate, endDate, statusId, changeTime, catalogOfferId, catalogOfferInstanceId);
        }


        public bool IsMatched(SubscriptionHistoryInfo other)
        {
            bool bReturn = true;

            Global.RO.Info("expected : " + this.ToString());
            Global.RO.Info("returned : " + other.ToString());


            if (userPuid != other.userPuid)
            {
                bReturn = false;
                Global.RO.Warn("userPuid is different");
            }

            if (offerId != other.offerId)
            {
                bReturn = false;
                Global.RO.Warn("offerId is different");
            }

            if (((TimeSpan)(startDate - other.startDate)).TotalHours > 1)
            {
                bReturn = false;
                Global.RO.Warn("startDate is different");
            }

            if (((TimeSpan)(endDate - other.endDate)).TotalHours > 1)
            {
                bReturn = false;
                Global.RO.Warn("endDate is different");
            }

            if (statusId != other.statusId)
            {
                bReturn = false;
                Global.RO.Warn("statusId is different");
            }

            if (((TimeSpan)(changeTime - other.changeTime)).TotalHours > 1)
            {
                bReturn = false;
                Global.RO.Warn("changeTime is different");
            }
          
            return bReturn;
        }

        public bool IsCatalogOfferCheckMatched(SubscriptionHistoryInfo other)
        {
            bool bReturn = true;

            Global.RO.Info("expected : "+this.ToString());
            Global.RO.Info("returned : "+other.ToString());

            
            if(userPuid != other.userPuid)
            {
                bReturn = false;
                Global.RO.Warn("userPuid is different");
            }
                
            if(offerId != other.offerId)
            {
                bReturn = false;
                Global.RO.Warn("offerId is different");
            }

            if (Math.Abs(((TimeSpan)(startDate - other.startDate)).TotalHours) > 1)
            {
                bReturn = false;
                Global.RO.Warn("startDate is different");
            }
            
            if (Math.Abs(((TimeSpan)(endDate-other.endDate)).TotalHours)>1)
            {
                bReturn = false;
                Global.RO.Warn("endDate is different");
            }
            
            if(statusId != other.statusId)
            {
                bReturn = false;
                Global.RO.Warn("statusId is different");
            }

            if (((TimeSpan)(changeTime-other.changeTime)).TotalHours>1)
            {
                bReturn = false;
                Global.RO.Warn("changeTime is different");
            }

            if (catalogOfferId != other.catalogOfferId)
            {
                bReturn = false;
                Global.RO.Warn("Catalog Offer Id is different");
            }


            if (catalogOfferInstanceId != other.catalogOfferInstanceId)
            {
                bReturn = false;
                Global.RO.Warn("Catalog OfferInstance Id is different");
            }



            return bReturn;
        }
    }
    
    public class UserSubInfo
    {
        public ulong offerId;
        public int instances;
        public string serviceInstanceId;
        public DateTime startDate;
        public DateTime endDate;
        public int subStatus;
        public bool provisionPending;
        public bool disablePending;
        public bool purchaseIncomplete;
        public string friendlyName;

        public static void DumpHeader()
        {
            Global.RO.Debug("OfferId            FriendlyName                   'SrvcInstanceId'   Status");
        }
        public void Dump()
        {
            int len = friendlyName.Length;
            Global.RO.Debug("0x{0,-16} {1,-30} {2,-18} {3}",
                offerId.ToString("X"),
                len > 30 ? friendlyName.Substring(1, 30) : friendlyName,
                "'" + serviceInstanceId + "'",
                subStatus);
        }
    };

    public class UserInfo
    {
        public ulong puid = 0;
        public ulong ownerPuid = 0;
        public ulong machinePuid = 0;
        public string nickname = "";
        public int accountStatus = 0;
        public byte nameChangeRequired = 0;
        public int newTermsOfService = 0;
        public DateTime suspendedUntil = DateTime.MinValue;
        public int totalDaysSuspended = 0;
        public DateTime voiceBannedUntil = DateTime.MinValue;
        public int totalDaysVoiceBanned = 0;
        public uint billingAccountStatus = 0;
        public DateTime acceptedTOS = DateTime.MinValue;
        public byte msSpam = 0;
        public byte partnerSpam = 0;
        public DateTime created = DateTime.MinValue;
        public ushort ticketFlags = 0;
        public ushort userFlags = 0;
        public DateTime changed = DateTime.MinValue;
        public int country = 0;
        public int language = 0;
        public int culture = 0;
        public string paymentInstrumentId;
        public string billingAccountId = "";
        public int createdAccountType;
        public ulong offlineXuid = 0;
        public byte isGeofenceExempt = 0;
        public byte isFreeGamertagEligible = 0;

        public bool queued
        {
            get
            {
                return billingAccountId.StartsWith("$XBOX");
            }
        }

        public string server = "";

        public void Dump()
        {
            Global.RO.Debug("      Username: " + nickname);
            Global.RO.Debug("          Puid: " + puid);
            if (ownerPuid != puid)
                Global.RO.Debug("    Owner puid: " + ownerPuid);
            Global.RO.Debug("        Queued: " + queued);
            Global.RO.Debug("        Server: " + server);

        }
        public bool Matches(XRLSetUserAccountStatus Request)
        {
            if (nameChangeRequired != Request.nameChangeRequired)
            {
                Global.RO.Error("Field nameChangeRequired mismatch (" + nameChangeRequired + ")!");
                return false;
            }
            if (Math.Abs((suspendedUntil - Request.suspendedUntil).TotalDays) > 1)
            {
                Global.RO.Error("Field suspendedUntil mismatch!");
                return false;
            }
            if (totalDaysSuspended != Request.totalDaysSuspended)
            {
                Global.RO.Error("Field totalDaysSuspended mismatch!");
                return false;
            }
            if (Math.Abs((voiceBannedUntil - Request.voiceBannedUntil).TotalDays) > 1)
            {
                Global.RO.Error("Field voiceBannedUntil mismatch!");
                return false;
            }
            if (totalDaysVoiceBanned != Request.totalDaysVoiceBanned)
            {
                Global.RO.Error("Field totalDaysVoiceBanned mismatch!");
                return false;
            }
            return true;
        }
        public bool Matches(XRLTroubleshootAccountResponse Request)
        {
            if (nameChangeRequired != Request.nameChangeRequired)
            {
                Global.RO.Error("Field nameChangeRequired mismatch (" + nameChangeRequired + ")!");
                return false;
            }
            if (Math.Abs((suspendedUntil - Request.suspendedUntil).TotalDays) > 1)
            {
                Global.RO.Error("Field suspendedUntil mismatch!");
                return false;
            }
            if (totalDaysSuspended != Request.totalDaysSuspended)
            {
                Global.RO.Error("Field totalDaysSuspended mismatch!");
                return false;
            }
            if (Math.Abs((voiceBannedUntil - Request.voiceBannedUntil).TotalDays) > 1)
            {
                Global.RO.Error("Field voiceBannedUntil mismatch!");
                return false;
            }
            if (totalDaysVoiceBanned != Request.totalDaysVoiceBanned)
            {
                Global.RO.Error("Field totalDaysVoiceBanned mismatch!");
                return false;
            }
            return true;
        }
    };

    public class QueuedUserInfo
    {
        public ulong puid = 0;
        public ulong ownerPuid = 0;
        public ulong baseOfferId = 0;
        public string billingOfferId = String.Empty;
        public string guid = String.Empty;
        public string purchaseGuid = String.Empty;
        public int status = 0;
        public DateTime changeDateTime = DateTime.MaxValue;
        public string server = null;
        public string accountInfo;

        public override string ToString()
        {
            StringBuilder str = new StringBuilder(256);

            str.Append("PUID: "); str.Append(puid.ToString("X"));
            str.Append(", OwnerPUID: "); str.Append(ownerPuid.ToString("X"));
            str.Append(", BaseOID: "); str.Append(baseOfferId.ToString("X"));

            str.Append(", BOID: "); str.Append(billingOfferId);
            str.Append(", GUID: "); str.Append(guid);
            str.Append(", PGUID: "); str.Append(purchaseGuid);

            str.Append(", Status: "); str.Append(status.ToString("X"));
            str.Append(", Change: "); str.Append(changeDateTime);
            str.Append(", Server: "); str.Append(server);

            return str.ToString();
        }
    };

    public class MachineAccount
    {
        public UInt64 MachinePuid;
        public string SerialNumber;
        public DateTime BlockedDate;
        public DateTime ResetDate;
        public Byte BetaUser;
        public Int32 BetaTitleId;
        public DateTime Changed;

        public override bool Equals(object obj)
        {
            if (obj is MachineAccount)
            {
                return
                    (
                    (obj as MachineAccount).MachinePuid == MachinePuid &&
                    (string.Compare((obj as MachineAccount).SerialNumber, SerialNumber, true) == 0) &&
                    (obj as MachineAccount).BlockedDate == BlockedDate &&
                    (obj as MachineAccount).ResetDate == ResetDate &&
                    (obj as MachineAccount).BetaUser == BetaUser &&
                    (obj as MachineAccount).BetaTitleId == BetaTitleId
                    );
            }
            else
            {
                return false;
            }
        }

        public override string ToString()
        {
            return String.Format("MachinePuid[{0}] SerialNumber[{1}] BlockedDate[{2}] ResetDate[{3}] BetaUser[{4}] BetaTitleId[{5}] Changed[{6}]",
                MachinePuid, SerialNumber, BlockedDate, ResetDate, BetaUser, BetaTitleId, Changed);
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }
    }

    public class UserLicense
    {
        public ulong UserId;
        public ulong OfferId;
        public ulong MachineId;
        public short HashBucket;
        public DateTime Changed;

        public override bool Equals(object obj)
        {
            if (obj is UserLicense)
            {
                return
                    (
                    (obj as UserLicense).UserId == UserId &&
                    (obj as UserLicense).OfferId == OfferId &&
                    (obj as UserLicense).MachineId == MachineId &&
                    (obj as UserLicense).HashBucket == HashBucket
                    );
            }
            else
            {
                return false;
            }
        }

        public override string ToString()
        {
            return String.Format("UserId[{0}] OfferId[{1}] MachineId[{2}] HashBucket[{3}] ChangedDate[{4}]",
                UserId, OfferId, MachineId, HashBucket, Changed);
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }
    }

    public class TitleVersion
    {
        public UInt32 TitleId;
        public UInt32 BaseVersion;
        public UInt32 UpdateVersion;
        public UInt32 BetaVersion;
        public DateTime Changed;
        public Byte ConsoleTypeId;

        public override bool Equals(object obj)
        {
            if (obj is TitleVersion)
            {
                return
                    (
                    (obj as TitleVersion).TitleId == TitleId &&
                    (obj as TitleVersion).BaseVersion == BaseVersion &&
                    (obj as TitleVersion).UpdateVersion == UpdateVersion &&
                    (obj as TitleVersion).BetaVersion == BetaVersion &&
                    (obj as TitleVersion).ConsoleTypeId == ConsoleTypeId
                    );
            }
            else
            {
                return false;
            }
        }

        public override string ToString()
        {
            return String.Format("TitleID[0x{0:x}] BaseVersion[{1}] UpdateVersion[{2}] BetaVersion[{3}] Changed[{4}] Console Type ID[{5}]",
                TitleId, BaseVersion, UpdateVersion, BetaVersion, Changed, ConsoleTypeId);
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }
    }

    public class TitleVersions : CollectionBase
    {
        public TitleVersions() { }

        public TitleVersion this[int index]
        {
            get { return List[index] as TitleVersion; }
            set { List[index] = value; }
        }

        public int Add(TitleVersion val)
        {
            return List.Add(val);
        }

        public bool Contains(TitleVersion val)
        {
            return List.Contains(val);
        }

        public void Remove(TitleVersion val)
        {
            List.Remove(val);
        }

        //Compare the two TitleVersions, but disregard changed date.
        public bool Equals(TitleVersions toCompare)
        {
            if (this.Count != toCompare.Count)
            {
                return false;
            }
            for (int i = 0; i < this.Count; i++)
            {
                if (!(this[i].Equals(toCompare[i])))
                {
                    return false;
                }
            }
            return true;
        }

        public override string ToString()
        {
            String printout = "";
            foreach (TitleVersion row in this)
            {
                printout += row + "\n";
            }
            return printout;
        }
    }

    public class TitleRating
    {
        public UInt32 TitleId;
        public Int32 RatingSystemId;
        public Int32 RatingId;
        public DateTime Changed;

        public override bool Equals(object obj)
        {
            if (obj is TitleRating)
            {
                return
                    (
                    (obj as TitleRating).TitleId == TitleId &&
                    (obj as TitleRating).RatingSystemId == RatingSystemId &&
                    (obj as TitleRating).RatingId == RatingId
                    );
            }
            else
            {
                return false;
            }
        }

        public override string ToString()
        {
            return String.Format("TitleId[0x{0:x}] RatingSystemId[{1}] RaitingId[{2}] Changed[{3}]",
                TitleId, RatingSystemId, RatingId, Changed);
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }
    }

    public class TitleRatings : CollectionBase
    {
        public TitleRatings() { }

        public TitleRating this[int index]
        {
            get { return List[index] as TitleRating; }
            set { List[index] = value; }
        }

        public int Add(TitleRating val)
        {
            return List.Add(val);
        }

        public bool Contains(TitleRating val)
        {
            return List.Contains(val);
        }

        public void Remove(TitleRating val)
        {
            List.Remove(val);
        }
    }

    public class TitleGenre
    {
        public UInt32 TitleId;
        public Int32 GenreId;
        public DateTime Changed;

        public override bool Equals(object obj)
        {
            if (obj is TitleGenre)
            {
                return
                    (
                    (obj as TitleGenre).TitleId == TitleId &&
                    (obj as TitleGenre).GenreId == GenreId
                    );
            }
            else
            {
                return false;
            }
        }

        public override string ToString()
        {
            return String.Format("TitleId[0x{0:x}] GenreId[{1}] Changed[{2}]",
                TitleId, GenreId, Changed);
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }
    }

    public class TitleGenres : CollectionBase
    {
        public TitleGenres() { }

        public TitleGenre this[int index]
        {
            get { return List[index] as TitleGenre; }
            set { List[index] = value; }
        }

        public int Add(TitleGenre val)
        {
            return List.Add(val);
        }

        public bool Contains(TitleGenre val)
        {
            return List.Contains(val);
        }

        public void Remove(TitleGenre val)
        {
            List.Remove(val);
        }
    }

    public class TitleCultureDetail
    {
        public UInt32 TitleId;
        public Int32 CultureId;
        public string Name;
        public string SellText;
        public string Publisher;
        public string Developer;
        public string Genre;
        public string Locale;     // This field is from the t_cultures table
        public DateTime Changed;

        public override bool Equals(object obj)
        {
            if (obj is TitleCultureDetail)
            {
                return
                    (
                    (obj as TitleCultureDetail).TitleId == TitleId &&
                    (obj as TitleCultureDetail).CultureId == CultureId &&
                    (obj as TitleCultureDetail).Name == Name &&
                    (obj as TitleCultureDetail).SellText == SellText &&
                    (obj as TitleCultureDetail).Publisher == Publisher &&
                    (obj as TitleCultureDetail).Developer == Developer &&
                    (obj as TitleCultureDetail).Genre == Genre
                    );
            }
            else
            {
                return false;
            }
        }

        public override string ToString()
        {
            return String.Format("TitleId[0x{0:x}] CultureId[{1}] Name[{2}] SellText[{3}] Publisher[{4}] Developer[{5}] Genre[{6}] Changed[{7}]",
                TitleId, CultureId, Name, SellText, Publisher, Developer, Genre, Changed);
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }
    }

    public class TitleCultureDetails : CollectionBase
    {
        public TitleCultureDetails() { }

        public TitleCultureDetail this[int index]
        {
            get { return List[index] as TitleCultureDetail; }
            set { List[index] = value; }
        }

        public int Add(TitleCultureDetail val)
        {
            return List.Add(val);
        }

        public bool Contains(TitleCultureDetail val)
        {
            return List.Contains(val);
        }

        public void Remove(TitleCultureDetail val)
        {
            List.Remove(val);
        }
    }

    public class AlternateTitleId
    {
        public UInt32 TitleId;
        public Int32 TitleRegion;
        public Int32 MediaId;
        public Int32 LiveTitleId;
        public Int32 AlternateId1;
        public Int32 AlternateId2;
        public Int32 AlternateId3;
        public Int32 AlternateId4;
        public Int32 Service1;
        public Int32 Service1AltId;
        public Int32 Service2;
        public Int32 Service2AltId;
        public Int32 Service3;
        public Int32 Service3AltId;
        public Int32 Service4;
        public Int32 Service4AltId;
        public DateTime Changed;

        public override bool Equals(object obj)
        {
            if (obj is AlternateTitleId)
            {
                return
                    (
                    (obj as AlternateTitleId).TitleId == TitleId &&
                    (obj as AlternateTitleId).TitleRegion == TitleRegion &&
                    (obj as AlternateTitleId).MediaId == MediaId &&
                    (obj as AlternateTitleId).LiveTitleId == LiveTitleId &&
                    (obj as AlternateTitleId).AlternateId1 == AlternateId1 &&
                    (obj as AlternateTitleId).AlternateId2 == AlternateId2 &&
                    (obj as AlternateTitleId).AlternateId3 == AlternateId3 &&
                    (obj as AlternateTitleId).AlternateId4 == AlternateId4 &&
                    (obj as AlternateTitleId).Service1 == Service1 &&
                    (obj as AlternateTitleId).Service1AltId == Service1AltId &&
                    (obj as AlternateTitleId).Service2 == Service2 &&
                    (obj as AlternateTitleId).Service2AltId == Service2AltId &&
                    (obj as AlternateTitleId).Service3 == Service3 &&
                    (obj as AlternateTitleId).Service3AltId == Service3AltId &&
                    (obj as AlternateTitleId).Service4 == Service4 &&
                    (obj as AlternateTitleId).Service4AltId == Service4AltId
                    );
            }
            else
            {
                return false;
            }
        }

        public override string ToString()
        {
            return String.Format("TitleId[0x{0:x}] TitleRegion[{1}] MediaId[{2}] LiveTitleId[{3}] AlternateId1[{4}] " +
                "AlternateId2[{5}] AlternateId3[{6}] AlternateId4[{7}] Service1[{8}] Service1AltId[{9}] Service2[{10}] " +
                "Service2AltId[{11}] Service3[{12}] Service3AltId[{13}] Service4[{14}] Service4AltId[{15}] Changed[{16}]",
                TitleId, TitleRegion, MediaId, LiveTitleId, AlternateId1, AlternateId2, AlternateId3, AlternateId4,
                Service1, Service1AltId, Service2, Service2AltId, Service3, Service3AltId, Service4, Service4AltId, Changed);
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }
    }

    public class AlternateTitleIds : CollectionBase
    {
        public AlternateTitleIds() { }

        public AlternateTitleId this[int index]
        {
            get { return List[index] as AlternateTitleId; }
            set { List[index] = value; }
        }

        public int Add(AlternateTitleId val)
        {
            return List.Add(val);
        }

        public bool Contains(AlternateTitleId val)
        {
            return List.Contains(val);
        }

        public void Remove(AlternateTitleId val)
        {
            List.Remove(val);
        }
    }

    public class TitleInformation
    {
        private string _sourceDb;

        // t_titles
        public UInt32 TitleId;
        public byte ConsoleTypeId;
        public DateTime LastModified;
        // t_title_feature_data
        public string Name;
        public bool Camera;
        public bool CoOp;
        public bool CustomSoundtrack;
        public bool Dolby51;
        public bool HardDriveEnhanced;
        public bool HardDriveRequired;
        public bool LiveAware;
        public bool LiveClans;
        public bool LiveCoOp;
        public bool LiveDownloads;
        public bool LiveFriends;
        public bool LiveMessaging;
        public bool LiveMultiplayer;
        public bool LiveScoreboard;
        public bool LiveServiceProxy;
        public bool LiveStats;
        public bool LiveTournaments;
        public bool LiveVoice;
        public bool LiveVoiceMessaging;
        public bool MemoryUnit;
        public bool MultiplayerVersus;
        public bool Peripherals;
        public Int32 PlayersOffline;
        public Int32 PlayersSystemLink;
        public Int32 PlayersLive;
        public bool PremiumOffers;
        public bool SystemLink;
        public bool UserCreatableContent;
        public bool XboxSupport;
        public bool Xbox2Support;
        public bool BountyExempt;   // This is from t_xprof_bounty_exempt_titles
        // t_title_trust_constants
        public TitleTrustConstants TrustConstants;
        // t_title_versions
        public TitleVersions TitleVersions;
        // t_title_ratings
        public TitleRatings TitleRatings;
        // t_title_genres
        public TitleGenres TitleGenres;
        // t_title_culture_details
        public TitleCultureDetails TitleCultureDetails;
        // t_alternate_titleids
        public AlternateTitleId AlternateTitleId;
        // Cross-Platform privilege
        public bool CrossPlatform;


        // Constructors
        //
        // The second constructor is meant to be used by the Uodb and Pcdb classes
        // to differentiate from where this title information is taken.
        public TitleInformation() { }
        public TitleInformation(string sourceDb)
        {
            _sourceDb = sourceDb;
        }

        public string SourceDb
        {
            get { return _sourceDb; }
        }
    }

    public class TitleTrustConstants
    {
        public uint titleId = 0;
        public double w2 = 0.0;
        public double w3 = 0.0;
        public double w4 = 0.0;
        public double w5 = 0.0;
        public double w6 = 0.0;
        public double w7 = 0.0;
        public double w8 = 0.0;
        public double w9 = 0.0;
        public double baseUserTrust = 0.0;
        public double minorityQuorum = 0.0;
        public double userCompetitionAmp = 0.0;
        public double publisherCompetitionAmp = 0.0;
        public uint lambda = 0;
        public uint baseSessionTime = 0;
        public double s1 = 0.0;
        public double s2 = 0.0;
        public double s3 = 0.0;
        public double s4 = 0.0;
        public double s5 = 0.0;
        public double s6 = 0.0;
        public double s7 = 0.0;
        public double s8 = 0.0;
        public double s9 = 0.0;
        public ulong totalSessions = 0L;
        public ulong totalSessionDisconnects = 0L;
        public ulong totalCompetitions = 0L;
        public ulong totalCompetitionNoShows = 0L;
        public ulong sessionBase = 0L;
        public ulong sessionXboxCount = 0L;
        public ulong sessionSeconds = 0L;
        public ulong sessionFreeForAll = 0L;
        public uint totalUsers = 0;
        public double r2 = 0.0;
        public double r3 = 0.0;
        public double r4 = 0.0;
        public double r5 = 0.0;
        public double r6 = 0.0;
        public double r7 = 0.0;
        public double r8 = 0.0;
        public double r9 = 0.0;
        public double k = 0.0;
        public byte lowerBottom = 0;
        public byte lowerMid = 0;
        public byte lowerTop = 0;
        public byte midBottom = 0;
        public byte midTop = 0;
        public byte upperBottom = 0;
        public byte upperMid = 0;
        public byte upperTop = 0;
        public DateTime changeDatetime = DateTime.MinValue;

        public TitleTrustConstants() { }

        public TitleTrustConstants(uint titleId, double w2, double w3, double w4, double w5, double w6, double w7, double w8, double w9,
            double baseUserTrust, double minorityQuorum, double userCompetitionAmp, double publisherCompetitionAmp,
            uint lambda, uint baseSessionTime, double s1, double s2, double s3, double s4, double s5, double s6, double s7, double s8, double s9,
            ulong totalSessions, ulong totalSessionDisconnects, ulong totalCompetitions, ulong totalCompetitionNoShows,
            ulong sessionBase, ulong sessionXboxCount, ulong sessionSeconds, ulong sessionFreeForAll, uint totalUsers,
            double r2, double r3, double r4, double r5, double r6, double r7, double r8, double r9, double k,
            byte lowerBottom, byte lowerMid, byte lowerTop, byte midBottom, byte midTop, byte upperBottom, byte upperMid, byte upperTop, DateTime changeDatetime)
        {
            this.titleId = titleId;
            this.w2 = w2;
            this.w3 = w3;
            this.w4 = w4;
            this.w5 = w5;
            this.w6 = w6;
            this.w7 = w7;
            this.w8 = w8;
            this.w9 = w9;
            this.baseUserTrust = baseUserTrust;
            this.minorityQuorum = minorityQuorum;
            this.userCompetitionAmp = userCompetitionAmp;
            this.publisherCompetitionAmp = publisherCompetitionAmp;
            this.lambda = lambda;
            this.baseSessionTime = baseSessionTime;
            this.s1 = s1;
            this.s2 = s2;
            this.s3 = s3;
            this.s4 = s4;
            this.s5 = s5;
            this.s6 = s6;
            this.s7 = s7;
            this.s8 = s8;
            this.s9 = s9;
            this.totalSessions = totalSessions;
            this.totalSessionDisconnects = totalSessionDisconnects;
            this.totalCompetitions = totalCompetitions;
            this.totalCompetitionNoShows = totalCompetitionNoShows;
            this.sessionBase = sessionBase;
            this.sessionXboxCount = sessionXboxCount;
            this.sessionSeconds = sessionSeconds;
            this.sessionFreeForAll = sessionFreeForAll;
            this.totalUsers = totalUsers;
            this.r2 = r2;
            this.r3 = r3;
            this.r4 = r4;
            this.r5 = r5;
            this.r6 = r6;
            this.r7 = r7;
            this.r8 = r8;
            this.r9 = r9;
            this.k = k;
            this.lowerBottom = lowerBottom;
            this.lowerMid = lowerMid;
            this.lowerTop = lowerTop;
            this.midBottom = midBottom;
            this.midTop = midTop;
            this.upperBottom = upperBottom;
            this.upperMid = upperMid;
            this.upperTop = upperTop;
            this.changeDatetime = changeDatetime;
        }

        public new TitleTrustConstants MemberwiseClone()
        {
            return (TitleTrustConstants)base.MemberwiseClone();
        }

    };

    public class UserTrustRatings
    {
        public ulong puid = 0L;
        public uint titleId = 0;
        public double c1_SuccessfulSessionCount = 0.0;
        public double c2_MinoritySessionCount = 0.0;
        public double c3_FailedSessionCount = 0.0;
        public double c4_ProblematicSessionCount = 0.0;
        public double c5_UDPReportCount = 0.0;
        public double c6_DisconnectCount = 0.0;
        public double c7_Type1SuspiciousCount = 0.0;
        public double c8_Type2SuspiciousCount = 0.0;
        public double c9_Type3SuspiciousCount = 0.0;
        public uint totalSessions = 0;
        public uint totalSessionDisconnects = 0;
        public uint totalCompetitions = 0;
        public uint totalCompetitionNoShows = 0;
        public uint sessionBase = 0;
        public uint sessionXboxCount = 0;
        public uint sessionSeconds = 0;
        public uint sessionFreeForAll = 0;
        public DateTime changeDatetime = DateTime.MinValue;

        public UserTrustRatings() { }

        public UserTrustRatings(ulong puid, uint titleId, double c1_SuccessfulSessionCount, double c2_MinoritySessionCount,
            double c3_FailedSessionCount, double c4_ProblematicSessionCount, double c5_UDPReportCount,
            double c6_DisconnectCount, double c7_Type1SuspiciousCount, double c8_Type2SuspiciousCount,
            double c9_Type3SuspiciousCount, uint totalSessions, uint totalSessionDisconnects,
            uint totalCompetitions, uint totalCompetitionNoShows, uint sessionBase, uint sessionXboxCount,
            uint sessionSeconds, uint sessionFreeForAll, DateTime changeDatetime)
        {
            this.puid = puid;
            this.titleId = titleId;
            this.c1_SuccessfulSessionCount = c1_SuccessfulSessionCount;
            this.c2_MinoritySessionCount = c2_MinoritySessionCount;
            this.c3_FailedSessionCount = c3_FailedSessionCount;
            this.c4_ProblematicSessionCount = c4_ProblematicSessionCount;
            this.c5_UDPReportCount = c5_UDPReportCount;
            this.c6_DisconnectCount = c6_DisconnectCount;
            this.c7_Type1SuspiciousCount = c7_Type1SuspiciousCount;
            this.c8_Type2SuspiciousCount = c8_Type2SuspiciousCount;
            this.c9_Type3SuspiciousCount = c9_Type3SuspiciousCount;
            this.totalSessions = totalSessions;
            this.totalSessionDisconnects = totalSessionDisconnects;
            this.totalCompetitions = totalCompetitions;
            this.totalCompetitionNoShows = totalCompetitionNoShows;
            this.sessionBase = sessionBase;
            this.sessionXboxCount = sessionXboxCount;
            this.sessionSeconds = sessionSeconds;
            this.sessionFreeForAll = sessionFreeForAll;
            this.changeDatetime = changeDatetime;
        }

        public new UserTrustRatings MemberwiseClone()
        {
            return (UserTrustRatings)base.MemberwiseClone();
        }
    };

    public enum SubscriptionStatus : uint
    {
        Queued = 0xFFFFFFFF, // not used
        Pending = 0,
        Enabled = 1,
        Suspended = 2,
        Expired = 3,
        Deprovisioned = 4,    // Canceled
        OldSubscription = 10,   // in UODB
        Expired_No_Violations = 128 // only for Xbox1, never in UODB
    };

    public enum AccountResetState : uint
    {
        ForcedNameChange = 1,
        ReacceptTermOfUse = 2,
        VoiceBan = 3,
        AccountBan = 4,
        Max = 5
    };


    // Essential info from t_service_instances
    public class ServiceInfoInstance
    {
        public int TitleID;
        public int TitleVersion;
        public int TitleRegion;
        public int SiteID;
        public int Port;
        public int ServiceAvailable;
    }

    // Essential info from t_services
    public class ServiceInfo
    {
        public int ServiceID;
        public string Description;
        public int MachineOnly;
        public ServiceInfoInstance[] Instances;
    }

    public class LockoutInfo
    {
        public ulong UserPuid;
        public ulong LockoutPuid;
        public DateTime Added;
        public int HashBucket;
        public DateTime Changed;
    }

    public class TitleUpdateLocationInfo
    {
        public uint baseVer;
        public uint updateVer;
        public uint rank;
        public string XRL;
    }

    public class TitleUpdatePackagesInfo
    {
        public uint baseVer;
        public uint updateVer;
        public string updateSymKey;
        public string publicKey;
        public uint installSize;
        public uint packageSize;
        public string contentID;
    }

    public class FriendRecord
    {
        public ulong BuddyId;
        public uint Status;
    }

    public class GamerTagChange
    {
        public string OldGamerTag;
        public string NewGamerTag;
        public DateTime Timestamp;
        public bool WasPurchased;
        public string IpAddress;

        public GamerTagChange(string oldGamerTag, string newGamerTag, DateTime timestamp, bool wasPurchased, string ipAddress)
        {
            this.OldGamerTag = oldGamerTag;
            this.NewGamerTag = newGamerTag;
            this.Timestamp = timestamp;
            this.WasPurchased = wasPurchased;
            this.IpAddress = ipAddress;
        }

        public override bool Equals(object other)
        {
            return (other is GamerTagChange && this == (GamerTagChange)other);
        }

        public override int GetHashCode()
        {
            return OldGamerTag.GetHashCode() ^ NewGamerTag.GetHashCode()
                ^ Timestamp.GetHashCode() ^ WasPurchased.GetHashCode()
                ^ IpAddress.GetHashCode();
        }


        public static bool operator ==(GamerTagChange rhs, GamerTagChange lhs)
        {
            return (lhs.OldGamerTag == rhs.OldGamerTag
                    && lhs.NewGamerTag == rhs.NewGamerTag
                    && lhs.Timestamp == rhs.Timestamp
                    && lhs.WasPurchased == rhs.WasPurchased
                    && lhs.IpAddress == rhs.IpAddress);
        }

        public static bool operator !=(GamerTagChange rhs, GamerTagChange lhs)
        {
            return !(rhs == lhs);
        }
    }

    public class PassportChange
    {
        public ulong OldPassportPuid;
        public ulong NewPassportPuid;
        public DateTime Timestamp;
        public byte Reason;
        public string IpAddress;

        public PassportChange(ulong oldPassportPuid, ulong newPassportPuid, DateTime timestamp, byte reason, string ipAddress)
        {
            this.OldPassportPuid = oldPassportPuid;
            this.NewPassportPuid = newPassportPuid;
            this.Timestamp = timestamp;
            this.Reason = reason;
            this.IpAddress = ipAddress;
        }

        public override bool Equals(object other)
        {
            return (other is PassportChange && this == (PassportChange)other);
        }

        public override int GetHashCode()
        {
            return OldPassportPuid.GetHashCode() ^ NewPassportPuid.GetHashCode()
                ^ Timestamp.GetHashCode() ^ Reason.GetHashCode()
                ^ IpAddress.GetHashCode();
        }


        public static bool operator ==(PassportChange rhs, PassportChange lhs)
        {
            return (lhs.OldPassportPuid == rhs.OldPassportPuid
                    && lhs.NewPassportPuid == rhs.NewPassportPuid
                    && lhs.Timestamp == rhs.Timestamp
                    && lhs.Reason == rhs.Reason
                    && lhs.IpAddress == rhs.IpAddress);
        }

        public static bool operator !=(PassportChange rhs, PassportChange lhs)
        {
            return !(rhs == lhs);
        }
    }

    /// <summary>
    ///     Offer type enumeration. See CreateBulkUsers()
    /// </summary>
    public enum OfferType
    {
        StarterKit12Month,
        PrepaidCode12Month,
        GameTrial,
        ConsoleTrial,
        Trial3Month,
        MonthlyRenewal,
        YearlyRenewal
    }

    public class UserWebMapping
    {
        public ulong      Puid=0;
        public int        CredentialType=0;
        public byte[]     GamerWebId=new byte[8];
        public byte[]     OwnerWebId=new byte[8];
        public ulong      GamerWebPuid=0;
        public ulong      OwnerWebPuid=0;
        public DateTime   Change=DateTime.Now;

        static public bool CompareArrays(byte []a, byte []b)
        {
            if (a.Length!=b.Length)
                return false;
            int i;
            for (i=0; i<a.Length; i++)
            {
                if (a[i]!=b[i])
                    return false;
            }
            return true;
        }

        public bool CompareGamer(byte []other)
        {
            return CompareArrays(GamerWebId, other);
        }

        public bool CompareOwner(byte []other)
        {
            return CompareArrays(OwnerWebId, other);
        }
    }


    /// <summary>
    /// Summary description for WebMapping.
    /// </summary>
    public class UserWebMappingList
    {
        ArrayList data=new ArrayList(4);

        public int Length
        {
            get
            {
                return data.Count;
            }
        }

        public UserWebMapping[] GetArray()
        {
            return (UserWebMapping[]) data.ToArray(typeof(UserWebMapping));
        }

        public void Add(UserWebMapping uwm)
        {
            data.Add(uwm);
        }

        public UserWebMapping this[int Index]
        {
            get
            {
                return data[Index] as UserWebMapping;
            }
            set
            {
                data[Index]=value;
            }
        }

        public UserWebMappingList()
        {
            //
            // TODO: Add constructor logic here
            //
        }
    }

    public class QueryGenerator
    {
        /// <summary> Generates an SQL query for the logic of: "if count=0 then insert, else update" </summary>
        public static string GenerateUpdateOrInsert(string table, string []columnNames, object []values, string []keyColumnNames)
        {
            if (keyColumnNames.Length==0)
            {
                throw new System.Exception("You must specify at least one key column");
            }

            if (values.Length!=columnNames.Length)
            {
                throw new System.Exception("Length of the values and columns array must match.");
            }

            //find the column values that line up with the keys
            int []keyValueIndices=new int[keyColumnNames.Length];
            for (int keyInd=0; keyInd<keyColumnNames.Length; ++keyInd)
            {
                keyValueIndices[keyInd]=-1;
                for (int colInd=0; colInd<columnNames.Length; ++colInd)
                {
                    if (columnNames[colInd]==keyColumnNames[keyInd])
                    {
                        keyValueIndices[keyInd]=colInd;
                        break;
                    }
                }

                if (keyValueIndices[keyInd]==-1)
                {
                    throw new System.Exception("Key column "+keyColumnNames[keyInd]+" not found in the column names.");
                }
            }

            //build the count subquery
            string countQuery="select count(*) from "+table+" where ";

            for (int i=0; i<keyColumnNames.Length; ++i)
            {
                if (i>0)
                {
                    countQuery+=" and ";
                }

                countQuery+=keyColumnNames[i]+"="+EvaluateObject(values[keyValueIndices[i]]);
            }

            //build the insert subquery
            string insertQuery="insert into "+table+" (";

            for (int i=0; i<columnNames.Length; ++i)
            {
                if (i>0)
                {
                    insertQuery+=", ";
                }

                insertQuery+=columnNames[i];
            }

            insertQuery+=") values (";

            for (int i=0; i<values.Length; ++i)
            {
                if (i>0)
                {
                    insertQuery+=", ";
                }

                insertQuery+=EvaluateObject(values[i]);
            }

            insertQuery+=")";

            //build the update subquery
            string updateQuery="update "+table+" set ";

            for (int i=0; i<columnNames.Length; ++i)
            {
                if (i>0)
                {
                    updateQuery+=", ";
                }

                updateQuery+=columnNames[i]+"="+EvaluateObject(values[i]);
            }

            updateQuery+=" where ";

            for (int i=0; i<keyColumnNames.Length; ++i)
            {
                if (i>0)
                {
                    updateQuery+=" and ";
                }

                updateQuery+=keyColumnNames[i]+"="+EvaluateObject(values[keyValueIndices[i]]);
            }

            //put it all together
            string query="if (0=("+countQuery+"))\nbegin "+insertQuery+" end else begin "+updateQuery+" end";
            return query;
        }

        public static string EvaluateObject(object o)
        {
            if (o==null)
            {
                return "null";
            }
            else if (o is byte[])
            {
                return "0x"+ServerTestFramework.Utilities.Hexer.tohex((byte[])o);
            }
            else if (o is long || o is int || o is short || o is sbyte || o is byte)
            {
                return o.ToString();
            }
            else if (o is ulong)
            {
                return ((long)(ulong)o).ToString();
            }
            else if (o is uint)
            {
                return ((int)(uint)o).ToString();
            }
            else if (o is ushort)
            {
                return ((short)(ushort)o).ToString();
            }
            else if (o is DateTime) //the default ToString will truncate precision less than a second, this preserves it
            {
                System.DateTime dt=(System.DateTime)o;
                System.DateTime maxDate=new System.DateTime(9999, 12, 31, 23, 59, 59, 990);

                if (dt<maxDate) //999 ms is too large for sql, but 990ms is not apparently
                {
                    return "'"+dt.ToString("yyyy'-'MM'-'dd HH':'mm':'ss'.'fff")+"'";
                }
                else
                {
                    return "'"+maxDate.ToString("yyyy'-'MM'-'dd HH':'mm':'ss'.'fff")+"'";
                }
            }
            else
            {
                return "'"+EscapeString(o.ToString())+"'";
            }
        }

        public static string EscapeString(string str)
        {
            return str.Replace("'","''");
        }
    };
}
