using System;
using System.Net;
using System.Diagnostics;
using System.Text;
using System.Runtime.InteropServices;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.UserAccount;
using System.IO;

using XOnExt = xonline.common.service.XOn;

namespace ServerTestFramework.LiveService.Auth
{
    public class LogonException : Exception
    {
        public LogonException(string message) : base(message) 
        { 
            //Global.RO.Error(message); 
        }
        public LogonException(string format, params object[] args) : base(String.Format(format, args)) 
        { 
            //Global.RO.Error(format, args); 
        }
    }
    
    public class PassportException : Exception
    {
        public string Name = "";
        public string Password = "";
        public string ErrorMessage = "";
        public int    Hr = 0;
        public string HrString = "";

        public PassportException() : base("PassportException")
        {
        }

        public PassportException (string message)
        {
            ErrorMessage = message;
        }

        public PassportException(string message, COMException e, string name, string password) : base(message, e)
        {
            Name = name;
            Password = password;
            ErrorMessage = message;
            Hr = e.ErrorCode;

            byte []hrStringBytes=new byte[1024];
            int hrStringBytesSize=hrStringBytes.Length;
            AuthClientBase.DLL_HrToString(Hr, hrStringBytes, ref hrStringBytesSize);
            HrString=ByteEncoding.Instance.GetString(hrStringBytes, 0, (int)hrStringBytesSize-1);
        }
            
        public PassportException(string message, string name, string password)
        { 
            Name = name;
            Password = password;
            ErrorMessage = message;
        }

        public override string Message
        {
            get
            {
                if (Name == "" && Password == "" && Hr == 0 && HrString == "")
                {
                    return ErrorMessage;
                }
                else
                {
                    return String.Format("{0} [name:{1} password:{2} hr:0x{3:X} ({4})]", ErrorMessage, Name, Password, Hr, HrString);
                }
            }
        }
    }

    public abstract class AuthClientBase
    {
        #region DllImports - Kerberos functions

        //
        // Xmacs
        //

        // New for Xenon!
        [DllImport("kerbclient2.dll", EntryPoint="kcl_BuildXenonMachineRequest", PreserveSig=false)]
        protected static extern void DLL_BuildXenonMachine(
            byte[]              pConsoleCert,
            int                 bSignConsoleCert,   // Controls whether the console cert gets signed or not
            int                 bUseTestXmacsKey,   // Use test xmacs key or real xmacs key
            byte[]              pTitleInfo,         // XeTitleInfo
            byte[]              pMachineUser,       // XonlinepUser
            uint[]              pPreauthTypeList,   // array of preauth types to add if possible
            uint                PreauthTypeListLength, //length of pPreauthTypeList array
            byte[]              pbMessage,
            ref int             cbMessage,
            IntPtr              pTgtContextToken,
            byte[]              pSerialNumberBytes); //12 bytes, normally ascii encoded normally, no null termination or anything

        // Old Xbox style
        [DllImport("kerbclient2.dll", EntryPoint="kcl_BuildXboxMachineRequest", PreserveSig=false)]
        protected static extern void DLL_BuildXboxMachine(
            byte[]              pTitleInfo,         // XeTitleInfo
            byte[]              pMachineUser,       // XonlinepUser
            uint[]              pPreauthTypeList,   // array of preauth types to add if possible
            uint                PreauthTypeListLength, //length of pPreauthTypeList array
            byte[]              pbMessage,
            ref int             cbMessage,
            IntPtr              pTgtContextToken);

         
        [DllImport("kerbclient2.dll", EntryPoint="kcl_VerifyMachineReply", PreserveSig=false)]
        protected static extern void DLL_VerifyMachine(
            byte[]              pbMessage,
            int                 cbMessage,
            IntPtr              pTgtContextToken,
            byte[]              pUser);         // XonlinepUser
        
        [DllImport("kerbclient2.dll", EntryPoint="kcl_PassportInit", CharSet=CharSet.Unicode, PreserveSig=false)]
        private static extern void DLL_PassportInit(
            string              passportEnvironment); // "INT" or "PROD"
        
        [DllImport("kerbclient2.dll", EntryPoint="kcl_PassportTerm", PreserveSig=true)]
        public static extern void DLL_PassportTerm();

        [DllImport("kerbclient2.dll", EntryPoint = "kcl_PassportGetTicket", CharSet = CharSet.Unicode, PreserveSig = false)]
        protected static extern void DLL_PassportGetTicket(
            string              memberName,
            string              password,
            string              service,
            string              servicePolicy, //optionally null for the default of "MBI_KEY_OLD"
            bool                ticketAsBinary, //true if you want the ticket in binary form, false if you want it as an ascii string
            byte[]   /* out */  ticket,
            ref int             cbTicket,
            byte[]   /* out */  key,
            ref int             cbKey);

        [DllImport("kerbclient2.dll", EntryPoint = "kcl_BuildPcMachineRequest", PreserveSig = false, BestFitMapping = false, ThrowOnUnmappableChar = true)]
        protected static extern void DLL_BuildPcMachineRequest(
            byte[]              ticket,
            int                 cbTicket,
            byte[]              pcId,
            int                 cbPcId,
            [MarshalAs(UnmanagedType.LPStr)]
            string              sponsorToken,
            byte[]              sessionKey,
            int                 cbSessionKey,
            [MarshalAs(UnmanagedType.LPStr)]
            string              clientName,           // "PC.@XBOX.COM"
            [MarshalAs(UnmanagedType.LPStr)]
            string              targetTicketRealm,    // "XBOX.COM"
            [MarshalAs(UnmanagedType.LPStr)]
            string              requestRealm,         // "MACS.XBOX.COM"
            uint[]              pPreauthTypeList,   // array of preauth types to add if possible
            uint                PreauthTypeListLength, //length of pPreauthTypeList array
            bool                bUseTestXmacsKey,
            byte[]              message,
            out int             cbMessage,
            IntPtr              pTgtContextToken);
        
        [DllImport("kerbclient2.dll", EntryPoint="kcl_VerifyPcMachine", PreserveSig=false)]
        protected static extern void DLL_VerifyPcMachine(
            byte[]              pbMessage,
            int                 cbMessage,
            IntPtr              pTgtContextToken,
            byte[]              pUser);         // XonlinepUser

        //
        // Askdc
        //

        [DllImport("kerbclient2.dll", EntryPoint="kcl_BuildAsRequest", PreserveSig=false)]
        protected static extern void DLL_BuildAs(
            byte[]              pTitleInfo,         // XeTitleInfo
            byte[]              pAsInfo,
            uint                cbAsInfo,
            uint                fMachineAccount,    // BOOL
            byte[]              pUser,              // XonlinepUser
            uint[]              pPreauthTypeList,   // array of preauth types to add if possible
            uint                PreauthTypeListLength, //length of pPreauthTypeList array
            byte[]              pEchoPreauthBytes,
            uint                cbEchoPreauthBytes,
            bool                allowFakeCompoundPreauth,
            byte[]              pbMessage,
            ref int             cbMessage,
            IntPtr              pTgtContextToken,
            IntPtr              pInputTgtContextToken);

        [DllImport("kerbclient2.dll", EntryPoint="kcl_VerifyAsReply", PreserveSig=false)]
        protected static extern void DLL_VerifyAs(
            byte[]              pbMessage,
            int                 cbMessage,
            IntPtr              pTgtContextToken);

        //
        // Xkdc
        //

        [DllImport("kerbclient2.dll", EntryPoint="kcl_BuildXboxTgsRequest", PreserveSig=false)]
        protected static extern void DLL_BuildXboxTgs(
            byte[]              pTitleInfo,         // XeTitleInfo
            IntPtr              pCombinedTgtContextToken,
            uint[]              pPreauthTypeList,   // array of preauth types to add if possible
            uint                PreauthTypeListLength, //length of pPreauthTypeList array
            byte[]              pbMessage,
            ref int             cbMessage,
            byte[]              pXKerbServicecontext);

        [DllImport("kerbclient2.dll", EntryPoint="kcl_VerifyXboxTgsReply", PreserveSig=false)]
        protected static extern void DLL_VerifyXboxTgs(
            IntPtr              pCombinedTgtContextToken,
            byte[]              pbMessage,
            int                 cbMessage,
            byte[]              pXKerbServicecontext);

        [DllImport("kerbclient2.dll", EntryPoint="kcl_BuildXenonTgsRequest", PreserveSig=false)]
        protected static extern void DLL_BuildXenonTgs(
            byte[]              pTitleInfo,             // XeTitleInfo
            IntPtr              pCombinedTgtContextToken,
            uint[]              pPreauthTypeList,   // array of preauth types to add if possible
            uint                PreauthTypeListLength, //length of pPreauthTypeList array
            byte[]              pbMessage,
            ref int             cbMessage,
            byte[]              pXKerbServicecontext);  // ServiceContextXe

        [DllImport("kerbclient2.dll", EntryPoint="kcl_VerifyXenonTgsReply", PreserveSig=false)]
        protected static extern void DLL_VerifyXenonTgs(
            IntPtr              pCombinedTgtContextToken,
            byte[]              pbMessage,
            int                 cbMessage,
            byte[]              pXKerbServicecontext,  // ServiceContextXe
            byte[]              pSessionKeyFromTgt); //returned from kerbclient, 16 bytes

        //
        // SG
        //

        [DllImport("kerbclient2.dll", EntryPoint = "kcl_BuildTicketTgs", PreserveSig = false, BestFitMapping = false, ThrowOnUnmappableChar = true)]
        protected static extern void DLL_BuildTicketTgs(
            byte[]              pAuthdata,
            [MarshalAs(UnmanagedType.LPStr)]
            string              szServerName,       // "sg" or "ts"
            [MarshalAs(UnmanagedType.LPStr)]
            string              szSiteName,         // "site1", "site9999", etc
            [MarshalAs(UnmanagedType.LPStr)]
            string              szTicketRealm,      // "XBOX.COM"
            [MarshalAs(UnmanagedType.LPStr)]
            string              szClientRealm,      // "PASSPORT.NET"
            [MarshalAs(UnmanagedType.LPStr)]
            string              szClientName1,      // "XE.538451958491@xbox.com"
            [MarshalAs(UnmanagedType.LPStr)]
            string              szClientName2,      // "PASSPORT.NET"
            byte[]              pbSessionKey,
            byte[]              pbSiteKey,
            long                qwTicketLifeSpan,
            byte[]              pbTicket,           // output
            out uint            cbMessage);

        [DllImport("kerbclient2.dll", EntryPoint="kcl_BuildApRequest", PreserveSig=false)]
        public static extern void DLL_BuildAp(
            byte[]              pXKerbServiceContext,
            out long            pqwTime,
            byte[]              pbSha,
            uint                cbSha,      // 20
            byte[]              pbMessage,
            out int             cbMessage);


        [DllImport("kerbclient2.dll", EntryPoint="kcl_VerifyApReply", PreserveSig=false)]
        protected static extern void DLL_VerifyAp(
            byte[]              pXKerbServiceContext,
            long[]              pqwTimes,
            int                 cTimes,
            byte[]              pbSha,
            int                 cbSha,
            byte[]              pbMessage,
            int                 cbMessage);


        #endregion - Kerberos functions

        #region DllImports - Library functions, TicketModifier stuff

        [DllImport("kerbclient2.dll", EntryPoint="kcl_Initialize", PreserveSig=false)]
        private static extern void DLL_Initialize(
            out int             pdwStatus);

        // Black box factory! Fun! This is hopefully temporary until we can get these structures imported
        // into C#.  
        // Type is one of the following:
        //      0: TgtContext token
        //      
        public enum TokenType
        {
            TgtContext = 0
        };

        [DllImport("kerbclient2.dll", EntryPoint="kcl_CreateToken", PreserveSig=false)]
        public static extern void DLL_CreateToken(
            uint                TokenType,
            out                 IntPtr pToken,
            byte[]              pOptionalData,
            uint                cbOptionalData,
            uint                dwOptionalDword);

        [DllImport("kerbclient2.dll", EntryPoint="kcl_DeleteToken", PreserveSig=false)]
        public static extern void DLL_DeleteToken(
            IntPtr              pToken);
        
        [DllImport("kerbclient2.dll", EntryPoint="kcl_HrToString")]
        public static extern int DLL_HrToString(
            int                 hr,
            byte              []pszErrorMsg,
            ref int             pszErrorMsgLength);
        
        [DllImport("kerbclient2.dll", EntryPoint="kcl_GetPassportAuthInfoFromToken", PreserveSig=false)]
        public static extern void DLL_GetPassportAuthInfoFromToken(
            IntPtr              pTgtContextToken,
            out uint            isInfoAvailable,
            out UInt64          userId,
            byte[] /* out */    gamertag,
            ref uint            gamertagLen);

        [DllImport("kerbclient2.dll", EntryPoint="kcl_GetTicketTimeRemaining", PreserveSig=false)]
        public static extern void DLL_GetTicketTimeRemaining(
            byte[]              rgKeyXboxCom,
            IntPtr              pTgtContextToken,
            out int             nSecsLeft);

        [DllImport("kerbclient2.dll", EntryPoint="kcl_AddToTicketTimeRemaining", PreserveSig=false)]
        public static extern void DLL_AddToTicketTimeRemaining(
            byte[]              rgKeyXboxCom,
            IntPtr              pTgtContextToken,
            int                 nSecsToAdd);

        [DllImport("kerbclient2.dll", EntryPoint="kcl_CopyPuidsOutToTgtContext", PreserveSig=false)]
        public static extern void DLL_CopyPuidsOutToTgtContext(
            byte[]              rgKeyXboxCom,
            IntPtr              pTgtContextToken,
            out ulong           puidMachine,
            ulong[]             puidUsers);

        [DllImport("kerbclient2.dll", EntryPoint="kcl_GetAuthDataStruct", PreserveSig=false)]
        public static extern void DLL_GetAuthDataStruct(
            byte[]              rgKeySite,
            byte[]              pXKerbServicecontext,  // ServiceContextXe
            byte[]              rgbAuthData, 
            out uint            pdwAuthDataSize, 
            out ushort          pwAuthDataVersion);

        [DllImport("kerbclient2.dll", EntryPoint="kcl_SetAuthDataStruct", PreserveSig=false)]
        public static extern void DLL_SetAuthDataStruct(
            byte[]              rgKeySite,
            byte[]              pXKerbServicecontext,  // ServiceContextXe
            byte[]              rgbAuthData);

        [DllImport("kerbclient2.dll", EntryPoint="kcl_LibrarySetTimeSkew")]
        public static extern void DLL_SetTimeSkew(
            long                nSkewSeconds);

        [DllImport("kerbclient2.dll", EntryPoint="kcl_LibraryGetTimeSkew")]
        public static extern void DLL_GetTimeSkew(
            out long            nSkewSeconds);

        // -- fuzzy fun!
        [StructLayout(LayoutKind.Sequential, Pack=4)]
        public struct SFuzzParam
        {
            //0-1: chance the data will be modified
            public float chance; 
            //max number of bits changed
            public uint maxBits;
        };

        //asn fuzz type list -- this must remain in sync with the struct in kerbfuzz.h
        [StructLayout(LayoutKind.Sequential, Pack=4)]
        public struct SAsnFuzzParams
        {
            //key: (x) = not used directly by kerbclient, (*) = used directly by kerbclient

            //ber
            public SFuzzParam ber_charStr;      //ASN1BEREncCharString - (x) - used by ASN1DEREncCharString
            //SFuzzParam ber_charStr16;    //ASN1BEREncChar16String - (x)
            //SFuzzParam ber_charStr32;    //ASN1BEREncChar32String - (x)
            public SFuzzParam ber_octStr;       //ASN1BEREncOctetString - (x) - used by ASN1DEREncOctetString
            public SFuzzParam ber_bitStr;       //ASN1BEREncBitString - (x) - used by ASN1DEREncBitString
            //SFuzzParam ber_floatDouble;  //ASN1BEREncDouble - (x)
            //SFuzzParam ber_genTime;      //ASN1BEREncGeneralizedTime - (x)
            public SFuzzParam ber_int32;        //ASN1BEREncS32 - (*) - used BY a boatload of things - uses ASN1BEREncTag and ASN1BEREncLength
            //SFuzzParam ber_intX;         //ASN1BEREncSX - (x)
            //SFuzzParam ber_zeroMBString; //ASN1BEREncZeroMultibyteString - (x)
            //SFuzzParam ber_mbString;     //ASN1BEREncMultibyteString - (x)
            //SFuzzParam ber_null;         //ASN1BEREncNull - (x)
            public SFuzzParam ber_objIden1;     //ASN1BEREncObjectIdentifier - (*) - uses ASN1BEREncTag and ASN1BEREncLength
            //SFuzzParam ber_objIden2;     //ASN1BEREncObjectIdentifier2 - (x)
            //SFuzzParam ber_removeZero;   //ASN1BEREncRemoveZeroBits - (x)
            //SFuzzParam ber_utcTime;      //ASN1BEREncUTCTime - (x)
            //SFuzzParam ber_flush;        //ASN1BEREncFlush - (x)
            public SFuzzParam ber_openType;     //ASN1BEREncOpenType - (*)
            //SFuzzParam ber_check;        //ASN1BEREncCheck - (x)
            public SFuzzParam ber_tag;          //ASN1BEREncTag - (x)
            //public SFuzzParam ber_expTag;       //ASN1BEREncExplicitTag - (*) - used BY a boatload of things
            public SFuzzParam ber_eoc;          //ASN1BEREncEndOfContents - (*) - used BY a boatload of things
            public SFuzzParam ber_length;       //ASN1BEREncLength - (x)
            public SFuzzParam ber_u32;          //ASN1BEREncU32 - (*) - uses ASN1BEREncTag and ASN1BEREncLength
            public SFuzzParam ber_booll;        //ASN1BEREncBool - (*) - uses ASN1BEREncTag and ASN1BEREncLength
            //SFuzzParam ber_eoid;         //ASN1BEREncEoid - (x)
            //SFuzzParam ber_utf8;         //ASN1BEREncUTF8String - (x)

            //cer
            //SFuzzParam cer_charStr;      //ASN1CEREncCharString - (x)
            //SFuzzParam cer_charStr16;    //ASN1CEREncChar16String - (x)
            //SFuzzParam cer_charStr32;    //ASN1CEREncChar32String - (x)
            //SFuzzParam cer_bitStr;       //ASN1CEREncBitString - (x)
            public SFuzzParam cer_genTime;      //ASN1CEREncGeneralizedTime - (x) - used by ASN1DEREncGeneralizedTime
            //SFuzzParam cer_zeroMBString; //ASN1CEREncZeroMultibyteString - (x)
            //SFuzzParam cer_mbString;     //ASN1CEREncMultibyteString - (x)
            //SFuzzParam cer_octStr;       //ASN1CEREncOctetString - (x)
            //SFuzzParam cer_utcTime;      //ASN1CEREncUTCTime - (x)
            //SFuzzParam cer_blkBegin;     //ASN1CEREncBeginBlk - (x)
            //SFuzzParam cer_blkNew;       //ASN1CEREncNewBlkElement - (x)
            //SFuzzParam cer_blkFlush;     //ASN1CEREncFlushBlkElement - (x)
            //SFuzzParam cer_blkEnd;       //ASN1CEREncEndBlk - (x)
            //SFuzzParam cer_utf8;         //ASN1CEREncUTF8String - (x) - uses ASN1BEREncUTF8String

            //der
            //SFuzzParam der_getTime;      //ASN1DEREncGeneralizedTime - (*) - uses ASN1CEREncGeneralizedTime
            //SFuzzParam der_utcTime;      //ASN1DEREncUTCTime - (x) - uses ASN1CEREncUTCTime
            //SFuzzParam der_blkBegin;     //ASN1DEREncBeginBlk - (x) - uses ASN1CEREncBeginBlk
            //SFuzzParam der_blkNew;       //ASN1DEREncNewBlkElement - (x) - uses ASN1CEREncNewBlkElement
            //SFuzzParam der_blkFlush;     //ASN1DEREncFlushBlkElement - (x) - uses ASN1CEREncFlushBlkElement
            //SFuzzParam der_blkEnd;       //ASN1DEREncEndBlk - (x) - uses ASN1CEREncEndBlk
            //SFuzzParam der_charStr;      //ASN1DEREncCharString - (*) - uses ASN1BEREncCharString
            //SFuzzParam der_charStr16;    //ASN1DEREncChar16String - (x) - uses ASN1BEREncCharString16
            //SFuzzParam der_charStr32;    //ASN1DEREncChar32String - (x) - uses ASN1BEREncChar32String
            //SFuzzParam der_bitStr;       //ASN1DEREncBitString - (*) - uses ASN1BEREncBitString
            //SFuzzParam der_zeroMBString; //ASN1DEREncZeroMultibyteString - (x) - uses ASN1BEREncZeroMultibyteString
            //SFuzzParam der_mbString;     //ASN1DEREncMultibyteString - (x) - uses ASN1BEREncMultibyteString
            //SFuzzParam der_octStr;       //ASN1DEREncOctetString - (*) - uses ASN1BEREncOctetString
            //SFuzzParam der_utf8;         //ASN1DEREncUTF8String - (x) - uses ASN1BEREncUTF8String
        };

        [DllImport("kerbclient2.dll", EntryPoint="kcl_SetAsnFuzzParams")]
        unsafe public static extern void DLL_SetAsnFuzzParams(
            SAsnFuzzParams *paramss);

        //kerb request type list -- this must remain in sync with the struct in kerbfuzz.h
        [StructLayout(LayoutKind.Sequential, Pack=4)]
        public struct SRequestFuzzParams
        {
            //types to fuzz
            public SFuzzParam ticket;
            public SFuzzParam tgt;
            public SFuzzParam title;
            public SFuzzParam service;
            public SFuzzParam user;
            public SFuzzParam cert;
            public SFuzzParam strings;
            public SFuzzParam keys;
            public SFuzzParam misc; //PC ID, random bools, etc

            //methods to fuzz (0 or non-0 ... not using bool due to C# interop)
            public uint XkerbBuildAsRequest;
            public uint kcl_BuildXenonMachineRequest;
            public uint kcl_BuildXenonTgsRequest;
            public uint kcl_BuildPcMachineRequest;
            public uint kcl_BuildAsWithPassportRequest;
        };

        [DllImport("kerbclient2.dll", EntryPoint="kcl_SetRequestFuzzParams")]
        unsafe public static extern void DLL_SetKerbRequestFuzzParams(
            SRequestFuzzParams *paramss);

        //grabs the returned error data echo bytes from a tgt
        [DllImport("kerbclient2.dll", EntryPoint="kcl_GetTGTEchoBytes")]
        public static extern uint kcl_GetTGTEchoBytes(IntPtr pTGTContext, byte []pData, uint cbData);

        #endregion stuff

        #region DllImports - Crypto stuff
    
        [DllImport("kerbclient2.dll", EntryPoint="XcHMAC4")]
        public static extern void XcHmac4(
            byte[] pbKeySha, int cbKeySha, 
            byte[] pb1, int cb1, 
            byte[] pb2, int cb2, 
            byte[] pb3, int cb3, 
            byte[] pb4, int cb4, 
            byte[] pbHash, int cbHash);
    
        [DllImport("kerbclient2.dll", EntryPoint="XcHMAC4")]
        unsafe public static extern void XcHmac4Unsafe(
            byte[] pbKeySha, int cbKeySha, 
            byte * pb1, int cb1, 
            byte * pb2, int cb2, 
            byte * pb3, int cb3, 
            byte * pb4, int cb4, 
            byte[] pbHash, int cbHash);
    

        [DllImport("kerbclient2.dll", EntryPoint="XcHMAC4WithKeyTable")]
        public static extern void XcHmac4WithKeyTable(
            byte[] pbKeyTable, 
            byte[] pb1, int cb1, 
            byte[] pb2, int cb2, 
            byte[] pb3, int cb3, 
            byte[] pb4, int cb4, 
            byte[] pbHash, int cbHash);

        [DllImport("kerbclient2.dll", EntryPoint="XcHMAC4WithKeyTable")]
        unsafe public static extern void XcHmac4WithKeyTableUnsafe(
            byte[] pbKeyTable, 
            byte * pb1, int cb1, 
            byte * pb2, int cb2, 
            byte * pb3, int cb3, 
            byte * pb4, int cb4, 
            byte[] pbHash, int cbHash);


        [DllImport("kerbclient2.dll", EntryPoint="XcCrypt")]
        public static extern void XcCrypt(
            uint dwOp, 
            byte[] pbKey, uint cbKey, 
            byte[] pbIv, 
            byte[] pb1, uint cb1,
            byte[] pb2, uint cb2);

        [DllImport("kerbclient2.dll", EntryPoint="XcCrypt2")]
        public static extern void XcCrypt2(
            uint cipherType,
            uint dwOp, 
            byte[] pbKey, uint cbKey, 
            byte[] pbIv, uint cbIv,
            byte[] pb1, uint cb1,
            byte[] pb2, uint cb2);

        [DllImport("kerbclient2.dll", EntryPoint="XcCrypt")]
        unsafe public static extern void XcCryptUnsafe(
            uint dwOp, 
            byte[] pbKey, uint cbKey, 
            byte[] pbIv, 
            byte * pb1, uint cb1,
            byte * pb2, uint cb2);


        [DllImport("kerbclient2.dll", EntryPoint="XcCryptWithKeyTable")]
        public static extern void XcCryptWithKeyTable(
            uint dwOp, 
            byte[] pbKeyTable, uint cbKey, 
            byte[] pbIv, 
            byte[] pb1, uint cb1,
            byte[] pb2, uint cb2);

        [DllImport("kerbclient2.dll", EntryPoint="XcCryptWithKeyTable")]
        unsafe public static extern void XcCryptWithKeyTableUnsafe(
            uint dwOp, 
            byte[] pbKeyTable, uint cbKey, 
            byte[] pbIv, 
            byte * pb1, uint cb1,
            byte * pb2, uint cb2);


        [DllImport("kerbclient2.dll", EntryPoint="XcDESKeyParity")]
        public static extern void XcDESKeyParity(
            byte[] pbKey,
            uint cbKey);

        [DllImport("kerbclient2.dll", EntryPoint="XcKeyTable")]
        public static extern void XcKeyTable(
            uint dwCipher,
            byte[] pbKeyTable,      // output
            byte[] pbKey);          // input

        [DllImport("kerbclient2.dll", EntryPoint="XcHMACMakeKeyTable")]
        public static extern void XcHMACMakeKeyTable(
            byte[] pbKeyMaterial,   // input
            uint cbKeyMaterial,     // input
            byte[] pbKey);          // output

        [DllImport("kerbclient2.dll", EntryPoint="ComputeDHGX")]
        public static extern void ComputeDHGX(
            byte[] pGX,
            byte[] pX);

        [DllImport("kerbclient2.dll", EntryPoint="ComputeDHGXY")]
        public static extern void ComputeDHGXY(
            byte[] pGXY,
            byte[] pGY,
            byte[] pX);

        // Constants for the dwOp parameter
        public const uint XC_SERVICE_ENCRYPT = 1;
        public const uint XC_SERVICE_DECRYPT = 0;

        // Constants for cipherType parameter
        public const uint XC_SERVICE_DEFAULT_CIPHER = 0xffffffff;
        public const uint XC_SERVICE_DES_CIPHER     = 0;
        public const uint XC_SERVICE_DES3_CIPHER    = 1;
        public const uint XC_SERVICE_AES_CIPHER     = 2;
        public const uint XC_SERVICE_AES256_CIPHER  = 0xff000002;
        public const uint XC_SERVICE_NULL_CIPHER    = 3;


        #endregion

        #region DllImports - KerbClient debug spew access

        [DllImport("kerbclient2.dll", EntryPoint="kcl_EnableDebugSpewCapture")]
        public static extern void kcl_EnableDebugSpewCapture(int enableLevel);

        [DllImport("kerbclient2.dll", EntryPoint="kcl_GetDebugSpewSize")]
        public static extern uint kcl_GetDebugSpewSize();

        [DllImport("kerbclient2.dll", EntryPoint="kcl_GetDebugSpew")]
        public static extern void kcl_GetDebugSpew(byte []buffer, uint bufferSize);

        #endregion

        // Constants.  Really.
        //
        public const int    k_Sha_Digest_Len        = 20;

        public static readonly int WAIT_AFTER_MACHINE_ACCOUNT_CREATION_IN_MS = 2000; //from client code: logon.cpp
        public static readonly int MAX_KERB_RETRIES = 6; //from client code: xkerberos.h
        public static int []c_dwDefaultKerbRetryDelayInMilliSeconds = new int[] { 2000, 2000, 2000, 2000, 2000, 2000 }; //from client code: from logon.cpp
        public static int []c_dwDefaultMACSRetryDelayInMilliSeconds = new int[] { 4000, 4000, 4000, 4000, 4000, 4000 }; //from client code: from logon.cpp

        // Static, publicly available helper members
        //
        static public ASCIIEncoding     ascii               = new ASCIIEncoding();
        static public RandomEx          rand                = new RandomEx();
        static public DeterministicRandom randfuzz          = new DeterministicRandom();

        // Protected base members
        //
        protected static readonly int  DefaultPacketSize    = 1500;
        protected byte[]                packet              = new byte[DefaultPacketSize];
        protected int                   packetLength        = DefaultPacketSize;
        protected byte[]                packetRecv          = null;
        protected int                   packetRecvLength    = 0;
        protected static int            fuzzIterations      = 0;      //number of bytes to fuzz
        protected static float          fuzzChance          = 0.0f;   //chance that the packet will be fuzzed (0-1)
        protected bool                  isSignedIn          = false;
        protected IPEndPoint            ipServer            = null;
        protected AuthContext           authContext         = null;

        // Public properties and members
        //
        public static int               DefaultTimeoutInMs  = 2000;
        public bool                     isManualSetup       = false;
        public int                      TimeoutInMs         = DefaultTimeoutInMs;
        public DateTime                 ClientBirth         = DateTime.Now; // time of this client's birth

        // kerbclient talk
        public enum KerbClientDebugLevel
        {
            Off=0,
            Warn=1,
            All=2
        }
        static protected Report roKerb = new Report("KerbClient");
        public static KerbClientDebugLevel KerbClientDebugSpew
        {
            get { return kerbClientDebugSpew; }
            set
            {
                kerbClientDebugSpew=value;
                kcl_EnableDebugSpewCapture((int)value);
            }
        }
        private static KerbClientDebugLevel kerbClientDebugSpew = KerbClientDebugLevel.Warn;

        public bool IsSignedIn
        {
            //get { return isSignedIn; }
            get { return (authContext != null ? authContext.SecKeys != null : false); }
        }

        public AuthContext Context
        {
            get { return authContext; }
            //set { authContext = value; }
        }

        public IPEndPoint IpServer
        {
            get { return ipServer; }
        }

        public byte[] SendPacketBuffer
        {
            get { return packet; }
        }

        public int SendPacketBufferLength
        {
            get { return packetLength; }
        }

        public byte[] ReceivePacketBuffer
        {
            get { return packetRecv; }
            set { packetRecv = value; }
        }

        public int ReceivePacketBufferLength
        {
            get { return packetRecvLength; }
            set { packetRecvLength = value; }
        }

        // "Fake" adjust our clock in relation to the KDC's clock.
        // Expressed in seconds. Static.
        public static long TimeSkew
        {
            get
            {
                long timeSkew;
                AuthClientBase.DLL_GetTimeSkew(out timeSkew);
                return timeSkew;
            }
            set
            {
                AuthClientBase.DLL_SetTimeSkew(value);
            }
        }

        private static string idcrlInitEnvironment=null;
        private static bool isKerbClientInitialized=false;
        private static object dllInitLock=new object();

        /// <summary>
        /// Inits passport IDCRL for the "INT" passport environment.  This is required before you can obtain tickets.
        /// This also calls InitializeKerbClient().
        /// </summary>
        public static bool InitializePassportIDCRL()
        {
            return InitializePassportIDCRL("INT");
        }

        /// <summary>
        /// Inits passport IDCRL for a specific passport environment.  This is required before you can obtain tickets.
        /// This also calls InitializeKerbClient().
        /// </summary>
        public static bool InitializePassportIDCRL(string passportEnvironment)
        {
            InitializeKerbClient();

            lock (dllInitLock)
            {
                if (idcrlInitEnvironment==passportEnvironment)
                {
                    return true;
                }

                //for the vastly most common case here, int, lets verify that IDCRL is actually configured correctly, and fix it if needed
                if (passportEnvironment.ToLower()=="int")
                {
                    object val=Microsoft.Win32.Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\IdentityCRL\\Environment\\INT", "RemoteFile", null);
                    if (val==null) //not setup, so set it up
                    {
                        Global.RO.Info("IDCRL is not configured for INT.  Adding setting to IDCRL for INT environment.");

                        //add registry key
                        Microsoft.Win32.Registry.SetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\Microsoft\\IdentityCRL\\Environment\\INT", "RemoteFile", "http://clientconfig.passport-int.net/PPCRLconfig.srf", Microsoft.Win32.RegistryValueKind.String);

                        //Normally we would delete cache in like C:\Documents and Settings\<user>\Application Data\Microsoft\IdentityCRL also... however... for a "fresh" client this is not needed... and it's also user-specific, and we don't know (or possibly even have access to) all possible users.  For now, lets just skip this step.
                    }
                }
                else
                {
                    Global.RO.Debug("Not verifying IDCRL configuration for IDCRL environment "+passportEnvironment);
                }

                //

                try
                {
                    DLL_PassportInit(passportEnvironment);
                }
                catch (Exception e)
                {
                    string HrString = "<unknown>";
                    int errorCode=0;
                    if (e is COMException)
                    {
                        errorCode=(e as COMException).ErrorCode;

                        byte []hrStringBytes=new byte[1024];
                        int hrStringBytesSize=hrStringBytes.Length;
                        DLL_HrToString(errorCode, hrStringBytes, ref hrStringBytesSize);
                        HrString=ByteEncoding.Instance.GetString(hrStringBytes, 0, (int)hrStringBytesSize-1);
                    }

                    Global.RO.Fatal("Passport IDCRL Init failed for passport environment: "+passportEnvironment+".  You will not be able to retrieve passport tickets.  Error=0x"+string.Format("{0:X}",errorCode)+": "+HrString);
                    idcrlInitEnvironment=null;
                    return false;
                }
                finally
                {
                    SpewKerbclientDebug();
                }

                Global.RO.Info("Successfully initialized IDCRL for passport environment: "+passportEnvironment);
                idcrlInitEnvironment=passportEnvironment;
                return true;
            }
        }

        /// <summary>
        /// Prepares KerbClient for use.  This must be done before it is valid to call any of the dll exports into kerbclient.
        /// </summary>
        public static bool InitializeKerbClient()
        {
            lock (dllInitLock)
            {
                if (isKerbClientInitialized)
                {
                    return true;
                }

                int status = -1;
                try
                {
                    AuthClientBase.DLL_Initialize(out status);
                    Global.RO.Info("Successfully initialized kerbclient, status=0x{0:X}", status);
                }
                catch (Exception e)
                {
                    Global.RO.Fatal("Error initializing kerbclient, status=0x{1:X}.  Exception: {1}", status, e.ToString());
                    return false;
                }
                finally
                {
                    SpewKerbclientDebug();
                }

                isKerbClientInitialized=true;
                return true;
            }
        }

        /// <summary>
        /// Base constructor. Doesn't do much. (It does init kerbclient if needed though)
        /// </summary>
        public AuthClientBase(AuthContext ctx, IPEndPoint ip, bool manualSetup)
        {
            if (!isKerbClientInitialized)
            {
                InitializeKerbClient();
            }

            authContext = ctx;
            ipServer = ip;
            isManualSetup = manualSetup;
            if (packet == null)
            {
                packet = new byte[DefaultPacketSize];
                packetLength = DefaultPacketSize;
            }

            // TODO: determine the environment we are running in. Set keySite1 and keyXboxCom to appropriate key
            // for the environment. 
        }

        protected void SendRecv(string serverName)
        {
            bool fuzz = (fuzzIterations>0 && fuzzChance>0.0f);
            if (fuzz)
            {
                fuzz = ((float)rand.NextDouble() < fuzzChance);
            }
            
            if (fuzz)
            {
                // Randomly mutate some bytes
                randfuzz.MutateBytes(packet, packetLength, fuzzIterations);
            }

            //clear anything already in the receive buffer (potentially leftover from previous timeouts)
            byte []clearBytes;
            do
            {
                clearBytes=authContext.Udp.Recv(0);
            } while(clearBytes!=null && clearBytes.Length>0);

            //do send and receive
            Send();
            Recv(TimeoutInMs);
            if (packetRecv == null)
            {
                throw new ServerTestFramework.Utilities.TimeoutException(String.Format("{0} -> {1}/{2} timed out in {3}ms", authContext.Udp.LocalIP.ToString(), serverName, ipServer.ToString(), TimeoutInMs));
            }
        }

        protected void Send()
        {
            // Send it
            authContext.Udp.SendFast(packet, (int)packetLength, ipServer);
        }

        protected void Recv(int timeoutInMs)
        {
            // Recv it
            packetRecv = authContext.Udp.RecvFast(timeoutInMs, out packetRecvLength);
        }

        //Used for negative replay attack cases
        public void ResendLastPacket()
        {
            if (packetLength==0 || packet==null || packet.Length==0)
            {
                throw new Exception("No packet to send");
            }

            Send();
        }

        public void ResendLastPacketAndRecv()
        {
            ResendLastPacket();
            Recv(TimeoutInMs);
            if (packetRecv == null)
            {
                throw new ServerTestFramework.Utilities.TimeoutException(String.Format("{0} -> {1} timed out in {2}ms", authContext.Udp.LocalIP.ToString(), ipServer.ToString(), TimeoutInMs));
            }
        }

        //
        public static void SetFuzzParameters(int iterations, float chance)
        {
            fuzzIterations = iterations;
            fuzzChance = chance;
        }

        /// <summary>
        /// Builds gamertag (principal) for a machine based on the console id
        /// </summary>
        /// <param name="ConsoleId">Input 5-byte console id</param>
        /// <param name="Gamertag">Output 15 character gamertag for machine name</param>
        public static void BuildXenonConsolePrincipal(byte[] ConsoleId, byte[] Gamertag)
        {
            long qwConsoleId = 0;
            for (int i = 0; i < ConsoleId.Length; i++)
            {
                qwConsoleId = (qwConsoleId << 8) + ConsoleId[i];
            }

            // First nibble is the verification digit, remaing 36 bits form the console id
            uint dwDigit = (uint)(qwConsoleId & 0xF);
            qwConsoleId >>= 4;
            string s = String.Format("XE.{0:D11}{1:D1}", qwConsoleId, dwDigit);
            StringToBytes(Gamertag, s);
        }

        public static void StringToBytes(byte[] destArray, string srcString)
        {
            // Fill with zeros first
            FillBytes(destArray, 0);
            if (srcString == null || srcString.Length == 0)
                return;
            int srcCount = Math.Min(ascii.GetByteCount(srcString), destArray.Length);
            ascii.GetBytes(srcString, 0, srcCount, destArray, 0);
        }

        public static string BytesToString(byte[] srcBytes)
        {
            return ascii.GetString(srcBytes).TrimEnd(new char[] {'\0'});
        }

        public static void FillBytes(byte[] destArray, byte val)
        {
            for (int i = 0; i < destArray.Length; i++)
            {
                destArray[i] = val;
            }
        }

        public enum PassportSite
        {
            KdcPanorama,
            KdcXenon,
            ActiveAuth
        };

        public static string GetPassportSite(PassportSite rpsSiteToUse)
        {
            string rpsSite;
            if (!Global.IsEnvironmentInternal)
            {
                Global.RO.Debug("Using kdc.test.xboxlive.com for RPS site, since we can't pull it from npdb.");
                rpsSite="kdc.test.xboxlive.com";
            }
            else
            {
                if (rpsSiteToUse==PassportSite.KdcPanorama)
                {
                    rpsSite=GetSinglePassportSiteFromMultisetting("kdcsvc_managed_rpsPCSites");
                }
                else if (rpsSiteToUse==PassportSite.KdcXenon)
                {
                    rpsSite=GetSinglePassportSiteFromMultisetting("kdcsvc_managed_rpsXenonSites");
                }
                else if (rpsSiteToUse==PassportSite.ActiveAuth)
                {
                    rpsSite=Global.XEnv.GetSetting("aamodule_Rps_site");
                }
                else
                {
                    throw new System.Exception("Invalid rps site: "+rpsSiteToUse);
                }
            }

            return rpsSite;
        }

        private static string GetSinglePassportSiteFromMultisetting(string multisettingName)
        {
            string []settings=Global.XEnv.MultiSettingRead(multisettingName);
            if (settings.Length==0)
            {
                throw new System.Exception("Passport multisetting "+multisettingName+" has no entries in npdb.  Cannot determine passport site to use.");
            }
            else if (settings.Length>1)
            {
                Global.RO.Warn("Passport multisetting "+multisettingName+" has more than one entry in npdb.  Using '"+settings[0]+"', but that MAY NOT BE THE CORRECT VALID CHOICE.  Please update this logic to determine the correct value to use in all cases.");
                return settings[0];
            }
            else
            {
                return settings[0];
            }
        }

        //intended for kdc use only
        public static void GetPassportTicket(
            string passportMemberName,
            string passportPassword,
            out byte[] ticket,
            out byte[] sessionKey,
            string servicePolicy,
            PassportSite rpsSiteToUse)
        {
            GetPassportTicket(passportMemberName, passportPassword, out ticket, out sessionKey, servicePolicy, GetPassportSite(rpsSiteToUse));
        }

        //intended for kdc use only
        public static void GetPassportTicket(
            string passportMemberName,
            string passportPassword,
            out byte[] ticket,
            out byte[] sessionKey,
            string servicePolicy,
            string rpsSite)
        {
            byte[] ticketScratch = new byte[2048];
            byte[] keyScratch    = new byte[100];
            int cbTicket = ticketScratch.Length;
            int cbKey = keyScratch.Length;

            // initialize idcrl if necessary (to default environment)
            if (idcrlInitEnvironment == null)
            {
                if (!InitializePassportIDCRL())
                {
                    throw new PassportException("Passport initialization failed, see log for more information.");
                }
            }

            for (int i=0; i<3; ++i) //retry up to 3 times
            {
                try
                {
                    Global.RO.Debug("[Passport] Retrieving \"{0}\" ticket for user \"{1}\", pw \"{2}\" on site \"{3}\"",
                        servicePolicy,
                        passportMemberName,
                        passportPassword,
                        rpsSite);

                    DLL_PassportGetTicket(
                        passportMemberName,
                        passportPassword,
                        rpsSite,
                        servicePolicy,
                        true,
                        ticketScratch,
                        ref cbTicket,
                        keyScratch,
                        ref cbKey);
                    break;
                }
                catch (COMException e)
                {
                    if (i==2)
                    {
                        throw new PassportException("Error getting ticket", e, passportMemberName, passportPassword);
                    }
                    else
                    {
                        Global.RO.Warn("Exception getting passport ticket for "+passportMemberName+" (will retry): "+e.Message);
                        System.Threading.Thread.Sleep(1000+4000*i);
                    }
                }
                finally
                {
                    SpewKerbclientDebug();
                }
            }

            if (cbTicket == 0)
                throw new PassportException("No ticket returned", passportMemberName, passportPassword);
            ticket = new byte[cbTicket];
            Buffer.BlockCopy(ticketScratch, 0, ticket, 0, cbTicket);

            if (cbKey == 0 && servicePolicy.ToLower().Contains("key"))
                throw new PassportException("No session key returned", passportMemberName, passportPassword);
            sessionKey = new byte[cbKey];
            Buffer.BlockCopy(keyScratch, 0, sessionKey, 0, cbKey);
        }

        //intended for kdc use only
        public static void GetPassportTicketSelfGen (
            string passportMemberName,
            long puid,
            out byte[] ticket,
            out byte[] sessionKey)
        {
            string xmacsRpsSite = "kdc.test.xboxlive.com"; //default to test environments
            if (!Global.IsEnvironmentInternal)
            {
                Global.RO.Debug("Using kdc.test.xboxlive.com for RPS site, since we can't pull it from npdb.");
            }
            else
            {
                xmacsRpsSite = Global.XEnv.GetSetting("kdcsvc_xmacs_Rps_site");
            }

            RPSTicketGen.TicketParameters ticketParams = new RPSTicketGen.TicketParameters();
            ticketParams.MemberName = passportMemberName;
            ticketParams.Puid = puid;
            ticketParams.CId = RPSTicketGen.TicketGen.ComputeCId(puid, DateTime.UtcNow);
            ticketParams.SiteId = ConvertSiteNameToNumber(xmacsRpsSite);
            ticketParams.Environment = ConvertSiteNameToCert(xmacsRpsSite);

            RPSTicketGen.TicketGen.GenerateTicketBytes(ticketParams, out ticket, out sessionKey);
        }

        //intended for activeauth use
        public static string GetAAPassportTicket (
            string passportMemberName,
            string passportPassword,
            string servicePolicy       //if null, default of MBI_KEY_OLD is used
            )
        {
            //TODO: what service for aa?
            string rpsSite = "kdc.test.xboxlive.com"; //default to test environments
            if (!Global.IsEnvironmentInternal)
            {
                Global.RO.Debug("Using kdc.test.xboxlive.com for RPS site, since we can't pull it from npdb.");
            }
            else
            {
                rpsSite = Global.XEnv.GetSetting(xonline.common.config.Setting.aamodule_Rps_site);
            }

            return GetAAPassportTicket(passportMemberName, passportPassword, servicePolicy, rpsSite);
        }

        //intended for activeauth use
        public static string GetAAPassportTicket(
            string passportMemberName,
            string passportPassword,
            string servicePolicy,       //if null, default of MBI_KEY_OLD is used
            string rpsSite
            )
        {
            byte[] ticketScratch = new byte[2048];
            byte[] keyScratch    = new byte[100];
            int cbTicket = ticketScratch.Length;
            int cbKey = keyScratch.Length;

            // initialize idcrl if necessary (to default environment)
            if (idcrlInitEnvironment == null)
            {
                if (!InitializePassportIDCRL())
                {
                    throw new PassportException("Passport initialization failed, see log for more information.");
                }
            }

            //get the ticket
            for (int i=0; i<3; ++i) //retry up to 3 times
            {
                try
                {
                    Global.RO.Debug("[Passport] Retrieving \"{0}\" ticket for user \"{1}\", pw \"{2}\"",
                        servicePolicy,
                        passportMemberName,
                        passportPassword);

                    DLL_PassportGetTicket(
                        passportMemberName,
                        passportPassword,
                        rpsSite,
                        servicePolicy,
                        false,
                        ticketScratch,
                        ref cbTicket,
                        keyScratch,
                        ref cbKey);
                    break;
                }
                catch (COMException e)
                {
                    if (i==2)
                    {
                        throw new PassportException("Error getting ticket", e, passportMemberName, passportPassword);
                    }
                    else
                    {
                        Global.RO.Warn("Exception getting passport ticket for "+passportMemberName+" (will retry): "+e.Message);
                        System.Threading.Thread.Sleep(1000+4000*i);
                    }
                }
                finally
                {
                    SpewKerbclientDebug();
                }
            }

            if (cbTicket == 0) throw new PassportException("No ticket returned", passportMemberName, passportPassword);

            //convert ascii ticket to string
            return Encoding.ASCII.GetString(ticketScratch,0,cbTicket-1);
        }

        /// <summary>
        /// Uses the RPS ticket generator to make a ticket locally.
        /// </summary>
        public static string GetAAPassportTicketSelfGen (
            string passportMemberName,
            long puid
            )
        {
            string rpsSite = "kdc.test.xboxlive.com"; //default to test environments
            if (!Global.IsEnvironmentInternal)
            {
                Global.RO.Debug("Using kdc.test.xboxlive.com for RPS site, since we can't pull it from npdb.");
            }
            else
            {
                rpsSite = Global.XEnv.GetSetting(xonline.common.config.Setting.aamodule_Rps_site);
            }

            return GetAAPassportTicketSelfGen(passportMemberName, puid, rpsSite);
        }

        /// <summary>
        /// Uses the RPS ticket generator to make a ticket locally.
        /// </summary>
        public static string GetAAPassportTicketSelfGen (
            string passportMemberName,
            long puid,
            string rpsSite
            )
        {
            RPSTicketGen.TicketParameters ticketParams = new RPSTicketGen.TicketParameters();
            ticketParams.MemberName = passportMemberName;
            ticketParams.Puid = puid;
            ticketParams.CId = RPSTicketGen.TicketGen.ComputeCId(puid, DateTime.UtcNow);
            ticketParams.SiteId = ConvertSiteNameToNumber(rpsSite);
            ticketParams.Environment = ConvertSiteNameToCert(rpsSite);

            return RPSTicketGen.TicketGen.GenerateTicket(ticketParams);
        }

        /// <summary>
        /// Uses the RPS ticket generator to make a ticket locally.
        /// </summary>
        public static string GetAAPassportDelegationTicketSelfGen(
            string passportMemberName,
            long puid,
            string rpsSite,
            string offerDotAction,
            long appId,
            System.DateTime ?expireTime
            )
        {
            RPSTicketGen.TicketParameters ticketParams = new RPSTicketGen.TicketParameters();
            ticketParams.TicketType = RPSTicketGen.TicketParameters.PassportTicketType.Delegation;
            ticketParams.MemberName = passportMemberName;
            ticketParams.Puid = puid;
            ticketParams.CId = RPSTicketGen.TicketGen.ComputeCId(puid, DateTime.UtcNow);
            ticketParams.SiteId = ConvertSiteNameToNumber(rpsSite);
            ticketParams.Environment = ConvertSiteNameToCert(rpsSite);
            ticketParams.OfferDotAction = offerDotAction;
            ticketParams.AppId = appId;

            if (expireTime!=null)
            {
                ticketParams.ExpireTime=(System.DateTime)expireTime;
            }

            return RPSTicketGen.TicketGen.GenerateTicket(ticketParams);
        }

        /// <summary>
        /// Converts our site names to their corresponding numbers.  Only for INT.
        /// </summary>
        public static uint ConvertSiteNameToNumber (string site)
        {
            site = site.Trim().ToLower();

            switch (site)
            {
                    // xblob
                case "kdc.xblob.xboxlive.com": return 267168;
                case "xuacs.xblob.xboxlive.com": return 267168;
                    // cert
                case "kdc.xboxlive.com": return 64173;
                case "xuacs.cert.xboxlive.com": return 64174;
                    // prod
                case "xuacs.xboxlive.com": return 76285;
                    // stress1, stress2, testnet
                case "kdc.test.xboxlive.com": return 64155;
                case "xuacs.test.xboxlive.com": return 64146;
                    // XSTS Del tokens
                case "xsts.test.xboxlive.com": return 285307;
                    // xbox.com sites
                case "live.test.xbox.com": return 60278;
                case "live.stress2.xbox.com": return 258199;
                case "live.stress.xbox.com": return 250338;
                case "live.storax.xbox.com": return 269655;
                case "live.dev.xbox.com": return 60733;
                case "live.part.xbox.com": return 61056;
                case "live.nobs.xbox.com": return 272648;
                case "live.cert.xbox.com": return 267529;
            }

            throw new ArgumentOutOfRangeException("site", site, "Given site value is unknown.");
        }

        /// <summary>
        /// Converts our site names to their corresponding environment cert.  Only for INT.
        /// </summary>
        public static RPSTicketGen.TicketParameters.EnvironmentEnum ConvertSiteNameToCert (string site)
        {
            site = site.Trim().ToLower();

            switch (site)
            {
                // xblob
                case "kdc.xblob.xboxlive.com":
                case "xuacs.xblob.xboxlive.com":
                    return RPSTicketGen.TicketParameters.EnvironmentEnum.Xblob;
                // cert
                // stress1, stress2, testnet
                case "kdc.xboxlive.com":
                case "xuacs.cert.xboxlive.com":
                case "kdc.test.xboxlive.com":
                case "xuacs.test.xboxlive.com":
                default:
                    return RPSTicketGen.TicketParameters.EnvironmentEnum.IntRps;

                // xbox.com sites
                case "live.test.xbox.com":
                case "live.stress2.xbox.com":
                case "live.stress.xbox.com":
                case "live.storax.xbox.com":
                case "live.dev.xbox.com":
                case "live.part.xbox.com":
                case "live.nobs.xbox.com":
                case "live.cert.xbox.com":
                    return RPSTicketGen.TicketParameters.EnvironmentEnum.IntXboxCom;
            }

            throw new ArgumentOutOfRangeException("site", site, "Given site value is unknown.");
        }

        //
        public static void SetTimestamp(byte[] data, int dataOffset, uint sequenceNum, ulong timestamp)
        {
            if (data != null && data.Length >= dataOffset + 4)
            {
                // We must be super uber fast, no allocating of nothin'.
                data[dataOffset + 0] = (byte)((sequenceNum       ) & 0xFF);
                data[dataOffset + 1] = (byte)((sequenceNum  >>  8) & 0xFF);
                data[dataOffset + 2] = (byte)((sequenceNum  >> 16) & 0xFF);
                data[dataOffset + 3] = (byte)((sequenceNum  >> 24) & 0xFF);
            }
            if (data != null && data.Length >= dataOffset + 12)
            {
                long ticks = (long)timestamp;
                //long ticks = DateTime.Now.Ticks - ClientBirth.Ticks;
                data[dataOffset + 4] = (byte)((ticks      ) & 0xFF);
                data[dataOffset + 5] = (byte)((ticks >>  8) & 0xFF);
                data[dataOffset + 6] = (byte)((ticks >> 16) & 0xFF);
                data[dataOffset + 7] = (byte)((ticks >> 24) & 0xFF);
                data[dataOffset + 8] = (byte)((ticks >> 32) & 0xFF);
                data[dataOffset + 9] = (byte)((ticks >> 40) & 0xFF);
                data[dataOffset +10] = (byte)((ticks >> 48) & 0xFF);
                data[dataOffset +11] = (byte)((ticks >> 56) & 0xFF);
            }
        }

        public static void GetTimestamp(byte[] data, int dataOffset, out uint sequenceNum, out ulong timestamp)
        {
            sequenceNum = 0;
            timestamp = 0;
            if (data != null && data.Length >= dataOffset + 4)
            {
                int v = 
                    (data[dataOffset + 0]      ) +
                    (data[dataOffset + 1] <<  8) +
                    (data[dataOffset + 2] << 16) +
                    (data[dataOffset + 3] << 24);
                sequenceNum = (uint)v;
            }
            if (data != null && data.Length >= dataOffset + 12)
            {
                long v =
                    (data[dataOffset + 4]       ) +
                    (data[dataOffset + 5]  <<  8) +
                    (data[dataOffset + 6]  << 16) +
                    (data[dataOffset + 7]  << 24) +
                    (data[dataOffset + 8]  << 32) +
                    (data[dataOffset + 9]  << 40) +
                    (data[dataOffset + 10] << 48) +
                    (data[dataOffset + 11] << 56);
                timestamp = (ulong)v;
            }
        }

        // call this to output any debug from kerbclient (if enabled) for the most recent call on the current thread
        public static void SpewKerbclientDebug()
        {
            if (KerbClientDebugSpew==KerbClientDebugLevel.Off)
            {
                return;
            }

            //get the message, as ascii bytes
            uint msgSize=kcl_GetDebugSpewSize();
            if (msgSize==0)
            {
                return;
            }
            byte []msg=new byte[msgSize];
            kcl_GetDebugSpew(msg, msgSize);

            //convert to widechar and output each line
            string str=ByteEncoding.Instance.GetString(msg, 0, (int)msgSize-1);
            string []strLines=str.Split(new char[]{'\n'});
            foreach (string line in strLines)
            {
                roKerb.Debug(line);
            }
        }

        // Abstract functions
        abstract protected void Initialize(AuthContext ctx);

        //abstract static public void SetDefaults(AuthContext ctx);

        //Helper used by both the managed and native kdc clients to verify whether ServiceAddress6 was returned in the correct cases
        public static void VerifyXkdcResponseCommon(int requestVersion, bool gotServiceAddressFailed, bool gotValidTicket, bool ?overrideServiceAddressFailedExpectation, uint overallHr, uint []userHR, bool isAutodiscover, bool ?overrideValidTicketExpectation)
        {
            //valid ticket pexpectations
            bool expectValidTicket=gotValidTicket; //we won't verify most cases for this, just a few specific ones, so default to correct
            bool anyBanned=false;

            if (userHR[0]==0x80151200 || userHR[1]==0x80151200 || userHR[2]==0x80151200 || userHR[3]==0x80151200) //XONLINE_E_LOGON_USER_ACCOUNT_REQUIRES_MANAGEMENT
            {
                expectValidTicket=true;
            }

            if (userHR[0]==0x80154005 || userHR[1]==0x80154005 || userHR[2]==0x80154005 || userHR[3]==0x80154005) //XONLINE_E_ACCOUNTS_ACCOUNT_BANNED
            {
                anyBanned=true;
                expectValidTicket=false;
            }

            if (overallHr!=0)
            {
                expectValidTicket=false;
            }

            if (overallHr==0x8015190D) //XONLINE_E_LOGON_XBOX_ACCOUNT_BANNED
            {
                anyBanned=true;
            }

            if (overrideValidTicketExpectation!=null)
            {
                expectValidTicket=(bool)overrideValidTicketExpectation;
            }

            //service address failed expectations
            bool expectServiceAddressFailed=false;

            if (requestVersion>=6)
            {
                expectServiceAddressFailed=!gotValidTicket;

                if (anyBanned)
                {
                    expectServiceAddressFailed=true;
                }

                if (overrideServiceAddressFailedExpectation!=null)
                {
                    expectServiceAddressFailed=(bool)overrideServiceAddressFailedExpectation;
                }
            }

            //
            ValueCheck.Test("Valid ticket returned by the xkdc", expectValidTicket, gotValidTicket);
            ValueCheck.Test("Response contained ServiceAddressFailed preauth", expectServiceAddressFailed, gotServiceAddressFailed);

            //For service address failed, we should NEVER get account requires management or unknown trust since those require valid tickets to process
            if (gotServiceAddressFailed)
            {
                if (userHR[0]==0x80151200 || userHR[1]==0x80151200 || userHR[2]==0x80151200 || userHR[3]==0x80151200) //XONLINE_E_LOGON_USER_ACCOUNT_REQUIRES_MANAGEMENT
                {
                    throw new UnexpectedTestResultException("A UserHR was XONLINE_E_LOGON_USER_ACCOUNT_REQUIRES_MANAGEMENT(0x80151200) in a ServiceAddressFailed.");
                }

                if (userHR[0]==0x80151013 || userHR[1]==0x80151013 || userHR[2]==0x80151013 || userHR[3]==0x80151013) //XONLINE_E_LOGON_USER_UNKNOWN_TRUST
                {
                    throw new UnexpectedTestResultException("A UserHR was XONLINE_E_LOGON_USER_UNKNOWN_TRUST(0x80151013) in a ServiceAddressFailed.");
                }
            }
        }
    }

    /// <summary>
    /// This class holds all auth-related information and is passed around between the 
    /// various auth clients (xmacs, askdc, xkdc, sg). It is test-oriented, so a lot of 
    /// information is exposed. However, it should also be very simple to use for mainline 
    /// stuff. Each auth client has its own requirements for what fields need to be set 
    /// prior to signing in and what fields are set after signing in. Refer to the 
    /// IsSignedIn* properties for the post-signin fields, and refer to the SetDefaults() 
    /// function in each client for the pre-signin fields.
    /// </summary>
    public class AuthContext : IDisposable
    {
        // What kind of client is this?
        protected ClientTypes           clientType          = ClientTypes.Xenon;

        // XMACS Xenon
        public bool                     UseXmacsTestKey     = false;
        //public IntPtr                   TokenCrypto         = IntPtr.Zero;
        public ConsoleCertificate       ConsoleCert         = null;
        public string                   ConsoleSerialNumber = null; // If not null it must be 12 bytes.  Only applicable if UseXenonMac2 is true.
        public bool                     UseXenonMac2        = true; // Whether Xbox360 requests should use the xenonmac1 or xenonmac2 preauth

        // XMACS Panorama
        public int                      DefaultPcXmacsPreauth = 1;  //1: use original preauth.  2: use encrypted passport preauth.

        // XKDC Xenon
        public ServiceContextXe         ServiceCtxXe        = null;     // Set before & afer XKDC
        public ulong                    FlowToken           = 0;        // used in the request only

        // XKDC Xbox
        public ServiceContextXbox       ServiceCtxXbox      = null;     // Set before & afer XKDC

        // KDCs and Panorama
        public const int                PcIdLength          = 8;

        // Panorama and Passport stuff (XMACS and ASKDC)
        public string                   PassportMemberName  = null;
        public string                   PassportPassword    = null;
        public string                   PassportTicketPolicy="";        //policy used to retrieve the currently stored passport ticket
        public byte[]                   PassportTicket      = null;
        public byte[]                   PassportSessionKey  = null;
        public bool                     IncludeEncryptedPassportByDefault = false; //if set, pc user requests will use the encrypted passport preauth for askdc rather than the old passport preauth, and xbox360 askdc user requests will include the preauth

        public byte[]                   PcId                = null; 
        public string                   SponsorToken        = null;
        public bool                     IsPCLimited         = false;    // if true, then we expect that the machine is a limited machine account
        public uint                     LimitedMacsLeft     = 100;      //number of uses remaining for a passport for limited machine creation

        // SG
        public SecReg                   SecKeys             = null;     // set after SG sign in (key exchange)
        public SiteInfo                 Site                = null;     // data for current site
        public long                     TicketLifetimeInMS  = (long) 1000 * (60*60*24*365); // one year 

        // All
        public XeTitleInfo              TitleInfo           = null;     // Used multiple places
        public XonlinepUser[]           Users               = null;     // Used multiple places
        public XonlinepUser             MachineUser         = null;     // pre-xmacs
        public XonlinepUser             UsersMachine        = null;     // post-xmacs
        public TgtContext               CombinedTgt         = null;     // for ASKDC
        public Authdata_Base            Authdata            = null;     // post-XKDC

        // Preauths to use (see kerbStructs.cs) - xmacs,askdc,xkdc - null means use default valid ones
        public uint[]                   PreAuthListXmacs    = null;
        public uint[]                   PreAuthListAskdc    = null;
        public uint[]                   PreAuthListXkdc     = null;

        //XenonServiceRequest preauth version to use for the request.  Currently only applicable to Xbox360 and PC.
        //0 = automatically pick a sane default for the current platform
        //4 = original xenon preauth (struct#2, v4)
        //5 = updated xenon preauth that supports 128 services (struct#3, v5)
        public int                      XenonPreauthVersion = 0;

        public bool?                    ExpectXkdcServiceAddressFailed = null; //Only relevent to request versions 6+.  null means "default expectations", else this overrides expectations.
        public bool?                    ExpectXkdcValidTicket = null; //null means "default expectations", else this overrides expectations.

        public bool                     AskdcFirstUserHasTgt = false;

        /// <summary>When set to true, this context is intended to be used for an LSP connection.</summary>
        public bool                     IsLspContext         = false;

        // ASKDC
        public AsRequestInfo            KerbAsRequestInfo    = null;

        // Note: Users[4] plus UsersMachine represent the inputs to the ASKDC client.  The 
        // MachineUser field is used as an input to XMACS. I know the names are confusing.

        // Not auth related
        //private AuthTransportLayer      _Transport           = null;
        public SimpleUdpSG              Udp                 = null;

        // Constants.  But not really.  Override them for negative tests.
        //
        public string k_MacsKerberosRealm                   = "MACS.XBOX.COM";
        public string k_PassportKerberosRealm               = "PASSPORT.NET";
        public string k_XboxKerberosRealm                   = "XBOX.COM";
        public string k_TicketClientName1                   = "XE.538451958491@xbox.com"; // TGS
        public string k_TicketClientName2                   = "PASSPORT.NET";             // TGS
        public string k_PcMachineName                       = "PC.@XBOX.COM";             // Panorama
        //public string k_PcUserName                          = "PC.USER@XBOX.COM";       // Panorama - value here is correct but this variable no longer used

        // Enums
        //

        public enum ClientTypes
        {
            Xbox,                   // Xbox console, Xbox title
            Xenon,                  // Xenon console, Xenon title
            XenonBackCompat,        // Xenon console, Xbox title
            Panorama                // Windows machine
        }

        // Read/write properties
        //

        public ClientTypes ClientType
        {
            get { return clientType; }
            set { clientType = value; SetDefaults(); }
        }

        public bool IsXenonConsole 
        {
            get { return ClientType == ClientTypes.Xenon || ClientType == ClientTypes.XenonBackCompat; }
        }

        public bool IsXenonTitle
        {
            get { return ClientType == ClientTypes.Xenon; }
        }

        public bool IsPanorama
        {
            get { return ClientType == ClientTypes.Panorama; }
        }

        public bool IsSignedInXmacs
        {
            get { return this.UsersMachine != null; } 
        }

        public bool IsSignedInAskdc
        {
            get { return this.CombinedTgt != null; }
        }

        public bool IsSignedInXkdc
        {
            get { return (IsXenonTitle && ServiceCtxXe != null) || (!IsXenonTitle && ServiceCtxXbox != null); }
        }

        public bool IsSignedInSg
        {
            get { return this.SecKeys != null; }
        }

        public int NumUsers
        {
            get
            {
                int num = 0;
                if (Users == null)
                    return 0;
                for (int i = 0; i < Users.Length; i++)
                {
                    if (Users[i] != null)
                        num++;
                }
                return num;
            }
        }

#if false
        /// <summary>
        /// Public accessor for lazy instantiation of Transport object
        /// </summary>
        public AuthTransportLayer Transport
        {
            get
            {
                if (_Transport == null)
                {
                    _Transport = new AuthUdpLayer();
                }
                return _Transport;
            }
            set { _Transport = value; }
        }
#endif

        /// <summary>
        /// Construct an AuthContext as a Xenon client
        /// </summary>
        public AuthContext ()
        {
            clientType = ClientTypes.Xenon;
            Initialize();
        }

        /// <summary>
        /// Construct an AuthContext with a specific client type
        /// </summary>
        /// <param name="type">What kind of client to simulate</param>
        public AuthContext(ClientTypes type)
        {
            clientType = type;
            Initialize();
        }

        /// <summary>
        /// Construct an AuthContext with a specific client type.
        /// </summary>
        /// <param name="type">What kind of client to simulate.</param>
        /// <param name="createUdp">If true, creates a SimpleUdpSg; if false, does not.</param>
        public AuthContext (ClientTypes type, bool createUdp)
        {
            clientType = type;
            Initialize(createUdp);
        }

        /// <summary>
        /// Copy constructor for faking out the SG for improving stress test performance
        /// </summary>
        /// <param name="ctx"></param>
        public AuthContext(AuthContext ctx, byte[] serviceContextBytes, byte[] authdataBytes)
        {
            // We're only doing a minimal subset of members for faking out the SG

            // Client type
            this.clientType = ctx.clientType;

            // ServiceContext
            if (ctx.ServiceCtxXe != null)
            {
                this.ServiceCtxXe = new ServiceContextXe();
                if (serviceContextBytes != null)
                    this.ServiceCtxXe.ReadBytes(serviceContextBytes);
                else
                    this.ServiceCtxXe.ReadBytes((byte[])ctx.ServiceCtxXe);
            }
            else if (ctx.ServiceCtxXbox != null)
            {
                this.ServiceCtxXbox = new ServiceContextXbox();
                if (serviceContextBytes != null)
                    this.ServiceCtxXbox.ReadBytes(serviceContextBytes);
                else
                    this.ServiceCtxXbox.ReadBytes((byte[])ctx.ServiceCtxXbox);
            }

            // Authdata
            this.Authdata = Authdata_Base.NewDefaultOfSameType(ctx.Authdata);
            if (authdataBytes != null)
                this.Authdata.ReadBytes(authdataBytes);
            else
                this.Authdata.ReadBytes((byte[])(ctx.Authdata));
                        
            // Users
            // shallow copy OK, it's read-only
            this.Users = (XonlinepUser[])ctx.Users.Clone();

            // Title info
            this.TitleInfo = new XeTitleInfo(ctx.TitleInfo.TitleId, ctx.TitleInfo.TitleVersion, ctx.TitleInfo.TitleGameRegion);

            // Udp - shared!
            this.Udp = ctx.Udp;
        }

        public void Initialize ()
        {
            Initialize(true);
        }

        public void Initialize (bool createUdp)
        {
            if (createUdp)
            {
                Udp = new SimpleUdpSG();
            }

            // These can, and should, be changed depending on what and who you want 
            // to log in with.
            TitleInfo = new XeTitleInfo();
            KerbAsRequestInfo=new AsRequestInfo();
            MachineUser = new XonlinepUser();
            Users = new XonlinepUser[4];

            SetDefaults();
        }

        public void SetDefaults()
        {
            // Default title depends on whether we are an Xbox or Xenon title
            if (IsXenonTitle)
                SetTitle(0xC0FE0800, 1, 1);
            else if (IsPanorama)
                SetTitle(0xC0FE0900, 1, 1);
            else
                SetTitle(0xFFC0FE00, 1, 1);

            // Set to default value, allows user to override in XML file
            this.UseXmacsTestKey = XmacsClient.UseXmacsTestKey();
        }

        /// <summary>
        /// Sets the title to be the 'dash' title depending on platform.
        /// </summary>
        public void SetDashTitle ()
        {
            if (IsXenonTitle)
                SetTitle(XOnExt.XENON_DASH_TITLE_ID, 1, 1);
            else if (IsPanorama)
                SetTitle(XOnExt.PC_DASH_TITLE_ID, 1, 1);
            else
                SetTitle(XOnExt.DASH_TITLE_ID, 1, 1);
        }

        /// <summary> Get a ticket from Passport and store it in the auth context. </summary>
        public void PassportAuthenticate(string policy, AuthClientBase.PassportSite rpsSiteToUse)
        {
            PassportAuthenticate(policy, AuthClientBase.GetPassportSite(rpsSiteToUse));
        }

        /// <summary> Get a ticket from Passport and store it in the auth context. </summary>
        public void PassportAuthenticate(string policy, string rpsSite)
        {
            if (policy==null || policy=="")
            {
                policy="MBI_KEY_OLD"; //original panorama policy
            }

            // Create a new passport user if none has been supplied
            if (PassportMemberName==null)
            {
                UacsCommon uc=new UacsCommon();
                UacsCommon.PassportUser passportUser=null;
                for (int i=0; i<10; ++i)
                {
                    try
                    {
                        passportUser=uc.CreatePassportUser();
                        break;
                    }
                    catch (Exception e)
                    {
                        if (i==9) throw;
                        Global.RO.Debug("CreatePassportUser failed(will retry):"+e.Message);
                    }
                }

                PassportMemberName=passportUser.MemberName;
                PassportPassword=passportUser.Password;
            }

            AuthClientBase.GetPassportTicket(
                PassportMemberName,
                PassportPassword,
                out PassportTicket,
                out PassportSessionKey,
                policy,
                rpsSite);
            PassportTicketPolicy=policy;
        }

        /// <summary> Get a ticket from Passport for the given user and password and store it in the auth context. </summary>
        public void PassportAuthenticate(string passportMemberName, string passportPassword, string policy, AuthClientBase.PassportSite rpsSiteToUse)
        {
            PassportAuthenticate(passportMemberName, passportPassword, policy, AuthClientBase.GetPassportSite(rpsSiteToUse));
        }

        /// <summary> Get a ticket from Passport for the given user and password and store it in the auth context. </summary>
        public void PassportAuthenticate(string passportMemberName, string passportPassword, string policy, string rpsSite)
        {
            this.PassportMemberName=passportMemberName;
            this.PassportPassword=passportPassword;
            PassportAuthenticate(policy, rpsSite);
        }

        /// <summary> Sets the machine from a MachineEditor, so that an askdc request can be performed using it (skips xmacs). </summary>
        public void SetMachine(ServerTestFramework.Database.MachineEditor machine)
        {
            MachineUser=new XonlinepUser();
            UsersMachine=MachineUser;

            MachineUser.xuid.qwUserID=machine.Id;
            MachineUser.SetGamertag(machine.GetDecoratedConsoleId());
            AuthClientBase.StringToBytes(MachineUser.Domain, "XBOX.COM");
            AuthClientBase.StringToBytes(MachineUser.KerberosRealm, "PASSPORT.NET");
            MachineUser.Key=machine.CalculateKey();
        }

        /// <summary>
        /// Create an XonlinepUser object with the given gamertag and 
        /// a default generated user key
        /// </summary>
        /// <param name="name">The gamertag of the new user</param>
        /// <returns>A new user object with the given gamertag</returns>
        public static XonlinepUser MakeUser(string name)
        {
            return MakeUser(name, null);
        }

        /// <summary>
        /// Create an XonlinepUser object with the given gamertag and
        /// user key
        /// </summary>
        /// <param name="name">The gamertag of the new user</param>
        /// <param name="key">The user key of the user</param>
        /// <returns>A new user object with the given gamertag</returns>
        public static XonlinepUser MakeUser(string name, byte[] key)
        {
            if (name == null)
                return null;

            XonlinepUser user = new XonlinepUser();
            AuthClientBase.StringToBytes(user.Gamertag, name);
            AuthClientBase.StringToBytes(user.Domain, "XBOX.COM");
            AuthClientBase.StringToBytes(user.KerberosRealm, "PASSPORT.NET");
            if (key == null)
            {
                user.Key=CalculateKeyFromGamertag(name, true);
            }
            else if (key.Length != user.Key.Length)
            {
                throw new Exception("User key length should be 16 bytes long");
            }
            else
            {
                Array.Copy(key, 0, user.Key, 0, user.Key.Length);
            }
            return user;
        }

        /// <summary>
        /// Creates a user with the given gamertag and puts them into a slot of this context
        /// </summary>
        /// <param name="name">The gamertag of the user to create</param>
        /// <param name="slot">The slot to populate. Can be slot 1 to 4 (i.e. controller ports).</param>
        public void SetUser(string name, int slot)
        {
            SetUser(MakeUser(name), slot);
        }

        /// <summary>
        /// Sets a provided user into the indicated slot of this context
        /// </summary>
        /// <param name="user">The UACS user account to set.  Make sure this user has been Create()ed</param>
        /// <param name="slot">The slot to populate. Can be slot 1 to 4 (i.e. controller ports).</param>
        public void SetUser(XeUser user, int slot)
        {
            if (IsPanorama && PassportMemberName == null && user.PassportMemberName != null) //for panorama the passport info is needed
            {
                SetUserPassport(user);
            }

            // Create an XonlienpUser account from the UACS user data and set that into the slot
            SetUser(MakeUser(user.Gamertag, user.m_response.XenonKey), slot, user.UserPuid);
        }

        /// <summary>
        /// Sets a provided user into the indicated slot of this context
        /// </summary>
        /// <param name="user">The UACS user account to set.  Make sure this user has been Created</param>
        /// <param name="slot">The slot to populate. Can be slot 1 to 4 (i.e. controller ports).</param>
        /// <param name="key">xenon key.</param>
        public void SetUser( XeUser user, int slot, byte[] key )
        {
            if ( IsPanorama && PassportMemberName == null && user.PassportMemberName != null ) //for panorama the passport info is needed
            {
                SetUserPassport( user );
            }

            // Create an XonlienpUser account from the UACS user data and set that into the slot
            SetUser( MakeUser( user.Gamertag, key ), slot, user.UserPuid );
        }

        /// <summary>
        /// Sets a provided user into the indicated slot of this context
        /// </summary>
        /// <param name="user">The user account to set.</param>
        /// <param name="slot">The slot to populate. Can be slot 1 to 4 (i.e. controller ports).</param>
        public void SetUser(KdcUser user, int slot)
        {
            if (IsPanorama)
            {
                SetUserPassport(user);
            }

            // Create an XonlienpUser account from the user data and set that into the slot
            SetUser(MakeUser(user.Gamertag, user.XenonKey), slot, user.UserID);
        }

        /// <summary>
        /// Sets a provided user into the indicated slot of this context
        /// </summary>
        /// <param name="user">The DB-based user account</param>
        /// <param name="slot">The slot to populate. Can be slot 1 to 4 (i.e. controller ports).</param>
        public void SetUser(ServerTestFramework.Database.UserEditor user, int slot)
        {
            if (IsPanorama && PassportMemberName==null) //for panorama the passport info is needed
            {
                Global.RO.Warn("A UserEditor instance does not have access to passport info, so cannot (by itself) be used for Panorama.  Please set passport info in the AuthContext manually.");
            }

            // Create an XonlinepUser account from the UserEditor data and the set that into the slot
            SetUser(MakeUser(user.Gamertag, (user.CurrentAccountType==0?user.XboxKey:user.XenonKey)), slot, user.Puid);
        }

        /// <summary>
        /// Sets the provided user into the indicated slot of this context
        /// </summary>
        /// <param name="user">The user object to populate the slot with</param>
        /// <param name="slot">The slot to populate. Can be slot 1 to 4 (i.e. controller ports).</param>
        /// <param name="userPuid">The user puid to set in the slot</param>
        public void SetUser(XonlinepUser user, int slot, ulong userPuid)
        {
            SetUser(user, slot);
            Users[slot].xuid.qwUserID = userPuid;
        }

        /// <summary>
        /// Sets the provided user into the indicated slot of this context
        /// </summary>
        /// <param name="user">The user object to populate the slot with</param>
        /// <param name="slot">The slot to populate. Can be slot 1 to 4 (i.e. controller ports).</param>
        public void SetUser(XonlinepUser user, int slot)
        {
            if (Users == null || slot < 0 || slot >= Users.Length)
                return;
            Users[slot] = user;
            if (this.CombinedTgt != null)
            {
                this.CombinedTgt.Dispose();
                this.CombinedTgt = null;
            }

            if (IsPanorama && PassportMemberName==null) //for panorama the passport info is needed
            {
                Global.RO.Warn("SetUser called with a XonlinepUser for a panorama client, but their passport info is not set.");
            }
        }

        /// <summary>
        /// Create a new KdcUser object using the given parameters
        /// </summary>
        /// <param name="createPassport">If true, create a passport for the user</param>
        /// <param name="createAsGold">If true, create the user as a gold user, else create a silver user</param>
        /// <returns>A new KdcUser object</returns>
        public static KdcUser MakeNewGenericUser(bool createPassport, bool createAsGold)
        {
            return MakeNewGenericUser(createPassport, createAsGold, false);
        }

        /// <summary>
        /// Create a new KdcUser object using the given parameters
        /// </summary>
        /// <param name="createPassport">If true, create a passport for the user</param>
        /// <param name="createAsGold">If true, create the user as a gold user, else create a silver user</param>
        /// <returns>A new KdcUser object</returns>
        public static KdcUser MakeNewGenericUser(bool createPassport, bool createAsGold, bool createMachine)
        {
            //create them
            KdcUser user=new KdcUser();
            user.CreateUser(createPassport);

            //set their subscription
            ServerTestFramework.Database.UserEditor ue=ServerTestFramework.Database.UserEditor.FromPuid(user.UserID);
            ue.RemoveAllSubscriptions(true);
            ue.AddBaseSubscription(createAsGold ? ServerTestFramework.Database.BaseSubscriptions.Xbox360Gold : ServerTestFramework.Database.BaseSubscriptions.Xbox360Silver);

            //set their machine
            if (createMachine)
            {
                ulong machinePuid=ServerTestFramework.Database.MachineEditor.CreateNew(ServerTestFramework.Database.MachineType.Xbox360).Id;
                ue.MachinePuid=unchecked((long)machinePuid);
            }

            return user;
        }

        /// <summary>
        /// Create a new XeUser object using the given parameters, which can be used for billing stuff.
        /// </summary>
        /// <param name="createPassport">If true, create a passport for the user</param>
        /// <param name="createAsGold">If true, create the user as a gold user, else create a silver user</param>
        /// <returns>A new XeUser object</returns>
        public static XeUser MakeNewBillingUser(bool createPassport, bool createAsGold, bool createMachine)
        {
            // Sometimes the billing box can be really slow, so lets increase the timeout
            FDTransaction.sReceiveTimeOut = 110 * 1000;

            ulong machinePuid = 0;

            if (createMachine)
            {
                machinePuid = ServerTestFramework.Database.MachineEditor.CreateNew(ServerTestFramework.Database.MachineType.Xbox360).Id;
            }

            // Create the user
            int retryCount = 5;
            XeUser user = null;
            for (uint i = 0; i <= retryCount; ++i)
            {
                if (createMachine)
                {
                    user = new XeUser(createPassport, machinePuid);
                }
                else
                {
                    user = new XeUser(createPassport);
                }

                user.CreateAsGold = createAsGold;

                Exception lastException = null;

                try
                {
                    lastException = null;
                    if (user.Create() != 0)
                    {
                        // Successfully created a user
                        break;
                    }
                }
                catch (IOException ioe)
                {
                    if (i == retryCount-1)
                    {
                        // These usually indicate that the request is timing out waiting at the service
                        // If we're on the last retry attempt, let's try an offer that works more often
                        user.CreateOffer = ServerTestFramework.LiveService.Billing.Offers.BaseOffers.GoldSignup;
                    }
                    lastException = new Exception("Request probably timed out, this is probably a billing issue", ioe);
                }
                catch (Exception e)
                {
                    lastException = e;
                }

                // So the user creation failed here
                // Clear the user
                Global.RO.Debug(user.GetDumpString());
                user = null;

                if (i < retryCount)
                {
                    // So we failed, but didn't get an exception.  Wait a bit then try again
                    Global.RO.Debug("Create user failed, will retry");

                    // Sometimes the billing box can be really slow, so lets increase the recieve timeout
                    int timeoutStep = 5 * 1000; // 5 Seconds
                    FDTransaction.sReceiveTimeOut += timeoutStep;

                    // Sleep for a bit
                    System.Threading.Thread.Sleep(1000*(int)i);
                }
                else
                {
                    // We're not retrying anymore
                    throw new Exception("Failed to create an Xbox Live billing user", lastException);
                }

            }

            return user;
        }

        /// <summary>
        /// Create a new silver KdcUser object and populate the given slot with it
        /// </summary>
        /// <param name="slot">The slot to populate. Can be slot 1 to 4 (i.e. controller ports).</param>
        /// <returns>The silver user that was created and populated into the slot</returns>
        public KdcUser SetNewUser(int slot)
        {
            return SetNewUser(slot, false);
        }

        /// <summary>
        /// Create a new KdcUser object and populate the given slot with it
        /// </summary>
        /// <param name="slot">The slot to populate. Can be slot 1 to 4 (i.e. controller ports).</param>
        /// <param name="createAsGold">If true, the user is created as a gold user</param>
        /// <returns>The user that was created and populated into the slot</returns>
        public KdcUser SetNewUser(int slot, bool createAsGold)
        {
            KdcUser user=MakeNewGenericUser(false, createAsGold);

            XonlinepUser xbluser=MakeUser(user.Gamertag, user.XenonKey);
            SetUser(xbluser, slot);
            return user;
        }

        /// <summary>
        /// Create a new silver KdcUser with a passport and populate the given slot with it
        /// </summary>
        /// <param name="slot">The slot to populate. Can be slot 1 to 4 (i.e. controller ports).</param>
        /// <returns>The silver user that was created and populated into the slot</returns>
        public KdcUser SetNewPassportUser(int slot)
        {
            return SetNewPassportUser(slot, false);
        }

        /// <summary>
        /// Create a new XeUser object with a passport and populate the given slot with it
        /// </summary>
        /// <param name="slot">The slot to populate. Can be slot 1 to 4 (i.e. controller ports).</param>
        /// <param name="createAsGold">If true, the user is created as a gold user</param>
        /// <returns>The user that was created and populated into the slot</returns>
        public KdcUser SetNewPassportUser(int slot, bool createAsGold)
        {
            KdcUser user=MakeNewGenericUser(true, createAsGold);

            SetUserPassport(user);

            XonlinepUser xbluser=MakeUser(user.Gamertag, user.XenonKey);
            SetUser(xbluser, slot);
            return user;
        }

        /// <summary>
        /// Sets the passport info for this context from a given user
        /// </summary>
        /// <param name="user">The user to get passport info from</param>
        public void SetUserPassport(XeUser user)
        {
            if (String.IsNullOrEmpty(user.PassportMemberName))
            {
                throw new Exception("SetUserPassport requires that the user have a passport.");
            }

            PassportMemberName = user.PassportMemberName;
            PassportPassword = user.PassportPassword;
        }

        /// <summary> Sets the passport info for this context from a given user if they have one, else does nothing.  If the user has more than one ticket for different policies cached, one is picked at random without any preferance. </summary>
        public void SetUserPassport(KdcUser user)
        {
            if (user.Passport!=null)
            {
                PassportMemberName=user.Passport.UserName;
                PassportPassword=user.Passport.Password;

                PassportTicket ticket=user.Passport.GetRandomCachedTicket();
                if (ticket!=null)
                {
                    PassportTicket=ticket.Bytes;
                    PassportSessionKey=ticket.Key;
                }
            }
        }

        /// <summary>
        /// If there are any users associated with thi context, clear them out
        /// </summary>
        public void ClearUsers()
        {
            if (Users == null)
            {
                return;
            }

            for (int i = 0; i < Users.Length; i++)
            {
                Users[i] = null;
            }

            if (this.CombinedTgt != null)
            {
                this.CombinedTgt.Dispose();
                this.CombinedTgt = null;
            }
        }

        public static byte[] CalculateKeyFromGamertag(string gamertag, bool xenon)
        {
            char []gamertagChars=gamertag.ToLower().ToCharArray();
            byte[] rawkey = new byte[16];
            for (int i=0; i<15 && i<gamertagChars.Length; ++i)
            {
                rawkey[i]=(byte)gamertagChars[i];
            }
            rawkey[15]=(byte)(xenon?2:1);
            return rawkey;
        }

        public void ClearPassport()
        {
            PassportMemberName = null;
            PassportPassword = null;
            PassportTicket = null;
            PassportSessionKey = null;
            PassportTicketPolicy = "";
        }

        public void SetTitle(uint id, uint ver, uint reg)
        { 
            TitleInfo.TitleId = id;
            TitleInfo.TitleVersion = ver;
            TitleInfo.TitleGameRegion = reg;
        }
        
        public XkdcResult GetXkdcResult()
        {
            XkdcResult sr;
            if (IsXenonTitle || IsPanorama)
            {
                if (this.ServiceCtxXe == null)
                    return null;
                sr = this.ServiceCtxXe.GetXkdcResult();
            }
            else
            {
                if (this.ServiceCtxXbox == null)
                    return null;
                sr = this.ServiceCtxXbox.GetXkdcResult();
            }
            sr.authData = this.Authdata;
            sr.MachineOnly = (NumUsers == 0);
            return sr;
        }

        public IPEndPoint GetSGSiteIP()
        {
            IpAddr a = ((IsXenonTitle || IsPanorama) ? 
                (ServiceCtxXe == null ? null : ServiceCtxXe.siteIPAddress) :
                (ServiceCtxXbox == null ? null : ServiceCtxXbox.siteIPAddress));
            if (a == null)
                return null;
            IPEndPoint ep = a.GetIPEndPoint();
            ep.Port = 3074;
            return ep;
        }

        public byte[] GetSessionKey()
        {
            byte[] key = ((IsXenonTitle || IsPanorama) ? 
                (ServiceCtxXe == null ? null : ServiceCtxXe.SessionKey) :
                (ServiceCtxXbox == null ? null : ServiceCtxXbox.SessionKey));
            return key;
        }

        public void ClearPcMachine()
        {
            ClearXmacs();
            ClearPassport();
        }

        public void ClearXmacs()
        {
            // Clear result
            this.UsersMachine = null;
            ClearAskdc();
        }

        public void ClearAskdc()
        {
            if (this.CombinedTgt != null)
            {
                this.CombinedTgt.Dispose();
                this.CombinedTgt = null;
            }
            ClearXkdc();
        }

        public void ClearXkdc()
        {
            this.ServiceCtxXbox = null;
            this.ServiceCtxXe = null;
            ClearSg();
        }

        public void ClearSg()
        {
            this.SecKeys = null;
        }


        #region IDisposable Members

        public void Dispose()
        {
            if (CombinedTgt != null)
            {
                CombinedTgt.Dispose();
                CombinedTgt = null;
            }
        }

        #endregion
    }





}

