using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_spscustomeraccount : ReportingTable
    {
        public static Report Log = new Report("T_spscustomeraccount");

        public string	_AccountID;
        public string	_FirstName;
        public string	_LastName;
        public string	_BillToAddressLine1;
        public string	_BillToAddressLine2;
        public string	_BillToAddressLine3;
        public string	_BillToCity;
        public string	_BillToState;
        public string	_BillToPostalCode;
        public string	_BillToCountry;
        public string	_ShipToAddressLine1;
        public string	_ShipToAddressLine2;
        public string	_ShipToAddressLine3;
        public string	_ShipToCity;
        public string	_ShipToState;
        public string	_ShipToPostalCode;
        public string	_ShipToCountry;
        public string	_PhoneCountryCode;
        public string	_PhoneAreaCode;
        public string	_PhoneNumber;
        public string	_PhoneExtension;
        public string	_Email;
        public string	_CompanyName;
        public string	_AccountStatus;
        public byte	_TestFlag;
        public string	_SPGTrackingID;


        /// <summary>
        /// Constructors
        /// </summary>
        public  T_spscustomeraccount()
        {
            _szTableName = "t_spscustomeraccount";
        }

        public  T_spscustomeraccount(string	AccountID,
                                                                string	FirstName,
                                                                string	LastName,
                                                                string	BillToAddressLine1,
                                                                string	BillToAddressLine2,
                                                                string	BillToAddressLine3,
                                                                string	BillToCity,
                                                                string	BillToState,
                                                                string	BillToPostalCode,
                                                                string	BillToCountry,
                                                                string	ShipToAddressLine1,
                                                                string	ShipToAddressLine2,
                                                                string	ShipToAddressLine3,
                                                                string	ShipToCity,
                                                                string	ShipToState,
                                                                string	ShipToPostalCode,
                                                                string	ShipToCountry,
                                                                string	PhoneCountryCode,
                                                                string	PhoneAreaCode,
                                                                string	PhoneNumber,
                                                                string	PhoneExtension,
                                                                string	Email,
                                                                string	CompanyName,
                                                                string	AccountStatus,
                                                                byte	TestFlag,
                                                                string	SPGTrackingID
        )
        {
            _szTableName = "t_spscustomeraccount";
            
            _AccountID =	AccountID;
            _FirstName =	FirstName;
            _LastName =	LastName;
            _BillToAddressLine1 =	BillToAddressLine1;
            _BillToAddressLine2 =	BillToAddressLine2;
            _BillToAddressLine3 =	BillToAddressLine3;
            _BillToCity =	BillToCity;
            _BillToState =	BillToState;
            _BillToPostalCode =	BillToPostalCode;
            _BillToCountry =	BillToCountry;
            _ShipToAddressLine1 =	ShipToAddressLine1;
            _ShipToAddressLine2 =	ShipToAddressLine2;
            _ShipToAddressLine3 =	ShipToAddressLine3;
            _ShipToCity =	ShipToCity;
            _ShipToState =	ShipToState;
            _ShipToPostalCode =	ShipToPostalCode;
            _ShipToCountry =	ShipToCountry;
            _PhoneCountryCode =	PhoneCountryCode;
            _PhoneAreaCode =	PhoneAreaCode;
            _PhoneNumber =	PhoneNumber;
            _PhoneExtension =	PhoneExtension;
            _Email =	Email;
            _CompanyName =	CompanyName;
            _AccountStatus =	AccountStatus;
            _TestFlag =	TestFlag;
            _SPGTrackingID =	SPGTrackingID;            
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlConnection conn)
        {
            // Get current max user id in the table
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;

            AddOneRow(Cmd);
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlCommand Cmd)
        {
            // Add a row
            Cmd.CommandType = CommandType.Text;

            if(_BillToAddressLine1 == null)
            {
                Cmd.CommandText   = string.Format("insert into t_spscustomeraccount(AccountID,FirstName,LastName,BillToAddressLine2,BillToAddressLine3,BillToCity,BillToState,BillToPostalCode,BillToCountry,ShipToAddressLine1,ShipToAddressLine2,ShipToAddressLine3,ShipToCity,ShipToState,ShipToPostalCode,ShipToCountry,PhoneCountryCode,PhoneAreaCode,PhoneNumber,PhoneExtension,Email,CompanyName,AccountStatus,TestFlag,SPGTrackingID) ");
                Cmd.CommandText += string.Format(" values('{0}', '{1}', '{2}', '{3}', '{4}', '{5}', '{6}', '{7}', '{8}', '{9}', '{10}', '{11}', '{12}', '{13}', '{14}', '{15}', '{16}', '{17}', '{18}', '{19}','{20}', '{21}', '{22}', {23}, '{24}')", 
                                                                    _AccountID,
                                                                    _FirstName,
                                                                    _LastName,
                                                                    _BillToAddressLine2,
                                                                    _BillToAddressLine3,
                                                                    _BillToCity,
                                                                    _BillToState,
                                                                    _BillToPostalCode,
                                                                    _BillToCountry,
                                                                    _ShipToAddressLine1,
                                                                    _ShipToAddressLine2,
                                                                    _ShipToAddressLine3,
                                                                    _ShipToCity,
                                                                    _ShipToState,
                                                                    _ShipToPostalCode,
                                                                    _ShipToCountry,
                                                                    _PhoneCountryCode,
                                                                    _PhoneAreaCode,
                                                                    _PhoneNumber,
                                                                    _PhoneExtension,
                                                                    _Email,
                                                                    _CompanyName,
                                                                    _AccountStatus,
                                                                    _TestFlag,
                                                                    _SPGTrackingID
                                                                    );  
            }                                                        
            else
            {
                Cmd.CommandText   = string.Format("insert into t_spscustomeraccount ");
                Cmd.CommandText += string.Format(" values('{0}', '{1}', '{2}', '{3}', '{4}', '{5}', '{6}', '{7}', '{8}', '{9}', '{10}', '{11}', '{12}', '{13}', '{14}', '{15}', '{16}', '{17}', '{18}', '{19}','{20}', '{21}', '{22}', '{23}', {24}, '{25}')", 
                                                                    _AccountID,
                                                                    _FirstName,
                                                                    _LastName,
                                                                    _BillToAddressLine1,
                                                                    _BillToAddressLine2,
                                                                    _BillToAddressLine3,
                                                                    _BillToCity,
                                                                    _BillToState,
                                                                    _BillToPostalCode,
                                                                    _BillToCountry,
                                                                    _ShipToAddressLine1,
                                                                    _ShipToAddressLine2,
                                                                    _ShipToAddressLine3,
                                                                    _ShipToCity,
                                                                    _ShipToState,
                                                                    _ShipToPostalCode,
                                                                    _ShipToCountry,
                                                                    _PhoneCountryCode,
                                                                    _PhoneAreaCode,
                                                                    _PhoneNumber,
                                                                    _PhoneExtension,
                                                                    _Email,
                                                                    _CompanyName,
                                                                    _AccountStatus,
                                                                    _TestFlag,
                                                                    _SPGTrackingID
                                                                    );  
            }                                                        

	     Cmd.CommandTimeout = 300;
            Cmd.ExecuteNonQuery();
        }

    }

}
