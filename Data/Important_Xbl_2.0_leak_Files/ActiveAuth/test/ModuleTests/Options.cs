using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace PirateSGTest
{
    [TestGroup, TestCasePriority(3), EnvRequirement("Manual")]
    public class TestSetupOptions: ActiveAuthTestBaseGroup
    {
        //
        [TestCase, Description("Turn on debug spew for the http client")]
        public void VerboseHttpOutput()
        {
            HttpClient.Verbose=true;
        }
    }
}