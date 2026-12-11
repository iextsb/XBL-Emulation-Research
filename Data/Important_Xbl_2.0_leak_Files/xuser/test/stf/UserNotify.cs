using System;
using System.ServiceModel;
using System.Net;
using System.IO;
using XUserTests;

using xonline.common.service;
using xonline.common.config;

using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;

namespace XUserTests
{
    [TestGroup, Owner("WisgT"), TestCasePriority(1)]
    class UserNotify : TestNode
    {

        [TestCase, Description("Verifies basic UserNotify functionality")]
        public void BasicTest()
        {

            XUserNotify xuserPost = new XUserNotify();

            UserMachineHistoryEditor ume = XUserTestUtil.CreateUserMachineHistory(null, null);
            Global.RO.Debug("Machine {0}, User: {1}", ume.MachinePuid, ume.UserPuid);
            xuserPost.SetUserMachinePair((Int64)ume.MachinePuid, (Int64)ume.UserPuid);
            HttpStatusCode resp = xuserPost.GetResponse();
            if (resp != HttpStatusCode.OK)
            {
                throw new ExpectedValueCheckException("Unexpected result from UserNotify got", HttpStatusCode.OK, resp);
            }
            if (ume.LastSignin == null)
            {
                throw new ExpectedValueCheckException("LastSignin not set");
            }

            if (ume.LastSignout != null)
            {
                throw new ExpectedValueCheckException("LastSigout was set");
            }
        }

        [TestCase, Description("Sets the Sign and out fields")]
        public void SignInAndOut()
        {

            XUserNotify xuserPost = new XUserNotify();

            UserMachineHistoryEditor ume = XUserTestUtil.CreateUserMachineHistory(null, null);
            xuserPost.SetUserMachinePair((Int64)ume.MachinePuid, (Int64)ume.UserPuid);
            HttpStatusCode resp = xuserPost.GetResponse();
            if (resp != HttpStatusCode.OK)
            {
                throw new ExpectedValueCheckException(
                           string.Format("Expected {0} result from UserNotify got: {1}", HttpStatusCode.OK, resp));
            }
            System.Threading.Thread.Sleep(1000);
            // need a new instance after sending
            xuserPost = new XUserNotify();
            xuserPost._SingOut = 1;
            xuserPost.SetUserMachinePair((Int64)ume.MachinePuid, (Int64)ume.UserPuid);
            resp = xuserPost.GetResponse();
            if (resp != HttpStatusCode.OK)
            {
                throw new ExpectedValueCheckException("Unexpected result from UserNotify got", HttpStatusCode.OK, resp);
            }

            if (ume.LastSignin == null)
            {
                throw new ExpectedValueCheckException("LastSignin not set");
            }

            if (ume.LastSignout == null)
            {
                throw new ExpectedValueCheckException("LastSignout not set");
            }

            if (ume.LastSignout < ume.LastSignin)
            {
                throw new ExpectedValueCheckException("LastSignout < LastSignin", ume.LastSignout, ume.LastSignin);
            }
        }

        [TestCase, Description("Sets the Sign and out fields in the same post")]
        public void SignInAndOutInSamePost()
        {

            XUserNotify xuserPost = new XUserNotify();

            UserMachineHistoryEditor ume = XUserTestUtil.CreateUserMachineHistory(null, null);
            xuserPost.SetUserMachinePair((Int64)ume.MachinePuid, (Int64)ume.UserPuid);
            xuserPost.FillStream();

            // need a new instance after sending
            xuserPost._SingOut = 1;
            xuserPost.FillStream();
            HttpStatusCode resp = xuserPost.GetResponse();
            if (resp != HttpStatusCode.OK)
            {
                throw new ExpectedValueCheckException("Unexpected result from UserNotify got", HttpStatusCode.OK, resp);
            }

            if (ume.LastSignin == null)
            {
                throw new ExpectedValueCheckException("LastSignin not set");
            }

            if (ume.LastSignout == null)
            {
                throw new ExpectedValueCheckException("LastSignout not set");
            }
            // todo: time might be ==
            if (ume.LastSignout < ume.LastSignin)
            {
                throw new ExpectedValueCheckException("LastSignout < LastSignin", ume.LastSignout, ume.LastSignin);
            }
            Global.RO.Debug("LastSignout: {0} LastSignin: {1}", ume.LastSignout, ume.LastSignin);
        }

        [TestCase, Description("Verifies that machine history is created for each user")]
        public void MultipleUsersPerMachine()
        {

            XUserNotify xuserPost = new XUserNotify();

            MachineEditor me = MachineEditor.CreateNew();
            UserEditor[] ues = XUserTestUtil.CreateUserEditors(4);
            Int64[] puids = new Int64[ues.Length];
            for (int i = 0; i < ues.Length; i++)
            {
                puids[i] = (Int64)ues[i].Puid;
            }
            xuserPost.SetUserMachinePair((Int64)me.Id, puids);

            HttpStatusCode resp = xuserPost.GetResponse();
            if (resp != HttpStatusCode.OK)
            {
                throw new ExpectedValueCheckException("Unexpected result from UserNotify got", HttpStatusCode.OK, resp);
            }

            UserMachineHistoryEditor[] umes = new UserMachineHistoryEditor[ues.Length];
            for (int i = 0; i < ues.Length; i++)
            {
                umes[i] = UserMachineHistoryEditor.FromId(ues[i].Puid, me.Id);
            }
            int index = 0;
            foreach (UserMachineHistoryEditor ume in umes)
            {
                if (ume.LastSignin == null)
                {
                    throw new ExpectedValueCheckException(
                        string.Format("LastSignin not set for index{0}", index));
                }

                if (ume.LastSignout != null)
                {
                    throw new ExpectedValueCheckException(
                        string.Format("LastSigout was set for index{0}", index));

                }
                index++;
            }

        }


        [TestCase, Description("Duplicate entries should not causes any issues")]
        [CompoundCase("{0}", 5)]
        [CompoundCase("{0}", 20)]
        public void DuplicatesInPost(TestNode self)
        {

            int count = (int)self.MyValues[0];
            XUserNotify xuserPost = new XUserNotify();

            UserMachineHistoryEditor ume = XUserTestUtil.CreateUserMachineHistory(null, null);
            xuserPost.SetUserMachinePair((Int64)ume.MachinePuid, (Int64)ume.UserPuid);
            for (int i = 0; i < count; i++)
            {
                xuserPost.FillStream();
            }

            HttpStatusCode resp = xuserPost.GetResponse();
            if (resp != HttpStatusCode.OK)
            {
                throw new ExpectedValueCheckException("Unexpected result from UserNotify got", HttpStatusCode.OK, resp);
            }
            if (ume.LastSignin == null)
            {
                throw new ExpectedValueCheckException("LastSignin not set");
            }

            if (ume.LastSignout != null)
            {
                throw new ExpectedValueCheckException("LastSigout was set");
            }

        }

        [TestCase, Description("Sends an incomplete post")]
        public void PartialPost()
        {
            XUserNotify xuserPost = new XUserNotify();

            UserMachineHistoryEditor[] umes = XUserTestUtil.CreateUserMachineHistorys(0, 3, false);
            for (int i = 0; i < umes.Length - 1; i++)
            {
                xuserPost.SetUserMachinePair((Int64)umes[i].MachinePuid, (Int64)umes[i].UserPuid);
                xuserPost.FillStream();
            }
            BinaryWriter bw = xuserPost.OpenStreamWriter();
            xuserPost.SetUserMachinePair((Int64)umes[umes.Length - 1].MachinePuid, (Int64)umes[umes.Length - 1].UserPuid);
            bw.Write((Int16)xuserPost._notificationType);
            bw.Write((Int16)xuserPost._notificationLength);
            bw.Write((UInt32)xuserPost._sgIp);
            bw.Write((UInt32)xuserPost._spi);
            bw.Write((UInt64)xuserPost._mPuid);
            bw.Write((UInt32)xuserPost._reserved);

            //Int64[4] – puids
            foreach (ulong uPuid in xuserPost._uPuids)
            {
                bw.Write((UInt64)uPuid);
            }
            bw.Write((UInt32)xuserPost._clientIp + 1); // host reveres client IP

            // missing the last Uint32
            try
            {
                HttpStatusCode resp = xuserPost.GetResponse();
                if (resp != HttpStatusCode.OK)
                {
                    throw new ExpectedValueCheckException("Unexpected result from UserNotify got", HttpStatusCode.OK, resp);
                }
            }
            catch (System.Net.WebException)
            {
            }
            for (int i = 0; i < umes.Length; i++)
            {
                if (umes[i].LastSignin != null)
                {
                    throw new ExpectedValueCheckException(
                        string.Format("LastSignin set for ume {0}", i));
                }

                if (umes[i].LastSignout != null)
                {
                    throw new ExpectedValueCheckException(
                        string.Format("LastSignin set for ume {0}", i));
                }
            }

        }

        [TestCase, Description("Sends a list of notifies to modify")]
        [CompoundCase("{0}", 10)]
        [CompoundCase("{0}", 200)]
        public void BufferedPost(TestNode self)
        {
            int umiCount = (int)self.MyValues[0];
            XUserNotify xuserPost = new XUserNotify();

            UserMachineHistoryEditor[] umes = XUserTestUtil.CreateUserMachineHistorys(0, Convert.ToUInt64(umiCount), false);
            foreach (UserMachineHistoryEditor ume in umes)
            {
                xuserPost.SetUserMachinePair((Int64)ume.MachinePuid, (Int64)ume.UserPuid);
                xuserPost.FillStream();
            }

            HttpStatusCode resp = xuserPost.GetResponse();
            if (resp != HttpStatusCode.OK)
            {
                throw new ExpectedValueCheckException("Unexpected result from UserNotify got", HttpStatusCode.OK, resp);
            }

            foreach (UserMachineHistoryEditor ume in umes)
            {
                if (ume.LastSignin == null)
                {
                    throw new ExpectedValueCheckException("LastSignin not set");
                }

                if (ume.LastSignout != null)
                {
                    throw new ExpectedValueCheckException("LastSigout was set");
                }
            }
        }

        [TestCase(BugID = 116484, BugDatabase = "TFS"), Description("Verifies that we error on a nonexistent user PUID")]
        public void InvalidUserPuid()
        {

            XUserNotify xuserPost = new XUserNotify();

            UserEditor ue = UserEditor.CreateNew();
            MachineEditor me = MachineEditor.CreateNew();
            xuserPost.SetUserMachinePair((Int64)me.Id, (Int64)ue.Puid);
            ue.CompletelyRemoveUser();
            HttpStatusCode resp = HttpStatusCode.Forbidden;
            try
            {

                resp = xuserPost.GetResponse();
                //throw new UnexpectedTestResultException("Post should have thrown System.Net.WebException");
            }
            catch (System.Net.WebException)
            {

            }
            if (resp == HttpStatusCode.OK)
            {
                throw new ExpectedValueCheckException("Unexpected result from UserNotify got", HttpStatusCode.Forbidden, resp);
            }
        }

        [TestCase(BugID = 116484, BugDatabase = "TFS"), Description("User PUID and Machine PUID swapped")]
        public void SwappedUserandMachinePuids()
        {

            XUserNotify xuserPost = new XUserNotify();

            UserMachineHistoryEditor ume = XUserTestUtil.CreateUserMachineHistory(null, null);
            xuserPost.SetUserMachinePair((Int64)ume.UserPuid, (Int64)ume.MachinePuid);
            HttpStatusCode resp = HttpStatusCode.Forbidden;
            try
            {
                resp = xuserPost.GetResponse();
            }
            catch (System.Net.WebException)
            {
            }
            if (resp == HttpStatusCode.OK)
            {
                throw new ExpectedValueCheckException("Unexpected result from UserNotify got", HttpStatusCode.Forbidden, resp);
            }
            if (ume.LastSignin != null)
            {
                throw new ExpectedValueCheckException("LastSignin was set");
            }

            if (ume.LastSignout != null)
            {
                throw new ExpectedValueCheckException("LastSigout was set");
            }
        }

    }

}