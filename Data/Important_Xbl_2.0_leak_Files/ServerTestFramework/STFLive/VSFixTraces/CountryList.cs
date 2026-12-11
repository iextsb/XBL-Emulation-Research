/*
 * CountryList.cs
 *
 * Class CountryDictionary represents a mapping from country code (byte) to
 * two-letter ISO country code.
 *
 * Copyright (c) Micrsoft Corporation. All Rights Reserved.
 *
 * Author: Steve Lamb (SLamb)
 */

using System;
using System.Collections;
using System.Data;
using System.Data.SqlClient;

using STF.common.config;
using STF.common.service;

namespace STF.common.utilities
{
    public class MinAge
    {
        public byte User;
        public byte Billing;
    }

    public class CountryInfo
    {
        public byte CountryId;
        public string CountryCode;
        public byte User;
        public byte Billing;
        public bool AllowDirectDebit;
        public bool AllowPayPal;
        public bool RequireCCAgeVerification;
    }

    public class CountryDictionary
    {

        private static Hashtable _countryInfo = null;
        private static Hashtable _countryInfoByCode = null;


        public static string CountryCode(byte countryId)
        {
            if (_countryInfo == null) Init();

            CountryInfo ci = CountryInfo(countryId);

            return (ci == null) ? null : ci.CountryCode;
        }

        public static byte CountryId(string countryCode)
        {
            if (_countryInfoByCode == null) Init();

            CountryInfo ci = CountryInfo(countryCode);

            return (ci == null) ? (byte)0 : ci.CountryId;

        }

        public static MinAge MinAge(byte countryId)
        {
            if (_countryInfo == null) Init();

            CountryInfo info = (CountryInfo) _countryInfo[countryId];

            MinAge age = new MinAge();
            age.User = info.User;
            age.Billing = info.Billing;
            return age;
        }

        public static CountryInfo CountryInfo(byte countryId)
        {
            if (_countryInfo == null) Init();

            return (CountryInfo) _countryInfo[countryId];

        }

        public static CountryInfo CountryInfo(string countryCode)
        {
            if (_countryInfoByCode == null) Init();

            if (String.IsNullOrEmpty(countryCode))
                return null;

            return (CountryInfo) _countryInfoByCode[countryCode.ToUpper()];
        }

        static void Init()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(ConfigUtil.NpdbConnectionString))
                {
                    conn.Open();

                    // Execute stored procedure
                    using (SqlCommand cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = "dbo.p_xuacs_get_countries";
                        cmd.CommandType = CommandType.StoredProcedure;

                        using (SqlDataReader rdr = cmd.ExecuteReader())
                        {
                            _countryInfo = new Hashtable();
                            _countryInfoByCode = new Hashtable();

                            while (rdr.Read())
                            {
                                byte countryId = rdr.GetByte(0);
                                string countryCode = rdr.GetString(1).ToUpper();

                                CountryInfo info = new CountryInfo();

                                info.CountryId = countryId;
                                info.CountryCode = countryCode;
                                info.User = rdr.GetByte(2);
                                info.Billing = rdr.GetByte(3);
                                info.AllowDirectDebit = ( rdr.GetByte(4) != 0 );
                                info.RequireCCAgeVerification = ( rdr.GetByte(5) != 0 );
                                info.AllowPayPal = ( rdr.GetByte(6) != 0 );
                                
                                _countryInfo[countryId] = info;
                                _countryInfoByCode[countryCode] = info;
                            }


                            if (_countryInfo.Count == 0)
                            {
                                throw new XRLException(HResult.XONLINE_E_DATABASE_RESULT_ERROR,
                                                       XEvent.Id.COUNTRY_LIST_MISSING,
                                                       "Calling 'p_xuacs_get_countries' returned 0 results!   (is the table populated?)");
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                _countryInfo = null;
                _countryInfoByCode = null;
            }
        }
    }
}



