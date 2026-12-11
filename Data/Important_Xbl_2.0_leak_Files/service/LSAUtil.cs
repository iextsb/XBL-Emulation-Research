using System;
using System.Runtime.InteropServices;
using System.Text;


namespace xonline.common.service
{
    [ComVisible(false)]
    public class LSAUtil
    {
        private static string szLogonService = "SeServiceLogonRight";

        // Import the LSA functions

        [DllImport("advapi32.dll", PreserveSig = true)]
        private static extern UInt32 LsaOpenPolicy(
            ref LSA_UNICODE_STRING SystemName,
            ref LSA_OBJECT_ATTRIBUTES ObjectAttributes,
            Int32 DesiredAccess,
            out IntPtr PolicyHandle
        );

        [DllImport("advapi32.dll", SetLastError = true, PreserveSig = true)]
        private static extern long LsaAddAccountRights(
            IntPtr PolicyHandle,
            IntPtr AccountSid,
            LSA_UNICODE_STRING[] UserRights,
            long CountOfRights);

        [DllImport("advapi32")]
        public static extern void FreeSid(IntPtr pSid);

        [DllImport("advapi32.dll", SetLastError = true, PreserveSig = true, BestFitMapping = false, ThrowOnUnmappableChar = true)]
        private static extern bool LookupAccountName(
            [MarshalAs(UnmanagedType.LPStr)] string lpSystemName,
            [MarshalAs(UnmanagedType.LPStr)] string lpAccountName,
            IntPtr psid,
            ref int cbsid,
            [MarshalAs(UnmanagedType.LPStr)] StringBuilder domainName,
            ref int cbdomainLength,
            ref int use);

        [DllImport("advapi32.dll")]
        private static extern bool IsValidSid(IntPtr pSid);

        [DllImport("advapi32.dll")]
        private static extern long LsaClose(IntPtr ObjectHandle);

        [DllImport("kernel32.dll")]
        private static extern int GetLastError();

        [DllImport("advapi32.dll")]
        private static extern long LsaNtStatusToWinError(long status);

        // define the structures

        [StructLayout(LayoutKind.Sequential)]
        private struct LSA_UNICODE_STRING
        {
            public UInt16 Length;
            public UInt16 MaximumLength;
            public IntPtr Buffer;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct LSA_OBJECT_ATTRIBUTES
        {
            public int Length;
            public IntPtr RootDirectory;
            public LSA_UNICODE_STRING ObjectName;
            public UInt32 Attributes;
            public IntPtr SecurityDescriptor;
            public IntPtr SecurityQualityOfService;
        }

        // enum all policies

        private enum LSAAccessPolicy : long
        {
            POLICY_VIEW_LOCAL_INFORMATION = 0x00000001L,
            POLICY_VIEW_AUDIT_INFORMATION = 0x00000002L,
            POLICY_GET_PRIVATE_INFORMATION = 0x00000004L,
            POLICY_TRUST_ADMIN = 0x00000008L,
            POLICY_CREATE_ACCOUNT = 0x00000010L,
            POLICY_CREATE_SECRET = 0x00000020L,
            POLICY_CREATE_PRIVILEGE = 0x00000040L,
            POLICY_SET_DEFAULT_QUOTA_LIMITS = 0x00000080L,
            POLICY_SET_AUDIT_REQUIREMENTS = 0x00000100L,
            POLICY_AUDIT_LOG_ADMIN = 0x00000200L,
            POLICY_SERVER_ADMIN = 0x00000400L,
            POLICY_LOOKUP_NAMES = 0x00000800L,
            POLICY_NOTIFICATION = 0x00001000L
        }

        public static long GrantLogonRights(string szAccount)
        {
            IntPtr sid = IntPtr.Zero;
            int iSidSize = 0;

            IntPtr hPolicy = IntPtr.Zero;

            StringBuilder szDomainName = new StringBuilder();
            int iDomainNameSize = 0;
            int iAccountType = 0;

            bool fResult;
            long lErr = 0;
            uint dwLsaRet = 0;
            long lResult = 0;

            LookupAccountName(string.Empty, szAccount, sid, ref iSidSize, szDomainName, ref iDomainNameSize, ref iAccountType);
            szDomainName = new StringBuilder(iDomainNameSize);
            sid = Marshal.AllocHGlobal(iSidSize);

            fResult = LookupAccountName(string.Empty, szAccount, sid, ref iSidSize, szDomainName, ref iDomainNameSize, ref iAccountType);

            if (!fResult)
            {
                lErr = GetLastError();
                goto lDone;
            }

            LSA_UNICODE_STRING szSystemName = new LSA_UNICODE_STRING();
            LSA_OBJECT_ATTRIBUTES oObjectAttributes = new LSA_OBJECT_ATTRIBUTES();
            oObjectAttributes.Length = 0;
            oObjectAttributes.RootDirectory = IntPtr.Zero;
            oObjectAttributes.Attributes = 0;
            oObjectAttributes.SecurityDescriptor = IntPtr.Zero;
            oObjectAttributes.SecurityQualityOfService = IntPtr.Zero;

            int iAccess = (int)(
                LSAAccessPolicy.POLICY_AUDIT_LOG_ADMIN |
                LSAAccessPolicy.POLICY_CREATE_ACCOUNT |
                LSAAccessPolicy.POLICY_CREATE_PRIVILEGE |
                LSAAccessPolicy.POLICY_CREATE_SECRET |
                LSAAccessPolicy.POLICY_GET_PRIVATE_INFORMATION |
                LSAAccessPolicy.POLICY_LOOKUP_NAMES |
                LSAAccessPolicy.POLICY_NOTIFICATION |
                LSAAccessPolicy.POLICY_SERVER_ADMIN |
                LSAAccessPolicy.POLICY_SET_AUDIT_REQUIREMENTS |
                LSAAccessPolicy.POLICY_SET_DEFAULT_QUOTA_LIMITS |
                LSAAccessPolicy.POLICY_TRUST_ADMIN |
                LSAAccessPolicy.POLICY_VIEW_AUDIT_INFORMATION |
                LSAAccessPolicy.POLICY_VIEW_LOCAL_INFORMATION
                );

            dwLsaRet = LsaOpenPolicy(ref szSystemName, ref oObjectAttributes, iAccess, out hPolicy);
            lErr = LsaNtStatusToWinError(dwLsaRet);

            if (0 != lErr)
            {
                goto lDone;
            }

            LSA_UNICODE_STRING[] szUserRights = new LSA_UNICODE_STRING[1];
            szUserRights[0] = new LSA_UNICODE_STRING();
            szUserRights[0].Buffer = Marshal.StringToHGlobalUni(szLogonService);
            szUserRights[0].Length = (UInt16)(szLogonService.Length * UnicodeEncoding.CharSize);
            szUserRights[0].MaximumLength = (UInt16)((szLogonService.Length + 1) * UnicodeEncoding.CharSize);

            lResult = LsaAddAccountRights(hPolicy, sid, szUserRights, 1);
            lErr = LsaNtStatusToWinError(dwLsaRet);

            if (0 != lErr)
            {
                goto lDone;
            }

        lDone:

            if (IntPtr.Zero != hPolicy)
            {
                LsaClose(hPolicy);
            }

            if (IntPtr.Zero != sid)
            {
                FreeSid(sid);
            }

            return lErr;
        }
    }
}

