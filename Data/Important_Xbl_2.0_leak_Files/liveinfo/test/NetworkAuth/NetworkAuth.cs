using System;
using System.Collections;
using System.Threading;
using System.Collections.Generic;
using System.Text;
using System.IO;
using System.Xml;
using System.Net;

using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.LiveService.LiveInfo;
using ServerTestFramework.Database;

using xonline.common.config;
using xonline.common.protocol;
using xonline.common.service;

namespace LiveInfo.NetworkAuthorization.Functional
{
    ///<HighLevel>
    ///The goal of this test plan is define the test coverage for the Network Authorization APIs. Included you will find API descriptions, a test matrix, and signoff criteria.
    ///
    ///<b>What is the Network Authorization List?</b>
    ///
    ///
    ///<b>How it works?</b>
    ///
    ///GetNetworkAuthorizationList only has one input value, and that is the title id to get an authorization list for. The title id is used to gather the network resources that a specific title is authorized to connect to. The frontdoor code walks through all of the rows in the table and builds an authorization list which is then cached for future requests.
    ///
    ///</HighLevel>
    ///<Goals>
    /// •	Verify that the items returned from the NSAL are as expected
    ///</Goals>
    ///<NonGoals>
    /// •	Test NPDB
    /// •	Test Client Side uses of this API
    /// •	Test other XSTS database tables and functionality
    /// •	Test STSConfig functionality
    ///</NonGoals>
    public class Doc
    {
    }

    [TestGroup]
    public class NetworkAuthorization : TestNode
    {
        /// <summary>
        /// BVT that verifies that a result is returned from GetNetworkAuthorizationList. A good 
        /// baseline case will be the dashboard getting it's own authorization list.  Even if the
        /// returned list is expected to be empty, this should still return succesfully.
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     BVT: A request is made for the dashboard authorization list
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     This test does no validation, it only verifies that a response is returned.
        ///     </section>
        /// </remarks>
        [TestCase, Description("BVT verifies that a result is returned from GetNetworkAuthorizationList")]
        [Owner("BenRan"), TestFrequency("Daily"), TestCasePriority(1)]
        public class BVT : TestNode
        {
            NetworkAuthHelper helper = null;

            public override void PreRun()
            {
                helper = new NetworkAuthHelper((UInt32)RandomEx.GlobalRandGen.Next());
                helper.GenerateEndpoints(1, 1);
                NetworkAuth.ReloadNetworkAuthorizationList();
            }

            public override void Run()
            {
                helper.Execute(false);

                foreach (var e in helper.Xrl.Response.authorizationList)
                {
                    Global.RO.Info("{0} [{1}]", e.GetServerString(), e.appliesTo);
                }
            }

            public override void PostRun()
            {
                helper.Dispose();
            }
        }

        [TestCase, Description("Reload the network authorization list")]
        [Owner("BenRan"), TestFrequency("Daily"), TestCasePriority(2)]
        public class ReloadNetworkAuthorizationList : TestNode
        {
            public override void Run()
            {
                NetworkAuth.ReloadNetworkAuthorizationList();
            }
        }

        /// <summary>
        /// </summary>
        ///
        /// <remarks>
        ///     <scenarios>
        ///     <b>Functional:</b> 
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     </section>
        /// </remarks>
        [TestCase, Description("Verifies that a request returns the expected resource list for various resource counts")]
        [Owner("BenRan"), TestFrequency("Daily"), TestCasePriority(1)]
        [CompoundCase("SinglePartnerOneEndpoint", 1, 1)]
        [CompoundCase("SinglePartnerTwoEndpoints", 1, 2)]
        [CompoundCase("SinglePartnerTenEndpoints", 1, 10)]
        [CompoundCase("SinglePartner50Endpoints", 1, 50)]
        [CompoundCase("SinglePartner199Endpoints", 1, 199)]
        [CompoundCase("SinglePartner200Endpoints", 1, 200)]
        [CompoundCase("MultiplePartnerOneEndpoint", 4, 1)]
        [CompoundCase("MultiplePartnerTwoEndpoints", 4, 2)]
        [CompoundCase("MultiplePartnerTenEndpoints", 4, 10)]
        [CompoundCase("MultiplePartner25Endpoints", 4, 25)]
        public class SimpleRequestVerify : TestNode
        {
            private NetworkAuthHelper helper;
            private UInt32 titleId;

            public override void PreRun()
            {
                titleId = (UInt32)RandomEx.GlobalRandGen.Next();
                helper = new NetworkAuthHelper(titleId);

                UInt32 businessPartnerCount = Convert.ToUInt32(MyValues[0]);
                UInt32 endpointCount = Convert.ToUInt32(MyValues[1]);

                helper.GenerateEndpoints(endpointCount, businessPartnerCount);
                NetworkAuth.ReloadNetworkAuthorizationList();
            }

            public override void Run()
            {
                helper.Execute();
            }

            public override void PostRun()
            {
                helper.Dispose();
            }
        }

        [TestCase, Description("Verifies that a request returns the expected resource list for various resource counts")]
        [Owner("BenRan"), TestFrequency("Daily"), TestCasePriority(3)]
        public class MoreThan200Endpoints : TestNode
        {
            private NetworkAuthHelper helper;

            public override void PreRun()
            {
                helper = new NetworkAuthHelper((UInt32)RandomEx.GlobalRandGen.Next());
                // Generate 210 endpoints
                helper.GenerateEndpoints(21, 10);
                NetworkAuth.ReloadNetworkAuthorizationList();
            }

            public override void Run()
            {
                // Verify the failure
                helper.Execute(HResult.E_FAIL);

                Global.RO.Success("Request failed as expected with more than 200 endpoints.");
            }

            public override void PostRun()
            {
                helper.Dispose();
            }
        }

        [TestCase, Description("Performance tests on the network authorization list reloading")]
        [Owner("BenRan"), TestFrequency("Daily"), TestCasePriority(2)]
        public class ReloadPerformance : TestNode
        {
            private NetworkAuthHelper helper;
            private UInt32 totalEndpoints = 100;

            public override void PreRun()
            {
                helper = new NetworkAuthHelper((UInt32)RandomEx.GlobalRandGen.Next());
                helper.GenerateEndpoints(totalEndpoints, 1);
                NetworkAuth.ReloadNetworkAuthorizationList();
            }

            public override void Run()
            {
                UInt32 endpointIncrement = 100;

                for (int i = 0; i < 10; i++)
                {
                    // Just make sure the request works
                    helper.Execute(false);

                    // Then add a bunch of endpoints to another title
                    NetworkAuth.GenerateEndpoints((UInt32)RandomEx.GlobalRandGen.Next(), endpointIncrement);
                    totalEndpoints += endpointIncrement;

                    DateTime reloadStart = DateTime.UtcNow;
                    NetworkAuth.ReloadNetworkAuthorizationList();
                    TimeSpan reloadTime = DateTime.UtcNow - reloadStart;

                    Global.RO.Info("Loaded {0} endpoints in {1} ms", totalEndpoints, (Int32)reloadTime.TotalMilliseconds);
                }
            }

            public override void PostRun()
            {
                helper.Dispose();
            }
        }

        [TestCase, Description("Verifies that a request returns the expected resource list for various resource counts")]
        [Owner("BenRan"), TestFrequency("Daily"), TestCasePriority(2)]
        public class MaximumRequestSize : TestNode
        {
            private NetworkAuthHelper helper;

            public override void PreRun()
            {
                helper = new NetworkAuthHelper((UInt32)RandomEx.GlobalRandGen.Next());
                // Generate 200 Endpoints with a bunch of max legth characters
                // Max length for all strings is 1014 bytes, remaining bytes are for other stuff
                helper.Endpoints = NetworkAuth.GenerateEndpoints(helper.TitleId, 100, 2, 269);
                NetworkAuth.ReloadNetworkAuthorizationList();
            }

            public override void Run()
            {
                // Don't auto verify the response
                helper.Execute(false);

                // We don't really need to verify the response contents, 
                // just that it's no longer than expected
                ValueCheck.Test("Response Count", 200, helper.Xrl.Response.authorizationListCount);
            }

            public override void PostRun()
            {
                helper.Dispose();
            }
        }

        [TestCase, Description("Checks that an invalid endpoint doesn't prevent valid values from loading")]
        [Owner("BenRan"), TestFrequency("Daily"), TestCasePriority(3)]
        [CompoundCase("InvalidProtocol", 100, 443, "www.xbox.com", 0, 0, "/", null)]
        [CompoundCase("InvalidPort", 2, 0, "www.xbox.com", 0, 0, "/", null)]
        [CompoundCase("InvalidServer", 2, 443, "--> || :) - :( - :O || <--", 0, 0, "/", null)]
        [CompoundCase("InvalidFromIp", 2, 443, "", Int32.MinValue, 0, "/", null)]
        [CompoundCase("InvalidToIp", 2, 443, "", 0, Int32.MinValue, "/", null)]
        [CompoundCase("MissingFromIp", 2, 443, "", 0x0100A8C0, 0, "/", null)]
        [CompoundCase("MissingToIp", 2, 443, "", 0, 0x0100A8C0, "/", null)]
        [CompoundCase("InvalidPath", 2, 443, "www.xbox.com", 0, 0, @"/Woot! o/-< o|-< o\-<", null)]
        //[CompoundCase("InvalidAppliesTo", 2, 443, "www.xbox.com", 0, 0, "/", ":( What is this!!!")]
        public class InvalidEndpoint : TestNode
        {
            private NetworkAuthHelper helper;

            public override void PreRun()
            {
                helper = new NetworkAuthHelper((UInt32)RandomEx.GlobalRandGen.Next());

                // Generate 10 endpoints
                helper.GenerateEndpoints(10, 1);

                // Then add one invalid one
                NetworkAuthorizationListItem endpoint = new NetworkAuthorizationListItem
                {
                    protocol = Convert.ToUInt16(MyValues[0]),
                    port = (UInt16)(Int32)MyValues[1],
                    server = (String)MyValues[2],
                    fromIP = (UInt32)(Int32)MyValues[3],
                    toIP = (UInt32)(Int32)MyValues[4],
                    path = (String)MyValues[5],
                    appliesTo = MyValues[6] == null ? helper.Endpoints[0].appliesTo : (String)MyValues[6],
                };

                endpoint.serverLen = (UInt16)endpoint.server.Length;
                endpoint.pathLen = (UInt16)endpoint.path.Length;
                endpoint.appliesToLen = (UInt16)endpoint.appliesTo.Length;

                helper.AddEndpoint(endpoint);

                try
                {
                    NetworkAuth.ReloadNetworkAuthorizationList();
                }
                // The invalid item may very well cause a load error, but we
                // want to ignore it, to see if the rest of the list loads
                catch { }
            }

            public override void Run()
            {
                helper.Execute();
            }

            public override void PostRun()
            {
                helper.Dispose();
            }
        }

        [TestCase, Description("Checks that an ip endpoint works properly")]
        [Owner("BenRan"), TestFrequency("Daily"), TestCasePriority(2)]
        [CompoundCase("SingleAddress", 0x0100A8C0, 0x0100A8C0)]
        [CompoundCase("ShortRange", 0x0100A8C0, 0x0200A8C0)]
        [CompoundCase("FullSubnet", 0xFF00A8C0, 0x0000A8C0)]
        [CompoundCase("LargeRange", 0x0000000A, 0x00000014)]
        [CompoundCase("AllAddresses", 0x00000000, 0xFFFFFFFF)]
        public class IPAddressEndpoint : TestNode
        {
            private NetworkAuthHelper helper;

            public override void PreRun()
            {
                helper = new NetworkAuthHelper((UInt32)RandomEx.GlobalRandGen.Next());
                helper.DumpLists = true;

                // Generate 1 endpoint
                helper.GenerateEndpoints(1, 1);

                // Generate an ip endpoint
                NetworkAuthorizationListItem endpoint = new NetworkAuthorizationListItem
                {
                    protocol = 0x01, // HTTP
                    port = 80,
                    server = "",
                    serverLen = 0,
                    fromIP = Convert.ToUInt32(MyValues[0]),
                    toIP = Convert.ToUInt32(MyValues[1]),
                    path = "/",
                    pathLen = 1,
                    appliesTo = helper.Endpoints[0].appliesTo,
                    appliesToLen = helper.Endpoints[0].appliesToLen,
                };

                helper.AddEndpoint(endpoint);

                try
                {
                    NetworkAuth.ReloadNetworkAuthorizationList();
                }
                // The invalid item may very well cause a load error, but we
                // want to ignore it, to see if the rest of the list loads
                catch { }
            }

            public override void Run()
            {
                helper.Execute();
            }

            public override void PostRun()
            {
                helper.Dispose();
            }
        }

        [TestCase, Description("Verifies the ordering of the return results")]
        public class EndpointOrdering : TestNode
        {
            private NetworkAuthHelper helper;

            protected override void EditInstances(ref List<CompoundCaseAttribute> instances)
            {
                var titleIds = new List<UInt32> {
                    0xFFFE07D1,
                    0xFFFF07D4,
                    0xFFFFDC01,
                    0xFFFFDC23,
                    0xFFFFDC48,
                    0x304807D1,
                    0x304E07D1,
                    0x305007D1,
                    0x305507D2,
                    0x314107D1,
                    0x325A07D1,
                    0x333207D1,
                    0x333707D1,
                    0x345007D0,
                    0x345007D3,
                    0x345007DB,
                    0x345007DD,
                    0x345007DE,
                    0x345907D0,
                    0x345907E5,
                    0x353507D1,
                    0x355407D1,
                    0x383607D1,
                    0x384B07D1,
                    0x394707D1,
                    0x395007D1,
                    0x415608B6,
                    0x423607D1,
                    0x423707D1,
                    0x423907D1,
                    0x42560804,
                    0x4256080D,
                    0x443007D2,
                    0x443407D1,
                    0x444607D1,
                    0x454107D5,
                    0x463707D1,
                    0x464D07D1,
                    0x465807D1,
                    0x473007D1,
                    0x473407D1,
                    0x475907D1,
                    0x475A07D1,
                    0x483907D1,
                    0x484707D1,
                    0x4B5A07D1,
                    0x4C3907D1,
                    0x4D4807D2,
                    0x4D5309CD,
                    0x4D5309DA,
                    0x4D5309E4,
                    0x4D5309F4,
                    0x4E4F07D1,
                    0x4E5707D1,
                    0x524A07D1,
                    0x534C07D2,
                    0x544807D1,
                    0x544A07D1,
                    0x54510897,
                    0x545707D1,
                    0x563107D1,
                    0x563807D1,
                    0x574307D1,
                    0x583207D1,
                    0x583307D1,
                    0x58480811,
                    0x5848085B,
                    0x58480869,
                    0x594C07D1,
                    0x594D07D2,
                    0x594D07D4,
                    0x594D07D5,
                    0x594D07D6,
                    0x594D07D8,
                    0x594D07D9,
                    0x594D07DA,
                    0x594D07DB,
                };

                foreach (var titleId in titleIds)
                {
                    instances.Add(new CompoundCaseAttribute(String.Format("0x{0:X8}", titleId), titleId));
                }
            }

            public override void PreRun()
            {
                helper = NetworkAuthHelper.FromTitleId((UInt32)MyValues[0]);
                helper.DumpLists = true;
            }

            public override void Run()
            {
                if (helper.Endpoints.Count == 0)
                {
                    throw new DidNotExecuteException("There are no endpoints configured for this title, so we won't bother testing it.");
                }

                helper.Execute();
            }

            public override void PostRun()
            {
                // Don't bother disposing because we didn't create
                // anything for this helper
                //helper.Dispose();
            }
        }

        [TestCase(185096, BugDatabase="ISSAll"), Description("Verify that duplicate non-expired endpoints aren't returned in the result")]
        public class DuplicateEndpoint : TestNode
        {
            private NetworkAuthHelper helper;

            public override void PreRun()
            {
                helper = new NetworkAuthHelper((UInt32)RandomEx.GlobalRandGen.Next());
                helper.DumpLists = true;

                // Generate 1 endpoint
                helper.GenerateEndpoints(1, 1);

                // Then prop it again
                NetworkAuth.PropEndpoint(helper.TitleId, helper.Endpoints[0]);

                try
                {
                    NetworkAuth.ReloadNetworkAuthorizationList();
                }
                // The invalid item may very well cause a load error, but we
                // want to ignore it, to see if the rest of the list loads
                catch { }
            }

            public override void Run()
            {
                helper.Execute();
            }

            public override void PostRun()
            {
                helper.Dispose();
            }
        }
    }
}