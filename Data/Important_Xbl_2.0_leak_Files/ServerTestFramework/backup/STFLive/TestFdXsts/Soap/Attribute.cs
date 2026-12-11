using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.TestFdXsts.Soap
{
    public class AttributeClient: AttributeClientBase
    {
        public AttributeClient()
        {
            EndPoint=Global.XEnv.GetVirtualInterface(xonline.common.config.VirtualInterface.testfdxstssoap_int);
        }

        public override void Platforms_None()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "Platforms_None", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void Platforms_Xbox360()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "Platforms_Xbox360", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void Platforms_Xbox360_Pc()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "Platforms_Xbox360_Pc", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void Titles_FFFE07D1()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "Titles_FFFE07D1", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void Titles_FFFE07D1_00112233_FFAA7700()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "Titles_FFFE07D1_00112233_FFAA7700", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void Privileges_None()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "Privileges_None", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void Privileges_254()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "Privileges_254", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public HttpClient.Request GeneratePrivileges_128_160_255Request()
        {
            return SoapHttpClient.BuildRequest("Attribute", "Privileges_128_160_255", null, AdditionalHeaders.ToArray(), EndPoint);
        }

        public override void Privileges_128_160_255()
        {
            HttpClient.Request request=GeneratePrivileges_128_160_255Request();
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void Privileges_192_193()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "Privileges_192_193", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void RequiresClaim_Tiger()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "RequiresClaim_Tiger", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void RequiresClaim_Lion_Tiger_Ocelot()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "RequiresClaim_Lion_Tiger_Ocelot", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void AllowedValues_Strings()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "AllowedValues_Strings", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void AuthEquals_StringAgeGroupElder()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "AuthEquals_StringAgeGroupElder", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void AuthEquals_StringAgeGroupElder_IntegerLanguage1337()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "AuthEquals_StringAgeGroupElder_IntegerLanguage1337", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void AuthEquals_Xuid()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "AuthEquals_Xuid", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void AuthGreaterThan_PositiveInteger()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "AuthGreaterThan_PositiveInteger", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void AuthGreaterThan_ZeroInteger()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "AuthGreaterThan_ZeroInteger", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void AuthGreaterThan_NegativeInteger()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "AuthGreaterThan_NegativeInteger", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void AuthGreaterThan_String()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "AuthGreaterThan_String", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void AuthLessThan_PositiveInteger()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "AuthLessThan_PositiveInteger", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void AuthLessThan_ZeroInteger()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "AuthLessThan_ZeroInteger", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void AuthLessThan_NegativeInteger()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "AuthLessThan_NegativeInteger", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void AuthLessThan_String()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "AuthLessThan_String", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void UserParameter_UnsignedLong(ulong ?userId)
        {
            SoapParameters soapParams=new SoapParameters();
            if (userId!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("userId", userId.ToString()));
            }

            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "UserParameter_UnsignedLong", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void UserParameter_NullableUnsignedLong(ulong ?userId)
        {
            SoapParameters soapParams=new SoapParameters();
            if (userId!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("userId", userId.ToString()));
            }

            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "UserParameter_UnsignedLong", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void UserParameter_SignedLong(long ?userId)
        {
            SoapParameters soapParams=new SoapParameters();
            if (userId!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("userId", userId.ToString()));
            }

            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "UserParameter_SignedLong", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void UserParameter_String(string userId)
        {
            SoapParameters soapParams=new SoapParameters();
            soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("userId", userId));

            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "UserParameter_String", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void UserParameter_Binary(byte []userId)
        {
            //binary is represented as a base64-encoded string
            string userIdEncoded=(userId!=null?System.Convert.ToBase64String(userId):null);

            SoapParameters soapParams=new SoapParameters();
            soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("userId", userIdEncoded));

            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "UserParameter_Binary", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void MachineParameter_UnsignedLong(ulong ?machineId)
        {
            SoapParameters soapParams=new SoapParameters();
            if (machineId!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("machineId", machineId.ToString()));
            }

            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "MachineParameter_UnsignedLong", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void MachineParameter_String(string machineId)
        {
            SoapParameters soapParams=new SoapParameters();
            if (machineId!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("machineId", machineId.ToString()));
            }

            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "MachineParameter_String", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void TitleParameter_UnsignedInt(uint ?titleId)
        {
            SoapParameters soapParams=new SoapParameters();
            if (titleId!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("titleId", titleId.ToString()));
            }

            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "TitleParameter_UnsignedInt", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void TitleParameter_SignedInt(int ?titleId)
        {
            SoapParameters soapParams=new SoapParameters();
            if (titleId!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("titleId", titleId.ToString()));
            }

            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "TitleParameter_SignedInt", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void TitleParameter_UnsignedLong(ulong ?titleId)
        {
            SoapParameters soapParams=new SoapParameters();
            if (titleId!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("titleId", titleId.ToString()));
            }

            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "TitleParameter_UnsignedLong", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void TitleParameter_String(string titleId)
        {
            SoapParameters soapParams=new SoapParameters();
            if (titleId!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("titleId", titleId.ToString()));
            }

            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "TitleParameter_String", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void TitleParameter_Binary(byte []titleId)
        {
            string titleIdEncoded=(titleId!=null?System.Convert.ToBase64String(titleId):null);

            SoapParameters soapParams=new SoapParameters();
            if (titleId!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("titleId", titleIdEncoded));
            }

            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "TitleParameter_Binary", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void TitleParameter_DateTime(System.DateTime ?titleId)
        {
            SoapParameters soapParams=new SoapParameters();
            if (titleId!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("titleId", titleId.ToString()));
            }

            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "TitleParameter_DateTime", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void CountryParameter_UnsignedInt(uint ?countryId)
        {
            SoapParameters soapParams=new SoapParameters();
            if (countryId!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("countryId", countryId.ToString()));
            }

            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "CountryParameter_UnsignedInt", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void CountryParameter_NullableSignedInt(int ?countryId)
        {
            SoapParameters soapParams=new SoapParameters();
            if (countryId!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("countryId", countryId.ToString()));
            }

            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "CountryParameter_NullableSignedInt", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void CountryParameter_SignedShort(short ?countryId)
        {
            SoapParameters soapParams=new SoapParameters();
            if (countryId!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("countryId", countryId.ToString()));
            }

            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "CountryParameter_SignedShort", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void CountryParameter_UnsignedByte(byte ?countryId)
        {
            SoapParameters soapParams=new SoapParameters();
            if (countryId!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("countryId", countryId.ToString()));
            }

            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "CountryParameter_UnsignedByte", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void CountryParameter_String(string countryId)
        {
            SoapParameters soapParams=new SoapParameters();
            if (countryId!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("countryId", countryId.ToString()));
            }

            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "CountryParameter_String", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void CountryParameter_Binary(byte []countryId)
        {
            //binary is represented as a base64-encoded string
            string countryIdEncoded=(countryId!=null?System.Convert.ToBase64String(countryId):null);

            SoapParameters soapParams=new SoapParameters();
            if (countryId!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("countryId", countryIdEncoded));
            }

            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "CountryParameter_Binary", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void CountryParameter_DateTime(System.DateTime ?countryId)
        {
            SoapParameters soapParams=new SoapParameters();
            if (countryId!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("countryId", countryId.ToString()));
            }

            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "CountryParameter_DateTime", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void MassiveCombo(ulong userId, ulong machineId, uint titleId, uint countryId)
        {
            SoapParameters soapParams=new SoapParameters();
            soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("userId", userId.ToString()));
            soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("countryId", countryId.ToString()));
            soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("titleId", titleId.ToString()));
            soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("machineId", machineId.ToString()));

            HttpClient.Request request=SoapHttpClient.BuildRequest("Attribute", "MassiveCombo", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }
    };
};
