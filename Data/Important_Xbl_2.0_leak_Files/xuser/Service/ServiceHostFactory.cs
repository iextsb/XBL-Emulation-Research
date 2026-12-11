using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;

using System.ServiceModel;
using System.ServiceModel.Activation;
using System.ServiceModel.Web;

using xonline.common.config;
using xonline.common.installer;
using xonline.common.service;
using xonline.common.mgmt;

[assembly: XomIisInstallerAttribute(Interface.xuser_int)]
[assembly: ConfigAttribute(Component.xuser)]

namespace xonline.xuser.service
{
    /// <summary>
    /// This is the class that hooks into the service host initialization performed by IIS. It 
    /// adds event handlers for the state transition events and is the place where you can put 
    /// init code. XUser.svc sets its ServiceHost object's factory property to this one.
    /// </summary>
    public class ServiceHostFactory : ServiceHostFactoryBase
    {
        public override System.ServiceModel.ServiceHostBase CreateServiceHost(string constructorString, Uri[] baseAddresses)
        {
            ServiceHost host = new ServiceHost(typeof(XUser), baseAddresses);

            host.Description.Behaviors.Add(new ErrorHandler());
            host.Description.Behaviors.Add(new CounterServiceBehavior());

            host.Opening += new EventHandler(ServiceHost_Opening);
            host.Opened += new EventHandler(ServiceHost_Opened);
            host.Closing += new EventHandler(ServiceHost_Closing);
            host.Closed += new EventHandler(ServiceHost_Closed);
            host.Faulted += new EventHandler(ServiceHost_Faulted);
            host.UnknownMessageReceived += new EventHandler<UnknownMessageReceivedEventArgs>(ServiceHost_UnknownMessageReceived);

            return host;
        }

        void ServiceHost_Opening(object sender, EventArgs e)
        {
        }

        void ServiceHost_Opened(object sender, EventArgs e)
        {
            EventBuilder.ShowSGInfo = false;
            Management.Init();
            Logging.Init();
        }

        void ServiceHost_Closing(object sender, EventArgs e)
        {
        }

        void ServiceHost_Closed(object sender, EventArgs e)
        {
        }

        void ServiceHost_Faulted(object sender, EventArgs e)
        {
        }

        void ServiceHost_UnknownMessageReceived(object sender, UnknownMessageReceivedEventArgs e)
        {
        }
    }
}
