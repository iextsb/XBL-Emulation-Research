using System;
using System.Net;
using System.IO;
using System.Reflection;
using System.Security;
using System.Security.Permissions;
using System.Threading;
using xonline.common.config;
using xonline.common.utilities;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Billing;
using ServerTestFramework.Database;
using xonline.common.service;
using xonline.common.protocol;

using CreateUserParamsDict = System.Collections.Generic.Dictionary<System.String, System.Object>;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XeUserParam
    {
        //Essential Information;
        public const string birthdate = "datetimeBirthdate";
        public const string clientIP = "stringClientIP";
        public const string countryCode = "stringCountryCode";
        public const string countryId = "byteCountryId";
        public const string email = "stringEMail";
        public const string firstname = "stringFirstname";
        public const string gamerTag = "stringGamerTag";
        public const string languageId = "ushortLanguageId";
        public const string lastname = "stringLastname";
        public const string machinePuid = "ulongMachinePuid";
        public const string msftOptIn = "byteMsftOptIn";
        public const string offlineXuid = "ulongOfflineXuid";
        public const string parentalControlGroup = "uintParentalControlGroup";
        public const string partnerOptIn = "bytePartnerOptIn";

        //Passport ID information;
        public const string passportMemberName = "stringPassportMemberName";
        public const string passportPassword = "stringPassportPassword";
        public const string userPassportPuid = "ulongUserPassportPuid";
        public const string ownerPassportPuid = "ulongOwnerPassportPuid";
        public const string passportUserSessionToken = "ulongPassportUserSessionToken";
        public const string passportOwnerSessionToken = "ulongPassportOwnerSessionToken";

        //Payment and other information;
        public const string paymentInstrumentType = "PaymentInstrumentTypeEnum";
        public const string titleId = "uintTitleId";
        public const string offerId = "ulongOfferId";
        public const string billingToken = "stringBillingToken";
        public const string addressInfo = "AddressInfo";
        public const string phoneInfo = "PhoneInfo";
        public const string creditCardInfo = "CreditCardInfo";
        public const string directDebitInfo = "DirectDebitInfo";
        public const string reservedBytes = "ReservedBytes";

        //For request and response;
        public const string request = "Request";
        public const string response = "Response";

        public CreateUserParamsDict paramDict;

        public XeUserParam()
        {
            paramDict = new CreateUserParamsDict();
            EnterNewParamDictEntry(machinePuid, MachineEditor.CreateNew().Id);
            EnterNewParamDictEntry(countryId, XeUser.Country.US);
            EnterNewParamDictEntry(languageId, XeUser.Language.en);
            EnterNewParamDictEntry(gamerTag, (new RandomEx()).GenerateRandomString("XEN", 15));
            EnterNewParamDictEntry(offlineXuid, (ulong) 0);
            EnterNewParamDictEntry(partnerOptIn, 0);
            EnterNewParamDictEntry(msftOptIn, 0);
            EnterNewParamDictEntry(email, "johnsmith" + Global.PassportMemberDomain);
        }

        public void EnterNewParamDictEntry(string paramName, Object obj)
        {
            paramDict[paramName] = obj;
        }

        static public PhoneInfoData GeneratePhoneInfo(XeUser.Country country)
        {
            PhoneInfoData phoneInfo = new PhoneInfoData();
            phoneInfo.PhonePrefix = "425";
            phoneInfo.PhoneNumber = "7075555";
            return phoneInfo;
        }

        static public DateTime GetBirthDate(byte countryId, ParentalControlGroup pcg)
        {
            switch (pcg)
            {
                case ParentalControlGroup.Medium:
                    return DateTime.UtcNow.AddYears(1 - CountryDictionary.MinAge(countryId).Billing);
                case ParentalControlGroup.Restricted:
                    return DateTime.UtcNow.AddYears(1 - CountryDictionary.MinAge(countryId).User);
                default:
                    return DateTime.UtcNow.AddYears(-30);
            }
        }

        static public ParentalControlGroup GetParentalControlGroup(byte countryId, DateTime birthDate)
        {
            if (birthDate <= DateTime.UtcNow.AddYears(1 - CountryDictionary.MinAge(countryId).Billing))
            {
                return ParentalControlGroup.Open;
            }
            else if (birthDate <= DateTime.UtcNow.AddYears(1 - CountryDictionary.MinAge(countryId).User))
            {
                return ParentalControlGroup.Medium;
            }
            else
            {
                return ParentalControlGroup.Restricted;
            }
        }

        static public ulong GetPassportPuid(byte countryId, out string memberName, out string password, out byte[] userSessionToken)
        {
            // create the passport account here.
            UacsCommon.PassportUser passportUser = (new UacsCommon()).CreatePassportUser(countryId);
            memberName = passportUser.MemberName;
            password = passportUser.Password;
            userSessionToken = passportUser.SessionToken;

            return PassportUtilities.GetPuidFromSessionToken(userSessionToken);
        }

        static public ulong GetPassportPuid(byte countryId)
        {
            // create the passport account here.
            UacsCommon.PassportUser passportUser = (new UacsCommon()).CreatePassportUser(countryId);
            return PassportUtilities.GetPuidFromSessionToken(passportUser.SessionToken);
        }

        static public byte[] CreatePassportSessionToken(byte countryId, out string memberName, out string password, out ulong userPassportPuid)
        {
            // create the passport account here.
            UacsCommon.PassportUser passportUser = (new UacsCommon()).CreatePassportUser(countryId);
            memberName = passportUser.MemberName;
            password = passportUser.Password;
            userPassportPuid = PassportUtilities.GetPuidFromSessionToken(passportUser.SessionToken);

            return passportUser.SessionToken;
        }

        static public byte[] CreatePassportSessionToken(byte countryId)
        {
            // create the passport account here.
            UacsCommon.PassportUser passportUser = (new UacsCommon()).CreatePassportUser(countryId);
            return passportUser.SessionToken;
        }
    }

    public enum ParentalControlGroup : uint
    {
        Open = 0, //Adult
        Medium = 1, //Teen
        Restricted = 2, //Child
    };

    public class RetryHelper
    {        
        public enum ExecutionResult : byte
        {
            Success = 0,
            Fail_Retryable = 1,
            Fail_NoRetry = 2,
            Ignored = 4
        };

        public class MethodInvocParamObj
        {
            public object inputObject;
            public string methodName;
            public object[] paramList;
            public System.Reflection.BindingFlags invokeAttr;

            public MethodInvocParamObj(object Object1, string nameOfMethod, object[] listOfParam, System.Reflection.BindingFlags attr)
            {
                inputObject = Object1;
                methodName = nameOfMethod;
                paramList = listOfParam;
                invokeAttr = attr;
            }
        }

        static public object DelegateExecute(MethodInvocParamObj paramObj)
        {
            //Throw exception when input is invalid;
            if (paramObj == null || paramObj.inputObject == null || paramObj.paramList == null)
            {
                throw new UnexpectedTestResultException("Input MethodInvocParamObj or associated object is null!");
            }

            Type tp = paramObj.inputObject.GetType();
            if (tp == null)
            {
                throw new UnexpectedTestResultException("Type information was not found for " + paramObj.methodName);
            }

            MethodInfo inputMethod = null;
            if (tp.ToString().Equals("System.RuntimeType"))
            {
                inputMethod = ((Type)paramObj.inputObject).GetMethod(paramObj.methodName, paramObj.invokeAttr);
            }
            else
            {
                inputMethod = tp.GetMethod(paramObj.methodName, paramObj.invokeAttr);
            }
            if (inputMethod == null)
            {
                throw new UnexpectedTestResultException("Method information was not found for " + paramObj.methodName);
            }
            object result = inputMethod.Invoke(paramObj.inputObject, paramObj.paramList);
            return result;
        }


        static public bool RetryExecution(MethodInvocParamObj paramObj1, uint numTimesToRetry)
        {
            if (paramObj1 == null)
            {
                throw new UnexpectedTestResultException("Input error! The first input object cannot be null!");
            }
            return RetryExecution(paramObj1, null, numTimesToRetry);
        }

        //Limitation: the invoked method must return "ExecutionResult";
        //paramObj1 is for the primary function which is need to be retried;
        //paramObjects is for intermediate functions that need to be executed between retries;
        static public bool RetryExecution(MethodInvocParamObj paramObj1, MethodInvocParamObj[] paramObjects, uint numTimesToRetry)
        {
            if (paramObj1 == null)
            {
                throw new UnexpectedTestResultException("Input error! The first input object cannot be null!");
            }

            if (numTimesToRetry <= 0)
            {
                throw new UnexpectedTestResultException("Number of retries can not be equal to or smaller than 0.");
            }

            uint retryCount = 0;
            do
            {
                ExecutionResult result = (ExecutionResult)DelegateExecute(paramObj1);
                if (result == ExecutionResult.Success)
                {
                    return true;
                }
                else if (result == ExecutionResult.Fail_NoRetry || result == ExecutionResult.Ignored)
                {
                    return false;
                }
                else
                {
                    if (retryCount == numTimesToRetry - 1)
                    {
                        Global.RO.Warn("'{0}' has been tried {1} time(s), all failed.", paramObj1.methodName, numTimesToRetry);
                        return false;
                    }

                    if (paramObjects != null && paramObjects.Length > 0)
                    {
                        for (int idx = 0; idx < paramObjects.Length; idx++)
                        {
                            Global.RO.Info("Running intermediate method {0} for the No.{1} time.", paramObjects[idx].methodName, retryCount + 1);
                            DelegateExecute(paramObjects[idx]);
                        }
                    }

                    Global.RO.Info("Running method {0} for the No.{1} time.", paramObj1.methodName, retryCount + 2);
                }
            }
            while (retryCount++ < numTimesToRetry);

            return true;
        }

    }

    public class FieldAccessor
    {
        static public void SetProperty(object Object, string name, object value)
        {
            Type thisType = Object.GetType();
            FieldInfo fdInfo = thisType.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (fdInfo == null)
                throw new UnexpectedTestResultException(string.Format("Field '{0}' information was not found  in {1}", name, Object.ToString()));
            fdInfo.SetValue(Object, value);
        }

        static public void SetMultipleProperties(object Object, string[] names, object[] values)
        {
            if (names.Length != values.Length)
                throw new UnexpectedTestResultException("Number of properties does not match number of values.");

            for (int idx = 0; idx < names.Length; idx ++ )
            {
                SetProperty(Object, names[idx], values[idx]);
            }
        }

        static public object GetProperty(object Object, string name)
        {
            Type thisType = Object.GetType();
            FieldInfo fdInfo = thisType.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (fdInfo == null)
                throw new UnexpectedTestResultException(string.Format("Field information was not found for {0} in {1}", name, Object.ToString()));
            return fdInfo.GetValue(Object);
        }

        static public void CopyFieldValueFromDiffObject(object dst, string dstField,
                                                            object src, string srcField)
        {
            SetProperty(dst, dstField, GetProperty(src, srcField));
        }
    }

    public class XeUserCreator
    {
        static public uint numOfRetries = 5;
        static public LightWgtXeUser CreateXeUser()
        {
            XeUserParam param = new XeUserParam();
            LightWgtXeUser user = new LightWgtXeUser(param);
            user.CreateUserInDB(numOfRetries);
            return user;
        }

        static public LightWgtXeUser CreateXeUserWithGivenPassport(byte[] givenUsrPsptTok, byte[] givenOwnrPsptTok)
        {
            XeUserParam param = new XeUserParam();
            param.EnterNewParamDictEntry(XeUserParam.passportUserSessionToken, givenUsrPsptTok);
            param.EnterNewParamDictEntry(XeUserParam.passportOwnerSessionToken, givenOwnrPsptTok);
            LightWgtXeUser user = new LightWgtXeUser(param);
            user.CreateUserInDB(numOfRetries);
            return user;
        }

        static public LightWgtXeUser CreateXeUser(ulong machinePuid)
        {
            XeUserParam param = new XeUserParam();
            param.EnterNewParamDictEntry(XeUserParam.machinePuid, machinePuid);
            LightWgtXeUser user = new LightWgtXeUser(param);
            user.CreateUserInDB(numOfRetries);
            return user;
        }

        static public LightWgtXeUser CreateXeUser(XeUser.Country countryId)
        {
            ushort languageId = CountryLanguage.GetFirstLanguageFromCountry((byte)countryId);
            return CreateXeUser(countryId, (XeUser.Language)languageId);
        }

        static public LightWgtXeUser CreateXeUser(XeUser.Country countryId, XeUser.Language languageId)
        {
            XeUserParam param = new XeUserParam();
            param.EnterNewParamDictEntry(XeUserParam.countryId, countryId);
            param.EnterNewParamDictEntry(XeUserParam.languageId, languageId);
            LightWgtXeUser user = new LightWgtXeUser(param);
            user.CreateUserInDB(numOfRetries);
            return user;
        }

        static public LightWgtXeUser CreateXeUser(string gamerTag)
        {
            XeUserParam param = new XeUserParam();
            param.EnterNewParamDictEntry(XeUserParam.gamerTag, gamerTag);
            LightWgtXeUser user = new LightWgtXeUser(param);
            user.CreateUserInDB(1);
            return user;
        }

        static public LightWgtXeUser CreateXeUser(string gamerTag, XeUser.Country countryId)
        {
            XeUserParam param = new XeUserParam();
            param.EnterNewParamDictEntry(XeUserParam.gamerTag, gamerTag);
            param.EnterNewParamDictEntry(XeUserParam.countryId, countryId);
            LightWgtXeUser user = new LightWgtXeUser(param);
            user.CreateUserInDB(1);
            return user;
        }

        static public LightWgtXeUser CreateXeUser(XeUser parent, ParentalControlGroup pcg)
        {
            XeUserParam param = new XeUserParam();
            param.EnterNewParamDictEntry(XeUserParam.parentalControlGroup, pcg);
            param.EnterNewParamDictEntry(XeUserParam.passportOwnerSessionToken, parent.PassportSessionToken);

            LightWgtXeUser user = new LightWgtXeUser(param);
            user.CreateUserInDB(numOfRetries);
            return user;
        }

        static public LightWgtXeUser CreateXeLightWtUser(XeUser.Country countryId)
        {
            XeUserParam param = new XeUserParam();
            param.EnterNewParamDictEntry(XeUserParam.countryId, countryId);
            LightWgtXeUser user = new LightWgtXeUser(param);
            user.CreatePartialUserInDB(numOfRetries);  
            return user;
        }

        static public LightWgtXeUser CreateMinorXeUser(XeUser parent, ParentalControlGroup controlGroup)
        {
            XeUserParam param = new XeUserParam();
            param.EnterNewParamDictEntry(XeUserParam.parentalControlGroup, controlGroup);
            param.EnterNewParamDictEntry(XeUserParam.passportOwnerSessionToken, parent.PassportSessionToken);

            LightWgtXeUser user = new LightWgtXeUser(param);
            user.CreateUserInDB(numOfRetries);
            return user;
        }

        static public LightWgtXeUser CreateMinorXeUser(byte[] passportSessionToken, ParentalControlGroup controlGroup)
        {
            XeUserParam param = new XeUserParam();
            param.EnterNewParamDictEntry(XeUserParam.parentalControlGroup, controlGroup);
            param.EnterNewParamDictEntry(XeUserParam.passportOwnerSessionToken, passportSessionToken);

            LightWgtXeUser user = new LightWgtXeUser(param);
            user.CreateUserInDB(numOfRetries);
            return user;
        }

        static public LightWgtXeUser CreateMinorXeUser(XeUser parent, ParentalControlGroup controlGroup, XeUser.Country countryId)
        {
            XeUserParam param = new XeUserParam();
            param.EnterNewParamDictEntry(XeUserParam.parentalControlGroup, controlGroup);
            param.EnterNewParamDictEntry(XeUserParam.passportOwnerSessionToken, parent.PassportSessionToken);
            param.EnterNewParamDictEntry(XeUserParam.countryId, countryId);

            LightWgtXeUser user = new LightWgtXeUser(param);
            user.CreateUserInDB(numOfRetries);
            return user;
        }

        static public LightWgtXeUser CreatePartialMinorXeUser(XeUser parent, ParentalControlGroup controlGroup)
        {
            XeUserParam param = new XeUserParam();
            param.EnterNewParamDictEntry(XeUserParam.parentalControlGroup, controlGroup);
            param.EnterNewParamDictEntry(XeUserParam.passportOwnerSessionToken, parent.PassportSessionToken);

            LightWgtXeUser user = new LightWgtXeUser(param);
            user.CreatePartialUserInDB(numOfRetries);
            return user;
        }
    }

    //If your change to this class will increase class content exposure,
    //please have a talk with fejiang, as this is a refectored class from XeUser,
    //we have long-term concerns regarding its maintainability;
    public class LightWgtXeUser
    {
        private XeUserParam param;
        public CreateUserParamsDict outputDict;

        public LightWgtXeUser()
        {
            outputDict = new CreateUserParamsDict();
            param = (new XeUserParam());
        }

        public LightWgtXeUser(XeUserParam inputParam)
        {
            outputDict = new CreateUserParamsDict();
            if (inputParam == null)
            {
                throw new UnexpectedTestResultException("Input XeUserParam cannot be null.");
            }
            else
            {
                param = inputParam;
            }
        }

        public ulong UserPuid
        {
            get { return (((XRLCreateUserAndBillableAccount)outputDict[XeUserParam.response]).Response.userPuid); }
        }


        // Create light weight user;
        //public void CreateLightWgtUserInDB(uint numOfRetries)
        public void CreateUserInDB(uint numOfRetries)
        {
            CreatePartialUserInDB(numOfRetries);
            XRLCreateUserAndBillableAccount tempXRL;
            //Assumption: when CreateUser request succeeds, we store the response in the output dictionary;
            //output dictionary is used as input here to provide UserPuid.
            if (outputDict.ContainsKey(XeUserParam.response))
            {
                tempXRL = (XRLCreateUserAndBillableAccount)outputDict[XeUserParam.response];
            }
            else
            {
                throw new UnexpectedTestResultException("User has not been created, no where to find UserPuid yet.");
            }
            ulong userPuid = tempXRL.Response.userPuid;
            UacsCommon.WaitForValidBillingAccountId(tempXRL.Response.userPuid);
            SetAccountInfoRequestExecution(param, userPuid);
        }

        public void CreatePartialUserInDB(uint numOfRetries)
        {
            XRLCreateUserAndBillableAccount xrl = new XRLCreateUserAndBillableAccount();
            PopulateXRLRequestValue(param, xrl);
            RetryHelper.MethodInvocParamObj paramObj1 = new RetryHelper.MethodInvocParamObj(
                                                this, "ExecuteCreateLightWgtAccountRequest",
                                                new object[2] { xrl, new uint[2] { HResult.XONLINE_E_ACCOUNTS_NAME_TAKEN, 
                                                                    HResult.XONLINE_E_ACCOUNTS_FORBIDDEN_GAMERTAG }},
                                                                    BindingFlags.NonPublic | BindingFlags.Instance);
            RetryHelper.MethodInvocParamObj paramObj2 = new RetryHelper.MethodInvocParamObj(
                                                this, "UpdateGamerTag",
                                                new object[1] { xrl },
                                                BindingFlags.NonPublic | BindingFlags.Instance);
            RetryHelper.MethodInvocParamObj[] paramObjects = new RetryHelper.MethodInvocParamObj[1]{paramObj2};
            RetryHelper.RetryExecution(paramObj1, paramObjects, numOfRetries);

            Global.RO.Info("User 0x{0:X} ({1}) created.", xrl.Response.userPuid, xrl.Request.gamertag);
        }

        public void PopulateXRLRequestValue(XeUserParam param, XRLCreateUserAndBillableAccount xrl)
        {            
            xrl.Request.countryId = (byte)param.paramDict[XeUserParam.countryId];
            xrl.Request.machinePuid = (ulong) param.paramDict[XeUserParam.machinePuid];

            if (param.paramDict.ContainsKey(XeUserParam.gamerTag))
            {
                xrl.Request.gamertag = (string)param.paramDict[XeUserParam.gamerTag];
            }
            else
            {
                xrl.Request.gamertag = (new RandomEx()).GenerateRandomString("XEN", 15);
            }

            //BirthDate overrides ParentalControl input;
            if (param.paramDict.ContainsKey(XeUserParam.birthdate))
            {
                xrl.Request.birthdate = (DateTime)param.paramDict[XeUserParam.birthdate];
            }
            else if ((param.paramDict.ContainsKey(XeUserParam.parentalControlGroup)))
            {
                ParentalControlGroup parentalControlGroup = (ParentalControlGroup)param.paramDict[XeUserParam.parentalControlGroup];
                xrl.Request.birthdate = XeUserParam.GetBirthDate(xrl.Request.countryId, parentalControlGroup);
            }
            else
            {
                xrl.Request.birthdate = XeUserParam.GetBirthDate(xrl.Request.countryId, ParentalControlGroup.Open);
            }

            if (param.paramDict.ContainsKey(XeUserParam.passportUserSessionToken))
            {
                xrl.Request.signedUserPassportPuid = (byte[])param.paramDict[XeUserParam.passportUserSessionToken];
            }
            else
            {
                string memberName, password;
                ulong userPassportPuid;
                xrl.Request.signedUserPassportPuid = XeUserParam.CreatePassportSessionToken(xrl.Request.countryId,
                                                                                            out memberName,
                                                                                            out password,
                                                                                            out userPassportPuid);
                outputDict.Add(XeUserParam.passportMemberName, memberName);
                outputDict.Add(XeUserParam.passportPassword, password);
                outputDict.Add(XeUserParam.userPassportPuid, userPassportPuid);
            }

            //If ParentalControlGroup info kicks in when no other info can be used to decide;
            if (param.paramDict.ContainsKey(XeUserParam.passportOwnerSessionToken))
            {
                xrl.Request.signedOwnerPassportPuid = (byte[])param.paramDict[XeUserParam.passportOwnerSessionToken];
            }
            else if (ParentalControlGroup.Open == XeUserParam.GetParentalControlGroup(xrl.Request.countryId, xrl.Request.birthdate) )
            {
                xrl.Request.signedOwnerPassportPuid = xrl.Request.signedUserPassportPuid;
            }
            else
            {
                xrl.Request.signedOwnerPassportPuid = XeUserParam.CreatePassportSessionToken(xrl.Request.countryId);
            }

            xrl.Request.email = (string)param.paramDict[XeUserParam.email];
            xrl.Request.languageId = (ushort)param.paramDict[XeUserParam.languageId];
            xrl.Request.msftOptIn = Convert.ToBoolean(param.paramDict[XeUserParam.msftOptIn]);
            xrl.Request.partnerOptIn = Convert.ToBoolean(param.paramDict[XeUserParam.partnerOptIn]);
            xrl.Request.isFreeGamertagChangeEligible = false;
            xrl.Request.offlineXuid = (ulong) param.paramDict[XeUserParam.offlineXuid];
        }

        private RetryHelper.ExecutionResult ExecuteCreateLightWgtAccountRequest(XRLCreateUserAndBillableAccount xrl, uint[] xErrsAllowedToRetry)
        {
            bool succeeded = false;
            try
            {
                succeeded = xrl.Execute();
            }
            //At this level, SocketException should not disturb the test.
            //Find out the SocketException information for analysis and evaluation.
            catch (System.Net.Sockets.SocketException e)
            {
                Global.RO.Warn("XRL execution has SocketException");
                Global.RO.Warn("Error code 0X{0:X}", e.ErrorCode);
                Global.RO.Warn("SocketError {0}", e.SocketErrorCode.ToString("F"));
                Global.RO.Warn("Error message {0}", e.Message);
                return RetryHelper.ExecutionResult.Fail_Retryable;
            }

            if (succeeded)
            {
                if (xrl.Response.userPuid == 0)
                {
                    throw new UnexpectedTestResultException("LightWgtUser is created with UserPuid as 0; something is seriously wrong!");
                }
                outputDict.Add(XeUserParam.response, xrl);
                UacsCommon.ShowServerID(xrl.Response.userPuid);
                return RetryHelper.ExecutionResult.Success;
            }
            else if (Array.Exists(xErrsAllowedToRetry, s => s == xrl.XErr))
            {
                Global.RO.Warn("User Creation Failed With Known Error {0}, Retrying ...", xrl.GetDumpString());
                return RetryHelper.ExecutionResult.Fail_Retryable;
            }
            else
                //return RetryHelper.ExecutionResult.Fail_NoRetry;
                throw new UnexpectedTestResultException("XeUser creation failed: " + xrl.GetDumpString());
        }

        //To purchas with token, lightweight user needs to have account info
        private bool SetAccountInfoRequestExecution(XeUserParam param, ulong userPuid)
        {
            if (param == null || param.paramDict == null)
            {
                throw new UnexpectedTestResultException("Input param is null.");
            }

            XRLXeSetAccountInfo request = new XRLXeSetAccountInfo();
            //
            byte countryId = (byte)param.paramDict[XeUserParam.countryId];
            if (param.paramDict.ContainsKey(XeUserParam.birthdate))
            {
                request.Birthdate = (DateTime)param.paramDict[XeUserParam.birthdate];
            }
            else if ((param.paramDict.ContainsKey(XeUserParam.parentalControlGroup)))
            {
                ParentalControlGroup parentalControlGroup = (ParentalControlGroup)param.paramDict[XeUserParam.parentalControlGroup];
                request.Birthdate = XeUserParam.GetBirthDate(countryId, parentalControlGroup);
            }
            else
            {
                request.Birthdate = XeUserParam.GetBirthDate(countryId, ParentalControlGroup.Open);
            }

            request.UserPuid = userPuid;
            request.FirstName = "John";
            request.LastName = "Smith";
            request.Email = (string)param.paramDict[XeUserParam.email]; ;
            request.LanguageId = (ushort)param.paramDict[XeUserParam.languageId];
            request.MsftOptIn = Convert.ToByte(param.paramDict[XeUserParam.msftOptIn]);
            request.PartnerOptIn = Convert.ToByte(param.paramDict[XeUserParam.partnerOptIn]);
            request.AddressInfo = new AddressInfoData();
            request.AddressInfo.SetDefaultAddress((XeUser.Country)countryId);
            request.PhoneInfo = XeUserParam.GeneratePhoneInfo((XeUser.Country)countryId);
            outputDict[XeUserParam.addressInfo] = request.AddressInfo;
            outputDict[XeUserParam.phoneInfo] = request.PhoneInfo;

            if (!request.Execute())
                throw new UnexpectedTestResultException("XeSetAccountInfo failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XeSetAccountInfo returned XErr=0x{0:x}", request.XErr));

            Global.RO.Info("Account Information has been set for user 0x{0:x}.", request.UserPuid);

            return true;
        }

        private void UpdateGamerTag(XRLCreateUserAndBillableAccount xrl)
        {
            RandomEx rnd = new RandomEx();
            xrl.Request.gamertag = rnd.GenerateRandomString("XEN", 15);
        }

    }  /* *+++++ END CLASS LIGHTWGTXEUSER ++++* */
}
