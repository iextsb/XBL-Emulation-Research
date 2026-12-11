using System;
using System.Collections.Generic;
using System.Text;
using System.Web;

using STF.common.config;
using STF.common.service;

namespace STF.common.feapp
{
    public abstract class FrontEndHandler<TRequest, TResponse> : IHttpHandler where TRequest  : XRLObject2, new()
                                                                              where TResponse : XRLObject2
    {
        #region Implementation of IHttpHandler

        /// <summary>
        /// Deserialize request and call the internal ProcessRequest method
        /// to get the returned resposne and HResult
        /// </summary>
        /// <param name="context">HttpContext from IIS</param>

        public void ProcessRequest(HttpContext context)
        {
            // make sure come in on one of the allowed interfaces

            FrontEndMapping mapping = FrontEndMapping.Get(context);
            XOService serviceId = mapping[CallSource.Check(mapping.Interfaces)];

            // if the interface has a service id,  then make sure
            // the caller has that service id in their auth  data

            if (serviceId != 0) {
                SGInfo.VerifyServiceId(serviceId);
            }

            // use the null constructor  to  instantiate  request

            TRequest  request  = new TRequest();
            TResponse response = null;

            // and then read the request buffer into  the request

            request.SchemaVersion = WireData.GetSchemaVersion(context.Request);
            request.ReadFromRequest(context.Request);

#if false
            // now authorize the request  against  the  attributes
            // defined for this request in the wiredata definition

            request.Authorize();
#endif           
            // call internal version for  the  deserialized  class.
            HResult hr = ProcessRequest(context, request, out response);

            // if we have response, set schema version and write it  out
            if (response != null) response.SchemaVersion = request.SchemaVersion;
            XRLUtil.SetXRLResponse(context.Response, serviceId, hr, response);
        }

        /// <summary>
        /// Implementation of IHttpHandler method. Pretty much every handler
        /// we have is reusable.  If  not,  concrete  classes  can  override.
        /// </summary>
        
        public virtual bool IsReusable
        {
            get { return true; }
        }

        #endregion

        #region Abstract methods

        /// <summary>
        /// Entry point where the real business logic of a process request  call
        /// is executed.   takes a request,  returns a response and  an  HResult.
        /// </summary>
        /// <param name="context">The HttpContext from the ASP.NET pipeline</param>
        /// <param name="request">The deserialized request object</param>
        /// <param name="request">The response object.  This can be returned as null.
        /// but it must have a type. If there is no response type, then use XRLObject2</param>
        /// <returns>An HResult.</returns>

        public abstract HResult ProcessRequest(HttpContext context, TRequest request, out TResponse response);

        #endregion
    }
}


