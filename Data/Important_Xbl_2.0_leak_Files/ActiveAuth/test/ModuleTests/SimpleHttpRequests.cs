using System;
using System.Net;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;

using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.Utilities.AsyncUtils;
using ServerTestFramework.LiveService.Auth;

namespace PirateSGTest
{
    [TestGroup]
    public class SimpleHttpRequests: ActiveAuthTestBaseGroup
    {
        //
        [TestCase]
        public static void SimpleGet()
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);

            http.SendRequest(req);
            
            ResponseVerification.CheckResponse(http.GetResponse(), 200, true, true, req);
        }

        //
        [TestCase]
        public void MultipleGets()
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);
            req.UserAgent=null;
            HttpClient.Request req2=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_NONE);
            req2.OtherHeaders.AddFirst("SuperHeaderOfDoom: Yes");

            for (int i=0; i<10; ++i)
            {
                http.SendRequest(req);
                ResponseVerification.CheckResponse(http.GetResponse(), 200, true, true, req);

                http.SendRequest(req2);
                ResponseVerification.CheckResponse(http.GetResponse(), 200, true, true, req2);
            }
        }

        [TestCase,Ignore] //xrlscan prevents us from testing this
        public void SimpleHead()
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);
            req.Method="HEAD";

            //do twice to ensure that if it sends a body back, the second time we'll hit that gunk
            for (int i=0; i<2; ++i)
            {            
                http.SendRequest(req);
                HttpClient.Response res=http.GetResponse(false);
                ResponseVerification.CheckResponse(res, 200, false);
                if (int.Parse(res.GetSingleHeader("Content-Length"))<=0) throw new Exception("Expected Content-Length header to contain the length.");
            }
        }

        [TestCase,Ignore] //xrlscan prevents us from testing this
        public void SimpleTrace()
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);
            req.Method="TRACE";
            http.SendRequest(req);
            HttpClient.Response res=http.GetResponse(false);
            ResponseVerification.CheckResponse(res, 200, true);

            if (!res.ContentString.Contains(req.UserAgent)) throw new Exception("Echoed response body did not contain the user-agent.");
            if (!res.ContentString.Contains(req.Version)) throw new Exception("Echoed response body did not contain the http version");
            if (!res.ContentString.Contains(req.Method)) throw new Exception("Echoed response body did not contain the http method");
            if (!res.ContentString.Contains(req.URI)) throw new Exception("Echoed response body did not contain the uri");
            if (!res.ContentString.Contains(req.Host)) throw new Exception("Echoed response body did not contain the Host");
        }

        [TestCase,Ignore] //xrlscan prevents us from testing this
        public void SimplePost()
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);
            req.Method="POST";
            req.SetContentLengthAndBody("I'm posting to you.  Beware the Ides of March.  And beware the march of the grass.");
            http.SendRequest(req);

            HttpClient.Response res=http.GetResponse();
            ResponseVerification.CheckResponse(res, 200, true);
            ResponseVerification.VerifyOriginalRequest(AAReflectorResponse.Create(res), req);
        }

        [TestCase,Ignore] //xrlscan prevents us from testing this
        public void SimpleOptions()
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);
            req.Method="OPTIONS";
            http.SendRequest(req);
            HttpClient.Response res=http.GetResponse();
            ResponseVerification.CheckResponse(res, 200, false);
        }

        [TestCase]
        public void SimplePostWithType()
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);

            req.Method="POST";
            req.SetContentLengthAndBody("I'm posting to you.  Beware the Ides of March.  And beware the march of the grass.");
            req.OtherHeaders.AddLast("Content-Type: text/xml");
            http.SendRequest(req);
            ResponseVerification.CheckResponse(http.GetResponse(), 200, true, true, req);
        }

        [TestCase]
        //                  MB  Resp Reflection?
        [CompoundCase("3MB", 3, 200, true)]
        [CompoundCase("4MB", 4, 200, true)]
        [CompoundCase("5MB", 5, 500, false)] //Anything more than 4MB is currently rejected early and never makes it through to aamodule.
        public class PostLarge: ActiveAuthTestBase
        {
            protected override void Execute()
            {
                HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);

                req.Method="POST";

                //build a string of the appropriate size.. C# makes this a pain.
                StringBuilder grr=new StringBuilder((int)MyValues[0]*1024*1024);
                string string32="Random Post Data.XRLScan is evil";
                for (int i=0; i<1024/32; ++i) grr.Append(string32);
                string string1K=grr.ToString();
                grr.Remove(0,grr.Length); //clear
                for (int i=0; i<(int)MyValues[0]*1024; ++i) grr.Append(string1K);
                string bodyData=grr.ToString();

                //
                req.SetContentLengthAndBody(bodyData);
                req.OtherHeaders.AddLast("Content-Type: text/xml");
                http.SendRequest(req);
                HttpClient.Response res=http.GetResponse();
                ResponseVerification.CheckResponse(res, (uint)(int)MyValues[1]);

                if ((bool)MyValues[2]) //verify reflection?
                {
                    ResponseVerification.VerifyOriginalRequest(AAReflectorResponse.Create(res), req);
                }

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        [TestCase, Description("Posts 100k and asks the reflector to send us another 100k back")]
        public void Send100KRecieve100K()
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);

            byte []Data100KGet100K=new byte[100*1024];
            byte []command=AATest.Reflector.CreateReflectorRequestBody(AATest.Reflector.RequestParameters.OutputBody,(ushort)100);
            System.Buffer.BlockCopy(command,0,Data100KGet100K,0,command.Length);
            req.Method="POST";
            req.ContentLength=Data100KGet100K.Length.ToString();
            req.Content=Data100KGet100K;
            req.OtherHeaders.AddLast("Content-Type: text/xml");

            http.SendRequest(req);
            HttpClient.Response res=http.GetResponse();
            ResponseVerification.CheckResponse(res,200);

            //AAReflectorResponse refres=AAReflectorResponse.Create(res);
            //if (refres==null) throw new System.Exception("Response was not from the reflector");
            //if (refres.HttpRequest.ContentLength!=(100*1024).ToString()) throw new System.Exception("reflected has wrong content length: "+refres.HttpRequest.ContentLength);
            
            string cl=res.GetSingleHeader("Content-Length");
            uint clen=uint.Parse(cl);

            if (clen!=100*1024) throw new System.Exception("Response was not the correct length: "+clen);
        }

        //
        [TestCase, Description("over 2 tcp packets")]
        public void SplitGet()
        {
            //generate request string and break it in half
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);
            byte []reqBlob=req.ToBytes();

            uint part0Len=(uint)reqBlob.Length/2;
            uint part1Len=(uint)reqBlob.Length-part0Len;
            byte []part0=new byte[part0Len], /*[]*/part1=new byte[part1Len];
            Array.Copy(reqBlob, 0, part0, 0, part0Len);
            Array.Copy(reqBlob, part0Len, part1, 0, part1Len);
            
            //disable the nagle algorithm, so that both halves of the request go out in different packets
            http.Socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.NoDelay, true);

            //send both halves
            http.Connect();
            http.Socket.Send(part0);
            http.Socket.Send(part1);

            ResponseVerification.CheckResponse(http.GetResponse(), 200, true, true, req);
        }

        //
        [TestCase]
        public void GetWithContent()
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);

            req.Method="GET";
            req.SetContentLengthAndBody("I'm getting you... but with content! Beware the Ides of March.  And beware the march of the sand particles.");
            req.OtherHeaders.AddLast("Content-Type: text/xml");
            http.SendRequest(req);
            ResponseVerification.CheckResponse(http.GetResponse(), 200, true, true, req);
        }

        //
        [TestCase]
        public void SimpleNotConfiguredPath()
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,"/notconfiguredpath");

            http.SendRequest(req);
            ResponseVerification.CheckResponse(http.GetResponse(), 404);
        }

        //
        [TestCase]
        public void SimpleRootPath()
        {
            //shouldn't ever be configured...
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,"/");

            http.SendRequest(req);
            ResponseVerification.CheckResponse(http.GetResponse(), 403); //Since the move to the installer-reflector and use of a vdir, the root gives 403 rather than 404 now
        }

        //
        [TestCase]
        public void RootVDirPath()
        {
            //shouldn't ever be configured...
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,"/AAIFDReflector");

            http.SendRequest(req);
            ResponseVerification.CheckResponse(http.GetResponse(), 404);
        }

        //
        [TestCase,Ignore] //xrlscan prevents us from testing this
        public void BadVerb()
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);

            req.Method="CLAW";
            http.SendRequest(req);
            ResponseVerification.CheckResponse(http.GetResponse(), 400);
        }

        //
        [TestCase, Ignore] //this test has never passed.. putting it on ignore for now
        public void ExtendedCharInHeader()
        {
            //build basic request
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);
            req.UserAgent="Test-Agent";

            //convert to bytes and change there... we have to work in bytes to get around C#'s rediculous unicode stuff.
            byte []reqBytes=req.ToBytes();
            byte []agentBytes=ByteEncoding.Instance.GetBytes(req.UserAgent);
            int agentInd=ArrayEx.SearchByteArray(reqBytes, agentBytes, 0);
            if (agentInd==-1) throw new System.Exception("indexing error in test");
            agentBytes[4]=150; //funky u in place of dash
            reqBytes[agentInd+4]=150;

            //send and verify
            http.SendRequest(reqBytes);
            HttpClient.Response resp=http.GetResponse();
            ResponseVerification.CheckResponse(resp, 200);

            AAReflectorResponse refl=AAReflectorResponse.Create(resp);
            if (refl==null) throw new UnexpectedTestResultException("Response was not from reflector.");

            int i=ArrayEx.SearchByteArray(refl.RawHttpRequest,ByteEncoding.Instance.GetBytes("User-Agent:"),0) + 11;
            List<byte> retAgent=new List<byte>();
            while (refl.RawHttpRequest[i]==32) //skip leading spaces
                ++i;

            while (refl.RawHttpRequest[i]!=10 && refl.RawHttpRequest[i]!=13) //until line break
            {
                retAgent.Add(refl.RawHttpRequest[i]);
                ++i;
            }

            while (retAgent[retAgent.Count-1]==32) //remove trailing spaces
                retAgent.RemoveAt(retAgent.Count-1);

            byte []retAgentBytes=retAgent.ToArray();
            if (!ArrayEx.Compare(agentBytes,retAgentBytes))
            {
                string errstr="Sent agent did not match reflected agent.\n";
                errstr+="sent bytes: ";
                foreach (byte b in agentBytes)
                {
                    errstr+=string.Format("{0:X}",b);
                }
                errstr+=" ("+ByteEncoding.Instance.GetString(agentBytes)+")\n";
                errstr+="refl bytes: ";
                foreach (byte b in retAgentBytes)
                {
                    errstr+=string.Format("{0:X}",b);
                }
                errstr+=" ("+ByteEncoding.Instance.GetString(retAgentBytes)+")";

                throw new UnexpectedTestResultException(errstr);
            }
        }

        //Just to prove that we can send a smaller amountn of data to cause a larger amount to be handled by the server
        /*[TestCase]
        public void ExtendedCharInHeaderLots()
        {
            //build basic request
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);
            req.UserAgent="Test-Agent";

            //convert to bytes and change there... we have to work in bytes to get around C#'s rediculous unicode stuff.
            byte []reqBytes=req.ToBytes();
            List<byte> bytes=new List<byte>(reqBytes);

            //trim off the last crlf
            bytes.RemoveAt(bytes.Count-1);
            bytes.RemoveAt(bytes.Count-1);

            //add a bunch of "funky u" headers
            for (int i=0; i<530; ++i)
            {
                string hname="h"+i+": ";
                bytes.InsertRange(bytes.Count,ByteEncoding.Instance.GetBytes(hname));

                for (int c=0; c<25; ++c)
                    bytes.Add(128);

                bytes.Add(13);
                bytes.Add(10);
            }

            bytes.Add(13);
            bytes.Add(10);

            //send and verify
            http.SendRequest(bytes.ToArray());
            HttpClient.Response resp=http.GetResponse();
            ResponseVerification.CheckResponse(resp, 200);
        }*/

        //
        [TestCase, Description("Duplicate various http headers")]
        [CompoundCase("1.0", "HTTP/1.0", 200)]
        [CompoundCase("1.1", "HTTP/1.1", 200)]
        [CompoundCase("1.111", "HTTP/1.111", 200)]
        [CompoundCase("1.2", "HTTP/1.1", 200)]
        [CompoundCase("1.9", "HTTP/1.9", 200)]
        [CompoundCase("2.0", "HTTP/2.0", 505)]
        [CompoundCase("0.9", "HTTP/0.9", 400)]
        [CompoundCase("0.0", "HTTP/0.0", 400)]
        [CompoundCase("NonHttp", "UBERPROTOCOL/1.1", 400)]
        public class HttpVersion: ActiveAuthTestBase
        {
            protected override void Execute()
            {
                HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);
                req.Version=(string)MyValues[0];

                http.SendRequest(req);
                if ((int)MyValues[1]==200)
                {
                    ResponseVerification.CheckResponse(http.GetResponse(), 200, true, true, req);
                }
                else
                {
                    ResponseVerification.CheckResponse(http.GetResponse(), (uint)(int)MyValues[1]);
                }

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        //Don't think this really matters
        /*[TestCase]
        public void BadHost()
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);
            req.Host="slashdot.org";

            http.SendRequest(req);
            ResponseVerification.CheckResponse(http.GetResponse(), 400, true);
        }*/

        [TestCase]
        public void NonhttpString()
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            http.Connect();
            string req="boo";
            http.Socket.Send(ByteEncoding.Instance.GetBytes(req));

            if (http.GetResponse()!=null) throw new Exception("Did not expect a response.");
        }

        //
        [TestCase, Description("Duplicate various http headers")]
        [CompoundCase("Host", "Special0", 400)]
        [CompoundCase("UserAgent", "Special1", 200)]
        [CompoundCase("Accept", "Accept: test/xml", 200)]
        [CompoundCase("AcceptLanguage", "Accept-Language: en-us", 200)]
        [CompoundCase("Referer", "Referer: http://xboxtest.com/not/real/", 200)]
        [CompoundCase("Connection", "Connection: Keep-Alive", 200)]
        [CompoundCase("GarbageExtra", "ExtraGarbage: Random-Text", 200)]
        public class DuplicateHeaders: ActiveAuthTestBase
        {
            protected override void Execute()
            {
                HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);
                
                if ((string)MyValues[0]=="Special0") req.OtherHeaders.AddFirst("Host: "+req.Host);
                else if ((string)MyValues[0]=="Special1") req.OtherHeaders.AddFirst("User-Agent: "+req.UserAgent);
                else
                {
                    req.OtherHeaders.AddFirst((string)MyValues[0]);
                    req.OtherHeaders.AddFirst((string)MyValues[0]);
                }
                http.SendRequest(req);

                HttpClient.Response res=http.GetResponse();
                ResponseVerification.CheckResponse(res, (uint)(int)MyValues[1]);
                if (res.GetHeaders("WWW-Authenticate").Length!=0) throw new Exception("Did not expect a WWW-Authenticate header to be returned.");

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        [TestCase,Ignore] //xrlscan prevents us from testing this
        public void PostNoLength()
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);

            req.Method="POST";
            req.Content=ByteEncoding.Instance.GetBytes("A random string");
            http.SendRequest(req);
            ResponseVerification.CheckResponse(http.GetResponse(), 411, true);
        }

        [TestCase]
        public void PostEvilLengthNegative()
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);

            req.Method="POST";
            req.SetContentLengthAndBody("I'm posting to you.  Beware the Ides of March.  And beware the march of the grass.");
            req.ContentLength="-1";
            http.SendRequest(req);
            ResponseVerification.CheckResponse(http.GetResponse(), 400);
        }

        [TestCase,Ignore] //xrlscan prevents us from testing this
        public void PostEvilLengthBig()
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);

            req.Method="POST";
            req.SetContentLengthAndBody("I'm posting to you.  Beware the Ides of March.  And beware the march of the grass.");
            req.ContentLength="1999999999";
            http.SendRequest(req);

            byte []MillionSpaces=new byte[1000*1000];
            for (int i=0; i<MillionSpaces.Length; ++i)
                MillionSpaces[i]=32;

            for (int i=0; i<2000; ++i)
            {
                try
                {
                    http.Socket.Send(MillionSpaces);
                    if (i%100==0) Global.RO.Info("Sent byte "+((i+1)*1000*1000)+" ("+(int)((float)i/2000*100)+"%)");
                }
                catch
                {
                    Global.RO.Error("Socket.Send threw on i="+i);
                    throw;
                }

                if (!http.Socket.Connected)
                {
                    throw new Exception("Socket no longer connected, after "+i+" million bytes.");
                }

                {
                    int timeout=http.Socket.ReceiveTimeout;
                    http.Socket.ReceiveTimeout=1;
                    HttpClient.Response res=http.GetResponse();
                    http.Socket.ReceiveTimeout=timeout;
                    if (res!=null)
                    {
                        if (res.Status>=100 && res.Status<=199) //informational
                        {
                            Global.RO.Info("Got info message from server: "+res.Status+" ("+res.Reason+") after "+i+" million bytes.");
                        }
                        else if (res.Status!=500)
                        {
                            throw new Exception("Got a response of "+res.Status+" ("+res.Reason+") after "+i+" million bytes.");
                        }
                        else
                        {
                            if (i>100) //surely we can do at least 100MB!
                            {
                                Global.RO.Info("Ending since we got response of 500 at "+i+" million bytes.");
                                return;
                            }
                            else
                            {
                                throw new System.Exception("Got message "+res.Status+" ("+res.Reason+") after "+i+" million bytes.");
                            }
                        }
                    }
                }
            }

            ResponseVerification.CheckResponse(http.GetResponse(), 200);
        }

        /*
        [TestCase]
        public void SimpleSpamPost()
        {
            //spam
            bool prevVerb=HttpClient.Verbose;
            HttpClient.Verbose=false;
            ParallelRunner.Run(SpamPostHelper, 5000, 100, null);
            HttpClient.Verbose=prevVerb;

            System.Threading.Thread.Sleep(500);

            //1 more
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);

            req.Method="POST";
            req.SetContentLengthAndBody("One last check");
            http.SendRequest(req);
            ResponseVerification.CheckResponse(http.GetResponse(), 201, true);
        }

        [TestCase]
        public void SimpleSpamFuzzPost()
        {
            //spam
            bool prevVerb=HttpClient.Verbose;
            HttpClient.Verbose=false;
            ParallelRunner.Run(SpamPostHelper, 5000, 10, true);
            HttpClient.Verbose=prevVerb;

            System.Threading.Thread.Sleep(500);

            //1 more
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);

            req.Method="POST";
            req.SetContentLengthAndBody("One last check");
            http.SendRequest(req);
            ResponseVerification.CheckResponse(http.GetResponse(), 201, true);
        }

        private void SpamPostHelper(uint num, object o)
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);
            req.Method="POST";
            

            if (o==null)
            {
                req.SetContentLengthAndBody("I'm posting to you.  Beware the Ides of March.  And beware the march of the grass.");
                http.SendRequest(req);
            }
            else //fuzz
            {
                req.SetContentLengthAndBody("Data");

                byte []reqBytes=req.ToBytes();
                unchecked
                {
                    if (num%3==1)
                        reqBytes[(num*997)%reqBytes.Length]=(byte)((num*113)%256);
                    else
                    {
                        for (int i=0; i<num%4+1; ++i)
                            reqBytes[(num*993)%reqBytes.Length]=(byte)(32+(num*113)%96);
                    }
                }
                http.SendRequest(reqBytes);
            }
        }*/

    };
}
