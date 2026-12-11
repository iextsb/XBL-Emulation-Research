using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeAddPaymentInstrument : XRLPayload
    {
        public enum PaymentInstrumentTypeEnum
        {
            None            = 0,
            CreditCard      = 1,
            DirectDebit     = 2
        }

        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;
        [XRLPayloadFld(IsMPuid=true)]
        public ulong MachinePuid = 0xfa00000012341234;
        public AddressInfoData AddressInfo;
        public PhoneInfoData PhoneInfo;
        public byte PaymentInstrumentType;
        public CreditCardInfoData CreditCardInfo;
        public DirectDebitInfoData DirectDebitInfo;

        public XRLXeAddPaymentInstrument()
        {
            // insert some dummy data
            this.PaymentInstrumentType = (byte)PaymentInstrumentTypeEnum.CreditCard;
            PopulateAddressInfo(out this.AddressInfo);
            PopulatePhoneInfo(out this.PhoneInfo);
            PopulateCreditCardInfo(out this.CreditCardInfo);
            PopulateDirectDebitInfo(out this.DirectDebitInfo);
        }

        private static void PopulateAddressInfo(out AddressInfoData address)
        {
            address = new AddressInfoData();
            address.Street1 = "4455 148th Ave NE";
            address.Street2 = "";
            address.City = "Bellevue";
            address.District = "";
            address.State = "WA";
            address.PostalCode = "98007";
        }

        private static void PopulatePhoneInfo(out PhoneInfoData phone)
        {
            phone = new PhoneInfoData();
            phone.PhonePrefix = "425";
            phone.PhoneNumber = "861-6245";
            phone.PhoneExtension = "";
        }

        private static void PopulateCreditCardInfo(out CreditCardInfoData creditCard)
        {
            creditCard = new CreditCardInfoData();
        
            string ccn = ServerTestFramework.Utilities.CreditCardRandomizer.GetRandomAccountNumber("visa");

            creditCard.AccountHolderName  = "Mike Martinsen";
            creditCard.AccountNumber      = ccn;
            creditCard.CardType           = (byte)CreditCardInfoData.CreditCardType.Visa;
            creditCard.CcvNumber          = "123";
            creditCard.ExpirationDate     = DateTime.UtcNow.AddYears(2);
        }

        private static void PopulateDirectDebitInfo(out DirectDebitInfoData debitInfo)
        {
            // Validate that this data meets any check constraints done
            // by the SCS 1box.
            debitInfo = new DirectDebitInfoData();

            // german direct debit 
            ServerTestFramework.Utilities.DirectDebitRandomizer ddr = new ServerTestFramework.Utilities.DirectDebitRandomizer("DE");

            ddr.Randomize();

            debitInfo.AccountHolderName  = "Mike Martinsen";
            debitInfo.AccountNumber      = ddr.AccountNumber;
            debitInfo.BankCode           = ddr.BankCode;
            debitInfo.BranchCode         = ddr.BranchCode;
            debitInfo.CheckDigits        = ddr.CheckDigits;
        }

        protected override string GetServiceName()
        {
            return "/xuacs/XeAddPaymentInstrument.ashx";
        }

        public override bool Execute()
        {
            throw new Exception("You're throwing away the response by calling Execute(). Please call Execute(out XRLXeAddPaymentInstrumentResponse Response) instead.");
        }

        public bool Execute(out XRLXeAddPaymentInstrumentResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeAddPaymentInstrumentResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeAddPaymentInstrumentResponse Response)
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
                    Response = new XRLXeAddPaymentInstrumentResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeAddPaymentInstrumentResponse : XRLPayload
    {
        public ushort PaymentInstrumentIdLength = 0;
        [WireInfo(SizeParam="PaymentInstrumentIdLength")]
        public string PaymentInstrumentId;
    }

    public class AddressInfo : XRLPayload
    {
        public ushort Street1Length = 0;
        [WireInfo(SizeParam="Street1Length")]
        public string Street1 = "";
        public ushort Street2Length = 0;
        [WireInfo(SizeParam="Street2Length")]
        public string Street2 = "";
        public ushort CityLength = 0;
        [WireInfo(SizeParam="CityLength")]
        public string City = "";
        public ushort DistrictLength = 0;
        [WireInfo(SizeParam="DistrictLength")]
        public string District = "";
        public ushort StateLength = 0;
        [WireInfo(SizeParam="StateLength")]
        public string State = "";
        public ushort PostalCodeLength = 0;
        [WireInfo(SizeParam="PostalCodeLength")]
        public string PostalCode = "";
    }

    public class PhoneInfo : XRLPayload
    {
        public ushort PhonePrefixLength;
        [WireInfo(SizeParam="PhonePrefixLength")]
        public string PhonePrefix = "";
        public ushort PhoneNumberLength;
        [WireInfo(SizeParam="PhoneNumberLength")]
        public string PhoneNumber = "";
        public ushort PhoneExtensionLength;
        [WireInfo(SizeParam="PhoneExtensionLength")]
        public string PhoneExtension = "";
    }

    public class CreditCardInfo : XRLPayload
    {
        public byte     CardType;
        public ushort   AccountHolderNameLength = 0;
        [WireInfo(SizeParam="AccountHolderNameLength")]
        public string   AccountHolderName = "";
        public ushort   AccountNumberLength = 0;
        [WireInfo(SizeParam="AccountNumberLength")]
        public string   AccountNumber = "";
        public ushort   CcvNumberLength = 0;
        [WireInfo(SizeParam="CcvNumberLength")]
        public string   CcvNumber = "";
        public DateTime ExpirationDate = new DateTime(2001,11,15);
    }

    public class DirectDebitInfo : XRLPayload
    {
        public ushort   AccountHolderNameLength = 0;
        [WireInfo(SizeParam="AccountHolderNameLength")]
        public string   AccountHolderName = "";
        public ushort   AccountNumberLength = 0;
        [WireInfo(SizeParam="AccountNumberLength")]
        public string   AccountNumber = "";
        public ushort BankCodeLength = 0;
        [WireInfo(SizeParam="BankCodeLength")]
        public string BankCode = "";
        public ushort BranchCodeLength = 0;
        [WireInfo(SizeParam="BranchCodeLength")]
        public string BranchCode = "";
        public ushort CheckDigitsLength = 0;
        [WireInfo(SizeParam="CheckDigitsLength")]
        public string CheckDigits = "";
    }

}
