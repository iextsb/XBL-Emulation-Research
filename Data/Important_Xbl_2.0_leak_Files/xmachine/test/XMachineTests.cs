using System;

using xonline.common.service;
using xonline.server.xmachine.fd.soap;

using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;

namespace XMachineTests
{
    public class XMachineTestUtil
    {
        public delegate void SimpleCall();

        //xrlscan will block calls that exceed the content length and return 404.  This will execute code expecting a 404 WebException.
        public static void ExecuteCallExpecting404(SimpleCall call)
        {
            try
            {
                call();
            }
            catch (System.Net.WebException we)
            {
                if (we.Response is System.Net.HttpWebResponse)
                {
                    if ((int)((System.Net.HttpWebResponse)we.Response).StatusCode==404)
                    {
                        Global.RO.Debug("Got expected HTTP error: "+we.Message);
                        return;
                    }
                }

                throw;
            }

            throw new UnexpectedTestResultException("Call unexpectedly succeeded.");
        }

        public static void ExecuteCallExpectingSoapError(SimpleCall call, string substringMatch)
        {
            try
            {
                call();
            }
            catch (System.Web.Services.Protocols.SoapException se)
            {
                if (se.Message.ToLower().Contains(substringMatch.ToLower()))
                {
                    Global.RO.Debug("Got expected SOAP error: "+se.Message);
                    return;
                }

                throw;
            }

            throw new UnexpectedTestResultException("Call unexpectedly succeeded.");
        }

        public static ulong CreateXbox360Machine()
        {
            KdcClientXbox360 client=new KdcClientXbox360();
            client.ExecuteXmacs(true);

            ulong puid=client.XmacsOutput.MachineId;
            Global.RO.Debug("Created Xbox360: MachineId=0x{0:X} ConsoleId={1} CertHash=0x{2}", puid, client.XmacsOutput.ConsoleId, Hexer.tohex(client.XmacsRequest.Input.FindConsoleCertificateInPreauths().ComputeHash()));
            return puid;
        }

        public static ulong CreateDuplicateXbox360Machine(string consoleId)
        {
            KdcClientXbox360 client=new KdcClientXbox360();
            client.CreateXmacsRequest();
            client.XmacsRequest.Input.ConsoleId=consoleId;
            client.XmacsRequest.Input.ConsoleCert=new ConsoleCertificate();
            client.XmacsRequest.Input.ConsoleCert.SetConsoleIdFromGamertag(client.XmacsRequest.Input.ConsoleId);
            client.XmacsRequest.Input.ConsoleCert.ConsolePublicKey.GenerateRandomKey();
            client.XmacsRequest.Input.ConsoleCert.Sign();
            client.ExecuteXmacs(true);

            ulong puid=client.XmacsOutput.MachineId;
            Global.RO.Debug("Created Xbox360: MachineId=0x{0:X} ConsoleId={1} CertHash=0x{2}", puid, client.XmacsOutput.ConsoleId, Hexer.tohex(client.XmacsRequest.Input.FindConsoleCertificateInPreauths().ComputeHash()));
            return puid;
        }

        public static string CreateUnlimitedPCVoucher()
        {
            string voucher=TokendbWS.CreatePanoramaVoucher(-1);
            Global.RO.Debug("Created new unlimited use count PC voucher: "+voucher+"(Hash=0x"+Hexer.tohex(TokendbWS.GetHashForPanoramaVoucher(voucher))+")"); //CreatePanoramaVoucher already has debug output
            return voucher;
        }

        public static ulong CreatePCMachine(string voucher)
        {
            KdcClientPC client=new KdcClientPC();
            client.CreateXmacsRequest();
            client.XmacsRequest.Input.SponsorToken=voucher;
            client.ExecuteXmacs(true);

            ulong puid=client.XmacsOutput.MachineId;
            Global.RO.Debug("Created PC: MachineId=0x{0:X} ConsoleId={1} Voucher={2}(Hash=0x{3}) PcId=0x{4}", puid, client.XmacsOutput.ConsoleId, voucher, Hexer.tohex(TokendbWS.GetHashForPanoramaVoucher(voucher)), client.XmacsRequest.Input.PcId);
            return puid;
        }

        public static ulong CreatePhoneMachine()
        {
            //TODO: At some point in the future maybe use the sts client to do this?
            MachineEditor mach=MachineEditor.CreateNew(MachineType.Phone);
            Global.RO.Debug("Created Phone: MachineId=0x{0:X} ConsoleId={1}", mach.Id, mach.ConsoleId);
            return mach.Id;
        }

        public static void ReloadConfig()
        {
            String xmgmtText;

            if (!ManagementConsole.ExecuteOnAllIISProcess(xonline.common.config.Interface.xmachine, "xmachine", "xmachine configcacherefresh", out xmgmtText))
            {
                // This just means that XMachine isn't running yet so we can ignore this error
                if (!xmgmtText.Contains("No process id for w3wp:xmachine seems to be running"))
                {
                    throw new UnexpectedTestResultException("Unable to reload configuration: " + xmgmtText);
                }
            }

            xonline.common.config.Config.DiscardCachedValues();
        }
    }
}
