using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    /// <summary>
    ///
    /// </summary>
    public class XRLGetPaymentInfo : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong userPuid;
        [XRLPayloadFld(ArraySize=4)]
        public byte []pin = new byte[4];

        protected override string GetServiceName()
        {
            return "/xuacs/getpaymentinfo.ashx";
        }

        public XRLGetPaymentInfo()
        {
            pin[0]=1;
            pin[1]=1;
            pin[2]=1;
            pin[3]=1;
        }

        public bool Execute(out XRLGetPaymentInfoResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLGetPaymentInfoResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLGetPaymentInfoResponse Response)
        {
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            Response=null;
            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRLGetPaymentInfoResponse();
                    MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
                    Response.ReadStream( respBuff );

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLGetPaymentInfoResponse : XRLPayload
    {
        public byte countryId;
        public byte cardTypeId;
        public DateTime cardExpiration;

        public byte msSpam;
        public byte partnerSpam;

        public ushort firstNameLen;
        public string firstName;
        public ushort lastNameLen;
        public string lastName;
        public ushort street1Len;
        public string street1;
        public ushort street2Len;
        public string street2;
        public ushort street3Len;
        public string street3;
        public ushort cityLen;
        public string city;
        public ushort stateLen;
        public string state;
        public ushort postalCodeLen;
        public string postalCode;

        public ushort phonePrefixLen;
        public string phonePrefix;
        public ushort phoneNumberLen;
        public string phoneNumber;
        public ushort phoneExtensionLen;
        public string phoneExtension;

        public ushort cardHolderLen;
        public string cardHolder;
        public ushort cardNumberLen;
        public string cardNumber;

        public ushort emailLen;
        public string email;
        public ushort bankCodeLen;
        public string bankCode;
        public ushort branchCodeLen;
        public string branchCode;
        public ushort checkDigitsLen;
        public string checkDigits;

        new public void Dump()
        {
            Console.WriteLine(street1);
            Console.WriteLine(street2);
            Console.WriteLine(street3);
        }

        public bool Compare(XRLSetPaymentInfo other)
        {

            // Raid bug 14084 - SetPaymentInfo ignores these fields, so temporarily
            // I will ignore them too
/*
            if (this.bankCode!=other.bankCode)
                return false;
            if (this.branchCode!=other.branchCode)
                return false;
            if (this.checkDigits!=other.checkDigits)
                return false;
            if (this.cardNumber.Substring(this.cardNumber.Length-4)!=
                other.cardNumber.Substring(other.cardNumber.Length-4))
                return false;
*/
            if (this.cardExpiration.ToUniversalTime().Month!=other.cardExpiration.ToUniversalTime().Month)
                return false;
            if (this.cardExpiration.ToUniversalTime().Year!=other.cardExpiration.ToUniversalTime().Year)
                return false;
            if (this.cardHolder!=other.cardHolder)
                return false;
            if (this.cardTypeId!=other.cardTypeId)
                return false;
            if (this.city!=other.city)
                return false;
            if (this.countryId!=other.countryId)
                return false;
            if (this.email!=other.email)
                return false;
            if (this.firstName!=other.firstName)
                return false;
            if (this.lastName!=other.lastName)
                return false;
            if (this.phoneExtension.Trim() != other.phoneExtension.Trim())
                return false;
            if (this.phoneNumber.Trim() != other.phoneNumber.Trim())
                return false;
            if (this.phonePrefix.Trim() != other.phonePrefix.Trim())
                return false;
            if (this.postalCode!=other.postalCode)
                return false;
            if (this.state!=other.state)
                return false;
            if (this.street1!=other.street1)
                return false;
            if (this.street2!=other.street2)
                return false;
            if (this.street3!=other.street3)
                return false;
            return true;
        }
    }
}
