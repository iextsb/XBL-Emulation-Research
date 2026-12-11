using System;
using System.IO;
using System.Security.Cryptography;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.UserAccount;

namespace ServerTestFramework.Utilities
{
    /// <summary>
    /// This class provides properties to generate random credit card numbers
    /// </summary>
    public class PassportUtilities
    {
        public static ulong GetPuidFromSessionToken(byte[] sessionToken)
        {
            if (sessionToken.Length != XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)
                throw new Exception("Session token is not the expected length.");

            return BitConverter.ToUInt64(sessionToken, 0);
        }

        public static ulong GenerateRandomULong()
        {
            // generate a fake puid
            Random rnd = new Random((int)DateTime.Now.Ticks);

            return (((ulong)rnd.Next()) << 32) + ((ulong)rnd.Next());
        }

        public static byte[] GenerateSessionToken(byte[] key)
        {
            // generate a fake puid
            Random rnd = new Random((int)DateTime.Now.Ticks);

            // Removed the following line because bug #48041 caused dummpy passport puids to fail user account creation
            //ulong dummyPuid = (((ulong)rnd.Next()) << 32) + ((ulong)rnd.Next());

            UacsCommon UACS = new UacsCommon();
            UacsCommon.PassportUser ppu = UACS.CreatePassportUser();
            ulong dummyPuid = ppu.PassportPuid;

            return GenerateSessionToken(dummyPuid, key);
        }


        public static byte[] GenerateSessionToken(ulong puid, byte[] key)
        {
            // Generate signed puid using the following format:
            // puid       (8 bytes)
            // signature  (20 bytes)
            
            byte[] signature;
            MemoryStream ms = new MemoryStream(XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN);
            BinaryWriter bw = new BinaryWriter(ms);
            bw.Write(puid);
            
            HMACSHA1 shaM = new HMACSHA1(key);
            shaM.ComputeHash(ms.GetBuffer(), 0, (int)ms.Length);
            signature = shaM.Hash;
            
            if(signature.Length != 20)
                throw new Exception(string.Format("Unexpected: invalid signature size:{0}", signature.Length.ToString()));
            
            bw.Write(signature);
            
            return ms.ToArray();
        }
    }
}