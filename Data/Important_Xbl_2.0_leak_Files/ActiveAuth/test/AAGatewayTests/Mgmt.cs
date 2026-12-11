using System;
using System.Collections.Generic;

using ServerTestFramework;
using ServerTestFramework.Utilities;

using xonline.common.config;

namespace AAGatewayTests
{
    [TestGroup, TestCasePriority(1)]
    class Mgmt : TestNode
    {
        [TestCase/* Old (BugID = 106267)*/]
        [Description("Check that the list command gives back all of the mapped XRLs.")]
        public class P_Mgmt_List : AAGatewayTestBase
        {
            protected const string Newline = "\r\n";
            protected const string InterfaceString = "Interface:  ";
            protected const string NumServString = "Number of services: ";

            protected override void AAExecute ()
            {
                Dictionary<string, XrlMapping> mapped = GetMappedXRLs();
                XmgmtCommandResult[] results = ExecuteXmgmtCmd("e :authsg list");

                foreach (XmgmtCommandResult result in results)
                {
                    // A specific error should have been printed about this already
                    if (!result.Success)
                    {
                        throw new UnexpectedTestResultException(
                            String.Format("Command failed for {0}", result.Server));
                    }

                    if (result.Response == null)
                    {
                        throw new UnexpectedTestResultException(
                            String.Format("Got no response from {0}", result.Server));
                    }

                    // Parse the lines from the result
                    Dictionary<string, string> parsed = new Dictionary<string, string>(mapped.Count);
                    int pos = 0, string_end, line_end;

                    while (true)
                    {
                        // first line is the url
                        line_end = result.Response.IndexOf(Newline, pos);
                        if (line_end == -1) { goto parse_error; }

                        string url = result.Response.Substring(pos, line_end - pos);

                        if (url.StartsWith(NumServString))
                        {
                            break;
                        }

                        // now look for the interface
                        pos = line_end + Newline.Length;
                        line_end = result.Response.IndexOf(Newline, pos);
                        if (line_end == -1) { goto parse_error; }
                        string_end = result.Response.IndexOf(InterfaceString, pos, line_end - pos);
                        if (string_end == -1) { goto parse_error; }

                        string_end += InterfaceString.Length;
                        string interface_value = result.Response.Substring(string_end, line_end - string_end);

                        // skip down 3 lines
                        pos = line_end + Newline.Length;

                        for (int i = 0; i < 3; ++i)
                        {
                            line_end = result.Response.IndexOf(Newline, pos);
                            if (line_end == -1) { goto parse_error; }
                            pos = line_end + Newline.Length;
                        }

                        // add them to the dictionary
                        parsed.Add(url, interface_value);
                    }

                    bool good = true;
                    string currentEnv = Config.Environment.ToLower();

                    foreach (KeyValuePair<string, XrlMapping> kvp in mapped)
                    {
                        string lower = kvp.Key.ToLower();
                        string allInterface = null;
                        string effectiveInterface = null;

                        if (parsed.ContainsKey(lower))
                        {
                            foreach (XrlMapping.Entry entry in kvp.Value.Entries)
                            {
                                string env = entry.Environment.ToLower();

                                if (env == currentEnv)
                                {
                                    effectiveInterface = entry.VirtualInterface;
                                }
                                else if (env == "all")
                                {
                                    allInterface = entry.VirtualInterface;
                                }
                            }

                            effectiveInterface = effectiveInterface ?? allInterface;

                            if (parsed[lower] == effectiveInterface)
                            {
                                parsed.Remove(lower);
                                continue;
                            }
                        }

                        // if effective interface is null, the mapping isn't valid in this environment
                        if (effectiveInterface != null)
                        {
                            Global.RO.Error("Unable to find database mapping: {0} -> ", kvp.Key, effectiveInterface);
                            good = false;
                        }
                    }

                    foreach (KeyValuePair<string, string> kvp in parsed)
                    {
                        Global.RO.Error("Unable to find parsed mapping: {0} -> {1}", kvp.Key, kvp.Value);
                        good = false;
                    }

                    if (good)
                    {
                        continue;
                    }
                    else
                    {
                        throw new UnexpectedTestResultException();
                    }

                parse_error:
                    throw new AAGatewayException("Error encountered while processing list output:\n{0}",
                        result.Response);
                }
            }
        }

        [TestCase]
        [Description("Verify that reload does pick up changes to settings and mapped XRLs. This test, and every call to reload, will expect the XEvent.Id.AAGW_CONFIG_INFO event.")]
        public class P_Mgmt_Reload : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient client = null;
                HttpClient.Request request = null;

                try
                {
                    // unmap or we will fail
                    MapFromGatewayToVirtualInterfaceDEPRECATED(TestFDReflectPath, ReflectorVInterfaceName, false);
                    ReloadWithFail();

                    client = new HttpClient(AAGatewayServer);
                    request = new HttpClient.Request(DefaultHost,
                        TestFDReflectPath);
                }
                finally
                {
                    // map it
                    MapFromGatewayToVirtualInterfaceDEPRECATED(TestFDReflectPath, ReflectorVInterfaceName, true);
                }

                // first without reloading
                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseForGatewayUnknownService(response, request);

                // reload
                ReloadWithFail();

                // and now it should work
                client.SendRequest(request);
                response = client.GetResponse();

                CheckResponseAgainstRequest(response, request);
            }
        }
    }
}
