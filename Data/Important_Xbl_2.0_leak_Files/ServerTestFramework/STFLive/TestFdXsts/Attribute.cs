using ServerTestFramework;

namespace ServerTestFramework.LiveService.TestFdXsts
{
    public abstract class AttributeClientBase: TestFdXstsClientBase
    {
        public abstract void Platforms_None();
        public abstract void Platforms_Xbox360();
        public abstract void Platforms_Xbox360_Pc();
        public abstract void Titles_FFFE07D1();
        public abstract void Titles_FFFE07D1_00112233_FFAA7700();
        public abstract void Privileges_None();
        public abstract void Privileges_254();
        public abstract void Privileges_128_160_255();
        public abstract void Privileges_192_193();
        public abstract void RequiresClaim_Tiger();
        public abstract void RequiresClaim_Lion_Tiger_Ocelot();
        public abstract void AllowedValues_Strings();
        public abstract void AuthEquals_StringAgeGroupElder();
        public abstract void AuthEquals_StringAgeGroupElder_IntegerLanguage1337();
        public abstract void AuthEquals_Xuid();
        public abstract void AuthGreaterThan_PositiveInteger();
        public abstract void AuthGreaterThan_ZeroInteger();
        public abstract void AuthGreaterThan_NegativeInteger();
        public abstract void AuthGreaterThan_String();
        public abstract void AuthLessThan_PositiveInteger();
        public abstract void AuthLessThan_ZeroInteger();
        public abstract void AuthLessThan_NegativeInteger();
        public abstract void AuthLessThan_String();
        public abstract void UserParameter_UnsignedLong(ulong ?userId);
        public abstract void UserParameter_NullableUnsignedLong(ulong ?userId);
        public abstract void UserParameter_SignedLong(long ?userId);
        public abstract void UserParameter_String(string userId);
        public abstract void UserParameter_Binary(byte []userId);
        public abstract void MachineParameter_UnsignedLong(ulong ?machineId);
        public abstract void MachineParameter_String(string machineId);
        public abstract void TitleParameter_UnsignedInt(uint ?titleId);
        public abstract void TitleParameter_SignedInt(int ?titleId);
        public abstract void TitleParameter_UnsignedLong(ulong ?titleId);
        public abstract void TitleParameter_String(string titleId);
        public abstract void TitleParameter_Binary(byte []titleId);
        public abstract void TitleParameter_DateTime(System.DateTime ?titleId);
        public abstract void CountryParameter_UnsignedInt(uint ?countryId);
        public abstract void CountryParameter_NullableSignedInt(int ?countryId);
        public abstract void CountryParameter_SignedShort(short ?countryId);
        public abstract void CountryParameter_UnsignedByte(byte ?countryId);
        public abstract void CountryParameter_String(string countryId);
        public abstract void CountryParameter_Binary(byte []countryId);
        public abstract void CountryParameter_DateTime(System.DateTime ?countryId);
        public abstract void MassiveCombo(ulong userId, ulong machineId, uint titleId, uint countryId);

        public static AttributeClientBase CreateClient(ProtocolToUse protocol, bool useAuthSg)
        {
            AttributeClientBase client;

            if (protocol==ProtocolToUse.Soap)
            {
                client=new ServerTestFramework.LiveService.TestFdXsts.Soap.AttributeClient();
            }
            else if (protocol==ProtocolToUse.Wcf)
            {
                client=new ServerTestFramework.LiveService.TestFdXsts.Wcf.AttributeClient();
            }
            else
            {
                throw new System.Exception("Unhandled protocol: "+protocol);
            }

            if (useAuthSg) //override default endpoint which directly hits testfd
            {
                client.EndPoint=Global.XEnv.GetVirtualInterface(xonline.common.config.VirtualInterface.authsg);
            }

            return client;
        }
    };
};
