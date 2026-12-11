using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.ServiceModel;

namespace xonline.xuser.contract
{
    [DataContract(Name = "MachineTrustLevel", Namespace = "http://xonline.xuser.V1")]
    public enum MachineTrustLevel
    {
        [EnumMember]
        Unknown   = -1,
        [EnumMember]
        Untrusted =  0,
        [EnumMember]
        Trusted   =  1,
    }

    [DataContract(Name = "UserKey", Namespace = "http://xonline.xuser.V1")]
    public class UserKey
    {
        public UserKey() { }

        public UserKey(string gamertag, int version, byte[] rawKey, byte[] encryptedKey, byte[] IV, byte[] SPPA, byte[] PPA)
        {
            this.Gamertag = gamertag;
            this.Version = version;
            this.RawKey = rawKey;
            this.EncryptedKey = encryptedKey;
            this.IV = IV;
            this.SPPA = SPPA;
            this.PPA = PPA;
        }

        [DataMember(Name = "Gamertag")]
        public string Gamertag { get; set; }

        [DataMember(Name = "Version")]
        public int Version { get; set; }

        [DataMember(Name = "EncryptedKey")]
        public byte[] EncryptedKey { get; set; }

        [DataMember(Name = "RawKey")]
        public byte[] RawKey { get; set; }

        [DataMember(Name = "IV")]
        public byte[] IV { get; set; }

        [DataMember(Name = "SPPA")]
        public byte[] SPPA { get; set; }

        [DataMember(Name = "PPA")]
        public byte[] PPA { get; set; }

    }


    [DataContract(Name = "UserMachine", Namespace = "http://xonline.xuser.V1")]
    public class UserMachine
    {
        public UserMachine() {
        }

        public UserMachine(
            ulong     userPuid,
            ulong     machinePuid,
            int       daysSeen,
            string    ipAddress,
            DateTime? firstSignIn,
            DateTime? lastSignIn,
            DateTime? lastSignOut,
            string    friendlyName,
            int       trustLevel
        )
        {
            UserPuid     = userPuid;
            MachinePuid  = machinePuid;
            DaysSeen     = daysSeen;

            if (string.IsNullOrEmpty(ipAddress) || (ipAddress == "0.0.0.0"))
                IpAddress = null;
            else {
                IpAddress = ipAddress;
            }

            FirstSignIn  = firstSignIn;
            LastSignIn   = lastSignIn;
            LastSignOut  = lastSignOut;
            FriendlyName = friendlyName;
            TrustLevel   = trustLevel;
        }
        
        [DataMember(Name = "UserPuid")]
        public ulong UserPuid { get; set; }

        [DataMember(Name = "MachinePuid")]
        public ulong MachinePuid { get; set; }

        [DataMember(Name = "DaysSeen")]
        public int DaysSeen { get; set; }
        
        [DataMember(Name = "IpAddress")]
        public string IpAddress { get; set; }

        [DataMember(Name = "FirstSignIn")]
        public DateTime? FirstSignIn { get; set; }

        [DataMember(Name = "LastSignIn")]
        public DateTime? LastSignIn { get; set; }

        [DataMember(Name = "LastSignOut")]
        public DateTime? LastSignOut { get; set; }

        [DataMember(Name = "FriendlyName")]
        public string FriendlyName { get; set; }

        [DataMember(Name = "TrustLevel")]
        public int TrustLevel { get; set; }
    }

    //History
    [DataContract(Name = "HistoryDetails", Namespace = "http://xonline.xuser.V1")]
    [KnownType(typeof(GamertagHistoryDetails))]
    [KnownType(typeof(PassportHistoryDetails))]
    [KnownType(typeof(RecoveryHistoryDetails))]
    public class HistoryDetails : IComparable
    {
        public HistoryDetails()
        {
            Timestamp = DateTime.UtcNow;
        }

        public HistoryDetails(
            ulong userPuid, 
            ulong? machinePuid, 
            string ipAddress,
            uint hr, 
            byte reason
            )
        {
            UserPuid = userPuid;

            MachinePuid = ((machinePuid == null) || (machinePuid == 0)) ? (ulong?)null : machinePuid;
            IpAddress = ((ipAddress == null) || (ipAddress == "0.0.0.0")) ? null : ipAddress;

            Timestamp = DateTime.UtcNow;
            HResult = hr;
            Reason = reason;
        }

        [DataMember(Name = "UserPuid", IsRequired = true)]
        public ulong UserPuid { get; set; }

        [DataMember(Name = "MachinePuid", IsRequired = true)]
        public ulong? MachinePuid { get; set; }

        [DataMember(Name = "IpAddress", IsRequired = true)]
        public string IpAddress { get; set; }

        [DataMember(Name = "Timestamp", IsRequired = true)]
        public DateTime Timestamp { get; set; }

        [DataMember(Name = "Result", IsRequired = true)]
        public uint HResult { get; set; }

        [DataMember(Name = "Reason", IsRequired = true)]
        public byte Reason { get; set; }

        public string Details { get; set; }

        int IComparable.CompareTo(object obj)
        {
            HistoryDetails details = (HistoryDetails)obj;
            return Timestamp < details.Timestamp ? 1 : -1;
        }

        public override string ToString()
        {
            return string.Format(
                "{0} {1}, User = {2}, Machine = {3}, IpAddress = {4}, {5}",
                Timestamp.ToString("yyyy/MM/dd HH:mm:ss.fff"), Reason,
                UserPuid, MachinePuid == null ? "<none>" : MachinePuid.ToString(), IpAddress, Details
            );
        }
    }

    [DataContract(Name = "HistorySummary", Namespace = "http://xonline.xuser.V1")]
    public class HistorySummary
    {
        public HistorySummary()
        {
        }

        public HistorySummary(
            HistoryDetails[] historyDetails
          )
        {
            var uniquePuids = new Dictionary<ulong, bool>();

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

                if (!uniquePuids.ContainsKey(historyDetail.UserPuid))
                {
                    uniquePuids.Add(historyDetail.UserPuid, true);
                }
            }

            Unique = uniquePuids.Count;
        }

        [DataMember(Name = "Unique", IsRequired = true)]
        public int Unique { get; set; }

        [DataMember(Name = "Total", IsRequired = true)]
        public int Total { get; set; }

        [DataMember(Name = "First", IsRequired = true)]
        public DateTime? First { get; set; }

        [DataMember(Name = "Last", IsRequired = true)]
        public DateTime? Last { get; set; }
    }

    [DataContract(Name = "GamertagHistoryDetails", Namespace = "http://xonline.xuser.V1")]
    public class GamertagHistoryDetails : HistoryDetails
    {
        public GamertagHistoryDetails()
        {
        }

        public GamertagHistoryDetails(
            ulong userPuid,
            ulong? machinePuid, 
            string ipAddress,
            uint hr, 
            byte reason,
            string oldGamertag, 
            string newGamertag
          ) : base(userPuid, machinePuid, ipAddress, hr, reason)
        {
            OldGamertag = oldGamertag;
            NewGamertag = newGamertag;

            InitDetails();
        }

        public override string ToString()
        {
            return string.Format("{0}, {1}", base.ToString(), Details);
        }

        [DataMember(Name = "OldGamertag", IsRequired = true)]
        public string OldGamertag { get; set; }

        [DataMember(Name = "NewGamertag", IsRequired = true)]
        public string NewGamertag { get; set; }

        public void InitDetails()
        {
            Details = string.Format("OldGamertag = {0}, NewGamertag = {1}",
                     OldGamertag == null ? "<none>" : "'" + OldGamertag + "'",
                     NewGamertag == null ? "<none>" : "'" + NewGamertag + "'");
        }

    }
        
    [DataContract(Name = "GamertagHistory", Namespace = "http://xonline.xuser.V1")]
    public class GamertagHistory : HistorySummary
    {
        public GamertagHistory()
        {
        }

        public GamertagHistory(
            GamertagHistoryDetails[] details
          ) : base(details)
        {
        }

        [DataMember(Name = "Details")]
        public GamertagHistoryDetails[] Details { get; set; }
    }

    [DataContract(Name = "PassportHistoryDetails", Namespace = "http://xonline.xuser.V1")]
    public class PassportHistoryDetails : HistoryDetails
    {
        public PassportHistoryDetails()
        {
        }

        public PassportHistoryDetails(
            ulong userPuid,
            ulong? machinePuid, 
            string ipAddress,
            uint hr, 
            byte reason,
            UInt64? oldPassportPuid,
            UInt64? newPassportPuid
          ) : base(userPuid, machinePuid, ipAddress, hr, reason)
        {
            OldPassportPuid = oldPassportPuid;
            NewPassportPuid = newPassportPuid;

            InitDetails();
        }

        [DataMember(Name = "OldPassportPuid", IsRequired = true)]
        public UInt64? OldPassportPuid { get; set; }

        [DataMember(Name = "NewPassportPuid", IsRequired = true)]
        public UInt64? NewPassportPuid { get; set; }

        public void InitDetails()
        {
            Details = string.Format(
                     "OldPassportPuid = {0}, NewPassportPuid = {1}",
                     OldPassportPuid == null ? "<none>" : "'" + OldPassportPuid + "'",
                     NewPassportPuid == null ? "<none>" : "'" + NewPassportPuid + "'");
        }

    }

    [DataContract(Name = "PassportHistory", Namespace = "http://xonline.xuser.V1")]
    public class PassportHistory : HistorySummary
    {
        public PassportHistory()
        {
        }

        public PassportHistory(
            PassportHistoryDetails[] details
          )
            : base(details)
        {
        }

        [DataMember(Name = "Details", IsRequired = true)]
        public PassportHistoryDetails[] Details { get; set; }
    }

    [DataContract(Name = "RecoveryHistory", Namespace = "http://xonline.xuser.V1")]
    public class RecoveryHistory : HistorySummary
    {
        public RecoveryHistory()
        {
        }

        public RecoveryHistory(
            RecoveryHistoryDetails[] details
          )
            : base(details)
        {
        }

        [DataMember(Name = "Details", IsRequired = true)]
        public RecoveryHistoryDetails[] Details { get; set; }
    }

    [DataContract(Name = "RecoveryHistoryDetails", Namespace = "http://xonline.xuser.V1")]
    public class RecoveryHistoryDetails : HistoryDetails
    {
        public RecoveryHistoryDetails()
        {
        }

        public RecoveryHistoryDetails(
            ulong userPuid,
            ulong machinePuid,
            string ipAddress,
            uint hr,
            byte reason,
            UInt64 passportPuid
          )
            : base(userPuid, machinePuid, ipAddress, hr, reason)
        {
            PassportPuid = passportPuid;

            InitDetails();
        }

        [DataMember(Name = "PassportPuid", IsRequired = true)]
        public UInt64 PassportPuid { get; set; }

        public void InitDetails()
        {
            Details = string.Format("PassportPuid = {0}", PassportPuid);
        }
    }

    [DataContract(Name = "UserMachineHistoryDetails", Namespace = "http://xonline.xuser.V1")]
    public class UserMachineHistoryDetails
    {
        public UserMachineHistoryDetails()
        {
        }

        public UserMachineHistoryDetails(
            ulong userPuid,
            ulong machinePuid,
            DateTime firstSeen,
            DateTime lastSeen,
            int daysSeen,
            string ipAddress)
        {
            UserPuid = userPuid;
            MachinePuid = machinePuid;
            FirstSeen = firstSeen;
            LastSeen = lastSeen;
            DaysSeen = daysSeen;
            IpAddress = ipAddress;
        }

        [DataMember(Name = "UserPuid", IsRequired = true)]
        public ulong UserPuid { get; set; }

        [DataMember(Name = "MachinePuid", IsRequired = true)]
        public ulong? MachinePuid { get; set; }

        [DataMember(Name = "FirstSeen", IsRequired = true)]
        public DateTime FirstSeen { get; set; }

        [DataMember(Name = "LastSeen", IsRequired = true)]
        public DateTime LastSeen { get; set; }

        [DataMember(Name = "DaysSeen", IsRequired = true)]
        public int DaysSeen { get; set; }

        [DataMember(Name = "IpAddress", IsRequired = true)]
        public string IpAddress { get; set; }

        // not real days seen. most days seen before a date.
        // it could be less,  but it is definitely no  more.
        public int DaysSeenBefore(DateTime before)
        {
            TimeSpan timespan = before - (DateTime)FirstSeen;
            if (timespan.TotalDays < 0) return 0;
            if (timespan.TotalDays < DaysSeen) return (int)timespan.TotalDays;
            return DaysSeen;
        }
    }
}
