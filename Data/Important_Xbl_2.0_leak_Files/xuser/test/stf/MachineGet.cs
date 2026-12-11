using System;
using XUserTests;
using xonline.common.service;
using xonline.xuser.soap;
using xonline.common.config;
using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;
using System.ServiceModel;

namespace XUserTests
{
    [TestGroup, Owner("WisgT"), TestCasePriority(1)]
    class MachineGet : XUserTestGroup
    {

        [TestCase, Description("Verifies functionality for a user on one console")]
        public void SingleMachineFromPuid()
        {

            UserMachineHistoryEditor ume = XUserTestUtil.CreateUserMachineHistory("XE.067303653001", "XUser1Machin");

            XUserTestSoapClient client = XUserTestUtil.GetUserClient();

            xonline.xuser.soap.UserMachine[] machines = client.MachineGet(ume.UserPuid, null, null, null);
            if (machines.Length != 1)
            {
                throw new ExpectedValueCheckException(
                        string.Format("Expected 1 result from MachineGet got: {0}", machines.Length));
            }
            XUserTestUtil.PrintMachines(machines);
            XUserTestUtil.VerifyMachine(machines[0], ume);
            
        }

        [TestCase, Description("Attempts to get a machine list for a user not in the XSTS header")]
        public void SingleMachineUserPuidNotInSTS()
        {

            UserMachineHistoryEditor ume = XUserTestUtil.CreateUserMachineHistory("XE.067303653001", "XUser1Machin");
            UserMachineHistoryEditor ume2 = XUserTestUtil.CreateUserMachineHistory("XE.067303653002", "XUser2Machin");
            xonline.xuser.soap.UserMachine[] machines;
            XUserTestSoapClient client = XUserTestUtil.GetUserClient();
            try
            {
                machines = client.MachineGet(ume.UserPuid, null, null, null, ume2.UserPuid, null);
                throw new UnexpectedTestResultException("MachineGet should have thrown System.Net.WebException");
            }
            catch (System.Net.WebException)
            {
            }

        }

        [TestCase, Description("Attempts to get a machine list with NO XSTS header")]
        public void SingleMachineUserPuidNoSTS()
        {

            UserMachineHistoryEditor ume = XUserTestUtil.CreateUserMachineHistory("XE.067303653001", "XUser1Machin");
            UserMachineHistoryEditor ume2 = XUserTestUtil.CreateUserMachineHistory("XE.067303653002", "XUser2Machin");
            xonline.xuser.soap.UserMachine[] machines;
            XUserTestSoapClient client = XUserTestUtil.GetUserClient();
            try
            {
                machines = client.MachineGet(ume.UserPuid, true, null, false, null, null, false);
                throw new UnexpectedTestResultException("MachineGet should have thrown System.Net.WebException");
            }
            catch (System.Net.WebException)
            {
            }

        }


        [TestCase, Description("Verifies functionality for no consoles")]
        public void MachineGetPuidNoMachinesTest()
        {
            Puid puid = XUserTestUtil.CreateUser();
            XUserTestSoapClient client = XUserTestUtil.GetUserClient();
            xonline.xuser.soap.UserMachine[] machines = client.MachineGet((ulong)puid, null, null, null);
            if (machines.Length != 0)
            {
                throw new ExpectedNotValueCheckException(
                    string.Format("Expected 0 result from MachineGet got: {0}", machines.Length));
            }
        }

        [TestCase, Description("Verifies a user on multiple consoles")]
        public void MultipleMachinesFromPuid()
        {
            UserMachineHistoryEditor[] umes = XUserTestUtil.CreateUserMachineHistorys(100000, 10);

            XUserTestSoapClient client = XUserTestUtil.GetUserClient();
            xonline.xuser.soap.UserMachine[] machines = client.MachineGet(umes[0].UserPuid, null, null, null);
            if (machines.Length != 10)
            {
                throw new ExpectedValueCheckException(
                        string.Format("Expected 10 results from MachineGet got: {0}", machines.Length));
            }
            XUserTestUtil.VerifyMachines(machines, umes);
        }

        [TestCase, Description("Verifies FirstSign is correctly updated when dt_first_signin is updated")]
        public void NonNullFirstSignin()
        {
            // We want a fresh machine that has a NULL in the dt_first_signin
            UserMachineHistoryEditor ume = XUserTestUtil.CreateUserMachineHistory(null, null);

            XUserTestSoapClient client = XUserTestUtil.GetUserClient();

            xonline.xuser.soap.UserMachine[] machines = client.MachineGet(ume.UserPuid, null, null, null);
            if (machines.Length > 1)
            {
                throw new ExpectedValueCheckException(
                        string.Format("Expected 1 result from MachineGet got: {0}", machines.Length));
            }
            XUserTestUtil.PrintMachines(machines);
            XUserTestUtil.VerifyMachine(machines[0], ume);

            ume.FirstSignin = DateTime.Now.AddDays(-5);
            machines = client.MachineGet(ume.UserPuid, null, null, null);
            if (machines.Length != 1)
            {
                throw new ExpectedValueCheckException(
                        string.Format("Expected 1 result from MachineGet got: {0}", machines.Length));
            }
            XUserTestUtil.PrintMachines(machines);
            XUserTestUtil.VerifyMachine(machines[0], ume);

            
        }

        [TestCase, Description("Verifies LastSign is correctly updated when dt_last_signin is updated")]
        public void NonNullLastSignin()
        {

            UserMachineHistoryEditor ume = XUserTestUtil.CreateUserMachineHistory(null, null);

            XUserTestSoapClient client = XUserTestUtil.GetUserClient();

            xonline.xuser.soap.UserMachine[] machines = client.MachineGet(ume.UserPuid, null, null, null);
            if (machines.Length != 1)
            {
                throw new ExpectedValueCheckException(
                        string.Format("Expected 1 result from MachineGet got: {0}", machines.Length));
            }
            XUserTestUtil.PrintMachines(machines);
            XUserTestUtil.VerifyMachine(machines[0], ume);

            ume.LastSignin = DateTime.Now.AddDays(-2);
            machines = client.MachineGet(ume.UserPuid, null, null, null);
            if (machines.Length != 1)
            {
                throw new ExpectedValueCheckException(
                        string.Format("Expected 1 result from MachineGet got: {0}", machines.Length));
            }
            XUserTestUtil.PrintMachines(machines);
            XUserTestUtil.VerifyMachine(machines[0], ume);

            
        }

        [TestCase, Description("Verifies functionality for Machine Puid Lookup")]
        public void mPuidValid()
        {

            UserMachineHistoryEditor[] umes = XUserTestUtil.CreateUserMachineHistorys(110000, 5);

            XUserTestSoapClient client = XUserTestUtil.GetUserClient();

            xonline.xuser.soap.UserMachine[] machines = client.MachineGet(umes[0].UserPuid, umes[0].MachinePuid, null, null);
            if (machines.Length != 1)
            {
                throw new ExpectedValueCheckException(
                        string.Format("Expected 1 result from MachineGet got: {0}", machines.Length));
            }
            XUserTestUtil.PrintMachines(machines);
            XUserTestUtil.VerifyMachine(machines[0], umes[0]);
            
        }

        [TestCase, Description("Verifies functionality for Machine Puid Lookup")]
        public void MPuid0Valid()
        {
            UserMachineHistoryEditor ume = XUserTestUtil.CreateUserMachineHistory(null, null);
            UserMachineHistoryEditor[] umes = XUserTestUtil.CreateUserMachineHistorys(110000, 5);

            XUserTestSoapClient client = XUserTestUtil.GetUserClient();

            xonline.xuser.soap.UserMachine[] machines = client.MachineGet(umes[0].UserPuid, ume.MachinePuid, null, null);
            if (machines.Length != 0)
            {
                throw new ExpectedValueCheckException(
                        string.Format("Expected 1 result from MachineGet got: {0}", machines.Length));
            }
            
        }

        [TestCase, Description("Verifies functionality for Machine Friendly Lookup")]
        public void FriendlyName1Valid()
        {

            UserMachineHistoryEditor[] umes = XUserTestUtil.CreateUserMachineHistorys(120000, 5, true);

            XUserTestSoapClient client = XUserTestUtil.GetUserClient();

            xonline.xuser.soap.UserMachine[] machines = client.MachineGet(umes[1].UserPuid, null, umes[3].FriendlyName, null);
            if (machines.Length != 1)
            {
                throw new ExpectedValueCheckException(
                        string.Format("Expected 1 result from MachineGet got: {0}", machines.Length));
            }
            XUserTestUtil.PrintMachines(machines);
            XUserTestUtil.VerifyMachine(machines[0], umes[3]);
            
        }

        [TestCase, Description("Verifies functionality for Machine Friendly Lookup no results")]
        public void FriendlyName0Valid()
        {

            UserMachineHistoryEditor[] umes = XUserTestUtil.CreateUserMachineHistorys(120000, 5, true);

            XUserTestSoapClient client = XUserTestUtil.GetUserClient();

            xonline.xuser.soap.UserMachine[] machines = client.MachineGet(umes[1].UserPuid, null, umes[3].FriendlyName + "a", null);
            if (machines.Length != 0)
            {
                throw new ExpectedValueCheckException(
                        string.Format("Expected 1 result from MachineGet got: {0}", machines.Length));
            }
            
        }

        [TestCase, Description("Verifies functionality for Machine date Lookup using old schema entries")]
        public void SinceOldSchema()
        {

            UserMachineHistoryEditor[] umes = XUserTestUtil.CreateUserMachineHistorys(0, 10, false);

            XUserTestSoapClient client = XUserTestUtil.GetUserClient();
            // (dt_last_signin > @dt_since OR dt_last_signout > @dt_since)
            xonline.xuser.soap.UserMachine[] machines = client.MachineGet(umes[1].UserPuid, null, null, umes[4].LastSeen);
            if (machines.Length != 5)
            {
                throw new ExpectedValueCheckException(
                        string.Format("Expected 5 result from MachineGet got: {0}", machines.Length));
            }
            //XUserTestUtil.VerifyMachines(machines.A, umes);
            
        }

        [TestCase, Description("Verifies functionality for Machine date Lookup using new schema entries")]
        public void SinceNewSchema()
        {

            UserMachineHistoryEditor[] umes = XUserTestUtil.CreateUserMachineHistorys(0, 10, true);

            XUserTestSoapClient client = XUserTestUtil.GetUserClient();
            // (dt_last_signin > @dt_since OR dt_last_signout > @dt_since)
            xonline.xuser.soap.UserMachine[] machines = client.MachineGet(umes[1].UserPuid, null, null, umes[4].LastSignout);
            if (machines.Length != 5)
            {
                throw new ExpectedValueCheckException(
                        string.Format("Expected 5 result from MachineGet got: {0}", machines.Length));
            }
            //XUserTestUtil.VerifyMachines(machines.A, umes);
            
        }

        [TestCase, Description("Verifies functionality for MachineGet with all fields")]
        public void AllFieldsSearch1Valid()
        {

            UserMachineHistoryEditor[] umes = XUserTestUtil.CreateUserMachineHistorys(142000, 10, true);

            XUserTestSoapClient client = XUserTestUtil.GetUserClient();
            // (dt_last_signin > @dt_since OR dt_last_signout > @dt_since)
            xonline.xuser.soap.UserMachine[] machines = client.MachineGet(umes[7].UserPuid, umes[7].MachinePuid, umes[7].FriendlyName, umes[4].LastSignout);
            if (machines.Length != 1)
            {
                throw new ExpectedValueCheckException(
                        string.Format("Expected 1 result from MachineGet got: {0}", machines.Length));
            }
            
        }

        [TestCase, Description("Verifies functionality for MachineGet with all fields for no results")]
        public void AllFieldsSearch0Valid()
        {

            UserMachineHistoryEditor[] umes = XUserTestUtil.CreateUserMachineHistorys(143000, 10, true);

            XUserTestSoapClient client = XUserTestUtil.GetUserClient();
            // (dt_last_signin > @dt_since OR dt_last_signout > @dt_since)
            xonline.xuser.soap.UserMachine[] machines = client.MachineGet(umes[3].UserPuid, umes[3].MachinePuid, umes[3].FriendlyName, umes[4].LastSignout);
            if (machines.Length != 0)
            {
                throw new ExpectedValueCheckException(
                        string.Format("Expected 0 result from MachineGet got: {0}", machines.Length));
            }
            
        }

        [TestCase, Description("Verifies functionality for a user on one PC")]
        public void SinglePCFromPuid()
        {

            UserEditor ue = UserEditor.CreateNew();
            MachineEditor me = MachineEditor.CreateNew(MachineType.PC);
            UserMachineHistoryEditor ume = UserMachineHistoryEditor.CreateOrUseExisting(ue.Puid, me.Id);

            XUserTestSoapClient client = XUserTestUtil.GetUserClient();

            xonline.xuser.soap.UserMachine[] machines = client.MachineGet(ume.UserPuid, null, null, null);
            if (machines.Length != 1)
            {
                throw new ExpectedValueCheckException(
                        string.Format("Expected 1 result from MachineGet got: {0}", machines.Length));
            }
            XUserTestUtil.PrintMachines(machines);
            XUserTestUtil.VerifyMachine(machines[0], ume);
            
        }

        [TestCase, Description("Verifies functionality for a user on one PC")]
        public void SinglePhoneFromPuid()
        {

            UserEditor ue = UserEditor.CreateNew();
            MachineEditor me = MachineEditor.CreateNew(MachineType.Phone);
            UserMachineHistoryEditor ume = UserMachineHistoryEditor.CreateOrUseExisting(ue.Puid, me.Id);

            XUserTestSoapClient client = XUserTestUtil.GetUserClient();

            xonline.xuser.soap.UserMachine[] machines = client.MachineGet(ume.UserPuid, null, null, null);
            if (machines.Length != 1)
            {
                throw new ExpectedValueCheckException(
                        string.Format("Expected 1 result from MachineGet got: {0}", machines.Length));
            }
            XUserTestUtil.PrintMachines(machines);
            XUserTestUtil.VerifyMachine(machines[0], ume);
            
        }

        [TestCase, Description("Verifies functionality for Duplicate consoles")]
        public void DuplicateMachineTest()
        {

            MachineEditor me1 = MachineEditor.CreateNew(MachineType.Xbox360);
            ulong dupePuid2 = XUserTestUtil.CreateDuplicateXbox360Machine(me1.ConsoleId);
            UserEditor ue = UserEditor.CreateNew();
            MachineEditor me2 = MachineEditor.CreateOrUseExistingId(dupePuid2);
            UserMachineHistoryEditor ume = UserMachineHistoryEditor.CreateOrUseExisting(ue.Puid, me1.Id);

            XUserTestSoapClient client = XUserTestUtil.GetUserClient();

            xonline.xuser.soap.UserMachine[] machines = client.MachineGet(ume.UserPuid, null, null, null);
            if (machines.Length != 1)
            {
                throw new ExpectedValueCheckException(
                        string.Format("Expected 1 result from MachineGet got: {0}", machines.Length));
            }
            XUserTestUtil.PrintMachines(machines);
            XUserTestUtil.VerifyMachine(machines[0], ume);
            me1.CompletelyRemoveMachine();
            me2.CompletelyRemoveMachine();
            
        }

    }
}
