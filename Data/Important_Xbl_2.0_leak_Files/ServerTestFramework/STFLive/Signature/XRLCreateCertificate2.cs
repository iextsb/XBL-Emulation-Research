using System;
using System.Collections.Generic;
using System.Text;
using xonline.common.protocol;
using xonline.common.config;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.LiveService.FakeSG;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Signature
{
    public class XRLCreateCertificate2 : XRLPayload<CreateCertificate2Request, CreateCertificate2Response>
    {
        private XmacsClient client;
        /// <summary>
        /// The client which represents the machine making the request
        /// </summary>
        public XmacsClient Client
        {
            get { return client; }
            set { client = value; }
        }

        private ConsoleCertificate consoleCert;
        /// <summary>
        /// The console certificate used for the request
        /// </summary>
        public ConsoleCertificate ConsoleCert
        {
            get { return consoleCert; }
            set { consoleCert = value; }
        }

        /// <summary>
        /// The AppId used in the request
        /// </summary>
        public String AppId
        {
            get { return Request.appId; }
            set { Request.appId = value; }
        }

        /// <summary>
        /// A convenience accessor for the console id used
        /// </summary>
        public String ConsoleId
        {
            get
            {
                if (client == null)
                {
                    return String.Empty;
                }

                return client.ConsoleId;
            }
        }

        public XRLCreateCertificate2()
        {
            consoleCert = new ConsoleCertificate();
        }

        /// <summary>
        /// Initialize the request with the default client type (Xenon).
        /// This sets up the console certificate into a know state, and
        /// initalizes a client for the request
        /// </summary>
        public void Initialize()
        {
            Initialize(AuthContext.ClientTypes.Xenon);
        }

        /// <summary>
        /// Initialize the request with a given client type.  Sets up the 
        /// console certificate into a know state, and initializes a client
        /// for the request.
        /// </summary>
        /// <param name="clientType">The type of client to create</param>
        public void Initialize(AuthContext.ClientTypes clientType)
        {
            // Initialize the console certificate
            consoleCert.Initialize();

            // Then create a client, sign them in, and set the console id on 
            // the certiicate
            client = new XmacsClient(new AuthContext(clientType));
            client.SignInXmacs();

            this.ConsoleCert.SetConsoleIdFromGamertag("XE." + client.ConsoleId);
        }

        /// <summary>
        /// Initialize the CreateCertificate2 request with a client of the given type and 
        /// preform the request
        /// </summary>
        /// <param name="clientType">The client type to generate</param>
        /// <returns>True if the request was successful, false otherwise</returns>
        public bool Execute(AuthContext.ClientTypes clientType)
        {
            Initialize(clientType);

            return Execute(true);
        }

        /// <summary>
        /// Execute CreateCertificate2 and fill out the request with the available information
        /// </summary>
        /// <param name="signCertificate">If true, the certificate will be resigned before being sent</param>
        /// <returns>True if the request was successful, false otherwise</returns>
        public bool Execute(bool signCertificate)
        {
            if (signCertificate)
            {
                consoleCert.Sign();
            }

            // Get the raw cert
            Byte[] rawCert = (Byte[])this.consoleCert;
            // And chop off the signature
            Array.Resize(ref rawCert, rawCert.Length - ConsoleCertificate.CONSOLE_CERTIFICATE_SIGNATURE_SIZE);

            this.Request.ConsoleCertificate = rawCert;
            this.Request.Signature = this.consoleCert.Signature;

            this.Request.appId = "generic_ssl";

            return Execute();
        }

        /// <summary>
        /// Execute the CreateCertificate2 request.  This method should only be called
        /// if the request is already fully  created.  This does not setup any  values 
        /// on the request object before submitting it.  The SGInfo will be initalized 
        /// if AutoSGInfo is set to true.
        /// </summary>
        /// <returns>True if the request was successful, false otherwise</returns>
        public override bool Execute()
        {
            return base.Execute(Global.XEnv.GetVirtualInterface(Interface.xsig));
        }

        /// <summary>
        /// Populate the SGInfo slot with the appropriate information from the request
        /// </summary>
        /// <param name="slot">The slot to populate</param>
        public override void PopulateSlot(ref CSGInfo slot)
        {
            // If a client has been created, then populate the slot info appropriately
            if (client != null)
            {
                slot.machinePuid = client.MachinePuid;
                slot.SetClientType(CSGInfo.ClientInfo.ToClientType(slot.machinePuid));
            }

            base.PopulateSlot(ref slot);
        }

        /// <summary>
        /// Sets the appropriate services on the request.  For this request we only 
        /// need the Signature service.
        /// </summary>
        protected override void SetServices()
        {
            Slot.ClearServices();
            Slot.AddService(XOService.Signature_Server);
        }
    }
}
