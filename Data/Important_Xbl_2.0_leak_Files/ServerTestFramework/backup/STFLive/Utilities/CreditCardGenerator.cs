using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.UserAccount;

namespace ServerTestFramework.Utilities
{
    /// <summary>
    /// This class provides properties to generate random credit card numbers
    /// </summary>
    public class CreditCardRandomizer
    {
        // not thread safe :(
        private static Random randomNumber = new Random();

        /// <summary>
        /// Static constructor - empty
        /// </summary>
        static CreditCardRandomizer()
        {
        }

        static public String Discover {    get    { return getRandomCC(6011, 16);    } }
        static public String Visa { get { return getRandomCC(4, 16); } }
        static public String MasterCard { get { return getRandomCC(51, 16); } }


        static public CreditCardInfoData GenerateVisaCard()
        {
            CreditCardInfoData cc = new CreditCardInfoData();
            cc.CardType = (byte)CreditCardInfoData.CreditCardType.Visa;
            cc.AccountHolderName = "John Smith";
            cc.AccountNumber = GetRandomAccountNumber("visa");
            cc.CcvNumber = "123";
            cc.ExpirationDate = DateTime.UtcNow.AddYears(2);

            return cc;
        }
        
        static public String AmericanExpress
        {
            get
            {

                Int32 prefix = 0;

                randomNumber.Next(1, 3);

                switch (randomNumber.Next(1, 3))
                {
                    case 1:
                        prefix = 34;
                        break;
                    case 2:
                        prefix = 37;
                        break;
                    default:
                        prefix = 34;
                        break;
                }

                return getRandomCC(prefix, 15);
            }
        }

        
        static public String Diners
        {
            get
            {
                Int32 prefix = 0;

                randomNumber.Next(1, 5);

                switch (randomNumber.Next(1, 5))
                {
                    case 1:
                        prefix = 30;
                        break;
                    case 2:
                        prefix = 36;
                        break;
                    case 3:
                        prefix = 38;
                        break;
                    case 4:
                        prefix = 39;
                        break;
                    default:
                        prefix = 30;
                        break;
                }

                return getRandomCC(prefix, 14);
            }
        }


        static public String KLCC
        {
            get
            {
                Int32 prefix = 0;

                randomNumber.Next(1, 5);

                switch (randomNumber.Next(1, 5))
                {
                    case 1:
                        prefix = 2;
                        break;
                    case 2:
                        prefix = 4;
                        break;
                    case 3:
                        prefix = 5;
                        break;
                    case 4:
                        prefix = 9;
                        break;
                    default:
                        prefix = 9;
                        break;
                }

                return getRandomCC(prefix, 16);
            }
        }


        static public String JCB
        {
            get
            {
                Int32 prefix = 0;

                prefix = randomNumber.Next(3528, 3589);

                return getRandomCC(prefix, 16);
            }
        }


        /// <summary>
        /// Returns a random credit card number for the type of card provided
        /// </summary>
        /// <param name="creditCardType">The credit card type. Can be American Express, Discover, JCB, Mastercard, or Visa. Tries to handle abbreviations and name variations (eg: AMEX). Defaults to Visa.</param>
        /// <returns>A random credit card number in string format</returns>
        static public String GetRandomAccountNumber(String creditCardType)
        {
            String accountNumber;

            creditCardType = creditCardType.ToLower();

            switch (creditCardType)
            {
                case "amex":
                case "americanexpress":
                case "american express":
                    accountNumber = AmericanExpress;
                    break;
                case "discover":
                    accountNumber = Discover;
                    break;
                case "jcb":
                    accountNumber = JCB;
                    break;
                case "mc":
                case "mastercard":
                case "master card":
                    accountNumber = MasterCard;
                    break;
                case "visa":
                    accountNumber = Visa;
                    break;
                case "diners":
                    accountNumber = Diners;
                    break;
                case "klcc":
                    accountNumber = KLCC;
                    break;
                default:
                    accountNumber = Visa;
                    break;
            }

            return accountNumber;
        }

        /// <summary>
        /// Constructs the actual random credit card number. All credit cards follow the same checksum, the only difference being the prefix and length of the number
        /// </summary>
        /// <param name="prefix">The prefix of the credit card type. For example, Visa cards start with a 4</param>
        /// <param name="length">The length of the credit card type. For example, Visa cards are all 16 digits in length</param>
        /// <returns>A random credit card number in string format</returns>
        static public String getRandomCC(Int32 prefix, Int32 length)
        {
            String accountString;
            Int32 sumOfAllDigits = 0;

            // Use the prefix if provided
            if (prefix == 0)
                accountString = String.Empty;
            else
                accountString = prefix.ToString();

            // Create a random string until the last digit ( reserved for checksum )
            while (accountString.Length < (length - 1))
            {
                accountString = accountString + randomNumber.Next(0, 9).ToString();
            }


            // Count up the string, 
            for (Int32 stringPosition = 0; stringPosition < accountString.Length; stringPosition++)
            {
                Int32 digit = Convert.ToInt32(accountString.Substring(stringPosition, 1));

                // Take the odd positions in the string and perform a checksum on them
                // Odd positions are the 1st, 3rd, 5th, etc., starting from the right
                // Even positioned numbers are used as is
                if (((accountString.Length - stringPosition) % 2) != 0)
                {
                    digit = digit * 2;

                    if (digit >= 10)
                        digit = digit - 9;
                }

                // Take the resulting number and sum it to the others.
                sumOfAllDigits = sumOfAllDigits + digit;
            }

            // Perform the checksum on the sum.
            sumOfAllDigits = (10 - (sumOfAllDigits % 10));

            if (sumOfAllDigits == 10)
                sumOfAllDigits = 0;

            // Append the checksum digit to the end of the string
            accountString = accountString + sumOfAllDigits.ToString();

            // Return the random credit card number
            return accountString;
        }
    }





    // ***************************************************************************************************
    // *
    // * DIRECTDEBITRANDOMIZER 
    // * 

    /// <summary>
    /// This class provides properties to generate random debit card numbers
    /// </summary>
    public class DirectDebitRandomizer
    {

        private String algorithm;
        private String accountNumber;
        private String accountNumberLastFour;
        private String bankCode;
        private String branchCode;
        private String checkDigits;
        private String country;
        private static Random randomizer = new Random();

        /// <summary>
        /// Default constructor - assumes Germany for the direct debit country
        /// </summary>
        public DirectDebitRandomizer() : this( "DE" )
        {
        }

        /// <summary>
        /// Uses the country provided to randomize on
        /// </summary>
        public DirectDebitRandomizer(String countryCode) : this(countryCode, "MOD11")
        {
        }

        /// <summary>
        /// Uses the country provided to randomize on
        /// </summary>
        public DirectDebitRandomizer(String countryCode, String alg)
        {
            this.algorithm = alg;
            this.accountNumber = String.Empty;
            this.accountNumberLastFour = String.Empty;
            this.bankCode = String.Empty;
            this.branchCode = String.Empty;
            this.checkDigits = String.Empty;
            Country = countryCode;
        }


        /// <summary>
        /// The account number of the direct debit account
        /// </summary>
        public String AccountNumber { get { return accountNumber; } set { accountNumber = value; } }

        /// <summary>
        /// The last four digits of the account number
        /// </summary>
        public String AccountNumberLastFour { get { return accountNumberLastFour; } set { accountNumberLastFour = value; } }

        /// <summary>
        /// The bank code of the direct debit account
        /// </summary>
        public String BankCode { get { return bankCode; } set { bankCode = value; } }

        /// <summary>
        /// The branch code of the direct debit account
        /// </summary>
        public String BranchCode { get { return branchCode; } set { branchCode = value; } }

        /// <summary>
        /// The checksum of the direct debit account
        /// </summary>
        public String CheckDigits { get { return checkDigits; } set { checkDigits = value; } }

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
        public String Algorithm { get { return algorithm; } set { algorithm = value; } }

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
            switch (Country.ToUpper())
            {
                // Germany
                case "DE":
                    // Generate and assign random values
                    this.bankCode = String.Empty;
                    this.branchCode = System.Math.Floor((randomizer.NextDouble() * 90000000) + 10000000).ToString();
                    this.accountNumber = System.Math.Floor((randomizer.NextDouble() * 9999999990) + 10).ToString();
                    this.checkDigits = String.Empty;

                    // Break out
                    break;

                // France
                case "FR":
                    // Generate and assign random values
                    this.bankCode = System.Math.Floor((randomizer.NextDouble() * 90000) + 10000).ToString();
                    this.branchCode = System.Math.Floor((randomizer.NextDouble() * 90000) + 10000).ToString();
                    this.accountNumber = String.Empty;
                    this.checkDigits = String.Empty;

                    // French accounts have 2 to 11 alphanumeric characters for account numbers. This constructs one
                    for (Int16 i = 1; i <= randomizer.Next(2, 11); i++)
                    {
                        Int32 randomNumber = randomizer.Next(48, 83);
                        if (randomNumber >= 58)
                        {
                            randomNumber += 7;
                        }

                        this.accountNumber += Convert.ToChar(randomNumber).ToString();
                    }

                    // Construct the checksum for a French account
                    this.checkDigits = GetCheckDigitsForFranceAccount();

                    // Break out
                    break;

                // The United Kingdom
                case "GB":              
                    // Generate and assign random values
                    // Currently only generate 8-digit acct number and 6-digit branch code
                    this.bankCode = String.Empty;
                    GetGBAccount();
                    this.checkDigits = String.Empty;
                    break;

                // The catch all
                default:
                    // Generate and assign random values using Germany (DE) as the default (it's the easiest)
                    this.bankCode = String.Empty;
                    this.branchCode = System.Math.Floor((randomizer.NextDouble() * 90000000) + 10000000).ToString();
                    this.accountNumber = System.Math.Floor((randomizer.NextDouble() * 9999999990) + 10).ToString();
                    this.checkDigits = String.Empty;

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
            fullBankAccountNumber = fullBankAccountNumber.PadRight((21 - this.accountNumber.Length), '0');

            // Add the account number to the end
            fullBankAccountNumber += this.AccountNumber;

            // A string that will be the full numeric string, after conversion
            String bigChecksumString = String.Empty;

            // Loop through the full account number and convert to a numeric string
            for (Int16 i = 0; i <= (fullBankAccountNumber.Length - 1); i++)
            {
                // A specific character in the Full Account Number, each time through the loop
                Char specificChar = Convert.ToChar(fullBankAccountNumber.Substring(i, 1));

                // If a numeric, add to the string straight out
                if (specificChar <= 57)
                {
                    bigChecksumString += specificChar - 48;
                }
                // Letters A through I are 1 through 9 in order. Add the number
                else if (specificChar <= 73)
                {
                    bigChecksumString += specificChar - 64;
                }
                // Letters J through R are 1 through 9 in order. Add the number
                else if (specificChar <= 82)
                {
                    bigChecksumString += specificChar - 73;
                }
                // Letters S through Z are 2 through 9 in order. Add the number
                else if (specificChar <= 90)
                {
                    bigChecksumString += specificChar - 81;
                }
            }

            // Finally add two zeroes to the end of the big long String
            bigChecksumString += "00";

            // leftOver is what is left after each modulus of 97 as we move down the big checksum string
            String leftOver = String.Empty;

            // Move down the big checksum string
            for (Int16 i = 0; i <= (bigChecksumString.Length - 1); i++)
            {
                // Append the next number to what was left from the last operation
                leftOver += bigChecksumString.Substring(i, 1);

                // Take leftOver, convert it to a number to modulus it against 97, then convert the result back to a string
                leftOver = Convert.ToString(Convert.ToInt16(leftOver) % 97);
            }

            // Now that we are done, subtract leftOver from 97
            Int32 checksum = 97 - Convert.ToInt32(leftOver);

            // This is the value to be returned
            String returnValue = String.Empty;

            // the return value must be 2 digits, so may need a leading zero
            if (checksum < 10)
            {
                returnValue = "0" + checksum.ToString();
            }
            else
            {
                returnValue = checksum.ToString();
            }

            return returnValue;
        }

        private void GetGBAccount()
        {
            throw new Exception("Generation of GB debit cards is not supported at this time.");
            /*
             * This is more complex than it looks. The SCG guys have more code for randomizing GB debit cards.
             * Since we're not supporting this for Xenon launch I won't include it in here.
             */
            /*
            GBRandomizer rand = new GBRandomizer();
            GBAcctNum gbAcct = rand.GetGBAcct(this.algorithm);
            this.branchCode = gbAcct.BranchCode;
            this.accountNumber = gbAcct.AcctNum;
            */
        }

    }
}