//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// TestConnection.cs
//
// Implementation of TestConnection SOAP API for XMachine FD
//
// Jan-13-2011 - Initial Revision
//

using System;
using System.Web.Services;

namespace xonline.server.xmachine.fd
{
    public partial class XMachine
    {
        [WebMethod]
        public string TestConnection(string inputMessage)
        {
            return inputMessage;
        }
    }
}

