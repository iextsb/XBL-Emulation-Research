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

    //If your change to this class will increase class content exposure,
    //please have a talk with fejiang, as this is a refectored class from XeUser,
    //we have long-term concerns regarding its maintainability;
    public class XeLiveAccountUser
    {
        private XeUserParam param;
        public CreateUserParamsDict outputDict;

        public XeLiveAccountUser()
        {
            outputDict = new CreateUserParamsDict();
            param = (new XeUserParam());
        }

        public XeLiveAccountUser(XeUserParam inputParam)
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
            get { return (((XRLXeCreateLiveAccountResponse)outputDict[XeUserParam.response]).UserPuid); }
        }

        public string Gamertag
        {
            get { return (((XRLXeCreateLiveAccount)outputDict[XeUserParam.request]).Gamertag); }
        }

        public void CreateUserThroughXRL(uint numOfRetries)
        {
            XRLXeCreateLiveAccount req = new XRLXeCreateLiveAccount();
            PopulateXRLRequestValue(param, req);
            RetryHelper.MethodInvocParamObj paramObj1 = new RetryHelper.MethodInvocParamObj(
                                    this, "ExecuteCreateLiveAccountRequest",
                                    new object[2] { req, new uint[2] { HResult.XONLINE_E_ACCOUNTS_NAME_TAKEN, 
                                                                    HResult.XONLINE_E_ACCOUNTS_FORBIDDEN_GAMERTAG }},
                                                        BindingFlags.NonPublic | BindingFlags.Instance);
            RetryHelper.MethodInvocParamObj paramObj2 = new RetryHelper.MethodInvocParamObj(
                                                this, "UpdateGamerTag",
                                                new object[1] { req },
                                                BindingFlags.NonPublic | BindingFlags.Instance);
            RetryHelper.MethodInvocParamObj[] paramObjects = new RetryHelper.MethodInvocParamObj[1] { paramObj2 };
            RetryHelper.RetryExecution(paramObj1, paramObjects, numOfRetries);
            Global.RO.Info("User 0x{0:X} ({1}) created.", this.UserPuid, req.Gamertag);
        }

        public void PopulateXRLRequestValue(XeUserParam param, XRLXeCreateLiveAccount req)
        {
            //variable value assignment needs to follow order, because some auto-generated variable values depend on other variables;
            req.CountryId = (byte)param.paramDict[XeUserParam.countryId];
            req.MachinePuid = (ulong) param.paramDict[XeUserParam.machinePuid];

            if (param.paramDict.ContainsKey(XeUserParam.gamerTag))
            {
                req.Gamertag = (string)param.paramDict[XeUserParam.gamerTag];
            }
            else
            {
                req.Gamertag = (new RandomEx()).GenerateRandomString("XEN", 15);
            }

            if ((param.paramDict.ContainsKey(XeUserParam.parentalControlGroup)))
            {
                req.ParentalControlGroupId = (byte)param.paramDict[XeUserParam.parentalControlGroup];
            }

            //BirthDate overrides ParentalControl input;
            if (param.paramDict.ContainsKey(XeUserParam.birthdate))
            {
                req.Birthdate = (DateTime)param.paramDict[XeUserParam.birthdate];
            }
            else if ((param.paramDict.ContainsKey(XeUserParam.parentalControlGroup)))
            {
                req.Birthdate = XeUserParam.GetBirthDate(req.CountryId, (ParentalControlGroup)req.ParentalControlGroupId);
            }
            else
            {
                req.ParentalControlGroupId = (byte)ParentalControlGroup.Open;
                req.Birthdate = XeUserParam.GetBirthDate(req.CountryId, ParentalControlGroup.Open);
            }

            if (param.paramDict.ContainsKey(XeUserParam.passportUserSessionToken))
            {
                req.SignedUserPassportPuid = (byte[])param.paramDict[XeUserParam.passportUserSessionToken];
            }
            else
            {
                req.SignedUserPassportPuid = XeUserParam.CreatePassportSessionToken((byte)param.paramDict[XeUserParam.countryId]);
            }

            //ParentalControlGroup info kicks in when no other info can be used to decide;
            if (param.paramDict.ContainsKey(XeUserParam.passportOwnerSessionToken))
            {
                req.SignedOwnerPassportPuid = (byte[])param.paramDict[XeUserParam.passportOwnerSessionToken];
            }
            else if (req.Birthdate <= DateTime.UtcNow.AddYears(-(CountryDictionary.MinAge((byte)req.CountryId).Billing)))
            {
                req.SignedOwnerPassportPuid = req.SignedUserPassportPuid;
            }
            else
            {
                req.SignedOwnerPassportPuid = XeUserParam.CreatePassportSessionToken((byte)param.paramDict[XeUserParam.countryId]);
            }
            if (param.paramDict.ContainsKey(XeUserParam.offerId))
            {
                req.OfferId = (ulong)param.paramDict[XeUserParam.offerId];
            }
            else
            {
                req.OfferId = Offers.GetBaseOfferId(Offers.BaseOffers.SilverFreeTrial);
            }

            req.Email = (string)param.paramDict[XeUserParam.email];
            req.LanguageId = (ushort)param.paramDict[XeUserParam.languageId];
            req.MsftOptIn = Convert.ToByte(param.paramDict[XeUserParam.msftOptIn]);
            req.PartnerOptIn = Convert.ToByte(param.paramDict[XeUserParam.partnerOptIn]);

            req.FirstName = "John";
            req.LastName = "Smith";
            req.AddressInfo = new AddressInfoData();
            req.AddressInfo.SetDefaultAddress((XeUser.Country)Convert.ToByte(param.paramDict[XeUserParam.countryId]));
            req.PhoneInfo = XeUserParam.GeneratePhoneInfo((XeUser.Country)param.paramDict[XeUserParam.countryId]);
            req.CreditCardInfo = new CreditCardInfoData();
            req.DirectDebitInfo = new DirectDebitInfoData();
            req.offlineXuid = (ulong) param.paramDict[XeUserParam.offlineXuid];
        }
        
        private RetryHelper.ExecutionResult ExecuteCreateLiveAccountRequest(XRLXeCreateLiveAccount req, uint[] xErrsAllowedToRetry)
        {
            XRLXeCreateLiveAccountResponse resp = new XRLXeCreateLiveAccountResponse();
            bool succeeded = req.Execute(out resp);

            if (succeeded)
            {
                if (resp.UserPuid == 0)
                {
                    throw new UnexpectedTestResultException("XeLiveAccountUser is created with UserPuid as 0; something is seriously wrong!");
                }
                //record the state of request and response for later validation outside of this class;
                outputDict.Add(XeUserParam.request, req);
                outputDict.Add(XeUserParam.response, resp);
                UacsCommon.ShowServerID(resp.UserPuid);
                return RetryHelper.ExecutionResult.Success;
            }
            else if (Array.Exists(xErrsAllowedToRetry, s => s == req.XErr))
            {
                Global.RO.Warn("User Creation Failed With Known Error {0}, Retrying ...", req.GetDumpString());
                return RetryHelper.ExecutionResult.Fail_Retryable;
            }
            else
                //return RetryHelper.ExecutionResult.Fail_NoRetry;
                throw new UnexpectedTestResultException("XeUser creation failed: " + req.GetDumpString());
        }

        private void UpdateGamerTag(XRLXeCreateLiveAccount req)
        {
            RandomEx rnd = new RandomEx();
            req.Gamertag = rnd.GenerateRandomString("XEN", 15);
        }
    }  /* *+++++ END CLASS LIGHTWGTXEUSER ++++* */
}
