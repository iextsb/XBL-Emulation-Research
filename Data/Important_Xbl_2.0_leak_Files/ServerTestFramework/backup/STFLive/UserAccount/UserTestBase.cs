using System;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.Database;

namespace ServerTestFramework.LiveService.UserAccount
{
    abstract public class UserTestBase : TestBase
    {
        private RandomEx randGen = new RandomEx();
        public RandomEx RandGen 
        {
            get
            {
                return randGen;
            }
        }
        
        private UacsCommon uacs = new UacsCommon();
        public UacsCommon UACS 
        {
            get
            {
                return uacs;
            }
        }

        public UserTestBase(string testName):base(testName) 
        {
        }
        
        public UserTestBase():base() 
        {
        }
        
        [Obsolete]
        static public Owner GenerateOwner(byte CountryCode)
        {
            Owner NewOwner=new Owner("Obsolete");
            NewOwner.SetAddress(CountryCode);
            return NewOwner;
        }

        protected void DumpInfo(XRLPayload Request)
        {
            lock(Parent)
            {
                Global.RO.Warn("X-Err: "+Global.XErrToString(Request.XErr));
                Global.RO.Warn("Http status: "+Request.httpStatus); 
            }
        }

        /// <summary>
        /// Verifies that the specified call failed, and that the returned error matches the expected code. 
        /// This behavior can be overriden to not check for an explicit error code
        /// 
        /// This function will also set ResultCode as needed
        /// </summary>
        static public bool TestNegative(XRLPayload test, uint expectedCode)
        {
            if (test.httpStatus!=HttpStatusCode.OK)
            {
                if (test.XErr==expectedCode)
                {
                    return true;
                }
            }

            test.Dump();
            throw new Exception("TestNegative expected "+Global.XErrToString(expectedCode)+", got "+Global.XErrToString(test.XErr));
        }

        //  CreateAndTestFailure is intended for NEGATIVE test cases
        protected ulong CreateAndTestPass(Owner ownr, string Description)
        {
            ulong puid=0;
            string Header;
            try
            {
                puid=ownr.Create();
            }
            catch (Exception e)
            {
                Header="Exception caught by test "+FullName;
                ConsoleX.WriteLine(CC.RED,Header);
                ConsoleX.WriteLine(CC.RED,e.ToString());
                Global.RO.Warn(FullName);
                Global.RO.Warn(e.ToString());
            }
            if (puid==0)
            {
                DumpInfo(ownr);
                Global.RO.Warn("Sub test failed! Description: "+Description);
                Global.RO.Info("Failed to create user "+ownr.gamertag);
                
                ResultCode=TEST_RESULTS.FAILED;
                throw new Exception("CreateAndTestPass failed, can't proceed!");
            }
            if (puid!=UodbWS.DoesUserExist(ownr.gamertag))
            {
                Global.RO.Warn("Sub test failed! Description: "+Description);
                ResultCode=TEST_RESULTS.FAILED;
                Global.RO.Warn("Catastrophic failure: user created, but does not exist in UODB");
            }
            return puid;
        }
        
        //  CreateAndTestFailure is intended for NEGATIVE test cases
        protected bool CreateAndTestFailure(Owner ownr, uint expected, string Description)
        {
            ulong puid=0;
            bool    bRet=false;

            puid=ownr.Create();
            bRet=TestNegative(ownr,expected);

            if (puid!=0)
            {
                Global.RO.Warn("Sub test failed! Description: "+Description);
                ResultCode=TEST_RESULTS.FAILED;
                if (0!=UodbWS.DoesUserExist(ownr.gamertag))
                    Global.RO.Warn("Catastrophic failure: user created successfully!");
                return bRet;
            }
            if (bRet==false)
            {
                Global.RO.Warn("Sub test returned wrong code "+Global.XErrToString(ownr.XErr)+"! Description: "+Description);
                ResultCode=TEST_RESULTS.FAILED;
                return bRet;
            }
            return bRet;
        }
    }
}
