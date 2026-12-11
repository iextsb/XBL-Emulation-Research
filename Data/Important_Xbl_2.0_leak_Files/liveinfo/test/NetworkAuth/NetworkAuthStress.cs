using System;
using ServerTestFramework;
using ServerTestFramework.Database;

namespace LiveInfo.NetworkAuthorization.Stress
{
    [TestGroup]
    public class NetworkAuthorizationStress : TestNode
    {
        /// <summary>
        /// Stress test for GetNetworkAuthorizationList. This test validates that the server 
        /// can meet expected TPS requirements for this API.
        /// </summary>
        /// 
        /// <remarks>
        ///     <scenarios>
        ///     <b>Stress:</b> A request is made over and over and the results are validated
        ///     to ensure quality and efficiency of the GetLiveInfo API.
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     </section>
        ///
        ///     <dependencies>
        ///     None.
        ///     </dependencies>
        /// </remarks>
        [StressTest, Owner("BenRan")]
        public class GetNetworkAuthorizationList : TestNode
        {
            public override void PreRun()
            {

            }

            public override void Run()
            {

            }

            public override void PostRun()
            {

            }
        }
    }
}