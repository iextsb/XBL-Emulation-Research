using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Web;

using xonline.common.config;
using xonline.common.service;
using xonline.common.mgmt;

#if MIDDLE_TIER_AAINFO
[assembly: ConfigAttribute("aafdreflector")]
#else
[assembly: ConfigAttribute("aaifdreflector")]
#endif

namespace AATest
{


public class ReflectorApp : HttpApplication
{
    public virtual void Application_Start(object sender, EventArgs e)
    {
        XomLoggingControl.Init();
    }

    static ReflectorApp()
    {
	Config.Assembly=System.Reflection.Assembly.GetExecutingAssembly();        
    }

    public virtual void Application_End(object sender, EventArgs e)
    {
        XomLoggingControl.Close();
    }
}



public partial class Reflector : IHttpHandler
{
    /// <summary>
    /// Why not? We don't store state across invocations.
    /// </summary>
    public bool IsReusable
    {
        get { return true; }
    }

    //creates a string from an exception, guarenteeing there are no line breaks in it
    public static string MakeSafeExceptionString(System.Exception exc)
    {
        string msg=exc.Message;
        msg+=" , stack: ";
        msg+=exc.StackTrace;
        msg=msg.Replace("\r","");
        msg=msg.Replace("\n"," , ");
        if (exc.InnerException!=null)
        {
            msg+="  -  ";
            msg+=MakeSafeExceptionString(exc.InnerException);
        }

        return msg;
    }

    /// <summary>
    /// Reflect a request.
    /// </summary>
    public void ProcessRequest (HttpContext context)
    {
        HttpRequest req = context.Request;
        HttpResponse resp = context.Response;

        // see if we need to do anything special for this request
        int preLength = Preamble.Length + 1;
        string errorString = "";

        bool do_aainfo_lookup = true;

        if (req.ContentLength >= preLength && CheckRequestForPreamble(req))
        {
            switch ((RequestParameters) ((byte) req.InputStream.ReadByte()))
            {
                case RequestParameters.ResponseWait:
                    if (req.ContentLength < preLength + 1)
                    {
                        errorString = "Byte parameter missing for ResponseWait";
                        break;
                    }
                    System.Threading.Thread.Sleep(req.InputStream.ReadByte() * 100);
                    break;

                case RequestParameters.ResponseWaitLong:
                    if (req.ContentLength < preLength + 1)
                    {
                        errorString = "Byte parameter missing for ResponseWaitLong";
                        break;
                    }
                    System.Threading.Thread.Sleep(req.InputStream.ReadByte() * 1000);
                    break;

                case RequestParameters.ResponseWaitShort:
                    if (req.ContentLength < preLength + 1)
                    {
                        errorString = "Byte parameter missing for ResponseWait";
                        break;
                    }
                    System.Threading.Thread.Sleep(req.InputStream.ReadByte());
                    break;

                case RequestParameters.ThrowUnhandledException:
                    throw new Exception("Throwing the exception for ThrowUnhandledException");

                case RequestParameters.Exit:
                    System.Environment.Exit(0);
                    break;

                case RequestParameters.NoAAInfoLookup:
                    do_aainfo_lookup = false;
                    break;

                case RequestParameters.ReturnError:
                    if (req.ContentLength < preLength + 2)
                    {
                        errorString = "2 byte parameter missing for ReturnError";
                        break;
                    }
                    resp.StatusCode = (req.InputStream.ReadByte() << 8) | req.InputStream.ReadByte();
                    resp.StatusDescription = "Reflector " + resp.StatusCode.ToString();
                    resp.End();
                    return;

                case RequestParameters.NoResponse:
                    resp.Close();
                    return;

                case RequestParameters.ReflectHeaders:
                    foreach (string header in req.Headers.Keys)
                    {
                        if (header.ToLower() != "content-length")
                        {
                            resp.AppendHeader(header, req.Headers[header]);
                        }
                    }
                    break;

                case RequestParameters.OutputBody:
                    if (req.ContentLength < preLength + 2)
                    {
                        errorString = "2 byte parameter missing for ReturnError";
                        break;
                    }
                    int val = (req.InputStream.ReadByte() << 8);
                    val |= req.InputStream.ReadByte();

                    byte[] bytes = new byte[1024];
                    (new Random()).NextBytes(bytes);

                    for (int i = 0; i < val; ++i)
                    {
                        resp.BinaryWrite(bytes);
                    }
                    return;

                case RequestParameters.Stress:
                    resp.Write(req.Url.PathAndQuery);
                    return;

                case RequestParameters.ResponseXMLContentType:
                    resp.ContentType = "text/xml";
                    break;
            }
        }

        // identify that we are in fact reflecting
        resp.Write("ActiveAuth Reflector Response\r\n" + errorString + "\r\n");

        // spit out context items from module
        foreach (DictionaryEntry entry in context.Items)
        {
            resp.Write(String.Format("HttpContext[\"{0}\"]: {1}\r\n",
                (entry.Key == null ? "<null>" : entry.Key.ToString()),
                (entry.Value == null ? "<null>" : entry.Value.ToString())));
        }

        resp.Write("\r\n");

        if (do_aainfo_lookup)
        {
            // AAInfo stuffs
#if MIDDLE_TIER_AAINFO
            AAInfo aainfo = AAInfoMiddleTier.Current;
#else
            AAInfo aainfo = AAInfoInternetTier.Current;
#endif

            //read from every aainfo field
            try
            {
                resp.Write(String.Format("__AAInfoCurrent: {0}\r\n", AAInfo.Current==null?"null":"exists"));
            }
            catch (Exception e)
            {
                resp.Write(String.Format("__AAInfoCurrent: !!!Exception: {0}\r\n", MakeSafeExceptionString(e)));
            }

            try
            {
                resp.Write(String.Format("__IsActiveAuthAvailable: {0}\r\n", AAInfo.IsActiveAuthAvailable));
            }
            catch (Exception e)
            {
                resp.Write(String.Format("__IsActiveAuthAvailable: !!!Exception: {0}\r\n", MakeSafeExceptionString(e)));
            }

            try
            {
                resp.Write(String.Format("__IsInternetTier: {0}\r\n", AAInfo.IsInternetTier));
            }
            catch (Exception e)
            {
                resp.Write(String.Format("__IsInternetTier: !!!Exception: {0}\r\n", MakeSafeExceptionString(e)));
            }

            try
            {
                resp.Write(String.Format("__IsMiddleTier: {0}\r\n", AAInfo.IsMiddleTier));
            }
            catch (Exception e)
            {
                resp.Write(String.Format("__IsMiddleTier: !!!Exception: {0}\r\n", MakeSafeExceptionString(e)));
            }

            if (aainfo==null)
            {
                resp.Write(String.Format("__IsAAInfoNull: true\r\n"));
            }
            else
            {
                resp.Write(String.Format("__IsAAInfoNull: false\r\n"));

                try
                {
                    resp.Write(String.Format("__PassportPuid: {0}\r\n", aainfo.PassportPuid));
                }
                catch (Exception e)
                {
                    resp.Write(String.Format("__PassportPuid: !!!Exception: {0}\r\n", MakeSafeExceptionString(e)));
                }

                try
                {
                    resp.Write(String.Format("__IpAddressInternet: {0}\r\n", aainfo.IpAddressInternet));
                }
                catch (Exception e)
                {
                    resp.Write(String.Format("__IpAddressInternet: !!!Exception: {0}\r\n", MakeSafeExceptionString(e)));
                }

                try
                {
                    resp.Write(String.Format("__LiveXuid: {0}\r\n", aainfo.LiveXuid));
                }
                catch (Exception e)
                {
                    resp.Write(String.Format("__LiveXuid: !!!Exception: {0}\r\n", MakeSafeExceptionString(e)));
                }

                try
                {
                    resp.Write(String.Format("__LiveXuidFromXCache: {0}\r\n", aainfo.LiveXuidFromXCache));
                }
                catch (Exception e)
                {
                    resp.Write(String.Format("__LiveXuidFromXCache: !!!Exception: {0}\r\n", MakeSafeExceptionString(e)));
                }

                try
                {
                    resp.Write(String.Format("__OriginatingIP: {0}\r\n", aainfo.OriginatingIP));
                }
                catch (Exception e)
                {
                    resp.Write(String.Format("__OriginatingIP: !!!Exception: {0}\r\n", MakeSafeExceptionString(e)));
                }

                try
                {
                    resp.Write(String.Format("__CountryId: {0}\r\n", aainfo.CountryId));
                }
                catch (Exception e)
                {
                    resp.Write(String.Format("__CountryId: !!!Exception: {0}\r\n", MakeSafeExceptionString(e)));
                }

                try
                {
                    aainfo.ToString();
                    resp.Write(String.Format("__ToString: {0}\r\n", "ok"));
                }
                catch (Exception e)
                {
                    resp.Write(String.Format("__ToString: !!!Exception: {0}\r\n", MakeSafeExceptionString(e)));
                }

                try
                {
                    string privis = "";

                    for (int i = 0; i <= XOn.XPRIVILEGE_MAX; ++i)
                    {
                        if (aainfo.HasPrivilege(i))
                        {
                            if (privis != "")
                            {
                                privis += ",";
                            }

                            privis += i.ToString();
                        }
                    }

                    resp.Write(String.Format("__HasPrivilege: {0}\r\n", privis));
                }
                catch (Exception e)
                {
                    resp.Write(String.Format("__HasPrivilege: !!!Exception: {0}\r\n", MakeSafeExceptionString(e)));
                }

                try
                {
                    resp.Write(String.Format("__IsUserValid: {0}\r\n", aainfo.IsUserValid));
                }
                catch (Exception e)
                {
                    resp.Write(String.Format("__IsUserValid: !!!Exception: {0}\r\n", MakeSafeExceptionString(e)));
                }
            }
        }

        resp.Write("\r\n");

        // reflect request
        // first line
        resp.Write(String.Format("{0} {1} {2}\r\n", req.HttpMethod, req.Url.PathAndQuery, 
        req.ServerVariables["SERVER_PROTOCOL"]));

        // headers
        foreach (string header in req.Headers.AllKeys)
        {
            resp.Write(String.Format("{0}: {1}\r\n", header, req.Headers[header]));
        }

        resp.Write("\r\n");

        // body
        int total = 0;
        byte[] buffer = new byte[1024];

        req.InputStream.Position = 0;

        while (0 != (total = req.InputStream.Read(buffer, 0, buffer.Length)))
        {
            resp.OutputStream.Write(buffer, 0, total);
        }
    }

    /// <summary>
    /// Checks the request for the preamble.
    /// </summary>
    /// <param name="request">The request to check.</param>
    /// <returns>True if the request starts with the preamble.</returns>
    public static bool CheckRequestForPreamble (HttpRequest request)
    {
        for (int i = 0; i < Preamble.Length; ++i)
        {
            if (request.InputStream.ReadByte() != (int) Preamble[i])
            {
                return false;
            }
        }

        return true;
    }
}

} //namespace
