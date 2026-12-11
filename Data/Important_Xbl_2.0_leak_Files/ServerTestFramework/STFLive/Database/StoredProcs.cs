using System;
using System.Text;
using System.Reflection;

namespace ServerTestFramework.Database
{

    public class       SpGetBillingNotifications : StoredProc
    {
        public ulong bi_user_puid = 0;
        public byte[] ti_message_all = new byte[1];
        public System.DateTime dt_notification_datetime;

        public override string GenerateExecString()
        {
            StringBuilder   SB = new StringBuilder("exec p_xuacs_user_billing_notifications_get");
            SPExecBuilder SP = BuildSP();
            SP.Add(bi_user_puid);
            SP.Add(ti_message_all);
            SP.Add(dt_notification_datetime);
            SB.Append(SP.ToString());
            return SB.ToString();
        }
    }
    
    public class		SpTitleVersions : StoredProc
	{
		public uint		titleId=0;
		public int		titleBaseVersion=0;
		public int		titleUpdateVersion=0;
		public int		versionFlag=0;

		public override	 string GenerateExecString()
		{
			StringBuilder	SB=new StringBuilder("exec p_svc_insert_title_versions ");
			SPExecBuilder	SP=BuildSP();
			SB.Append(SP.ToString());
			return SB.ToString();
		}
	}

	public class		SpTitleUpdatePackages : StoredProc
	{
		public uint		titleId=0;
		public int		titleBaseVersion=0;
		public int		titleUpdateVersion=0;
		public int		packageSize=0;
		public int		installSize=0;
		public byte[]	updateKey=new byte[16]; 
		public byte[]	publicKey=new byte[284];
		
		public override	 string GenerateExecString()
		{
			StringBuilder	SB=new StringBuilder("exec p_svc_insert_title_update_packages ");
			SPExecBuilder	SP=BuildSP();
			SB.Append(SP.ToString());
			return SB.ToString();
		}
	}

	public class		SpOfferLocation : StoredProc
	{
		public ulong	offerId=0;
		public int		locationRank=0;
		public string	XRL;

		public override	 string GenerateExecString()
		{
			StringBuilder	SB=new StringBuilder("exec p_svc_insert_offer_locations ");
			SPExecBuilder	SP=BuildSP();
			SB.Append(SP.ToString());
			return SB.ToString();
		}
	}

	public class		SpTitleUpdateLocations : StoredProc
	{
		public uint		titleId=0;
		public int		titleBaseVersion=0;
		public int		titleUpdateVersion=0;
		public int		locationRank=0;
		public string	XRL;
		
		public override	 string GenerateExecString()
		{
			StringBuilder	SB=new StringBuilder("exec p_svc_insert_title_update_locations ");
			SPExecBuilder	SP=BuildSP();
			SB.Append(SP.ToString());
			return SB.ToString();
		}
	}

	public class		SpOfferRegion : StoredProc
	{
		public ulong	offerId=0;
		public byte		countryId=103;
		public string	billingOfferId="JACARIZRAZITISAMPION";			// 36
		public int		priceWhole=1;
		public int		priceFractional=0;
		public short	specificOfferDetails=0;
		
		public override	 string GenerateExecString()
		{
			StringBuilder	SB=new StringBuilder("exec p_svc_insert_offer_regions ");
			SPExecBuilder	SP=new SPExecBuilder();
			SP.Add(offerId);
			SP.Add(countryId);
			SP.Add(billingOfferId);
			SP.Add(priceWhole);
			SP.Add(priceFractional);
			SP.Add(specificOfferDetails);
			SB.Append(SP.ToString());
			return SB.ToString();
		}
	}

	public class		SpOfferDescription : StoredProc
	{
		public ulong		offerId=0;
		public byte			[]blob=new byte[128];
		public int			descriptionIndex=0;

		public override	 string GenerateExecString()
		{
			StringBuilder	SB=new StringBuilder("exec p_svc_insert_offer_descriptions ");
			SPExecBuilder	SP=new SPExecBuilder();
			SP.Add(offerId);
			SP.Add(blob);
			SP.Add(descriptionIndex);
			SB.Append(SP.ToString());
			return SB.ToString();
		}
	}

    public class SpXbox1OfferEnum : StoredProc
    {
        public byte countryid = 103;
        public uint titleID = 0;
        public int offeringtype = -1;
        public int descriptionindex = 0;
        public int bitfilter = -1;
        public int esrbrating = 0;
        
        public override string GenerateExecString()
        {
            StringBuilder SB = new StringBuilder("exec p_xbos_enumerate ");
            SPExecBuilder SP = new SPExecBuilder();
            SP.Add(countryid);
            SP.Add(titleID);
            SP.Add(offeringtype);
            SP.Add(descriptionindex);
            SP.Add(bitfilter);
            SP.Add(esrbrating);
            SB.Append(SP.ToString());
            return SB.ToString();
        }
    }


	public class		SpOfferDescriptionDetails : StoredProc
	{
		public ulong	offerId=0;
		public byte[]	detailsBlob=new byte[16]; 
		public int		descriptionIndex=0;
		public int		order=0;
		
		public override	 string GenerateExecString()
		{
			StringBuilder	SB=new StringBuilder("exec p_svc_insert_offer_description_details ");
			SPExecBuilder	SP=BuildSP();
			SB.Append(SP.ToString());
			return SB.ToString();
		}
	}

	public class		SpTitle : StoredProc
	{
		public uint		titleId=0x524D0000;
		public int		initialVersion=0;

		public override	 string GenerateExecString()
		{
			StringBuilder	SB=new StringBuilder("exec p_svc_insert_titles ");
			SPExecBuilder	SP=new SPExecBuilder();
			SP.Add(titleId);
			SP.Add(initialVersion);
			SB.Append(SP.ToString());
			return SB.ToString();
		}
	}

	public class		SpOffer : StoredProc
	{
		public const uint PER_USER_RIGHTS     =    0x001;
		public const uint PER_MACHINE_RIGHTS  =    0x002;
		public const uint ONLY_PURCHASE_ONCE  =    0x100;        

		public uint		titleId=0;
		public ulong	offerId=0; //                   bigint,
		public int		ESRBid=0; //                     int,
		public bool		cancelable=false; //                  bit,
		public int		packageSize=128; //                int,
		public int		installSize=256; //                int,
		public byte[]	symKey=new byte[16]; //                    varbinary(16),
		public int		bitFilter=1; //                   int,
		public string	billingSvcComponentId=String.Empty; //    nvarchar(36),
		public int		offerTypeId=1;
		public int		offerFrequencyId=0;
		public DateTime startDate=DateTime.Now.AddYears(-1);
		public DateTime endDate=DateTime.Now.AddYears(1);
		public string	friendlyName="FakeOffer"; //150
		public byte[]	publicKey=new byte[284]; // 284
		public uint		policyFlags=PER_USER_RIGHTS;

		public override string GenerateExecString()
		{
			StringBuilder	SB=new StringBuilder("exec p_svc_insert_offers ");
			SPExecBuilder	SP=new SPExecBuilder();
			SP.Add(titleId);
			SP.Add(offerId);
			SP.Add(ESRBid);
			SP.Add(cancelable);
			SP.Add(packageSize);
			SP.Add(installSize);
			SP.Add(symKey);
			SP.Add(bitFilter);
			SP.Add(billingSvcComponentId);
			SP.Add(offerTypeId);
			SP.Add(offerFrequencyId);
			SP.Add(startDate);
			SP.Add(endDate);
			SP.Add(friendlyName);
			SP.Add(publicKey);
			SP.Add(policyFlags);
			SB.Append(SP.ToString());
			return SB.ToString();
		}
	}

	public class SpGameSaveConfig : StoredProc
	{
		public uint		titleId;
		public string   xmlConfig;
		public string   xdkVersion;

		public override	 string GenerateExecString()
		{
			StringBuilder	SB=new StringBuilder("exec p_game_save_config ");
			SPExecBuilder	SP=new SPExecBuilder();
			SP.Add(titleId);
			SP.Add(xmlConfig);
			SP.Add(xdkVersion);
			SB.Append(SP.ToString());
			return SB.ToString();
		}
	}

	public class SpGameGetConfig : StoredProc
	{
		public uint titleId;

		public override string GenerateExecString()
		{
			StringBuilder SB = new StringBuilder("exec p_game_get_config ");
			SPExecBuilder SP = new SPExecBuilder();
			SP.Add(titleId);
			SB.Append(SP.ToString());
			return SB.ToString();
		}
	}

    public class SPUpdateUserLicenses : StoredProc
    {
        public ulong OldConsoleId;
        public ulong NewConsoleId;

        public override string GenerateExecString()
        {
            StringBuilder sb = new StringBuilder("exec p_svc_update_user_licenses ");
            SPExecBuilder sp = new SPExecBuilder();
            sp.Add(OldConsoleId);
            sp.Add(NewConsoleId);
            sb.Append(sp.ToString());
            return sb.ToString();
        }
    }
	
	public abstract class StoredProc
	{
		internal protected SPExecBuilder	BuildSP()
		{
			SPExecBuilder	SP=new SPExecBuilder();
			FieldInfo[] fields = GetType().GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
			for (int i = 0; i < fields.Length; i++)
			{
				FieldInfo field = fields[i];
				SP.Add(field.GetValue(this));
			}
			return SP;
		}
		public abstract string	GenerateExecString();
	}
		
	public class SPExecBuilder
	{
		StringBuilder SB=new StringBuilder(256);
		public override string ToString()
		{
			string ret=SB.ToString();
			int lastComma=ret.LastIndexOf(",");
			if (lastComma>0)
				return ret.Substring(0,lastComma);
			return ret;
		}
		public void Add(object o)
		{
			if (o is System.Int32)
			{
				Add((int) o);
				return;
			}
			if (o is System.UInt32)
			{
				Add((uint) o);
				return;
			}
			if (o is System.Int64)
			{
				Add((long) o);
				return;
			}
			if (o is System.UInt64)
			{
				Add((ulong) o);
				return;
			}
			if (o is System.Boolean)
			{
				Add((bool) o);
				return;
			}
			if (o is System.String)
			{
				Add((string) o);
				return;
			}
			if (o.GetType().IsArray)
			{
				Add((byte[]) o);
				return;
			}
			throw new Exception("SPExecBuilder can't process type "+o.GetType().ToString());
		}

		public void Add(int i)
		{
			SB.Append(i.ToString()+", ");
		}
		public void Add(uint i)
		{
			SB.Append(i.ToString()+", ");
		}
		public void Add(bool i)
		{
			SB.Append((i?1:0).ToString()+", ");
		}
		public void Add(long i)
		{
			SB.Append(i.ToString()+", ");
		}
		public void Add(ulong i)
		{
			SB.Append(i.ToString()+", ");
		}
		public void Add(string s)
		{
			SB.Append("'"+s+"', ");
		}
		public void Add(DateTime t)
		{
			string s=t.ToString();
			if (s.Length<2)
			{
				// get rid of the terminating ,
				s=s.Substring(0,s.Length-2);
			}
			Add(s);
		}
		public void Add(byte []b)
		{
			SB.Append("0x");
			foreach (byte bt in b)
				SB.Append(bt.ToString("X02"));
			SB.Append(", ");
		}
	}
}
		
