using System;
using System.ServiceModel;

using Microsoft.XboxLive.Auth.Policy;

namespace xonline.xuser.contract
{   
    [ServiceContract(Name = "IXUser", Namespace = "http://xonline.xuser.V1")]
    public interface IXUser
    {
        [OperationContract(Name = "MachineGet")]
        UserMachine[] MachineGet(ulong userPuid, ulong? machinePuid, string friendlyName, DateTime? since);

        [OperationContract(Name = "MachineTrustLevelSet")]
        [ServiceKnownType(typeof(MachineTrustLevel))]
        void MachineTrustLevelSet(ulong userPuid, ulong machinePuid, MachineTrustLevel trustLevel);

        [OperationContract(Name = "MachineFriendlyNameSet")]
        void MachineFriendlyNameSet(ulong userPuid, ulong machinePuid, string friendlyName);

        [OperationContract(Name = "UserKeyGet")]
        UserKey UserKeyGet(ulong userPuid);

        [OperationContract(Name = "UserKeyReset")]
        UserKey UserKeyReset(ulong userPuid);

        [OperationContract(Name = "GamertagHistoryGetByGamertag")]
        GamertagHistory GamertagHistoryGetByGamertag(string gamertag, DateTime? since, bool details);

        [OperationContract(Name = "GamertagHistoryGetByUserPuid")]
        GamertagHistory GamertagHistoryGetByUserPuid(ulong userPuid, ulong? machinePuid, DateTime? since, bool details);

        [OperationContract(Name = "PassportHistoryGet")]
        PassportHistory PassportHistoryGet(ulong userPuid, ulong? machinePuid, DateTime? since, bool details);

        [OperationContract(Name = "RecoveryHistoryGet")]
        RecoveryHistory RecoveryHistoryGet(ulong userPuid, ulong? machinePuid, DateTime? since, bool details);
        
        [OperationContract(Name = "GamertagHistoryLog")]
        void GamertagHistoryLog(GamertagHistoryDetails gthd);
        
        [OperationContract(Name = "PassportHistoryLog")]
        void PassportHistoryLog(PassportHistoryDetails phd);

        [OperationContract(Name = "RecoveryHistoryLog")]
        void RecoveryHistoryLog(RecoveryHistoryDetails rhd);
    }
}

