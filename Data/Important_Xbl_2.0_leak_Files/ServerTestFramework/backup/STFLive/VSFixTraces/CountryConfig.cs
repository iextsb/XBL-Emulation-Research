/*
 * CountryConfig.cs
 *
 */

namespace STF.common.utilities
{
    //
    // For the Spring 2006 release, this is just a placeholder class.
    //
    // For the Fall 2006 release, this class should be extended to incorporate
    // the range of config information that is currently represented in the
    // country info XML files (*.cixml) that are compiled and kept on the
    // content download servers for the clients to consume.
    //
    public class CountryConfig
    {
        public static CountryConfig GetCountryConfig(byte countryId)
        {
            CountryConfig cc = new CountryConfig();

            cc.CountryId = countryId;
            cc.RegionName = CountryDictionary.CountryCode(countryId);
            cc.PhoneRequired = true;

            if ( cc.RegionName == "DE" )
            {
                cc.PhoneRequired = false;
            }

            return cc;
        }

        public string RegionName;
        public bool PhoneRequired;
        public byte CountryId;
    }
}



