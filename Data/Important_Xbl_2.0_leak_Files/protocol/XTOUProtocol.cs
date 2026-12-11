using xonline.common.service;       // XRLObject2

namespace xonline.common.protocol
{
    public class GetLanguagesForCountryRequest : XRLObject2
    {
        public byte countryId;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xtou/GetLanguagesForCountry.ashx"; }
        }
    }

    public class XtouLanguageDefinition : XRLObject2
    {
        public int languageId;

        public ushort languageNameLength = 0;

        [WireInfo(SizeParam = "languageNameLength")]
        public string languageName;
    }

    public class GetLanguagesForCountryResponse : XRLObject2
    {
        public ushort count;

        [WireInfo(SizeParam="count")]
        public XtouLanguageDefinition[] languageDefinitions;
    }
}
