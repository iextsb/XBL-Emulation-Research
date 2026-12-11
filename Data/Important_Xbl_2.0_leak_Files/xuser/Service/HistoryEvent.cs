using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

using xonline.common.service;
using xonline.common.mgmt;
using CORE = xonline.core.history;

using xonline.xuser.contract;

namespace xonline.xuser.service
{
    public class HistoryEvent
    {
        private XEvent.Id _eventId;
        private Puid      _userPuid;

        private HistoryDetails[] _userHistoryDetails;
        private Dictionary<Puid?, UserMachineHistoryDetails> _machineHistoryDetails;

        public HistoryEvent(
            XEvent.Id                                   eventId,
            Puid                                        userPuid,
            HistoryDetails[]                            userHistoryDetails,
            Dictionary<Puid?, UserMachineHistoryDetails> machineHistoryDetails
        )
        {
            _eventId               = eventId;
            _userPuid              = userPuid;
            _userHistoryDetails    = userHistoryDetails;
            _machineHistoryDetails = machineHistoryDetails;
        }

        public XEvent.Id EventId {
            get { return _eventId; }
        }

        public Puid UserPuid {
            get { return _userPuid; }
        }

        public Puid? MachinePuid {
            get {
                return _userHistoryDetails[0].MachinePuid;
            }
        }

        public DateTime Timestamp {
            get {
                if (_userHistoryDetails == null) return new DateTime(2002, 11, 22);
                return _userHistoryDetails[_userHistoryDetails.Length - 1].Timestamp;
            }
        }

        public int DaysSeen {
            get {
                int daysSeen = int.MaxValue;

                foreach (HistoryDetails userHistoryDetail in _userHistoryDetails) {
                    ulong machinePuid = (ulong)(userHistoryDetail.MachinePuid ?? 0);
                    int currentDaysSeen = _machineHistoryDetails.ContainsKey(machinePuid) ? _machineHistoryDetails[machinePuid].DaysSeenBefore(userHistoryDetail.Timestamp) : 0;
                    if (currentDaysSeen < daysSeen) daysSeen = currentDaysSeen;
                }

                return daysSeen;
            }
        }

        public void Log()
        {
            Xom.NtEvent(_eventId, ToString());
        }


        public override string ToString()
        {
            string eventString;
            StringBuilder stringBuilder = new StringBuilder();

            switch (_eventId) {
                case XEvent.Id.ACCOUNTS_HIJACKING_WARNING: eventString = "Possible hijacking of"; break;
                case XEvent.Id.ACCOUNTS_HIJACKING_ERROR:   eventString = "Probable hijacking of"; break;
                default:                                   eventString = "Unknown event for";     break;
            }

            stringBuilder.AppendFormat("{0} userPuid {1}, {2} record(s) follow", eventString, _userPuid, _userHistoryDetails.Length);
            stringBuilder.AppendLine();

            foreach (HistoryDetails historyDetail in _userHistoryDetails)
            {
                string ipAddress = historyDetail.IpAddress ?? "             ";
                Puid machinePuid = (Puid) (historyDetail.MachinePuid ?? 0);

                int daysSeen = _machineHistoryDetails.ContainsKey(machinePuid) ?
                    _machineHistoryDetails[machinePuid].DaysSeenBefore(historyDetail.Timestamp) : 0;

                switch ((CORE.HistoryReason)historyDetail.Reason)
                {
                    case CORE.HistoryReason.RecoverAccount:         eventString = "Recovery"; break;
                    case CORE.HistoryReason.PurchaseGamertag:       eventString = "Gamertag"; break;
                    case CORE.HistoryReason.SwitchUserPassport:     eventString = "Passport"; break;
                    case CORE.HistoryReason.PassportChangePassword: eventString = "Password"; break;
                    default:                                        eventString = "Unknown "; break;
                }

                stringBuilder.AppendFormat(
                    "    {0} : {1}, machinePuid {2}, ipAddress {3}, daysSeen {4}",
                    historyDetail.Timestamp.ToString("yyyy/MM/dd HH:mm:ss.fff"),
                    eventString, machinePuid, ipAddress, daysSeen
                );

                stringBuilder.AppendLine();
            }

            return stringBuilder.ToString();
        }
    }
}

