using System;
using System.Diagnostics;

namespace STF.common.config {
    internal partial class ConfigEvent {
        public enum Severity : uint {
            Info    = 0x40000000,
            Warning = 0x80000000,
            Error   = 0xC0000000
        }

        public static Severity SeverityFromId(ConfigEvent.Id eventId)
        {
            uint severity = ((uint) eventId) & 0xC0000000;
            Debug.Assert(severity != 0);
            return (Severity) severity;
        }

        public static ushort MessageFromId(ConfigEvent.Id eventId)
        {
            return (ushort) (((uint) eventId) & 0xFFFF);
        }
    }
}
