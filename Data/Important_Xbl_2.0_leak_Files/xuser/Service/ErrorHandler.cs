using System;
using System.Collections.ObjectModel;
using System.ServiceModel;
using System.ServiceModel.Channels;
using System.ServiceModel.Description;
using System.ServiceModel.Dispatcher;
using System.ServiceModel.Web;

using xonline.common.exceptions;
using xonline.common.service;

namespace xonline.xuser.service
{
    public class ErrorHandler : IServiceBehavior, IErrorHandler
    {
        public ErrorHandler()
        {
        }

        public void AddBindingParameters(ServiceDescription serviceDescription, ServiceHostBase serviceHostBase, Collection<ServiceEndpoint> endpoints, BindingParameterCollection bindingParameters)
        {
        }

        public void ApplyDispatchBehavior(ServiceDescription serviceDescription, ServiceHostBase serviceHostBase)
        {
            IErrorHandler errorHandler = new ErrorHandler();

            foreach (ChannelDispatcherBase channelDispatcherBase in serviceHostBase.ChannelDispatchers)
            {
                ChannelDispatcher channelDispatcher = channelDispatcherBase as ChannelDispatcher;
                channelDispatcher.ErrorHandlers.Add(errorHandler);
            }
        }

        public void Validate(ServiceDescription serviceDescription, ServiceHostBase serviceHostBase)
        {
        }

        public bool HandleError(Exception e)
        {
            return true;
        }

        public void ProvideFault(Exception e, MessageVersion version, ref Message fault)
        {
            WebOperationContext webOperationContext = WebOperationContext.Current;

            if (webOperationContext != null)
            {
                HResult hr = XblException.GetHResult(e);
                webOperationContext.OutgoingResponse.Headers.Add("X-Err", hr.ToString());
            }
        }
    }

}

