using System;
using System.Collections;
using System.Collections.Generic;

using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;

using xonline.common.config;
using xonline.common.protocol;
using xonline.common.service;

using PirateSGTest;

namespace AAGatewayTests
{
    [TestGroup, TestCasePriority(2)]
    class Instances : TestNode
    {
        /// <summary>The instances that are used by tests.</summary>
        public InstanceEditor[] TestInstances = new InstanceEditor[2];

        public const string MainPolicyKey = AAGatewayTestBase.TestFDReflectFolderPath + "authsg/Instances/Main";
        public const int MainPolicyInstance = 0;

        public const string SharedPolicyKey = AAGatewayTestBase.TestFDReflectFolderPath + "authsg/Instances/Shared";

        public override void PreRun ()
        {
            // if the environment doesn't have a load balancer, create instances for testing
            // if it does, use the existing ones so that we go through the it
            if (EnvironmentHasLoadBalancer)
            {
                TestInstances[0] = InstanceEditor.FromName("activeauth");
                TestInstances[1] = InstanceEditor.FromName("avatar");
            }
            else
            {
                for (int i = 0; i < TestInstances.Length; ++i)
                {
                    string name = "TestInst" + i;

                    InstanceEditor current = InstanceEditor.CreateOrUseExisting(name);
                    current.Hostname = name;

                    TestInstances[i] = current;
                }
            }

            // create policies
            string currentEnv = Config.Environment;

            ActiveAuthHttpConfig.PolicyEntry MainPolicy = new ActiveAuthHttpConfig.PolicyEntry()
            {
                Path = MainPolicyKey,
                Environment = currentEnv,
                Instance = TestInstances[MainPolicyInstance].Name
            };

            SharedSetup.ConfigureUri(MainPolicy);

            for (int i = 0; i < TestInstances.Length; ++i)
            {
                ActiveAuthHttpConfig.PolicyEntry sharedPolicy = new ActiveAuthHttpConfig.PolicyEntry()
                {
                    Path = SharedPolicyKey,
                    Environment = currentEnv,
                    Instance = TestInstances[i].Name,
                    AllowListHeadersIncoming = "InstanceHeader" + i
                };

                SharedSetup.ConfigureUri(sharedPolicy);
            }

            // reload everything
            SharedSetup.Reload();
        }

        public override void PostRun ()
        {
            for (int i = 0; i < TestInstances.Length; ++i)
            {
                TestInstances[i] = null;
            }
        }

        /// <summary>
        /// True if we expect a load balancer to be present; false if not.
        /// </summary>
        protected bool EnvironmentHasLoadBalancer
        {
            get
            {
                string currentEnv = Config.Environment.ToLower();

                if (currentEnv == "xblob")
                {
                    return false;
                }

                return true;
            }
        }

        public class InstanceTestBase : AAGatewayTestBase
        {
            protected Instances InstancesGroupParent
            {
                get
                {
                    TestNode parent = Parent;
                    while (parent != null)
                    {
                        Instances ans = parent as Instances;
                        if (ans != null)
                        {
                            return ans;
                        }
                        parent = parent.Parent;
                    }

                    return null;
                }
            }

            protected InstanceEditor GetInstance(int index)
            {
                Instances inst = InstancesGroupParent;
                return inst.TestInstances[index % inst.TestInstances.Length];
            }

            protected void AddReflectRequest (HttpClient.Request request)
            {
                request.Method = "POST";
                request.OtherHeaders.AddLast("Content-type: text/xml");

                TestFdReflectorRequest refreq = new TestFdReflectorRequest();
                refreq.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                refreq.ActionValue = TestFdReflectorRequest.Action.Reflect;

                request.SetContentLengthAndBody(refreq.ToArray());
            }
        }


        [TestCase]
        [Description("No Host header at all.")]
        public class NoHostHeaderHTTP11 : InstanceTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient client = new HttpClient(AAGatewayServer);
                HttpClient.Request request = new HttpClient.Request(null, MainPolicyKey);
                AddReflectRequest(request);

                client.SendRequest(request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseForBadRequest(response);
            }
        }


        [TestCase]
        [Description("Correct host header value; just to make sure that it will work.")]
        public class CorrectHostHeader : InstanceTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient client = new HttpClient(AAGatewayServer);
                HttpClient.Request request = new HttpClient.Request(GetInstance(MainPolicyInstance).Hostname, MainPolicyKey);
                AddReflectRequest(request);

                client.SendRequest(request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseAgainstRequest(response, request);
            }
        }


        [TestCase]
        [Description("Wrong host header value; the value we pass in is for a different instance.")]
        public class WrongHostHeader : InstanceTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient client = new HttpClient(AAGatewayServer);
                HttpClient.Request request = new HttpClient.Request(GetInstance(MainPolicyInstance + 1).Hostname, MainPolicyKey);
                AddReflectRequest(request);

                client.SendRequest(request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseForModuleBlock(response);
            }
        }
    }
}
