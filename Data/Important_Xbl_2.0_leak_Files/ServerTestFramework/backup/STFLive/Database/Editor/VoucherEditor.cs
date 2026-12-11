using xonline.common.sql.webstore;
using xonline.common.config;
using Microsoft.Webstore.WstClient;

using System.Collections.Generic;

using ServerTestFramework.Utilities;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Utility for altering or creating Vouchers directly in the database.
    /// </summary>
    public class VoucherEditor: EditorCommon
    {
        /// <summary>
        /// Voucher Hash (20 bytes).  This is and the offer id are the only non-cached information we store about the voucher.
        /// Note that the hash is one way - you can't go backwards from the hash to the user string.
        /// </summary>
        public byte []Hash
        {
            get { return hash; }
        }
        private byte []hash;

        /// <summary>
        /// OfferId for the voucher.  This and the hash are the only non-cached information we store about the voucher.
        /// </summary>
        public ulong OfferId
        {
            get { return offerId; }
        }
        private ulong offerId;

        // --
        #region Create an instance of VoucherEditor

        /// <summary>
        /// Construct from an existing Voucher hash (does not guarentee that the Voucher exists).
        /// </summary>
        public static VoucherEditor FromHash(byte []voucherHash, ulong offer)
        {
            if (voucherHash.Length!=20)
            {
                throw new System.Exception("Voucher hash must be 20 bytes.");
            }

            VoucherEditor Voucher=new VoucherEditor();
            Voucher.hash=voucherHash;
            Voucher.offerId=offer;
            return Voucher;
        }

        /// <summary>
        /// Construct from an existing 5x5 token (does not guarentee that the Voucher exists).
        /// </summary>
        public static VoucherEditor FromToken(string token, ulong offer)
        {
            return FromHash(Hexer.unhex(TokendbWS.GetVoucherHash(token)), offer);
        }

        /// <summary>
        /// Constructs from an Voucher hash, creating the Voucher in the db if it does not already exist.
        /// </summary>
        public static VoucherEditor CreateOrUseExistingHash(byte []voucherHash, ulong offer)
        {
            VoucherEditor voucher=FromHash(voucherHash, offer);

            if (!TokendbWS.DoesVoucherExist(voucherHash, offer))
            {
                using (WSClient ws = new WSClient(ConfigUtil.TokendbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
                {
                    ws.PartitionType=WstPartitionType.Logical;
                    ws.SetHashVal(System.BitConverter.ToUInt64(voucherHash, 0));
                    int bucket=ws.Partition;
                    ws.CommandSql="INSERT INTO t_vouchers ([bin_voucher_hash],              [bi_offer_id],  [i_use_count], [i_voucher_status_id], [f_in_scg], [f_console_version],  [si_hash_bucket]) "+
                                                   "VALUES(0x"+Hexer.tohex(voucherHash)+", "+(long)offer+", -1,            0,                     0,          2,                   "+bucket+")";
                    ws.ExecuteNonQuery();
                }
            }

            return voucher;
        }

        /// <summary>
        /// Constructs from a 5x5 token, creating the Voucher in the db if it does not already exist.
        /// </summary>
        public static VoucherEditor CreateOrUseExistingToken(string token, ulong offer)
        {
            return CreateOrUseExistingHash(Hexer.unhex(TokendbWS.GetVoucherHash(token)), offer);
        }

        /// <summary>
        /// Creates a new voucher with a random hash.
        /// </summary>
        public static VoucherEditor CreateNew(ulong offer)
        {
            string voucher="STFXX";
            for (int i=1; i<5; ++i)
            {
                if (i!=0) voucher+="-";
                voucher+=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomUpperAlphaNumericString(5);
            }

            return CreateOrUseExistingToken(voucher, offer);
        }

        //constructor is not for public consumption.
        private VoucherEditor()
        {
        }

        #endregion

        // --
        #region Lookup or alter properties of the Voucher

        /// <summary>
        /// Whether the Voucher actually exists in the db.
        /// </summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists = TokendbWS.DoesVoucherExist(hash, offerId);
                SetCacheEntry("exists", exists);
                return exists;
            }
        }


        /// <summary>
        /// Number of times the voucher can be used (-1 = unlimited).
        /// </summary>
        public int UseCount
        {
            get
            {
                return GetGenericVoucherProperty<int>("i_use_count", "usecount");
            }

            set
            {
                SetGenericVoucherProperty("i_use_count", "usecount", value);
            }
        }

        /// <summary>
        /// Voucher's status.
        /// </summary>
        public int Status
        {
            get
            {
                return GetGenericVoucherProperty<int>("i_voucher_status_id", "statusid");
            }

            set
            {
                SetGenericVoucherProperty("i_voucher_status_id", "statusid", value);
            }
        }

        /// <summary>
        /// Whether it is in scg, whatever that is, I guess.
        /// </summary>
        public byte InScg
        {
            get
            {
                return GetGenericVoucherProperty<byte>("f_in_scg", "inscg");
            }

            set
            {
                SetGenericVoucherProperty("f_in_scg", "inscg", value);
            }
        }

        /// <summary>
        /// Console version (type?).
        /// </summary>
        public byte ConsoleVersion
        {
            get
            {
                return GetGenericVoucherProperty<byte>("f_console_version", "consoleversion");
            }

            set
            {
                SetGenericVoucherProperty("f_console_version", "consoleversion", value);
            }
        }

        /// <summary>
        /// Hash bucket for the voucher.
        /// </summary>
        public short HashBucket
        {
            get
            {
                return GetGenericVoucherProperty<short>("si_hash_bucket", "hashbucket");
            }
        }

        /// <summary>
        /// Generic implementation of returning a property from an Voucher (or cache if able).
        /// </summary>
        private TypeOfProperty GetGenericVoucherProperty<TypeOfProperty>(string columnName, string cacheName)
        {
            if (HasCachedEntry(cacheName))
            {
                return (TypeOfProperty)cache[cacheName];
            }

            object ret=TokendbWS.ExecuteSQLScalar("select "+columnName+" from t_vouchers where bin_voucher_hash=0x"+Hexer.tohex(hash)+" and bi_offer_id="+(long)offerId, System.BitConverter.ToUInt64(hash, 0));
            if (ret!=null)
            {
                TypeOfProperty val=(TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(cacheName, val);
                return val;
            }

            throw new RowDoesNotExistException("t_vouchers", columnName, "0x"+Hexer.tohex(hash)+" and "+offerId);
        }

        /// <summary>
        /// Generic implementation of setting a property in an Voucher.  The value must be convertible to a string in a way that SQL understands.
        /// </summary>
        private void SetGenericVoucherProperty<TypeOfProperty>(string columnName, string cacheName, TypeOfProperty value)
        {
            TokendbWS.ExecuteSQLNonQuery("update t_vouchers set "+columnName+"='"+EscapeString(value.ToString())+"' where bin_voucher_hash=0x"+Hexer.tohex(hash)+" and bi_offer_id="+(long)offerId, System.BitConverter.ToUInt64(hash, 0));
            SetCacheEntry(cacheName, value);
        }

        #endregion

        //Short descriptive useful string that doesn't require db hits
        public override string ToString()
        {
            return "Voucher 0x"+Hexer.tohex(hash);
        }

        //int string containing every field of the Voucher.  This call is expensive, as it makes many db hits.
        public string FullDescription
        {
            get
            {
                if (!Exists)
                {
                    return "Nonexistant "+ToString();
                }
                else
                {
                    string ret=ToString();
                    //TODO: add details...
                    return ret;
                }
            }
        }
    };
}
