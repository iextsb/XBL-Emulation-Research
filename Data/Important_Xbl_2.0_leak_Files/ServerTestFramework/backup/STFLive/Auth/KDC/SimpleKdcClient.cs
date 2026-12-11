using ServerTestFramework.LiveService.Auth.Asn;

namespace ServerTestFramework.LiveService.Auth
{
    /// <summary> Allows you to set a few basic properties then perform all the steps needed to get an Xkdc ticket without knowing how the KDC works. </summary>
    public class SimpleKdcClient
    {
        //Input:
        public KdcUser []Users=null; //This may be set with up to 4 users to authenticate.
        public System.Nullable<uint> TitleID; //Title id to get a ticket for.  If not set, the platform's dash title will be used.
        public uint []Services=null; //List of services to request.  If null, autodiscover (or some defaults in the case of xbox1) will be used.

        //Input/Output:
        public XmacsGenericReplyOutput Machine=null; //If set, this existing machine will be authenticated, rather than creating a new machine.  If a new machine is created this will be set.

        //Output:
        public XkdcGenericReplyOutput []XkdcOutputs; //Tickets, keys, and other information back from the xkdc for each site.

        //Whether to throw an exception if an xkdc reply is not a kerberos error, but the overall hr result from the xbox preauth indicates failure.
        public bool XkdcThrowOnOverallHRFailure=true;

        // --

        protected KdcClient kdc;

        //
        public SimpleKdcClient(AuthContext.ClientTypes initialClientType)
        {
            kdc=new KdcClient(initialClientType);
        }

        /// <summary> Creates a machine account with xmacs, authenticates all users and the machine with askdc, then gets one or more tickets from the xkdc. </summary>
        public void Execute()
        {
            //clear anything old and set client settings
            kdc.ClearXmacs();
            kdc.ClearAskdc();
            kdc.ClearXkdc();
            XkdcOutputs=null;

            kdc.XkdcThrowOnOverallHRFailure=XkdcThrowOnOverallHRFailure;

            //do xmacs
            if (Machine==null)
            {
                kdc.ExecuteXmacs(true);
                Machine=kdc.XmacsOutput;
            }
            else
            {
                kdc.XmacsOutput=Machine;
            }

            //do askdc
            if (Users!=null && Users.Length>0)
            {
                if (Users.Length<=4)
                {
                    foreach (KdcUser user in Users)
                    {
                        kdc.CreateAskdcUserRequest(user);
                        kdc.ExecuteAskdc(true);
                    }
                }
                else //(Users.Length>4)
                {
                    throw new KdcClientException("Only 4 users may be authenticated.");
                }
            }

            kdc.CreateAskdcMachineRequest();
            kdc.ExecuteAskdc(true);

            //do xkdc
            kdc.CreateXkdcRequest();

            if (TitleID!=null)
            {
                kdc.XkdcRequest.Input.TitleID=(uint)TitleID;
            }

            if (Services!=null)
            {
                kdc.XkdcRequest.Input.AutoDiscoverServices=0;
                kdc.XkdcRequest.Input.Services=Services;
            }

            System.Collections.Generic.List<XkdcGenericReplyOutput> xkdcOut=new System.Collections.Generic.List<XkdcGenericReplyOutput>();
            kdc.ExecuteXkdc(true);
            xkdcOut.Add(kdc.XkdcOutput);

            while (kdc.XkdcResultHasMoreSites())
            {
                kdc.SetXkdcRequestForNextSite();
                kdc.ExecuteXkdc(true);
                xkdcOut.Add(kdc.XkdcOutput);
            }

            XkdcOutputs=xkdcOut.ToArray();
        }
    };
}
