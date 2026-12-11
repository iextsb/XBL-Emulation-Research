// 
// HttpContextAdapter.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Provides a wrapper around either an IIS HttpContext or an HttpListener 
// HttpListenerContext.
// 
// Author: kgoodier 5/2010
//

using System;
using System.IO;
using System.Text;
using System.Web;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Xml;
using System.Xml.Serialization;
using System.Net;
using System.Security.Principal;

// WCF
using System.ServiceModel;
using System.ServiceModel.Channels;


namespace xonline.common.service
{

// --------------------------------------------------------------------------------------
// HttpContextAdapter
//
// Provides a common interface in front of HttpContext and HttpListenerContext objects.  
// This is the bare set of what we need at the moment; please add more as needed.
// --------------------------------------------------------------------------------------
public class HttpContextAdapter : IDisposable
{
    public IHttpRequestAdapter      Request { get; private set; }
    public IHttpResponseAdapter     Response { get; private set; }
    public IDictionary              Items { get; private set; }
    private object                  OriginalContext { get; set; }

    public HttpContextAdapter(HttpContext iisCtx)
    {
        OriginalContext = iisCtx;
        Request = new IisRequestAdapter(iisCtx);
        Response = new IisResponseAdapter(iisCtx);
        Items = iisCtx.Items;
        Current = this;
    }

    public HttpContextAdapter(HttpListenerContext hlCtx)
    {
        OriginalContext = hlCtx;
        Request = new HttpListenerRequestAdapter(hlCtx);
        Response = new HttpListenerResponseAdapter(hlCtx);
        Items = new Hashtable();
        Current = this;
    }

    public HttpContextAdapter(OperationContext opCtx)
    {
        // Note the Wcf adapters are not fully implemented, in particular the Response 
        // interface. We're mostly using it as a bridge to the http headers and remote 
        // endpoint.
        OriginalContext = opCtx;
        Request = new WcfRequestAdapter(opCtx);
        Response = new WcfResponseAdapter(opCtx);
        Items = new Hashtable();
        Current = this;
    }

    public void Dispose()
    {
        Request.Dispose();
        Response.Dispose();
        Request = null;
        Response = null;
        Items = null;
        OriginalContext = null;

        if (_Current == this)
        {
            _Current = null;
        }
    }

    [ThreadStatic]
    private static HttpContextAdapter _Current;

    /// <summary>
    /// Get the current HttpContextAdapter automatically if you are using ASP.Net or
    /// WCF. Does not work for HttpListener.
    /// </summary>
    public static HttpContextAdapter Current
    {
        get
        {
            if (HttpContext.Current != null)
            {
                if (_Current == null || HttpContext.Current != _Current.OriginalContext)
                {
                    _Current = new HttpContextAdapter(HttpContext.Current);
                }
            }
            else if (OperationContext.Current != null)
            {
                if (_Current == null || OperationContext.Current != _Current.OriginalContext)
                {
                    _Current = new HttpContextAdapter(OperationContext.Current);
                }
            }
            return _Current;
        }
        set
        {
            _Current = value;
        }
    }

    // @@@ TODO: add a Current property that is thread static, and is reset upon the start
    // and end of every request. Tricky.

    #region Interfaces

    // {{{ Interfaces 

// --------------------------------------------------------------------------------------
// IHttpRequestAdapter
//
// Provides a common interface in front of HttpRequest and HttpListenerRequest objects.  
// --------------------------------------------------------------------------------------
public interface IHttpRequestAdapter : IDisposable
{
    Uri                 Url { get; }
    string              HttpMethod { get; }
    long                ContentLength { get; }
    IPEndPoint          LocalEP { get; }
    IPEndPoint          RemoteEP { get; }
    NameValueCollection Headers { get; }
    NameValueCollection QueryString { get; }

    Stream              InputStream { get; }
}

// --------------------------------------------------------------------------------------
// IHttpResponseAdapter
//
// Provides a common interface in front of HttpResponse and HttpListenerResponse objects.  
// --------------------------------------------------------------------------------------
public interface IHttpResponseAdapter : IDisposable
{
    // Response
    int                 StatusCode { get; set; }
    string              ContentType { get; set; }
    TextWriter          Output { get; }

    void BinaryWrite(byte[] data);

}

// interfaces }}}

    #endregion

    #region IIS Request/Response Adapters
// {{{ IIS Request / Response adapters

// --------------------------------------------------------------------------------------
// IisRequestAdapter
// --------------------------------------------------------------------------------------
private class IisRequestAdapter : IHttpRequestAdapter
{
    private HttpRequest _req;

    public IisRequestAdapter(HttpContext ctx)
    {
        _req = ctx.Request;
    }

    public void Dispose()
    {
        // nothing to do
    }

    public Uri Url 
    { 
        get 
        {
            return _req.Url;
        }
    }

    public string HttpMethod 
    { 
        get
        {
            return _req.HttpMethod;
        }
    }

    public long ContentLength 
    { 
        get
        {
            return (long)_req.ContentLength;
        }
    }

    public IPEndPoint LocalEP 
    { 
        get
        {
            int localPort;

            // Helper from xrlscan
            string serverPort = _req.Headers[XHttpHdr.SERVERPORT];
            if (serverPort != null)
            {
                // Strangely, while the REMOTE_PORT server variable returns the port in network
                // order, so we have to byte swap it, the SERVER_PORT server variable returns
                // the port in host order, so no byte swap is required. Very confusing.
                localPort = (int)Convert.ToUInt16(serverPort);
            }
            else
            {
                localPort = (int)(_req.Url.Port);
            }

            // kgoodier: I cannot find a way to get the local IP in IIS/ASP.NET. That's 
            // ok, since our code only ever needs the local port anyway.  
            //
            // _req.ServerVariables["SERVER_NAME"]
            // - returns "The server's host name, DNS alias, or IP address as it would 
            // appear in self-referencing URLs."
            return new IPEndPoint(IPAddress.Loopback, localPort);
        }
    }

    public IPEndPoint RemoteEP 
    { 
        get
        {
            IPAddress srcIP;
            int srcPort;
            string sgIPPort = _req.Headers[XHttpHdr.SGIPPORT];
            if (sgIPPort != null)
            {
                // Header added by xrlscan/udpadapter
                int colon = sgIPPort.IndexOf(':');
                if (colon > -1)
                {
                    srcIP = IPAddress.Parse(sgIPPort.Substring(0,colon));
                    srcPort = (int)Convert.ToUInt16(sgIPPort.Substring(colon + 1));
                    return new IPEndPoint(srcIP, srcPort);
                }
            }
            srcIP = IPAddress.Parse(_req.UserHostAddress);
            srcPort = (int)Convert.ToUInt16(_req.ServerVariables.Get("REMOTE_PORT"));
            return new IPEndPoint(srcIP, srcPort);
        }
    }

    public NameValueCollection Headers 
    { 
        get
        {
            return _req.Headers;
        }
    }

    public NameValueCollection QueryString
    {
        get 
        {
            return _req.QueryString;
        }
    }

    public Stream InputStream 
    { 
        get
        {
            return _req.InputStream;
        }
    }

}

// --------------------------------------------------------------------------------------
// IisResponseAdapter
// --------------------------------------------------------------------------------------
private class IisResponseAdapter : IHttpResponseAdapter
{
    private HttpResponse _resp;

    public IisResponseAdapter(HttpContext ctx)
    {
        _resp = ctx.Response;
    }

    public void Dispose()
    {
        // nothing to do
    }

    public int StatusCode
    {
        get { return _resp.StatusCode; }
        set { _resp.StatusCode = value; }
    }

    public string ContentType
    {
        get { return _resp.ContentType; }
        set { _resp.ContentType = value; }
    }

    public TextWriter Output
    {
        get { return _resp.Output; }
    }

    public void BinaryWrite(byte[] data)
    {
        if (data != null)
        {
            // We want to avoid the use of _resp.BinaryWrite since that isn't 
            // allowed by .Net for local instances of HttpContext (i.e., ones constructed 
            // by the tests). So we'll work around it by converting our bytes to UTF8 
            // characters and writing those.
            
            int count = data.Length;
            char[] charData = new char[count];
            MemoryStream ms = new MemoryStream(data, 0, count);
            StreamReader sr = new StreamReader(ms, Encoding.UTF8, true);

            // Read all characters at once. Not ideal, but our stylesheets won't ever be 
            // *that* large. Some notes from Ian:
            //
            // note that according to 
            // http://msdn.microsoft.com/en-us/library/9kstw824(VS.80).aspx there is room 
            // for a performance improvement here by:
            //  1. specifying the size of the internal buffer in the Streamreader 
            //  constructor to some desired block size
            //  2. locking the output charData array to the same size as that internal 
            //  buffer and 
            //  3. repeatedly reading slightly fewer characters than will fit into that 
            //  destination array and writing the data to the response stream in multiple 
            //  passes until all the characters have been read from the StreamReader

            // read out up to count chars (the number of chars cannot exceed count since 
            // chars are at least 1 byte each)
            int charsRead = sr.Read(charData, 0, count);

            // write the retrieved chars out to the resopnse stream, using the real number 
            // of chars found in the UTF-8 stream rather than the number of bytes passed 
            // in initially. This avoid use of the HttpResponse.OutputStream (instead uses 
            // the Writer), and thus no exception for our tests.
            _resp.Write(charData, 0, charsRead);
        }
    }


}

// IIS }}}

    #endregion

    #region HttpListener Request/Response Adapters
// {{{ HttpListener Request / Response adapters

// --------------------------------------------------------------------------------------
// HttpListenerRequestAdapter
// --------------------------------------------------------------------------------------
private class HttpListenerRequestAdapter : IHttpRequestAdapter
{
    private HttpListenerRequest _req;
    private MemoryStream        _OutputStorage;

    public HttpListenerRequestAdapter(HttpListenerContext ctx)
    {
        _req = ctx.Request;
        _OutputStorage = new MemoryStream();
    }

    public void Dispose()
    {
    }

    public Uri Url 
    { 
        get 
        {
            return _req.Url;
        }
    }

    public string HttpMethod 
    { 
        get
        {
            return _req.HttpMethod;
        }
    }

    public long ContentLength 
    { 
        get
        {
            return _req.ContentLength64;
        }
    }

    public IPEndPoint LocalEP 
    { 
        get
        {
            return _req.LocalEndPoint;
        }
    }

    public IPEndPoint RemoteEP 
    { 
        get
        {
            return _req.RemoteEndPoint;
        }
    }

    public NameValueCollection Headers 
    { 
        get
        {
            return _req.Headers;
        }
    }

    public NameValueCollection QueryString
    {
        get 
        {
            return _req.QueryString;
        }
    }

    public Stream InputStream 
    { 
        get
        {
            return _req.InputStream;
        }
    }
}

// --------------------------------------------------------------------------------------
// HttpListenerResponseAdapter
// --------------------------------------------------------------------------------------
private class HttpListenerResponseAdapter : IHttpResponseAdapter
{
    private HttpListenerResponse _resp;
    private MemoryStream         _OutputStorage;

    public HttpListenerResponseAdapter(HttpListenerContext ctx)
    {
        _resp = ctx.Response;
        _OutputStorage = new MemoryStream();
    }

    public void Dispose()
    {
        CloseOutput();
    }

    public int StatusCode
    {
        get { return _resp.StatusCode; }
        set { _resp.StatusCode = value; }
    }

    public string ContentType
    {
        get { return _resp.ContentType; }
        set { _resp.ContentType = value; }
    }

    public TextWriter Output
    {
        get { return new StreamWriter(_OutputStorage); }  //return new StreamWriter(_resp.OutputStream); }
    }

    public void BinaryWrite(byte[] data)
    {
        if (data != null)
        {
            //_resp.OutputStream.Write(data, 0, data.Length);
            BinaryWriter bw = new BinaryWriter(_OutputStorage);
            bw.Write(data);
        }
    }

    // Extra method for annoying outputstream cleanup
    private void CloseOutput()
    {
        byte[] data = _OutputStorage.GetBuffer();
        long dataLength = _OutputStorage.Length;
        // data.Length is probably larger than _OutputStorage.Length, fyi. It represents 
        // the total buffer size.

        _resp.ContentLength64 = dataLength;
        _resp.OutputStream.Write(data, 0, (int)dataLength);
        _resp.OutputStream.Close();
    }

}

    // HttpListener }}}

    #endregion

    #region WCF Request/Response Adapters
// {{{ WCF Request/Response adapters

// --------------------------------------------------------------------------------------
// WcfRequestAdapter
// --------------------------------------------------------------------------------------
private class WcfRequestAdapter : IHttpRequestAdapter
{
    private OperationContext                _ctx;
    private RemoteEndpointMessageProperty   _endpointProperty;
    private HttpRequestMessageProperty      _httpRequestProperty;

    public WcfRequestAdapter(OperationContext ctx)
    {
        _ctx = ctx;
        if (ctx != null)
        {
            MessageProperties messageProperties = ctx.IncomingMessageProperties;
            _endpointProperty = (RemoteEndpointMessageProperty)messageProperties[RemoteEndpointMessageProperty.Name];
            _httpRequestProperty = (HttpRequestMessageProperty)messageProperties[HttpRequestMessageProperty.Name];
        }
    }

    public void Dispose()
    {
    }

    public Uri Url
    {
        get
        {
            return _ctx.IncomingMessageHeaders.To;
        }
    }

    public string HttpMethod
    {
        get
        {
            return _httpRequestProperty.Method;
        }
    }

    public long ContentLength
    {
        get
        {
            throw new NotImplementedException();
        }
    }

    public IPEndPoint LocalEP
    {
        get
        {
            throw new NotImplementedException();
        }
    }

    public IPEndPoint RemoteEP
    {
        get
        {
            return new IPEndPoint(IPAddress.Parse(_endpointProperty.Address), _endpointProperty.Port);
        }
    }

    public NameValueCollection Headers
    {
        get
        {
            return _httpRequestProperty.Headers;
        }
    }

    public NameValueCollection QueryString
    {
        get
        {
            return HttpUtility.ParseQueryString(_httpRequestProperty.QueryString);
        }
    }

    public Stream InputStream
    {
        get
        {
            throw new NotImplementedException();
        }
    }
}

// --------------------------------------------------------------------------------------
// WcfResponseAdapter
// --------------------------------------------------------------------------------------
private class WcfResponseAdapter : IHttpResponseAdapter
{
    private OperationContext    _ctx;

    public WcfResponseAdapter(OperationContext ctx)
    {
        _ctx = ctx;
    }

    public void Dispose()
    {
    }

    public int StatusCode
    {
        get { throw new NotImplementedException(); }
        set { throw new NotImplementedException(); }
    }

    public string ContentType
    {
        get { throw new NotImplementedException(); }
        set { throw new NotImplementedException(); }
    }

    public TextWriter Output
    {
        get { throw new NotImplementedException(); }
    }

    public void BinaryWrite(byte[] data)
    {
        throw new NotImplementedException();
    }
}

    // Wcf }}}

#endregion

}


}
