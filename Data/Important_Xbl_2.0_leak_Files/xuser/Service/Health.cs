using System;
using System.IO;
using System.Text;
using System.Web;
using System.Web.Caching;
using System.Diagnostics;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

using xonline.common.config;
using xonline.common.service;
using xonline.common.mgmt;

using xonline.common.health;

namespace xonline.xuser.service
{

    public class XUserHealthRequest : BaseHealthRequest
    {
       public override void ProcessRequest( HttpContext ctx )
       {
           if (!IsHealthInitialized)
           {
             Management.Init();

             IsHealthInitialized = true;
           }

           base.ProcessRequest( ctx );

       }
      
       private bool IsHealthInitialized = false;
    }

}

