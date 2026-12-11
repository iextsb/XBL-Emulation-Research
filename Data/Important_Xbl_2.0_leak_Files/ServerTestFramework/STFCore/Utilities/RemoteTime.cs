using System;
using System.Management;

namespace ServerTestFramework.Utilities
{
	public class RemoteTime
	{
        public static DateTime GetRemoteDateTime(string remoteName)
        {
            ConnectionOptions           cOptions = new ConnectionOptions();
            ManagementScope             mScope = new ManagementScope("\\\\" + remoteName + "\\root\\cimv2", cOptions);
            ObjectQuery                 oQuery = new SelectQuery("Win32_UTCTime");
            ManagementObjectSearcher    moSearcher = new ManagementObjectSearcher(mScope, oQuery);
            ManagementObjectCollection  moCollection = moSearcher.Get();
            ManagementBaseObject[]      mbObject = new ManagementBaseObject[1];

            moCollection.CopyTo(mbObject, 0);

            DateTime                    dt = new DateTime((int) Convert.ToUInt32(mbObject[0]["year"]), (int) Convert.ToUInt32(mbObject[0]["month"]), (int) Convert.ToUInt32(mbObject[0]["day"]), (int) Convert.ToUInt32(mbObject[0]["hour"]), (int) Convert.ToUInt32(mbObject[0]["minute"]), (int) Convert.ToUInt32(mbObject[0]["second"]));

            return dt;
        }
    }
}
