using System;
using System.Collections.Generic;
using System.Text;
using ServerTestFramework.STFTools.ConfigFiles;

namespace ServerTestFramework.STFTools
{
    public partial class XLASTFactory
    {
        public PresenceMode AddPresence(XboxLiveSubmissionProject xlast)
        {
            PresenceMode newMode = new PresenceMode();

            newMode.clsid = PresenceModeCLSID;
            newMode.contextValue = xlast.GameConfigProject.Presence.nextContextValue;
            newMode.friendlyName = "RichPresenceString" + newMode.contextValue.ToString("d3");
            newMode.stringId = AddString(xlast, newMode.friendlyName + " String.");
            xlast.GameConfigProject.Presence.Add(newMode);
            xlast.GameConfigProject.Presence.nextContextValue++;
            return newMode;
        }

        private void CreatePresence(XboxLiveSubmissionProject xlast)
        {
            xlast.GameConfigProject.Presence.clsid = PresenceCLSID;
            xlast.GameConfigProject.Presence.nextContextValue = 0;

            // XLAST files without at least one Presence mode are invalid, so add one.
            AddPresence(xlast);
        }
    }
}
