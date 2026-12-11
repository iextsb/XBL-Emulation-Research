using xonline.common.config;
using xonline.common.protocol;
using xonline.common.service;
using xonline.common.sql.webstore;

using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;

namespace ServerTestFramework.LiveService.UserAccount
{
    // -- protocol

    public class XRLGetUserBillingNotifications: XRLPayload<GetUserBillingNotificationsRequest, GetUserBillingNotificationsResponse>
    {
        public bool AutoSGInfo=true;
        private static ulong cachedMachine=0;

        //Do the request using it, creating a new machine puid to use if not already done.
        public override bool Execute()
        {
            if (cachedMachine==0)
            {
                XmacsClient xmacs=new XmacsClient(new AuthContext(AuthContext.ClientTypes.Xenon));
                xmacs.SignInXmacs();
                cachedMachine=xmacs.GetMachinePuid();
            }

            return Execute(cachedMachine);
        }

        //Do the request from an existing machine account
        public bool Execute(ulong machinePuid)
        {
            if (AutoSGInfo)
            {
                ManualSlotSetup=true;
                SetDefaultValidSGInfo(machinePuid, Request.userPuid, ref Slot);
            }

            // to support schema version
            if (!CustomHeader.Contains("X-Schema-Ver:"))
                CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";

            return Execute(Global.XEnv.GetVirtualInterface(Interface.xuacs));
        }

        //Sets fields in SGInfo needed to make a valid request
        public static void SetDefaultValidSGInfo(ulong machinePuid, ulong userPuid, ref CSGInfo sgInfo)
        {
            sgInfo.machinePuid=machinePuid;
            sgInfo.userPuid3=userPuid;
            sgInfo.ClearServices();
            sgInfo.AddService(XOService.User_Account);

            if (machinePuid>=0xfa00000000000000 && machinePuid<=0xfaffffffffffffff)
            {
                sgInfo.SetClientType(CSGInfo.ClientType.Xenon);
            }
            else if (machinePuid>=0xfb00000000000000 && machinePuid<=0xfbffffffffffffff)
            {
                sgInfo.SetClientType(CSGInfo.ClientType.PC);
            }
        }
    }

    // -- helpers

    public class BillingNotificationHelpers
    {
        //converts a UserBillingNotification to a string for display
        public static string NotificationToString(UserBillingNotification noti)
        {
            string s="";
            s+="\n notificationDate: "+noti.notificationDate;
            s+="\n isReadNotification: "+noti.isReadNotification;
            s+="\n notificationId: "+noti.notificationId;
            if (noti.notificationId==UserBillingNotification.notificationIdSubscriptionExpiration) s+=" (SubscriptionExpiration)";
            if (noti.notificationId==UserBillingNotification.notificationIdCreditCardDecline) s+=" (CreditCardDecline)";
            s+="\n creditCardType: "+noti.creditCardType;
            s+="\n accountNumberLastFour: "+noti.accountNumberLastFour;
            s+="\n declineReasonId: "+noti.declineReasonId;
            s+="\n subscriptionExpirationDate: "+noti.subscriptionExpirationDate;
            s+="\n subscriptionIsTrial: "+noti.subscriptionIsTrial;
            s+="\n subscriptionTitleId: "+noti.subscriptionTitleId;
            s+="\n subscriptionOfferId: "+noti.subscriptionOfferId;
            return s;
        }

        //if true, all calls to add a notification will generate debug output
        public static bool VerboseNotificationAdds=false;

        //adds a billing notification to the user for their subscription expiring
        public static void AddUserBillingNotificationSubscriptionExpire(ulong puid, System.Guid guid, System.DateTime notificationDate, byte flags, System.DateTime expireDate)
        {
            AddUserBillingNotification(puid, guid, UserBillingNotification.notificationIdSubscriptionExpiration, notificationDate, flags, expireDate, null, null, null);
        }

        //adds a billing notification to the user for their credit card being declined
        public static void AddUserBillingNotificationCCDecline(ulong puid, System.Guid guid, System.DateTime notificationDate, byte flags, byte ccType, short ccLastFour, byte ccDeclineReason)
        {
            AddUserBillingNotification(puid, guid, UserBillingNotification.notificationIdCreditCardDecline, notificationDate, flags, null, ccType, ccLastFour, ccDeclineReason);
        }

        //calls p_xuacs_user_billing_notifications_add
        public static void AddUserBillingNotification(ulong puid, System.Guid guid, int eventId, System.DateTime notificationDate, byte flags, System.Nullable<System.DateTime> expireDate, System.Nullable<byte> ccType, System.Nullable<short> ccLastFour, System.Nullable<byte> ccDeclineReason)
        {
            if (VerboseNotificationAdds)
            {
                Global.RO.Debug("Calling p_xuacs_user_billing_notifications_add: puid="+puid+" guid="+guid+" eventId="+eventId+" notificationDate="+notificationDate+" flags="+flags+" expireDate="+expireDate+" ccType="+ccType+" ccLastFour="+ccLastFour+" ccDeclineReason="+ccDeclineReason);
            }

            int bucket=UodbWS.GetHashBucket(puid);
            string expireDateValue=(expireDate==null?"null":"'"+expireDate+"'");
            string ccTypeValue=(ccType==null?"null":""+(int)ccType);
            string ccLastFourValue=(ccLastFour==null?"null":""+(int)ccLastFour);
            string ccDeclineReasonValue=(ccDeclineReason==null?"null":""+(int)ccDeclineReason);
            UodbWS.ExecuteSQLNonQuery("exec p_xuacs_user_billing_notifications_add "+(long)puid+", '"+guid+"', "+eventId+", '"+notificationDate+"', "+(int)flags+", "+expireDateValue+", "+ccTypeValue+", "+ccLastFourValue+", "+ccDeclineReasonValue+", "+bucket, puid);
        }

        public static void AddUserSubscriptionNotification(ulong puid, System.Guid trackingGuid, System.DateTime notificationDate, System.DateTime endDate, uint titleId, System.Guid offerId, ulong uodbOfferId, bool isTrial)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.ClearParameters();
                ws.SetHashVal(puid);
                ws.StoredProc = "dbo.p_xuacs_user_subscription_notifications_add";

                ws.AddParameter(ParamType.RETVAL, "@hr", 0);
                ws.AddParameter("@bi_user_puid", puid);
                ws.AddParameter("@uid_tracking_guid", trackingGuid);
                ws.AddParameter("@i_event_id", UserBillingNotification.notificationIdSubscriptionExpiration);
                ws.AddParameter("@dt_arrival_datetime", notificationDate);
                ws.AddParameter("@dt_end_date", endDate);
                ws.AddParameter("@i_title_id", titleId);
                ws.AddParameter("@uid_offer_id", offerId);
                ws.AddParameter("@bi_offer_id", uodbOfferId);
                ws.AddParameter("@ti_is_trial", (isTrial ? 1 : 0));
                ws.AddParameter("@si_hash_bucket", ws.Partition);

                ws.ExecuteNonQuery();
            }
        }
    }
}
