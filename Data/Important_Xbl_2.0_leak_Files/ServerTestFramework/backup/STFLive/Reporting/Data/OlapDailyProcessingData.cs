using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using ServerTestFramework.STFLive.Database;

using ServerTestFramework.STFLive.Reporting.Tables;

namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// GameUsageFactData
    /// </summary>
    public class OlapDailyProcessingData : ReportingData
    {
        public static Report Log = new Report("OlapDailyProcessingData");

        protected ReportingDatabase _source;
        protected ReportingDataType _objectType;
        protected InternalDataType _dataType;

        /// <summary>
        /// Constructor
        /// </summary>
        public OlapDailyProcessingData()
        {
            _objectType = ReportingDataType.OlapReportData;
        }
        
        /// <summary>
        /// Data source: UODB, SSIS, ReportingDB, etc
        /// </summary>
        public override ReportingDatabase Source
        {
            get { return _source; }
            set { _source = value; }
        }

        /// <summary>
        ///  Get ReportingData object type
        /// </summary>
        public override ReportingDataType ObjectType
        {
            get { return _objectType; }
        }

        /// <summary>
        /// Get internal data type (Queries, Raw, Counts)
        /// </summary>
        public override InternalDataType DataType
        {
            get { return _dataType; }
            set { _dataType = value; }
        }
    }
    
    /// <summary>
    /// GameUsageFactData
    /// </summary>
    public class OlapDailyProcessingBVTData : OlapDailyProcessingData
    {
        public bool PopulateSingleFactTablesForOneday(ReportingDB rdb, int iDate, int iTime)
        {
            bool bReturn = true;
            Source = rdb;

            Log.Info("PopulateSingleFactTablesForOneday started.");
        
            //
            // Populate Data - user/title/offer
            //

            //
            T_titles t_titles = new T_titles();
            int iTitleId_xbox1, iTitleId_xbox360;

            iTitleId_xbox1 = t_titles.AddOneRow(rdb.Connection, 0);
            iTitleId_xbox360 = t_titles.AddOneRow(rdb.Connection, 2);

            //
            T_offers t_offers = new T_offers();
            long biOfferId1 = t_offers.AddOneRow(rdb.Connection, 0); //Xbox1 Offer
            long biOfferId2 = t_offers.AddOneRow(rdb.Connection, 2); //Xbox360 Offer

            //
            T_title_offers t_title_offers = new T_title_offers();
            try{
                t_title_offers.AddOneRow(rdb.Connection, iTitleId_xbox1, biOfferId1);
                t_title_offers.AddOneRow(rdb.Connection, iTitleId_xbox360, biOfferId2);
            }
            catch(Exception e){
                Log.Warn("t_title_offers: "+e.Message);
                bReturn = false;
            }


            T_content_package t_content_package =  new T_content_package();
            try{
                t_content_package.AddOneRow(rdb.Connection, biOfferId2);
            }
            catch(Exception e){
                Log.Warn("t_content_package: "+e.Message);
                bReturn = false;
            }

            //
            T_users t_users1 = new T_users();
            T_users t_users2 = new T_users();
            long biUserPuid1 = t_users1.AddOneRow(rdb.Connection);   //Xbox1 User
            long biUserPuid2 = t_users2.AddOneRow(rdb.Connection);   //Xbox360 User
            
            //
            T_base_offers t_base_offers = new T_base_offers();
            long biBaseOfferId1 = t_base_offers.AddOneRow(rdb.Connection);
            long biBaseOfferId2 = t_base_offers.AddOneRow(rdb.Connection);
            t_offers.AddOneRow(rdb.Connection, 0, biBaseOfferId1); //Xbox1 Offer
            t_offers.AddOneRow(rdb.Connection, 2, biBaseOfferId2); //Xbox360 Offer
            

            //
                T_subscriptions t_subscriptions = new T_subscriptions();
            try{
                t_subscriptions.AddOneRow(rdb.Connection, biUserPuid1, biBaseOfferId1);
                t_subscriptions.AddOneRow(rdb.Connection, biUserPuid2, biBaseOfferId1);
            }
            catch(Exception e){
                Log.Warn("t_subscriptions: "+e.Message);
                bReturn = false;
            }
            
            //
            // Populate Data - fact tables
            //

            //
            T_rdb_new_account_fact t_rdb_new_account_fact = new T_rdb_new_account_fact();
            try{
                t_rdb_new_account_fact.AddOneRow(rdb.Connection, iDate, iTime, biUserPuid1, biBaseOfferId1);
            }
            catch(Exception e){
                Log.Warn("t_new_account_fact: "+e.Message);
                bReturn = false;
            }

            //
            T_rdb_migrate_account_fact t_rdb_migrate_account_fact = new T_rdb_migrate_account_fact();
            try{
                t_rdb_migrate_account_fact.AddOneRow(rdb.Connection, iDate, iTime, biUserPuid1);
            }
            catch(Exception e){
                Log.Warn("t_rdb_migrate_account_fact: "+e.Message);
                bReturn = false;
            }

            //
            T_rdb_provision_fact t_rdb_provision_fact = new T_rdb_provision_fact();
            try{
                t_rdb_provision_fact.AddOneRow(rdb.Connection, iDate, iTime, biUserPuid1, biBaseOfferId1);
            }
            catch(Exception e){
                Log.Warn("t_rdb_provision_fact: "+e.Message);
                bReturn = false;
            }

            //
            T_rdb_session_fact t_rdb_session_fact = new T_rdb_session_fact();
            try{
                t_rdb_session_fact.AddOneRow(rdb.Connection, iDate, iTime, biUserPuid2, iTitleId_xbox360);
                //t_rdb_session_fact.AddOneRow(rdb.Connection, iDate, iTime.AddMinutes(1), biUserPuid2, iTitleId_xbox360);
            }
            catch(Exception e){
                Log.Warn("t_rdb_session_fact: "+e.Message);
                bReturn = false;
            }

            //
            T_rdb_presence_fact t_rdb_presence_fact = new T_rdb_presence_fact();
            try{
                t_rdb_presence_fact.AddOneRow(rdb.Connection, iDate, iTime, biUserPuid1, iTitleId_xbox1);
            }
            catch(Exception e){
                Log.Warn("t_rdb_presence_fact: "+e.Message);
                bReturn = false;
            }

            //
            T_rdb_msg_snd_fact t_rdb_msg_snd_fact = new T_rdb_msg_snd_fact();
            try{
                t_rdb_msg_snd_fact.AddOneRow(rdb.Connection, iDate, iTime, biUserPuid1, iTitleId_xbox360);
            }
            catch(Exception e){
                Log.Warn("t_rdb_msg_snd_fact: "+e.Message);
                bReturn = false;
            }

            //
            T_rdb_guest_fact t_rdb_guest_fact = new T_rdb_guest_fact();
            try{
                t_rdb_guest_fact.AddOneRow(rdb.Connection, iDate, iTime, biUserPuid1, iTitleId_xbox360);
            }
            catch(Exception e){
                Log.Warn("t_rdb_guest_fact: "+e.Message);
                bReturn = false;
            }

            //
            T_rdb_purchase_fact t_rdb_purchase_fact = new T_rdb_purchase_fact();
            try{
                t_rdb_purchase_fact.AddOneRow(rdb.Connection, iDate, iTime, biUserPuid2, iTitleId_xbox360, biOfferId2);
            }
            catch(Exception e){
                Log.Warn("t_rdb_purchase_fact: "+e.Message);
                bReturn = false;
            }

            //
            T_rdb_content_fact t_rdb_content_fact = new T_rdb_content_fact();
            try{
                t_rdb_content_fact.AddOneRow(rdb.Connection, iDate, iTime, biUserPuid1, iTitleId_xbox1, biOfferId1);  //Xbox1 Content
                }
            catch(Exception e){
                Log.Warn("t_rdb_content_fact: "+e.Message);
                bReturn = false;
            }

            //
            T_rdb_content_xbox360_fact t_rdb_content_xbox360_fact = new T_rdb_content_xbox360_fact();
            try{
                t_rdb_content_xbox360_fact.AddOneRow(rdb.Connection, iDate, iTime, biUserPuid2,  biOfferId2);  //Xbox360 Content
                }
            catch(Exception e){
                Log.Warn("T_rdb_content_xbox360_fact: "+e.Message);
                bReturn = false;
            }

            Log.Info("PopulateSingleFactTablesForOneday ended.");

            return bReturn;
        }    
    }
}
