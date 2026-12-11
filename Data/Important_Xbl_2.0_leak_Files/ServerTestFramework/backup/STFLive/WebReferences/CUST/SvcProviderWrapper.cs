using System;
using System.Net;
using System.Net.Security;
using System.Text;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;

using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.UserAccount;
using ServerTestFramework.Utilities;
using ServerTestFramework.Database;
using xonline.common.config;
using xonline.common.protocol;
using xonline.common.service;

namespace ServerTestFramework.CUST
{
    /// <summary>
    /// Summary description for SvcProviderWrapper.
    /// </summary>
    public class AccountInfo
    {
        public bool isOwner=false;
        public bool isActive=false;
        public bool isLockedOut=false;
        public bool isVoiceBanned=false;
        public bool isNicknameBanned=false;
        public bool mustChangeXName=false;
        public bool isGeofenceExempt = false;

        public virtual void BanAll()
        {
            isOwner = isActive = isLockedOut = isVoiceBanned = isNicknameBanned = mustChangeXName = isGeofenceExempt=true;
        }

        public bool IsEqualTo(AccountInfo AI)
        {
            if (isLockedOut!=AI.isLockedOut)
                return false;
            if (isVoiceBanned!=AI.isVoiceBanned)
                return false;
            if (isNicknameBanned!=AI.isNicknameBanned)
                return false;
            if (mustChangeXName!=AI.mustChangeXName)
                return false;
            if (isGeofenceExempt != AI.isGeofenceExempt)
                return false;
            return true;
        }

        public virtual bool IsEqualTo(UserInfo uInfo)
        {
            DateTime    UTCTime=DateTime.Now.ToUniversalTime();
            if ((uInfo.nameChangeRequired!=0)!=mustChangeXName)
                return false;
            if ((uInfo.suspendedUntil>UTCTime) != isLockedOut)
                return false;
            if ((uInfo.voiceBannedUntil>UTCTime) != isVoiceBanned)
                return false;
            if ((uInfo.isGeofenceExempt != 0) != isGeofenceExempt)
                return false;
            return true;
        }

        public virtual void Dump()
        {
            string s = string.Format("AI: Locked:{0} NickBanned:{1} VoiceBanned:{2} MustChange:{3} GeofenceExempt:{4}", isLockedOut, isNicknameBanned, isVoiceBanned, mustChangeXName, isGeofenceExempt);
            Global.RO.Info(s);
        }
    }

#if false
    /// <summary>
    /// A new AccountInfo class contains isGeofenceExempt field. Should use this class for all new tests.
    /// </summary>
    public class AccountInfo2 : AccountInfo
    {
        public bool isGeofenceExempt = false;

        public override void BanAll()
        {
            base.BanAll();
            isGeofenceExempt = true;
        }

        public bool IsEqualTo(AccountInfo2 AI)
        {
            if (!base.IsEqualTo(AI))
                return false;
            if (isGeofenceExempt != AI.isGeofenceExempt)
                return false;
            return true;
        }

        public override bool IsEqualTo(UserInfo uInfo)
        {
            if (!base.IsEqualTo(uInfo))
                return false;
            if ((uInfo.isGeofenceExempt != 0) != isGeofenceExempt)
                return false;
            return true;
        }

        public override void Dump()
        {
            string s = string.Format("AI: Locked:{0} NickBanned:{1} VoiceBanned:{2} MustChange:{3} GeofenceExempt:{4}", isLockedOut, isNicknameBanned, isVoiceBanned, mustChangeXName, isGeofenceExempt);
            Global.RO.Info(s);
        }
    }
#endif

    /// <summary>
    /// Summary description for SvcProviderWrapper.
    /// </summary>
    public class AccountInfoEx
    {
        public ulong        Puid;
        public ulong        OwnerPuid;
        public DateTime     ResumeDate;
        public int          SuspensionLength;
        public DateTime     VoiceResumeDate;
        public int          VoiceBanLength;
        public bool         MustChangeXName;
        public DateTime     AcceptedTOS;
        public byte         CountryId;
        public string       ErrorString;
        public bool isGeofenceExempt = false;

        public bool IsEqualTo(AccountInfoEx aix)
        {
            if (Puid != aix.Puid)
                return false;
            if (OwnerPuid != aix.OwnerPuid)
                return false;
            if (ResumeDate != aix.ResumeDate)
                return false;
            if (SuspensionLength != aix.SuspensionLength)
                return false;
            if (VoiceResumeDate != aix.VoiceResumeDate)
                return false;
            if (VoiceBanLength != aix.VoiceBanLength)
                return false;
            if (MustChangeXName != aix.MustChangeXName)
                return false;
            if (AcceptedTOS != aix.AcceptedTOS)
                return false;
            if (CountryId != aix.CountryId)
                return false;
            if (ErrorString != aix.ErrorString)
                return false;
            if (isGeofenceExempt != aix.isGeofenceExempt)
                return false;

            return true;
        }

        public bool IsEqualTo(UserInfo uInfo)
        {
            DateTime    UTCTime=DateTime.Now.ToUniversalTime();
            if ((uInfo.nameChangeRequired!=0)!=MustChangeXName)
                return false;
            if ((uInfo.isGeofenceExempt != 0) != isGeofenceExempt)
                return false;

            // TODO: probably need some better tests here

            return true;
        }

        public void Dump()
        {
            StringBuilder str = new StringBuilder();

            str.Append("Puid: "); str.Append(Puid);
            str.Append(", OnrPuid: "); str.Append(OwnerPuid);
            str.Append(", ResumeDt: "); str.Append(ResumeDate);
            str.Append(", SuspLen: "); str.Append(SuspensionLength);
            str.Append(", VoResumeDt: "); str.Append(VoiceResumeDate);
            str.Append(", VoBanLen: "); str.Append(VoiceBanLength);
            str.Append(", MustCngXN: "); str.Append(MustChangeXName);
            str.Append(", AptTOS: "); str.Append(AcceptedTOS);
            str.Append(", Country: "); str.Append(CountryId);
            str.Append(", IsGeofenceExempt: "); str.Append(isGeofenceExempt);
            str.Append(", ErrorStr: "); str.Append(ErrorString);

            Global.RO.Info(str.ToString());
        }
    }

    /// <summary>
    /// Summary description for SvcProviderWrapper.
    /// </summary>
    public class MachineAccountInfo
    {
        public bool     isLockedOut=false;
        public string   ErrorString;

        public bool IsEqualTo(MachineAccountInfo MAI)
        {
            if (isLockedOut!=MAI.isLockedOut)
                return false;
            return true;
        }

        public virtual void Dump()
        {
            string s = string.Format("MAI: Locked:{0}", isLockedOut);
            Global.RO.Info(s);
        }
    }

    public class SvcProviderWrapper
    {
/*
        class MyCertPolicy : ICertificatePolicy
        {
            public bool CheckValidationResult(ServicePoint sp, X509Certificate cert, WebRequest request, int problem)
            {
                if (problem != 0)
                {
                    Console.WriteLine("The problem is = "+problem.ToString("X"));
                }
                return true;
            }
        }
*/
        CXSuppApi Prov=new CXSuppApi();

        public static int   TimeOut=60000;
        public static int   ConcurrentCalls=0;
        public string       ErrorString="";
        public ulong        ReturnCode=99;

        public string CustomHeader
        {
            get
            {
                return Prov.CustomHeader;
            }
            set
            {
                Prov.CustomHeader = value;
            }
        }

        static protected Regex RegexXCBKReturn1=new Regex(@"<ResponseInfo><ErrorCode/><ResponseClass>(?<responseClass>(.)+)</ResponseClass><ResponseMessage/></ResponseInfo>");
        static protected Regex RegexXCBKReturn2=new Regex(@"<ResponseInfo><ErrorCode>(?<errorCode>(.)+)</ErrorCode><ResponseClass>(?<responseClass>(.)+)</ResponseClass><ResponseMessage/></ResponseInfo>");

        static public void Initialize()
        {
            //ServicePointManager.CertificatePolicy=new MyCertPolicy();
            ServicePointManager.ServerCertificateValidationCallback += delegate(
                object sender, X509Certificate certificate, X509Chain chain, SslPolicyErrors sslPolicyErrors)
            {
                if (sslPolicyErrors != SslPolicyErrors.None)
                {
                    Console.WriteLine("Security Support Provider Interface (SSPI) Status Code = " + sslPolicyErrors.ToString());
                }
                return true;
            };
        }

        public ulong    GetPuidFromXName(string Name, out string error)
        {
            ulong puid;
            ReturnCode=Prov.getPuidFromXName(Name,out puid, out error);
            ErrorString = error;
            return puid;
        }

        public ulong    GetAccount(ulong puid, out AccountInfo info)
        {
            info=new AccountInfo();
            ReturnCode=Prov.getAccount(puid,out info.isOwner, out info.isActive, out info.isLockedOut, out info.isVoiceBanned, out info.isNicknameBanned, out info.mustChangeXName, out info.isGeofenceExempt, out ErrorString);
            return ReturnCode;
        }

        public ulong    GetAccountEx(ulong puid, out AccountInfoEx info)
        {
            info=new AccountInfoEx();
            info.Puid = puid;
            ReturnCode=Prov.getAccountEx(puid,out info.OwnerPuid, out info.ResumeDate, out info.SuspensionLength, out info.VoiceResumeDate, out info.VoiceBanLength, out info.MustChangeXName, out info.AcceptedTOS, out info.CountryId, out info.isGeofenceExempt, out ErrorString);
            info.ErrorString = ErrorString;
            return ReturnCode;
        }

        public ConsoleApplications[] ConsoleApplicationsGetByGamerTag(string gamertag, string consoleId)
        {
            ReturnCode = xonline.common.service.HResult.S_OK;
            return Prov.ConsoleApplicationsGetByGamerTag(gamertag, consoleId);
        }

        public ConsoleApplications[] ConsoleApplicationsGetByUserPuid(Puid userPuid, string consoleId)
        {
            ReturnCode = xonline.common.service.HResult.S_OK;
            return Prov.ConsoleApplicationsGetByUserPuid(userPuid, consoleId);
        }

        public ConsoleApplications[] ConsoleApplicationsGetByConsoleId(string consoleId)
        {
            ReturnCode = xonline.common.service.HResult.S_OK;
            return Prov.ConsoleApplicationsGetByConsoleId(consoleId);
        }

        public ConsoleApplications ConsoleApplicationsGetByMachinePuid(Puid machinePuid)
        {
            ReturnCode = xonline.common.service.HResult.S_OK;
            return Prov.ConsoleApplicationsGetByMachinePuid(machinePuid);
        }

        public ulong    GetMachineAccountByConsoleId(ulong puid, string consoleId, out MachineAccountInfo info)
        {
            info = new MachineAccountInfo();
            ReturnCode=Prov.getMachineAccountByConsoleId(puid, consoleId, out info.isLockedOut, out ErrorString);
            info.ErrorString = ErrorString;
            return ReturnCode;
        }

        public ulong GetPassportMemberName(ulong puid, out string userPmn, out string parentPmn)
        {
            ReturnCode = Prov.getPassportMemberName(puid, out userPmn, out parentPmn, out ErrorString);
            return ReturnCode;
        }

        public ulong    ModifyAccount(ulong puid, AccountInfo info)
        {
            ReturnCode = Prov.modifyAccount(puid, info.isLockedOut, info.isVoiceBanned, info.isNicknameBanned, info.mustChangeXName, info.isGeofenceExempt, out ErrorString);
            return ReturnCode;
        }

        public ulong    BanAccount(ulong puid, AccountInfo info)
        {
            ReturnCode = Prov.banAccount(puid, info.isLockedOut, out ErrorString);
            return ReturnCode;
        }

        public ulong    SetUserMotto(ulong puid, string newMotto)
        {
            ReturnCode = Prov.SetUserMotto(puid, newMotto, out ErrorString);
            return ReturnCode;
        }

        public ulong    SetUserProfileItems(ulong puid, ProfileItem [] items)
        {
            ReturnCode = Prov.SetUserProfileItems(puid, items, out ErrorString);
            return ReturnCode;
        }

        public ulong    RemoveGamerPicture(ulong puid)
        {
            ReturnCode = Prov.RemoveGamerPicture(puid, out ErrorString);
            return ReturnCode;
        }

        public ulong    GetRelatedAccounts(ulong puid, out ulong []Accounts, out string []Names)
        {
            ReturnCode=Prov.getRelatedAccounts(puid, out Accounts, out Names, out ErrorString);
            return ReturnCode;
        }

        public uint     GetSubscriptionCodeStatus(
            string      Code,
            out bool    IsValid,
            out bool    IsUsed,
            out bool    UsedMaxTimes,
            out ulong   LastUser,
            out string  LastUserName,
            out DateTime LastUsage,
            out ulong   OfferID,
            out string  InstanceID)
        {
            ReturnCode=Prov.getSubscriptionCodeStatus(
                            Code,
                            out IsValid,
                            out IsUsed,
                            out UsedMaxTimes,
                            out LastUser,
                            out LastUserName,
                            out LastUsage,
                            out OfferID,
                            out InstanceID,
                            out ErrorString);
            return (uint)ReturnCode;
        }

        public uint GetXMLFromXName(string Name, out string userXML, out string error)
        {
            ReturnCode = Prov.GetXMLFromXName(Name, out userXML, out error);
            ErrorString = error;
            return (uint)ReturnCode;
        }

        public uint SwapUserWLID(   Puid xuid,
                                    string oldUserPassportName,
                                    string newUserPassportName,
                                    out string error)
        {
            ReturnCode = Prov.SwapUserWLID( xuid,
                                            oldUserPassportName,
                                            newUserPassportName,
                                            out error);
            ErrorString = error;
            return (uint)ReturnCode;
        }

        public uint SwapOwnerWLID(  Puid xuid,
                                    string oldOwnerPassportName,
                                    string newOwnerPassportName,
                                    out string error)
        {
            ReturnCode = Prov.SwapOwnerWLID(xuid,
                                            oldOwnerPassportName,
                                            newOwnerPassportName,
                                            out error);
            ErrorString = error;
            return (uint)ReturnCode;
        }

        public uint SwapUserDateOfBirth(Puid xuid,
                                        DateTime userDateOfBirth,
                                        out string error)
        {
            ReturnCode = Prov.SwapUserDateOfBirth(  xuid,
                                                    userDateOfBirth,
                                                    out error);
            ErrorString = error;
            return (uint)ReturnCode;
        }

        public uint GetFamilyMembersByGamertag(string gamertag, out FamilyMember[] familyMembers, out string errorString)
        {
            ReturnCode = xonline.common.service.HResult.S_OK;
            return Prov.GetFamilyMembersByGamertag(gamertag, out familyMembers, out errorString);
        }

        public uint GetFamilyMembersByPuid(ulong userPuid, out FamilyMember[] familyMembers, out string errorString)
        {
            ReturnCode = xonline.common.service.HResult.S_OK;
            return Prov.GetFamilyMembersByPuid(userPuid, out familyMembers, out errorString);
        }

        public uint FamilyHistoryGetByGamertag(string gamertag, out FamilyHistoryDetail[] details, out string errorString)
        {
            ReturnCode = xonline.common.service.HResult.S_OK;
            return Prov.FamilyHistoryGetByGamertag(gamertag, out details, out errorString);
        }

        public uint FamilyHistoryGetByPuid(ulong userPuid, out FamilyHistoryDetail[] details, out string errorString)
        {
            ReturnCode = xonline.common.service.HResult.S_OK;
            return Prov.FamilyHistoryGetByPuid(userPuid, out details, out errorString);
        }

        public uint SetFamilyGoldSeatExemptionByGamertag(string ownerGamertag, string dependentGamertag, out string errorString)
        {
            ReturnCode = xonline.common.service.HResult.S_OK;
            return Prov.SetFamilyGoldSeatExemptionByGamertag(ownerGamertag, dependentGamertag, out errorString);
        }

        public uint SetFamilyGoldSeatExemptionByPuid(ulong ownerPassportPuid, ulong dependentPuid, out string errorString)
        {
            ReturnCode = xonline.common.service.HResult.S_OK;
            return Prov.SetFamilyGoldSeatExemptionByPuid(ownerPassportPuid, dependentPuid, out errorString);
        }

        public uint SetFreeGamertagEligible(ulong userPuid, bool isEligible, out string errorString)
        {
            ReturnCode = xonline.common.service.HResult.S_OK;
            return Prov.SetFreeGamertagEligible(userPuid, isEligible, out errorString);
        }

        public SvcProviderWrapper() : this(Global.XEnv.GetVirtualInterface(VirtualInterface.xsuppapi))
        {
        }

        public SvcProviderWrapper(System.Net.IPEndPoint ServerEP)
        {
            ServicePointManager.DefaultConnectionLimit=220;
            Prov.Timeout=TimeOut;

            string ServerAddr = ServerEP.Address.ToString();
            if (ServerEP.Port != 80)
            {
                ServerAddr += ":" + ServerEP.Port;
            }

            Prov.Url="http://"+ServerAddr+"/xsuppapi/cxsuppapi.asmx";
        }

        public SvcProviderWrapper(LiveServer Server)
        {
            ServicePointManager.DefaultConnectionLimit=220;
            Prov.Timeout=TimeOut;
            Prov.Url="http://"+Server.IPToString()+"/xsuppapi/cxsuppapi.asmx";
//          Prov.Credentials=new NetworkCredential("xontest\\spsp_xbox_sp","4RtmmKw5sHcBgrFxrvA8Gc3vz4c");
        }
    }
}
