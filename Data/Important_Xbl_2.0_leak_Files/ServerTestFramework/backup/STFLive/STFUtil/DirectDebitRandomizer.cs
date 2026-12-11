using System;
using System.Diagnostics;

//namespace Microsoft.Subscriptions.Test.BDK.Tools
namespace xonline.common.stfutil
{
    /// <summary>
    /// This class provides properties to generate random credit card numbers
    /// </summary>
    public class DirectDebitRandomizer
    {

        #region // Fields

        private String algorithm;
        private String accountNumber;
        private String accountNumberLastFour;
        private String bankCode;
        private String branchCode;
        private String checkDigits;
        private String country;
        private static Random randomizer = new Random();
        #endregion

        #region // Constructors

        /// <summary>
        /// Default constructor - assumes France for the direct debit country
        /// </summary>
        public DirectDebitRandomizer() : this( "FR" )
        {
        }

        /// <summary>
        /// Uses the country provided to randomize on
        /// </summary>
        public DirectDebitRandomizer( String countryCode) : this(countryCode, "MOD11")
        {
        }

        /// <summary>
        /// Uses the country provided to randomize on
        /// </summary>
        public DirectDebitRandomizer( String countryCode, String alg )
        {
            this.algorithm = alg;
            this.accountNumber = String.Empty;
            this.accountNumberLastFour = String.Empty;
            this.bankCode = String.Empty;
            this.branchCode = String.Empty;
            this.checkDigits = String.Empty;
            Country = countryCode;
        }

        #endregion

        #region // Properties

        /// <summary>
        /// The account number of the direct debit account
        /// </summary>
        public String AccountNumber
        {
            get
            {
                return accountNumber;
            }
            set
            {
                accountNumber = value;
            }
        }

        /// <summary>
        /// The last four digits of the account number
        /// </summary>
        public String AccountNumberLastFour
        {
            get
            {
                return accountNumberLastFour;
            }
            set
            {
                accountNumberLastFour = value;
            }
        }

        /// <summary>
        /// The bank code of the direct debit account
        /// </summary>
        public String BankCode
        {
            get
            {
                return bankCode;
            }
            set
            {
                bankCode = value;
            }
        }

        /// <summary>
        /// The branch code of the direct debit account
        /// </summary>
        public String BranchCode
        {
            get
            {
                return branchCode;
            }
            set
            {
                branchCode = value;
            }
        }

        /// <summary>
        /// The checksum of the direct debit account
        /// </summary>
        public String CheckDigits
        {
            get
            {
                return checkDigits;
            }
            set
            {
                checkDigits = value;
            }
        }

        /// <summary>
        /// The country of the direct debit account
        /// </summary>
        public String Country
        {
            get
            {
                return country;
            }
            set
            {
                country = value;
                RandomizeDirectDebitValues();
            }
        }
        /// <summary>
        /// Alogrithm used to generate acct number
        /// </summary>
        public String Algorithm
        {
            get
            {
                return algorithm;
            }
            set
            {
                algorithm = value;
            }
        }

        #endregion

        #region // Methods

        /// <summary>
        /// Generates a random direct debit account number, bank code, branch code, etc.
        /// These values are in the various properties of this class and are synched with each other to provide a valid direct debit account.
        /// </summary>
        public void Randomize()
        {
            RandomizeDirectDebitValues();
        }

        /// <summary>
        /// Generates a random direct debit account number, bank code, branch code, etc.
        /// These values are in the various properties of this class and are synched with each other to provide a valid direct debit account.
        /// </summary>
        private void RandomizeDirectDebitValues()
        {
            switch ( Country.ToUpper() )
            {
                    // Germany
                case "DE":
                    // Generate and assign random values
                    this.bankCode      = String.Empty;
                    this.branchCode    = System.Math.Floor( ( randomizer.NextDouble() * 90000000   ) + 10000000 ).ToString();
                    this.accountNumber = System.Math.Floor( ( randomizer.NextDouble() * 9999999990 ) + 10       ).ToString();
                    this.checkDigits   = String.Empty;

                    // Break out
                    break;

                    // France
                case "FR":
                    // Generate and assign random values
                    this.bankCode      = System.Math.Floor( ( randomizer.NextDouble() * 90000 ) + 10000 ).ToString();
                    this.branchCode    = System.Math.Floor( ( randomizer.NextDouble() * 90000 ) + 10000 ).ToString();
                    this.accountNumber = String.Empty;
                    this.checkDigits   = String.Empty;

                    // French accounts have 2 to 11 alphanumeric characters for account numbers. This constructs one
                    for ( Int16 i = 1; i <= randomizer.Next( 2, 11 ); i++ )
                    {
                        Int32 randomNumber = randomizer.Next( 48, 83 );
                        if ( randomNumber >= 58 )
                        {
                            randomNumber += 7;
                        }

                        this.accountNumber += Convert.ToChar( randomNumber ).ToString();
                    }

                    // Construct the checksum for a French account
                    this.checkDigits = GetCheckDigitsForFranceAccount();

                    // Break out
                    break;

                    // The catch all
                default:
                    // Generate and assign random values using Germany (DE) as the default (it's the easiest)
                    this.bankCode      = String.Empty;
                    this.branchCode    = System.Math.Floor( ( randomizer.NextDouble() * 90000000   ) + 10000000 ).ToString();
                    this.accountNumber = System.Math.Floor( ( randomizer.NextDouble() * 9999999990 ) + 10       ).ToString();
                    this.checkDigits   = String.Empty;

                    // Break out
                    break;
            }
        }

        /// <summary>
        /// Returns the Check Digits value based on the algorithm for a French direct debit account.
        /// </summary>
        /// <returns></returns>
        private String GetCheckDigitsForFranceAccount()
        {
            // Build in the first half of the full account number
            String fullBankAccountNumber = this.BankCode + this.BranchCode;

            // Pad the full account number with zeros
            fullBankAccountNumber = fullBankAccountNumber.PadRight( ( 21 - this.accountNumber.Length ), '0' );

            // Add the account number to the end
            fullBankAccountNumber += this.AccountNumber;

            // A string that will be the full numeric string, after conversion
            String bigChecksumString = String.Empty;

            // Loop through the full account number and convert to a numeric string
            for ( Int16 i = 0; i <= ( fullBankAccountNumber.Length - 1 ); i++ )
            {
                // A specific character in the Full Account Number, each time through the loop
                Char specificChar = Convert.ToChar( fullBankAccountNumber.Substring( i, 1 ) );

                // If a numeric, add to the string straight out
                if ( specificChar <= 57 )
                {
                    bigChecksumString += specificChar - 48;
                }
                    // Letters A through I are 1 through 9 in order. Add the number
                else if ( specificChar <= 73 )
                {
                    bigChecksumString += specificChar - 64;
                }
                    // Letters J through R are 1 through 9 in order. Add the number
                else if ( specificChar <= 82 )
                {
                    bigChecksumString += specificChar - 73;
                }
                    // Letters S through Z are 2 through 9 in order. Add the number
                else if ( specificChar <= 90 )
                {
                    bigChecksumString += specificChar - 81;
                }
            }

            // Finally add two zeroes to the end of the big long String
            bigChecksumString += "00";

            // leftOver is what is left after each modulus of 97 as we move down the big checksum string
            String leftOver = String.Empty;

            // Move down the big checksum string
            for ( Int16 i = 0; i <= ( bigChecksumString.Length - 1 ); i++ )
            {
                // Append the next number to what was left from the last operation
                leftOver += bigChecksumString.Substring( i, 1 );

                // Take leftOver, convert it to a number to modulus it against 97, then convert the result back to a string
                leftOver = Convert.ToString( Convert.ToInt16( leftOver ) % 97 );
            }

            // Now that we are done, subtract leftOver from 97
            Int32 checksum = 97 - Convert.ToInt32( leftOver );

            // This is the value to be returned
            String returnValue = String.Empty;

            // the return value must be 2 digits, so may need a leading zero
            if ( checksum < 10 )
            {
                returnValue = "0" + checksum.ToString();
            }
            else
            {
                returnValue = checksum.ToString();
            }

            return returnValue;
        }

        #endregion
    }
}
