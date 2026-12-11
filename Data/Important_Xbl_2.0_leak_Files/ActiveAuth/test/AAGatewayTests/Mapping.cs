using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading;

using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Auth;

using xonline.common.protocol;

namespace AAGatewayTests
{
    [TestGroup, TestCasePriority(2)]
    class Mapping : TestNode
    {
        /// <summary>
        /// Will increase the number of mappings by the given amount, then test that all of those mappings work.
        /// </summary>
        public class P_Mapping_Number : AAGatewayTestBase
        {
            protected int Count = 0;

            protected int RespCount = 0;
            protected ManualResetEvent Blocker = new ManualResetEvent(true);

            protected BitArray GetResps, PostResps;

            public P_Mapping_Number (int count)
            {
                Count = count;
                GetResps = new BitArray(count);
                PostResps = new BitArray(count);
            }

            private const string MappingNumberSubname = "authsg/MappingNumber";
            private const string MappingPreConstruct = TestFDReflectFolderPath + MappingNumberSubname;

            private string CreateMappingPath (int i)
            {
                return MappingPreConstruct + i.ToString();
            }

            protected override void AAExecute ()
            {
                string last_path = CreateMappingPath(Count - 1);
                string check = ExecuteScalarSQL("Select vc_policy_key from t_activeauth_policies " +
                    "where vc_policy_key = '" + last_path + "'");

                // need to add an entry for each of the N forwards
                if (check != last_path)
                {
                    Global.RO.Debug("Beginning config for " + Name);

                    for (int i = 0; i < Count; ++i)
                    {
                        string path = CreateMappingPath(i);

                        MapFromGatewayToVirtualInterfaceDEPRECATED(path, ReflectorVInterfaceName, true);
                        SetModulePolicyDEPRECATED(path);
                    }

                    Global.RO.Debug("Reloading for " + Name);

                    ReloadWithFail();
                    ReloadModule();
                    ReloadXrlscan();

                    Global.RO.Debug("Config finished for " + Name);
                }

                HttpClient.Request request_get = new HttpClient.Request(DefaultHost,
                    TestFDReflectPath);
                request_get.Method = "GET";

                HttpClient.Request request_post = new HttpClient.Request(DefaultHost,
                    TestFDReflectPath);
                request_post.Method = "POST";
                request_post.OtherHeaders.AddLast("Content-Type: text/xml");
                request_post.SetContentLengthAndBody("PS This is a POST <script>.");

                // we use this to not quit 
                RespCount = 0;
                if (!Blocker.Reset())
                {
                    throw new Exception("Could not reset the sync obj.");
                }

                GetResps.SetAll(false);
                PostResps.SetAll(false);

                // kick off a whole bunch of async requests
                for (int i = 0; i < Count; ++i)
                {
                    HttpClient Client1 = new HttpClient(AAGatewayServer);
                    HttpClient Client2 = new HttpClient(AAGatewayServer);

                    string path = CreateMappingPath(i);

                    request_get.URI = path;
                    request_post.URI = path;

                    Client1.SendReceiveAsync(request_get, true, ProcessResponses);
                    Client2.SendReceiveAsync(request_post, true, ProcessResponses);
                    Thread.Sleep(10);
                }

                Global.RO.Debug("Waiting for responses for " + Name);
                Blocker.WaitOne();

                for (int i = 0; i < Count; ++i)
                {
                    if (!GetResps[i])
                    {
                        throw new UnexpectedTestResultException(
                            String.Format("Did not receive response for GET {0}", CreateMappingPath(i)));
                    }
                }

                for (int i = 0; i < Count; ++i)
                {
                    if (!PostResps[i])
                    {
                        throw new UnexpectedTestResultException(
                            String.Format("Did not receive response for POST {0}", CreateMappingPath(i)));
                    }
                }
            }

            protected void ProcessResponses (HttpClient.Response response)
            {
                try
                {
                    if (response == null)
                    {
                        Global.RO.Error("A response was null.");
                        return;
                    }

                    if (response.Exception != null)
                    {
                        Global.RO.Error("There was an error getting the response:\n" + response.Exception.Message);
                    }

                    if (response.Status != 200)
                    {
                        Global.RO.Error("Received a negative response:\n" + response.ToString());
                        return;
                    }

                    TestFdReflectorResponse reflected = new TestFdReflectorResponse();
                    reflected.ReadBytes(response.ContentBytes);

                    if (reflected == null)
                    {
                        Global.RO.Error("Response did not parse as reflected:\n" + response.ToString());
                        return;
                    }

                    string uri = reflected.HttpRequest.URLAndQueryString;

                    if (!uri.StartsWith(MappingPreConstruct))
                    {
                        Global.RO.Error("Reflected request was not from this test:\n" + response.ToString());
                        return;
                    }

                    int i;

                    if (!int.TryParse(uri.Substring(MappingPreConstruct.Length), out i))
                    {
                        Global.RO.Error("Reflected request did not contain the number:\n" + response.ToString());
                        return;
                    }

                    if (reflected.HttpRequest.Method == "GET")
                    {
                        if (reflected.HttpRequest.Content != null && reflected.HttpRequest.Content.Length > 0)
                        {
                            Global.RO.Error("Reflected GET request had a body:\n" + response.ToString());
                            return;
                        }

                        lock (GetResps)
                        {
                            GetResps.Set(i, true);
                        }
                    }
                    else if (reflected.HttpRequest.Method == "POST")
                    {
                        if (reflected.HttpRequest.Content == null)
                        {
                            Global.RO.Error("Reflected POST request did not have a body:\n" + response.ToString());
                            return;
                        }

                        if (Encoding.UTF8.GetString(reflected.HttpRequest.Content) != "PS This is a POST <script>.")
                        {
                            Global.RO.Error("Reflected POST request did not have the correct body:\n" + response.ToString());
                            return;
                        }

                        lock (PostResps)
                        {
                            PostResps.Set(i, true);
                        }
                    }
                    else
                    {
                        Global.RO.Error("Reflected request had an invalid method:\n" + response.ToString());
                    }
                }
                catch (Exception e)
                {
                    Global.RO.Error("There was an error dealing with the response:\n" + e.Message);
                }
                finally
                {
                    // Do the async thing
                    if (Interlocked.Increment(ref RespCount) == 2 * Count)
                    {
                        if (!Blocker.Set())
                        {
                            Global.RO.Error("Failed to set the sync obj, " + Name + " cannot complete.");
                        }
                    }
                }
            }
        }

        [TestCase]
        [Description("Creates 100 XRL mappings and exercises each one with a GET and a POST.")]
        public class P_Mapping_100 : P_Mapping_Number
        {
            public P_Mapping_100 () : base(100) { }
        }

        [TestCase]
        [Description("Creates 1,000 XRL mappings and exercises each one with a GET and a POST.")]
        [Ignore]
        public class P_Mapping_1000 : P_Mapping_Number
        {
            public P_Mapping_1000 () : base(1000) { }
        }

        [TestCase]
        [Description("Creates 10,000 XRL mappings and exercises each one with a GET and a POST.")]
        [Ignore]
        public class P_Mapping_10000 : P_Mapping_Number
        {
            public P_Mapping_10000 () : base(10000) { }
        }
    }
}
