using System;
using System.Net;
using System.Web.Services.Protocols;
using System.Threading;
using System.Collections;
using System.Collections.Generic;
using System.Xml;

using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.msnrr.single;
using ServerTestFramework.LiveService.msnrr.multi;
using ServerTestFramework.LiveService.msnrr.aggregator;

using xonline.common.config;


namespace ServerTestFramework.LiveService.msnrr
{
    public class MsnRRClient
    {
        public static void SaveRating(Guid contentTypeId, 
                                      object itemId, 
                                      long authorsPuid, 
                                      int ratingValue)
        {
            MsnRRServiceWrapper service = new MsnRRServiceWrapper();
            try 
            {
                service.SaveRating(contentTypeId, 
                                   itemId, 
                                   authorsPuid, 
                                   ratingValue);
            } 
            catch (MsnRRException) 
            {
                // place to filter exceptions based on error code if needed 
                throw;
            }
        }

        public static void GetRatingByUserWithAverage(
            Guid contentTypeId, 
            object itemId, 
            long puid, 
            out int userRating, 
            out float averageRating, 
            out int count)
        {
        
            MsnRRServiceWrapper service = new MsnRRServiceWrapper();
            try 
            {
                service.GetRatingByUserWithAverage(contentTypeId, 
                                                   itemId, 
                                                   puid, 
                                                   out userRating, 
                                                   out averageRating, 
                                                   out count);
            } 
            catch (MsnRRException) 
            {
                // place to filter exceptions based on error code if needed 
                throw;
            }
        }

        // returns true if there is more results (use transactionToken) 
        // or false if everything has been returned...
        public static bool GetRatingAverages(Guid contentTypeId, 
                                             DateTime fromTime, 
                                             ref string transactionToken, 
                                             out DateTime transactionStartTime,
                                             out XmlNode result)
        {
            MsnRRServiceWrapper service = new MsnRRServiceWrapper();
            try 
            {
                return service.GetRatingAverages(contentTypeId, 
                                                 fromTime, 
                                                 ref transactionToken, 
                                                 out transactionStartTime, 
                                                 out result);
            } 
            catch (MsnRRException) 
            {
                // place to filter exceptions based on error code if needed 
                throw;
            }
        }
    }



    public class MsnRRServiceWrapper
    {
        private SingleRating m_msnRRService;
        private Aggregator m_msnRRAggregatorService;

        /* ************************************************************** */
        /* **********                CTOR                     *********** */
        /* ************************************************************** */
        public MsnRRServiceWrapper()
        {
            m_msnRRService = new SingleRating();
            m_msnRRAggregatorService = new Aggregator();

            m_msnRRService.Url = 
                Config.GetSetting("msnrr_serviceSingleRatingUrl");
            m_msnRRService.PreAuthenticate = true; 

            m_msnRRAggregatorService.Url = 
                Config.GetSetting("msnrr_serviceAggregatorUrl");
            m_msnRRAggregatorService.PreAuthenticate = true;
        }
        
        /* ************************************************************** */
        /* **********                SINGLE RATING APIS       *********** */
        /* ************************************************************** */
        public void SaveRating(Guid contentTypeId, object itemId, long puid, int ratingValue)
        {
            try
            {
                m_msnRRService.Timeout = 30 * 1000;
                
                int returnCode = m_msnRRService.SaveRating(contentTypeId, itemId, (long)puid, Guid.Empty, ratingValue);
                
                MsnRRException error = MsnRRException.FromMsnRRReturnCode(returnCode);
                if(error != null) 
                {
                    throw error;
                }

                return;
            }
            catch (SoapException se)
            {
                MsnRRException e = MsnRRException.FromSoapException(se);
                throw e;
            }
            catch (WebException)
            {
                throw;
            }
        }



        public void GetRatingByUserWithAverage(Guid contentTypeId, object itemId, long puid, out int userRating, out float averageRating, out int count)
        {
            userRating = 0;
            averageRating = 0.0F;
            count = 0;

            try
            {
                int timeout = 30 * 1000;
                m_msnRRService.Timeout = timeout;


                int returnCode = m_msnRRService.GetRatingByUserWithAverage(contentTypeId, itemId, 
                    (long)puid, Guid.Empty, out userRating, out averageRating, out count);

                MsnRRException error = MsnRRException.FromMsnRRReturnCode(returnCode);
                if(error != null) 
                {
                    throw error;
                }

                return;
            }
            catch (SoapException se)
            {
                MsnRRException e = MsnRRException.FromSoapException(se);
                throw e;
            }
            catch (WebException)
            {
                throw;
            }
        }


        /* ************************************************************** */
        /* **********                AGGREGATOR   APIS         ********** */
        /* ************************************************************** */
        public bool GetRatingAverages(Guid contentTypeId, DateTime fromTime, 
            ref string transactionToken, out DateTime transactionStartTime, out XmlNode result)
        {
            bool hasMoreResults = false;

            transactionStartTime = DateTime.UtcNow;
            result = null;

            try
            {
                int timeout = 30 * 1000;
                m_msnRRAggregatorService.Timeout = timeout;


                int returnCode = m_msnRRAggregatorService.GetRatingAverages(contentTypeId, fromTime, false,
                    ref transactionToken, out transactionStartTime, out result);

                // resultCode == 0 means Method was successful, but not all items have been served
                // 20001 means : "Transaction is complete, all items have been served"
                if(returnCode == 0) 
                {
                    hasMoreResults = true;
                }

                MsnRRException error = MsnRRException.FromMsnRRReturnCode(returnCode);
                if(error != null) 
                {
                    throw error;
                }

                return hasMoreResults;
            }
            catch (SoapException se)
            {
                MsnRRException e = MsnRRException.FromSoapException(se);
                throw e;
            }
            catch (WebException)
            {
                throw;
            }
        }
    }

    public class MsnRRException : Exception
    {
        public MsnRRException(string message, SoapException e)
            : base(message, e)
        {
        }


        public static MsnRRException FromSoapException(SoapException e)
        {
            return new MsnRRException(e.Message, e);
        }

        public static MsnRRException FromMsnRRReturnCode(int returnCode)
        {
            switch(returnCode)
            {
                case 0: // means success in most cases
                case 20001: // means "Transaction is complete, all items have been served", another success case
                    return null;
                case 10003:
                    return new MsnRRException(
                        "Invalid content type id. This error also occurs if content type does not have a rating attribute or review field.",
                        null
                        );
                case 10005:
                    return new MsnRRException(
                        "Invalid item id",
                        null
                        );
                case 10007:
                    return new MsnRRException(
                        "Puid cannot be zero",
                        null
                        );
                case 10029:
                    return new MsnRRException(
                        "Content type has multiple rating attribute ids, use the Multiple Rating Interface.",
                        null
                        );
                case 20003:
                    return new MsnRRException(
                        "Token does not match request parameters, start over with no token.",
                        null
                        );
                case 99999:
                default:
                    return new MsnRRException(
                        "Unknown error",
                        null
                        );
            }
        }
    }
}


