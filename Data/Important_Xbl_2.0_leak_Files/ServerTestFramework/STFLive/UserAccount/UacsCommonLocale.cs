using System;
using System.IO;
using System.Threading;
using ServerTestFramework;
using System.Collections;
using System.DirectoryServices;

using ServerTestFramework.WebWidget;
using ServerTestFramework.Utilities;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService.UserAccount.WebService2;

namespace ServerTestFramework.LiveService.UserAccount
{
    /// <summary>
    /// This class provides common UACS functionality related to locale
    /// </summary>
    public partial class UacsCommon
    {
        public static ulong CreateXboxComUser(byte countryId, ushort languageId, out ulong passportPuid)
        {
            XRLXeCreateXboxComAccount createRequest;
            XRLXeCreateXboxComAccountResponse createResponse;

            int retryCount = 0;
            do
            {
                // create an xbox com user
                createRequest = new XRLXeCreateXboxComAccount(countryId, languageId);
                createResponse = new XRLXeCreateXboxComAccountResponse();

                if (!createRequest.Execute(out createResponse))
                {
                    if (createRequest.XErr != HResult.XONLINE_E_ACCOUNTS_NAME_TAKEN)
                    {
                        throw new UnexpectedTestResultException("XeCreateXboxComAccount() failed: " + createRequest.GetDumpString());
                    }
                    else
                    {
                        Global.RO.Info("XeCreateXboxComAccount.CreateXboxComUser() got XONLINE_E_ACCOUNTS_NAME_TAKEN. Retrying...");
                        retryCount++;
                        continue;
                    }
                }
                if (createRequest.XErr != HResult.S_OK)
                    throw new UnexpectedTestResultException(String.Format("XeCreateXboxComAccount returned XErr=0x{0:x}", createRequest.XErr));
                if (createResponse.UserPuid == 0)
                    throw new UnexpectedTestResultException("XeCreateXboxComAccount return value was 0.");
                break;
            } while (retryCount < 3); // Loop while NAME_TAKEN error is returned

            passportPuid = createRequest.UserPassportPuid;
            return createResponse.UserPuid;
        }
    }
}
