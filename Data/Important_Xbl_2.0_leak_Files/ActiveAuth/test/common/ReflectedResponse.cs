using System;
using System.Text;
using System.Collections.Generic;

using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Auth;

using xonline.common.protocol;

namespace PirateSGTest
{
    #region Parser for reflected responses

    //
    public class ReflectedAAInfo
    {
        //pseudo-fields
        public bool   IsAAInfoNull=true;
        public string AAInfoCurrent=""; //either "null" or "exists"

        //real fields
        public bool   IsAAInfoAvailable=false;
        public bool   IsInternetTier = false;
        public bool   IsMiddleTier = false;
        public ulong  PassportPuid=0;
        public string IpAddressInternet="";
        public string OriginatingIP="";
        public ulong  LiveXuid=0;
        public ulong  LiveXuidFromXCache=0;
        public byte   CountryId=0;
        public int    []Privileges=new int[0];
        public bool   IsUserValid;

        //
        public string ReturnedExceptions=null; //only non-null if there were exceptions

        //helper to check if a privelege is set
        public bool HasPrivilege(int priv)
        {
            foreach (int p in Privileges)
            {
                if (p==priv) return true;
            }
            return false;
        }
    };

    /// <summary>
    /// parses a http response for a response returned by the aa test reflector
    /// </summary>
    public class AAReflectorResponse
    {
        /// <summary>
        /// Parses an http response to extract the data returned from the aa reflector.
        /// </summary>
        /// <param name="res">reflected http response or response body bytes</param>
        /// <returns>The parsed response, or null if the response was not from the reflector</returns>
        public static AAReflectorResponse Create(HttpClient.Response res)
        {
            if (res==null) return null;
            return Create(res.ContentBytes);
        }
        public static AAReflectorResponse Create(byte []body)
        {
            if (body==null || body.Length==0) return null;

            //verify that the response is actually from the reflector - it should start with this
            byte []requiredStartMark=ByteEncoding.Instance.GetBytes("ActiveAuth Reflector Response\r\n");
            if (body.Length<requiredStartMark.Length) return null;
            for (uint i=0; i<requiredStartMark.Length; ++i)
            {
                if (requiredStartMark[i]!=body[i]) return null;
            }

            AAReflectorResponse refl=new AAReflectorResponse();

            //parse error message
            int errStart=requiredStartMark.Length;
            int contextStart=ArrayEx.SearchByteArray(body,ByteEncoding.Instance.GetBytes("\r\n"),errStart);
            if (errStart!=contextStart)
            {
                refl.ErrorMessage=ByteEncoding.Instance.GetString(body,errStart,contextStart-errStart);
            }
            contextStart+=2;

            //parse the context section into key value pairs
            int aaInfoStart=contextStart+2;
            if (aaInfoStart>=body.Length) return refl;

            bool hasContext=true;
            if (ArrayEx.SearchByteArray(body,ByteEncoding.Instance.GetBytes("\r\n"),contextStart)==contextStart) hasContext=false;
            if (hasContext)
            {
                aaInfoStart=ArrayEx.SearchByteArray(body,ByteEncoding.Instance.GetBytes("\r\n\r\n"),contextStart);
                if (aaInfoStart==-1)
                {
                    Global.RO.Warn("Response was from reflector, but we don't know how to parse the returned context section.");
                    return refl; //give back what we know at least
                }
                aaInfoStart+=4; //rnrn

                string blob=ByteEncoding.Instance.GetString(body,contextStart,aaInfoStart-contextStart-4);
                string []lines=blob.Split(new string[]{"\r\n"},StringSplitOptions.RemoveEmptyEntries);
                foreach (string line in lines)
                {
                    int colonPosition=line.IndexOf(":");
                    if (colonPosition==-1)
                    {
                        Global.RO.Warn("Response was from reflector, but a context line was not valid (will skip): "+line);
                        continue;
                    }

                    string []colonHalves=new string[2];
                    colonHalves[0]=line.Substring(0, colonPosition);
                    colonHalves[1]=line.Substring(colonPosition+1);

                    string value=colonHalves[1].Trim();

                    string []splitKeyParts=colonHalves[0].Split(new char[]{'"'});
                    string key=splitKeyParts[1];

                    refl.HttpContextPairs.Add(new KeyValuePair<string,string>(key,value));
                }
            }

            //parse aa info values
            int reflectedHttpStart=aaInfoStart+2;
            if (reflectedHttpStart>=body.Length) return refl;

            bool hasAAInfo=true;
            if (ArrayEx.SearchByteArray(body,ByteEncoding.Instance.GetBytes("\r\n"),aaInfoStart)==aaInfoStart) hasAAInfo=false;
            if (hasAAInfo)
            {
                reflectedHttpStart=ArrayEx.SearchByteArray(body,ByteEncoding.Instance.GetBytes("\r\n\r\n"),aaInfoStart);
                if (reflectedHttpStart==-1)
                {
                    Global.RO.Warn("Response was from reflector, but we don't know how to parse the returned aainfo section.");
                    return refl; //give back what we know at least
                }
                reflectedHttpStart+=4; //rnrn

                string blob=ByteEncoding.Instance.GetString(body,aaInfoStart,reflectedHttpStart-aaInfoStart-4);
                string []lines=blob.Split(new string[]{"\r\n"},StringSplitOptions.RemoveEmptyEntries);
                foreach (string line in lines)
                {
                    int firstColonInd=line.IndexOf(':');
                    if (firstColonInd==-1)
                    {
                        Global.RO.Warn("Response was from reflector, an aainfo line was not valid (will skip): "+line);
                        continue;
                    }

                    string key=line.Substring(0,firstColonInd).Trim();
                    string value=line.Substring(firstColonInd+1).Trim();

                    if (value.StartsWith("!!!Exception:"))
                    {
                        string excString=value.Substring(value.IndexOf(':')+1).Trim();
                        if (refl.AAInfo.ReturnedExceptions==null) refl.AAInfo.ReturnedExceptions="";
                        refl.AAInfo.ReturnedExceptions+=key+": "+excString+"\n";
                        continue;
                    }

                    if (key == "__IsAAInfoNull") refl.AAInfo.IsAAInfoNull = (value.ToLower() == "true" ? true : false);
                    else if (key == "__IsInternetTier") refl.AAInfo.IsInternetTier = (value.ToLower() == "true" ? true : false);
                    else if (key == "__IsMiddleTier") refl.AAInfo.IsMiddleTier = (value.ToLower() == "true" ? true : false);
                    else if (key=="__IsActiveAuthAvailable") refl.AAInfo.IsAAInfoAvailable=(value.ToLower()=="true"?true:false);
                    else if (key=="__PassportPuid") refl.AAInfo.PassportPuid=ulong.Parse(value);
                    else if (key=="__IpAddressInternet") refl.AAInfo.IpAddressInternet=value;
                    else if (key=="__LiveXuid") refl.AAInfo.LiveXuid=ulong.Parse(value);
                    else if (key=="__LiveXuidFromXCache") refl.AAInfo.LiveXuidFromXCache=ulong.Parse(value);
                    else if (key=="__CountryId") refl.AAInfo.CountryId=byte.Parse(value);
                    else if (key=="__OriginatingIP") refl.AAInfo.OriginatingIP=value;
                    else if (key=="__AAInfoCurrent") refl.AAInfo.AAInfoCurrent=value;
                    else if (key=="__ToString")
                    {
                        //special one, should always be "ok"
                        if (value!="ok")
                        {
                            Global.RO.Warn("__ToString was not \"ok\"");
                        }
                    }
                    else if (key=="__HasPrivilege")
                    {
                        if (value.Trim().Length>0)
                        {
                            string []privs=value.Split(new char[]{','});
                            if (privs.Length>0)
                            {
                                refl.AAInfo.Privileges=new int[privs.Length];
                                for (int i=0; i<privs.Length; ++i)
                                    refl.AAInfo.Privileges[i]=int.Parse(privs[i].Trim());
                            }
                        }
                    }
                    else if (key=="__IsUserValid") refl.AAInfo.IsUserValid=(value.ToLower()=="true"?true:false);
                    else
                    {
                        Global.RO.Warn("Unknown AAInfo key while parsing reflected response: "+key);
                    }
                }
            }

            //the rest is the reflected http request
            refl.RawHttpRequest=new byte[body.Length-reflectedHttpStart];
            System.Buffer.BlockCopy(body,reflectedHttpStart,refl.RawHttpRequest,0,refl.RawHttpRequest.Length);

            refl.HttpRequest=new HttpClient.Request(refl.RawHttpRequest);

            return refl;
        }

        //
        /// <summary>
        /// retrieves a list of values for a specific context
        /// </summary>
        public string[] GetContextValues(string name)
        {
            List<string> values=new List<string>();
            foreach (KeyValuePair<string,string> pair in HttpContextPairs)
            {
                if (pair.Key==name)
                {
                    values.Add(pair.Value);
                }
            }

            return values.ToArray();
        }

        // -- members

        /// <summary>
        /// Error string returned by the reflector.  Will normally be null since none shoud normally be returned.
        /// </summary>
        public string ErrorMessage;

        /// <summary>
        /// The parsed out http context data
        /// </summary>
        public List< KeyValuePair<string,string> > HttpContextPairs=new List<KeyValuePair<string,string>>();

        /// <summary>
        /// The parsed out AAInfo
        /// </summary>
        public ReflectedAAInfo AAInfo=new ReflectedAAInfo();

        /// <summary>
        /// The raw bytes of http request that was reflected
        /// </summary>
        /// 
        public byte []RawHttpRequest;
        /// <summary>
        /// Parsed out version of the http request that was reflected
        /// </summary>
        public HttpClient.Request HttpRequest;
    };

    #endregion //Parser for reflected responses


    #region Verification of responses

    /// <summary>
    /// Utilities to verify the correctness of a response
    /// </summary>
    public class ResponseVerification
    {
        /// <summary>
        /// Verifies that a response is valid.
        /// </summary>
        public static void CheckResponse(HttpClient.Response res)
        {
            ActiveAuthHttpClient.CheckMinimalResponseHeaders(res);

            //must NEVER have authz
            foreach (KeyValuePair<string,string> pair in res.Headers)
            {
                if (pair.Key.ToLower().Trim()=="authz") throw new System.Exception("Response contained an authz header.  That must NEVER happen.");
            }
        }
        /// <summary>
        /// Verifies that a response is valid and that the response code is what was expected.
        /// </summary>
        public static void CheckResponse(HttpClient.Response res, uint code)
        {
            if (res==null) throw new UnexpectedTestResultException("Expected a response.");
            if (res.Status!=code) throw new UnexpectedTestResultException("Expected reponse code to be "+code+", but it was "+res.Status+"("+res.Reason+")");

            CheckResponse(res);
        }
        /// <summary>
        /// Verifies that a response is valid and that the response code is what was expected.
        /// And that it either does or does not contain any body content.
        /// </summary>
        public static void CheckResponse(HttpClient.Response res, uint code, bool content)
        {
            bool reflectedData=(res==null || res.Status!=200?false:true);
            CheckResponse(res,code,content,reflectedData,null);
        }
        /// <summary>
        /// Verifies that a response is valid and that the response code is what was expected.
        /// And that the reflected content matches the original request.
        /// </summary>
        public static void CheckResponse(HttpClient.Response res, uint code, bool content, bool reflectedContent, HttpClient.Request originalRequest)
        {
            CheckResponse(res,code);

            //whether content was expected
            if (content)
            {
                if (res.ContentString==null || res.ContentString.Length==0) throw new UnexpectedTestResultException("Expected there to be content returned.");
            }
            else
            {
                if (res.ContentString!=null && res.ContentString.Length!=0) throw new UnexpectedTestResultException("Did NOT expect any content to be returned.");
            }

            //check that the request data was reflected
            if (content && reflectedContent)
            {
                AAReflectorResponse reflData=AAReflectorResponse.Create(res);
                if (reflData==null)
                {
                    throw new UnexpectedTestResultException("Content was not returned from the reflector, but it was expected to be.");
                }

                if (originalRequest!=null)
                {
                    VerifyOriginalRequest(reflData,originalRequest);
                }
            }
        }

        /// <summary>
        /// Checks that a parse response matches the original request.
        /// </summary>
        public static void VerifyOriginalRequest(AAReflectorResponse resp, HttpClient.Request req)
        {
            if (resp==null)
            {
                throw new UnexpectedTestResultException("No reflected response to check.");
            }
            if (req==null)
            {
                throw new UnexpectedTestResultException("No request to compare against.");
            }

            //verify that the headers in the request ended up in the response
            ValueCheck.Test("Method", req.Method, resp.HttpRequest.Method);
            ValueCheck.Test("URI", req.URI, resp.HttpRequest.URI);
            ValueCheck.Test("Version", req.Version, resp.HttpRequest.Version);
#if GatewayTests
            if (resp.HttpRequest.Host == null || resp.HttpRequest.Host == "")
            {
                throw new Exception("Host header did not have a value.");
            }
#else
            //Change 816341 (bug Xbox360CS 175018) to work around a bug in ASP.NET caching causes XrlScan to replace the Host header value in all incoming requests to the local machine name.  However this was later reverted... and something else done.  Let's just accept both.
            if (resp.HttpRequest.Host!=req.Host) //if we don't have a match with what we sent, see if we have a matching server name instead
            {
                string []validHostNames=Global.XEnv.GetServerListByInterface(AAModuleSuite.IFDReflectorInterface);
                bool hostIsValid=false;
                if (resp.HttpRequest.Host!=null)
                {
                    foreach (string h in validHostNames)
                    {
                        if (resp.HttpRequest.Host.ToLower()==h.ToLower())
                        {
                            hostIsValid=true;
                            break;
                        }
                    }
                }

                if (!hostIsValid)
                {
                    throw new UnexpectedTestResultException("HTTP Host header is not correct: "+resp.HttpRequest.Host);
                }
            }

            ValueCheck.Test("User-Agent", req.UserAgent, resp.HttpRequest.UserAgent);
#endif

            ValueCheck.Test("ContentLength", req.ContentLength, resp.HttpRequest.ContentLength);

            foreach (string reqHeadStr in req.OtherHeaders)
            {
#if GatewayTests
                // Gateway tests won't get this reflected
                if (reqHeadStr.StartsWith("Authorization"))
                {
                    continue;
                }
#endif
                string reqTrimmed=reqHeadStr.Trim();
                bool found=false;
                foreach (string respHeadStr in resp.HttpRequest.OtherHeaders)
                {
                    if (reqTrimmed==respHeadStr.Trim())
                    {
                        found=true;
                        break;
                    }
                }

                if (!found)
                {
                    throw new UnexpectedTestResultException("Header was sent, but not reflected back to us: "+reqHeadStr);
                }
            }
            
            //verify that the body matches
            if (resp.HttpRequest.Content==null && req.Content!=null)
            {
                throw new UnexpectedTestResultException("Request contained content, but the reflected response did not.");
            }
            else if (resp.HttpRequest.Content!=null && req.Content==null)
            {
                throw new UnexpectedTestResultException("The reflected response contained content, but the original request did not.");
            }
            else if (resp.HttpRequest.Content!=null && req.Content!=null)
            {
                ValueCheck.Test("Number of bytes in body", req.Content.Length, resp.HttpRequest.Content.Length);

                for (int i=0; i<resp.HttpRequest.Content.Length; ++i)
                {
                    if (resp.HttpRequest.Content[i]!=req.Content[i]) throw new UnexpectedTestResultException("Data in the body is different at byte index "+i);
                }
            }
        }

        /// <summary>
        /// Checks that a parse response matches the original request.
        /// </summary>
        public static void VerifyOriginalRequest (TestFdReflectorResponse resp, HttpClient.Request req)
        {
            if (resp == null)
            {
                throw new UnexpectedTestResultException("No reflected response to check.");
            }
            if (req == null)
            {
                throw new UnexpectedTestResultException("No request to compare against.");
            }

            //verify that the headers in the request ended up in the response
            ValueCheck.Test("Method", req.Method, resp.HttpRequest.Method);
            ValueCheck.Test("URI", req.URI, resp.HttpRequest.URLAndQueryString);
            ValueCheck.Test("Version", req.Version, resp.HttpRequest.ServerProtocol);

            string rr_host = resp.HttpRequest.Headers.Dict["Host"];
#if GatewayTests
            if (rr_host == null || rr_host == "")
            {
                throw new Exception("Host header did not have a value.");
            }
#else
            //Change 816341 (bug Xbox360CS 175018) to work around a bug in ASP.NET caching causes XrlScan to replace the Host header value in all incoming requests to the local machine name.
            //ValueCheck.Test("Host", req.Host, rr_host); //We no longer expect what we sent to come back for this header.
            string []validHostNames=Global.XEnv.GetServerListByInterface(AAModuleSuite.IFDReflectorInterface);
            bool hostIsValid=false;
            if (rr_host!=null)
            {
                foreach (string h in validHostNames)
                {
                    if (rr_host.ToLower()==h.ToLower())
                    {
                        hostIsValid=true;
                        break;
                    }
                }
            }

            if (!hostIsValid)
            {
                throw new UnexpectedTestResultException("HTTP Host header is not correct: "+rr_host);
            }

            ValueCheck.Test("User-Agent", req.UserAgent, resp.HttpRequest.Headers.Dict["User-Agent"]);
#endif

            string rr_cl;
            if (!resp.HttpRequest.Headers.Dict.TryGetValue("Content-Length", out rr_cl)) { rr_cl = null; }
            ValueCheck.Test("ContentLength", req.ContentLength, rr_cl);

            foreach (string reqHeadStr in req.OtherHeaders)
            {
#if GatewayTests
                // Gateway tests won't get this reflected
                if (reqHeadStr.StartsWith("Authorization") || reqHeadStr.StartsWith("X-Authorization"))
                {
                    continue;
                }
#endif
                if (reqHeadStr.StartsWith("X-Floken")) continue; //Flow token is not reflected. It's added to the AAInfo.
                
                string reqTrimmed = reqHeadStr.Trim();
                bool found = false;
                foreach (string respHeadNameStr in resp.HttpRequest.Headers.Dict.Keys)
                {
                    string respHeadStr = respHeadNameStr + ": " + resp.HttpRequest.Headers.Dict[respHeadNameStr];
                    if (reqTrimmed == respHeadStr)
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    throw new UnexpectedTestResultException("Header was sent, but not reflected back to us: " + reqHeadStr);
                }
            }

            //verify that the body matches
            bool resp_isempty = (resp.HttpRequest.Content == null || resp.HttpRequest.Content.Length == 0);
            bool req_isempty = (req.Content == null || req.Content.Length == 0);

            if (resp_isempty && !req_isempty)
            {
                throw new UnexpectedTestResultException("Request contained content, but the reflected response did not.");
            }
            else if (!resp_isempty && req_isempty)
            {
                throw new UnexpectedTestResultException("The reflected response contained content, but the original request did not.");
            }
            else if (!resp_isempty && !req_isempty)
            {
                ValueCheck.Test("Number of bytes in body", req.Content.Length, resp.HttpRequest.Content.Length);

                for (int i = 0; i < resp.HttpRequest.Content.Length; ++i)
                {
                    if (resp.HttpRequest.Content[i] != req.Content[i]) throw new UnexpectedTestResultException("Data in the body is different at byte index " + i);
                }
            }
        }

        /// <summary>
        /// Checks the contexts to verify they do or do not contain passport info
        /// </summary>
        public static void CheckPassportContext(AAReflectorResponse resp, bool hasPassport)
        {
            if (resp==null)
            {
                throw new System.Exception("No reflected response to check.");
            }

            //context
            string []vals=resp.GetContextValues("AAInfo_IpAddressInternet");
#if GatewayTests
            ValueCheck.Test("AAInfo_IpAddressInternet context count", 0, vals.Length);
#else
            ValueCheck.Test("AAInfo_IpAddressInternet context count", 1, vals.Length);
            if (vals[0].Length < 4 || vals[0].Length > 15) throw new UnexpectedTestResultException("AAInfo_IpAddressInternet ip is suspicious");
#endif

            vals=resp.GetContextValues("AAInfo_PassportPuid");
#if ModuleTests
            if (hasPassport)
            {
                ValueCheck.Test("AAInfo_PassportPuid context count", 1, vals.Length);
                if (vals[0].Length<1 || vals[0].Length>30) throw new UnexpectedTestResultException("AAInfo_PassportPuid is suspicious");
                long passportPuid;
                bool worked=long.TryParse(vals[0], out passportPuid);
                if (!worked) throw new UnexpectedTestResultException("Could not parse AAInfo_PassportPuid to a long: "+vals[0]);
            }
            else
            {
                //new behavior here: it should exist but be value 0
                ValueCheck.Test("AAInfo_PassportPuid context count", 1, vals.Length);
                long passportPuid;
                bool worked=long.TryParse(vals[0], out passportPuid);
                if (!worked) throw new UnexpectedTestResultException("Could not parse http context AAInfo_PassportPuid to a long: "+vals[0]);
                if (passportPuid!=0) throw new UnexpectedTestResultException("http context Passport puid should have been 0");
            }
#else
            ValueCheck.Test("AAInfo_PassportPuid context count", 0, vals.Length);
#endif
        }

        /// <summary>
        /// Checks the contexts to verify they do or do not contain passport info
        /// </summary>
        public static void CheckPassportContext (TestFdReflectorResponse resp, bool hasPassport)
        {
            if (resp == null)
            {
                throw new System.Exception("No reflected response to check.");
            }

            //context
            Dictionary<string,string> context = resp.HttpContext.Dict;

#if GatewayTests
            ValueCheck.IsFalse(context.ContainsKey("AAInfo_IpAddressInternet"), "AAInfo_IpAddressInternet context count");
#else
            ValueCheck.IsTrue(context.ContainsKey("AAInfo_IpAddressInternet"), "AAInfo_IpAddressInternet context count");
            string AAInfo_IpAddressInternet = context["AAInfo_IpAddressInternet"];
            if (AAInfo_IpAddressInternet.Length < 4 || AAInfo_IpAddressInternet.Length > 15)
            {
                throw new UnexpectedTestResultException("AAInfo_IpAddressInternet ip is suspicious");
            }
#endif

#if ModuleTests
            //new behavior here: it should exist but be value 0
            ValueCheck.IsTrue(context.ContainsKey("AAInfo_PassportPuid"), "AAInfo_PassportPuid context count");
            string AAInfo_PassportPuid = context["AAInfo_PassportPuid"];

            if (hasPassport)
            {
                if (AAInfo_PassportPuid.Length < 1 || AAInfo_PassportPuid.Length > 30)
                {
                    throw new UnexpectedTestResultException("AAInfo_PassportPuid is suspicious");
                }
                long passportPuid;
                bool worked = long.TryParse(AAInfo_PassportPuid, out passportPuid);
                if (!worked) throw new UnexpectedTestResultException("Could not parse AAInfo_PassportPuid to a long: " + AAInfo_PassportPuid);
            }
            else
            {
                long passportPuid;
                bool worked = long.TryParse(AAInfo_PassportPuid, out passportPuid);
                if (!worked) throw new UnexpectedTestResultException("Could not parse http context AAInfo_PassportPuid to a long: " + AAInfo_PassportPuid);
                if (passportPuid!=0) throw new UnexpectedTestResultException("http context Passport puid should have been 0");
            }
#else
            ValueCheck.IsFalse(context.ContainsKey("AAInfo_PassportPuid"), "AAInfo_PassportPuid context count");
#endif
        }

    };

    #endregion //Verification of responses
}
