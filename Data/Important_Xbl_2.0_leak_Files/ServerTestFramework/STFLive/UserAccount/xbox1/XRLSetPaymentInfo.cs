using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    /// <summary>
    ///
    /// </summary>
    public class XRLSetPaymentInfo : XRLPayload
    {

        [XRLPayloadFld(IsUPuid=true)]
        public ulong userPuid;

        [XRLPayloadFld(ArraySize=XOn.ACCOUNT_PIN_LENGTH)]
        public byte[] accountPin = new byte[XOn.ACCOUNT_PIN_LENGTH];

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

        protected override string GetServiceName()
        {
            return "/xuacs/setpaymentinfo.ashx";
        }

        public XRLSetPaymentInfo()
        {
            this.accountPin[0]=1;
            this.accountPin[1]=1;
            this.accountPin[2]=1;
            this.accountPin[3]=1;
            this.bankCode="1";
            this.branchCode="2";
            this.cardExpiration=System.DateTime.Now.AddYears(1);
            this.cardHolder="Relja Markovic";
            this.cardNumber="4111111111111111";
            this.cardTypeId=0;
            this.checkDigits="21";
            this.city="Carnation";
            this.countryId=103;
            this.email="xboxstress@winisp.net";
            this.firstName="Relja";
            this.lastName="Markovic";
            this.phoneNumber="555-4291";
            this.phonePrefix="425";
            this.phoneExtension=" ";
            this.postalCode="98014";
            this.state="WA";
            this.street1="street1";
            this.street2="street2";
            this.street3="street3";
        }

        override public bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs));
        }

        public void GetFrom(Owner owner)
        {
            string last=owner.GetLast4DigitsOfCC();
            accountPin[0]=(byte) (last[0]-'0');
            accountPin[1]=(byte) (last[1]-'0');
            accountPin[2]=(byte) (last[2]-'0');
            accountPin[3]=(byte) (last[3]-'0');

            this.firstName=owner.firstName;
            this.lastName=owner.lastName;
            this.street1=owner.street1;
            this.street2=owner.street2;
            this.street3=owner.street3;
            this.postalCode=owner.postalCode;
            this.state=owner.state;
            this.phoneNumber=owner.phoneNumber;
            this.phonePrefix=owner.phonePrefix;
            this.phoneExtension=owner.phoneExtension;
            this.cardHolder=owner.cardHolder;
            this.cardExpiration=owner.cardExpiration;
            this.cardTypeId=owner.cardTypeId;

//            cardNumber=owner.cardNumber.Substring(cardNumber.Length-4);
        }

        public void GetFrom(ulong userPuid, XRLGetPaymentInfoResponse paymentinfo)
        {
            accountPin[0]=(byte) (paymentinfo.cardNumber[paymentinfo.cardNumberLen-4]-'0');
            accountPin[1]=(byte) (paymentinfo.cardNumber[paymentinfo.cardNumberLen-3]-'0');
            accountPin[2]=(byte) (paymentinfo.cardNumber[paymentinfo.cardNumberLen-2]-'0');
            accountPin[3]=(byte) (paymentinfo.cardNumber[paymentinfo.cardNumberLen-1]-'0');

            this.firstName=paymentinfo.firstName;
            this.lastName=paymentinfo.lastName;
            this.street1=paymentinfo.street1;
            this.street2=paymentinfo.street2;
            this.street3=paymentinfo.street3;
            this.postalCode=paymentinfo.postalCode;
            this.state=paymentinfo.state;
            this.phoneNumber=paymentinfo.phoneNumber;
            this.phonePrefix=paymentinfo.phonePrefix;
            this.phoneExtension=paymentinfo.phoneExtension;
            this.cardHolder=paymentinfo.cardHolder;
            this.cardExpiration=paymentinfo.cardExpiration;
            this.cardTypeId=paymentinfo.cardTypeId;
            this.userPuid=userPuid;
            this.msSpam=paymentinfo.msSpam;
            this.partnerSpam=paymentinfo.partnerSpam;
            this.ServiceId=paymentinfo.ServiceId;
            this.Slot=paymentinfo.Slot;
            this.email=paymentinfo.email;
            this.city=paymentinfo.city;
            this.countryId=paymentinfo.countryId;
        }
    }
}
