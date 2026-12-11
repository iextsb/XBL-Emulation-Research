using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.TestFdXsts.Wcf
{
    internal class AttributeWsdlWrapper: ServerTestFramework.LiveService.TestFdXstsWcf.Wsdl.Attribute.Attribute
    {
        System.Collections.Generic.List<string> AdditionalHeaders;

        public AttributeWsdlWrapper(System.Collections.Generic.List<string> headers, System.Net.IPEndPoint endpoint)
        {
            AdditionalHeaders=headers;
            Url="http://"+endpoint+"/testfdxstswcf/Attribute.svc";
        }

        protected override System.Net.WebRequest GetWebRequest(System.Uri uri)
        {
            System.Net.WebRequest req=base.GetWebRequest(uri);

            if (AdditionalHeaders!=null)
            {
                foreach (string s in AdditionalHeaders)
                {
                    int indexOfSplitter=s.IndexOf(":");
                    string left=s.Substring(0, indexOfSplitter);
                    string right=s.Substring(indexOfSplitter+1);
                    req.Headers.Add(left, right);
                }
            }

            return req;
        }

        protected override System.Net.WebResponse GetWebResponse(System.Net.WebRequest request)
        {
            System.Net.WebResponse response=base.GetWebResponse(request);
            if (response is System.Net.HttpWebResponse)
            {
                WcfCommon.VerifyResponse((System.Net.HttpWebResponse)response);
            }
            return response;
        }
    };

    public class AttributeClient: AttributeClientBase
    {
        public AttributeClient()
        {
            EndPoint=Global.XEnv.GetVirtualInterface(xonline.common.config.VirtualInterface.testfdxstswcf_int);
        }

        public override void Platforms_None()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.Platforms_None();
                });
            }
        }

        public override void Platforms_Xbox360()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.Platforms_Xbox360();
                });
            }
        }

        public override void Platforms_Xbox360_Pc()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.Platforms_Xbox360_Pc();
                });
            }
        }

        public override void Titles_FFFE07D1()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.Titles_FFFE07D1();
                });
            }
        }

        public override void Titles_FFFE07D1_00112233_FFAA7700()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.Titles_FFFE07D1_00112233_FFAA7700();
                });
            }
        }

        public override void Privileges_None()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.Privileges_None();
                });
            }
        }

        public override void Privileges_254()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.Privileges_254();
                });
            }
        }

        public override void Privileges_128_160_255()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.Privileges_128_160_255();
                });
            }
        }

        public override void Privileges_192_193()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.Privileges_192_193();
                });
            }
        }

        public override void RequiresClaim_Tiger()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.RequiresClaim_Tiger();
                });
            }
        }

        public override void RequiresClaim_Lion_Tiger_Ocelot()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.RequiresClaim_Lion_Tiger_Ocelot();
                });
            }
        }

        public override void AllowedValues_Strings()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.AllowedValues_Strings();
                });
            }
        }

        public override void AuthEquals_StringAgeGroupElder()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.AuthEquals_StringAgeGroupElder();
                });
            }
        }

        public override void AuthEquals_StringAgeGroupElder_IntegerLanguage1337()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.AuthEquals_StringAgeGroupElder_IntegerLanguage1337();
                });
            }
        }

        public override void AuthEquals_Xuid()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.AuthEquals_Xuid();
                });
            }
        }

        public override void AuthGreaterThan_PositiveInteger()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.AuthGreaterThan_PositiveInteger();
                });
            }
        }

        public override void AuthGreaterThan_ZeroInteger()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.AuthGreaterThan_ZeroInteger();
                });
            }
        }

        public override void AuthGreaterThan_NegativeInteger()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.AuthGreaterThan_NegativeInteger();
                });
            }
        }

        public override void AuthGreaterThan_String()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.AuthGreaterThan_String();
                });
            }
        }

        public override void AuthLessThan_PositiveInteger()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.AuthLessThan_PositiveInteger();
                });
            }
        }

        public override void AuthLessThan_ZeroInteger()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.AuthLessThan_ZeroInteger();
                });
            }
        }

        public override void AuthLessThan_NegativeInteger()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.AuthLessThan_NegativeInteger();
                });
            }
        }

        public override void AuthLessThan_String()
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.AuthLessThan_String();
                });
            }
        }


        public override void UserParameter_UnsignedLong(ulong ?userId)
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    if (userId!=null)
                    {
                        client.UserParameter_UnsignedLong((ulong)userId, true);
                    }
                    else
                    {
                        client.UserParameter_UnsignedLong(0, false);
                    }
                });
            }
        }

        public override void UserParameter_NullableUnsignedLong(ulong ?userId)
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.UserParameter_NullableUnsignedLong(userId, true);
                });
            }
        }

        public override void UserParameter_SignedLong(long ?userId)
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    if (userId!=null)
                    {
                        client.UserParameter_SignedLong((long)userId, true);
                    }
                    else
                    {
                        client.UserParameter_SignedLong(0, false);
                    }
                });
            }
        }

        public override void UserParameter_String(string userId)
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.UserParameter_String(userId);
                });
            }
        }

        public override void UserParameter_Binary(byte []userId)
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.UserParameter_Binary(userId);
                });
            }
        }

        public override void MachineParameter_UnsignedLong(ulong ?machineId)
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    if (machineId!=null)
                    {
                        client.MachineParameter_UnsignedLong((ulong)machineId, true);
                    }
                    else
                    {
                        client.MachineParameter_UnsignedLong(0, false);
                    }
                });
            }
        }

        public override void MachineParameter_String(string machineId)
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.MachineParameter_String(machineId);
                });
            }
        }

        public override void TitleParameter_UnsignedInt(uint ?titleId)
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    if (titleId!=null)
                    {
                        client.TitleParameter_UnsignedInt((uint)titleId, true);
                    }
                    else
                    {
                        client.TitleParameter_UnsignedInt(0, false);
                    }
                });
            }
        }

        public override void TitleParameter_SignedInt(int ?titleId)
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    if (titleId!=null)
                    {
                        client.TitleParameter_SignedInt((int)titleId, true);
                    }
                    else
                    {
                        client.TitleParameter_SignedInt(0, false);
                    }
                });
            }
        }

        public override void TitleParameter_UnsignedLong(ulong ?titleId)
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    if (titleId!=null)
                    {
                        client.TitleParameter_UnsignedLong((ulong)titleId, true);
                    }
                    else
                    {
                        client.TitleParameter_UnsignedLong(0, false);
                    }
                });
            }
        }

        public override void TitleParameter_String(string titleId)
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.TitleParameter_String(titleId);
                });
            }
        }

        public override void TitleParameter_Binary(byte []titleId)
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.TitleParameter_Binary(titleId);
                });
            }
        }

        public override void TitleParameter_DateTime(System.DateTime ?titleId)
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    if (titleId!=null)
                    {
                        client.TitleParameter_DateTime((System.DateTime)titleId, true);
                    }
                    else
                    {
                        client.TitleParameter_DateTime(System.DateTime.MinValue, false);
                    }
                });
            }
        }

        public override void CountryParameter_UnsignedInt(uint ?countryId)
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    if (countryId!=null)
                    {
                        client.CountryParameter_UnsignedInt((uint)countryId, true);
                    }
                    else
                    {
                        client.CountryParameter_UnsignedInt(0, false);
                    }
                });
            }
        }

        public override void CountryParameter_NullableSignedInt(int ?countryId)
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.CountryParameter_NullableSignedInt(countryId, true);
                });
            }
        }

        public override void CountryParameter_SignedShort(short ?countryId)
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    if (countryId!=null)
                    {
                        client.CountryParameter_SignedShort((short)countryId, true);
                    }
                    else
                    {
                        client.CountryParameter_SignedShort(0, false);
                    }
                });
            }
        }

        public override void CountryParameter_UnsignedByte(byte ?countryId)
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    if (countryId!=null)
                    {
                        client.CountryParameter_UnsignedByte((byte)countryId, true);
                    }
                    else
                    {
                        client.CountryParameter_UnsignedByte(0, false);
                    }
                });
            }
        }

        public override void CountryParameter_String(string countryId)
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.CountryParameter_String(countryId);
                });
            }
        }

        public override void CountryParameter_Binary(byte []countryId)
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.CountryParameter_Binary(countryId);
                });
            }
        }

        public override void CountryParameter_DateTime(System.DateTime ?countryId)
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    if (countryId!=null)
                    {
                        client.CountryParameter_DateTime((System.DateTime)countryId, true);
                    }
                    else
                    {
                        client.CountryParameter_DateTime(System.DateTime.MinValue, false);
                    }
                });
            }
        }

        public override void MassiveCombo(ulong userId, ulong machineId, uint titleId, uint countryId)
        {
            using (AttributeWsdlWrapper client=new AttributeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.MassiveCombo(userId, true, machineId, true, titleId, true, countryId, true);
                });
            }
        }
    };
};
