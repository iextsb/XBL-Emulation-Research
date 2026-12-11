using System;
using System.IO;
using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Feedback
{
	/// <summary>
	/// Summary description for FeedbackSupport.
	/// </summary>
	public class FeedbackWS
	{
		static string StartDT= DateTime.UtcNow.ToString();
        static string ProfileWebstoreApp = "profiledb";
		
		static public void verifyFeedback(long user,long target,int title,byte type ,string nickname)
		{
			string query = "SELECT count(*) FROM [t_user_feedback_v1]";
			query+="	where [bi_user_puid]="+user+"  and  [bi_target_puid]="+target+" and  [i_title_id]="+title+" and  [i_type]="+type;

            object retval = UodbWS.ExecuteSQLScalar(query, target);
			if(retval ==null || (int)retval<=0)
				throw new Exception("Feedback entry not found in DB");
		}

		static public int GetAggCount(ulong user,uint type )
		{
			string query = "SELECT [i_count] FROM [t_user_review_aggregates]";
			query+="where [bi_user_puid]="+user+" and  [i_type]="+type;

            object retval = UodbWS.ExecuteSQLScalar(query, user);
		
			if(retval !=null)
				return (int)retval;

			return 0;
		}

		static public int AddRatingData(ulong user , int gamesplayed,int  usersplayed ,int  reviewssent )
		{
            int hash = UodbWS.GetHashBucket(user);
			string query = "Exec p_feedback_add_rating_data "+user+","+gamesplayed+","+usersplayed+","+reviewssent+",0,"+hash;

            UodbWS.ExecuteSQLNonQuery(query, user);
			return 0;
		}

		static public double GetRating(ulong user)
		{
			double rating =0;
			string query = "SELECT [vb_value] FROM [t_user_settings]";
			query+="where [bi_user_puid]="+user+"and  i_title_id=-129071 and i_setting_id=1342439435";

            object retval = WebstoreDB.ExecuteSQLScalar(ProfileWebstoreApp, query, user);
			if(retval !=null)
			{
				BinaryReader  tmp  = new BinaryReader(new MemoryStream((byte[])retval));
				rating= tmp.ReadSingle();
			}
		
			return rating;
		}

		static public void SetRating(ulong user, float rating)
		{
            byte[] ratingInBytes = System.BitConverter.GetBytes(rating);
            byte[] ratingInBigEndian = new byte[4];
            ratingInBigEndian[0] = ratingInBytes[3];
            ratingInBigEndian[1] = ratingInBytes[2];
            ratingInBigEndian[2] = ratingInBytes[1];
            ratingInBigEndian[3] = ratingInBytes[0];

            uint ratingBuffer = System.BitConverter.ToUInt32(ratingInBigEndian, 0);

            int hash = WebstoreDB.GetHashBucket(ProfileWebstoreApp, user);
            string query = "update t_user_settings set vb_value = 0x" + ratingBuffer.ToString("X8") + ", dt_change_datetime = getutcdate()where bi_user_puid =" + user + " and i_title_id = -129071 and i_setting_id = 1342439435 ";
            query += " if (@@rowcount = 0) insert into t_user_settings (bi_user_puid, i_title_id, i_setting_id, vb_value, dt_change_datetime, si_hash_bucket)  values (" + user + ", -129071, 1342439435, " + rating + ", getutcdate()," + hash + ")";

            int retval = WebstoreDB.ExecuteSQLNonQuery(ProfileWebstoreApp, query, user);
		}

        static public int GetAffiliacteFlags(PNUser user, long target, int title)
		{
            user.Reconnect();
            System.Threading.Thread.Sleep(5000);
            user.Alive();

			string query = "SELECT [i_list_flag] FROM [t_xprof_affiliates]";
            query += " where [bi_user_puid]= " + user.UserId + "and [bi_affiliate_puid]=" + target + "and  [i_title_id]=" + title;

            object retval = UodbWS.ExecuteSQLScalar(query, (ulong)user.UserId);

			if(retval !=null)
				return (int)retval;

			return 0;
		}

		static public object verifyReview(long user,long target,int title,int type ,long  context)
		{
			string query = "SELECT count(*) FROM [t_user_review]";
			query+="	where [bi_user_puid]="+user+"  and  [bi_target_puid]="+target+" and  [i_title_id]="+title+" and  [i_type]="+type+" and [bi_context]="+context;
			
            object retval = UodbWS.ExecuteSQLScalar(query, (ulong)target);

			return retval;
		}

		static public void verifyComplaint(long user,long target,int title,int type ,long  context)
		{
			string query = "SELECT count(*) FROM [t_user_complaint]";
			query+="	where [bi_user_puid]="+user+"  and  [bi_target_puid]="+target+" and  [i_title_id]="+title+" and  [i_type]="+type+" and [bi_context]="+context;
			
            object retval = UodbWS.ExecuteSQLScalar(query, (ulong)target);
			if(retval==null || ((int)retval)<=0)
				throw new Exception("User Review entry not found in DB");
		}

		static public void prepareforStress()
		{
			string q1= "ALTER TABLE t_user_review NOCHECK CONSTRAINT fk_t_user_review_target_puid";
			string q2 ="ALTER TABLE t_user_complaint NOCHECK CONSTRAINT fk_t_user_complaint_target_puid";
			string q3 ="ALTER TABLE t_user_review_aggregates NOCHECK CONSTRAINT fk_t_user_aggregates_user_puid";

            UodbWS.ExecuteSQLNonQuery(q1, null);  // all partitions
            UodbWS.ExecuteSQLNonQuery(q2, null);  // all partitions
            UodbWS.ExecuteSQLNonQuery(q3, null);  // all partitions
		}


		static public void ClearFeedbackAndVerify(ulong tuser)
		{
			//... execute the clear feedback job...

			string tmp = DateTime.UtcNow.ToString("u");
			tmp= tmp.Remove(tmp.Length-1,1);

			string query = " exec p_feedback_cleanup_data '"+tmp+"'";
            int Nrec = UodbWS.ExecuteSQLNonQuery(query, tuser);


			// make sure the feedback is cleaned.

			query = "SELECT count(*) FROM [t_user_feedback_v1]";
			query +=" where [bi_target_puid]= " + tuser;

            object retval = UodbWS.ExecuteSQLScalar(query, tuser);
			if(retval ==null || (int)retval > 0)
				throw new Exception("Feedback entry not found in DB");

			// make sure the feedback is cleaned.

			query = "SELECT count(*) FROM [t_user_review]";
			query +=" where [bi_target_puid]= " + tuser;

            retval = UodbWS.ExecuteSQLScalar(query, tuser);
			if(retval ==null || (int)retval > 0)
				throw new Exception("Feedback entry not found in DB");

			// make sure the feedback is cleaned.

			query = "SELECT count(*) FROM [t_user_complaint]";
			query +=" where [bi_target_puid]= " + tuser;

            retval = UodbWS.ExecuteSQLScalar(query, tuser);
			if(retval ==null || (int)retval > 0)
				throw new Exception("Feedback entry not found in DB");
		}
	}



	public class FeedbackReq
	{
		public void SendComplaint(ulong  senderPUID,ulong   targetPUID,uint    titleID,uint    type,ulong   context)
		{
			SubmitComplaintRequest req = new  SubmitComplaintRequest(senderPUID,targetPUID,titleID,type,context);
			Response resp = req.Execute();
			
			if(!HResult.Succeeded(resp.Xerr))
				throw new Exception("request failed with Error " + resp.Xerr);
		}

		public void SendReview(ulong  senderPUID,ulong   targetPUID,uint    titleID,uint    type,ulong   context)
		{
			SubmitReview req = new  SubmitReview(senderPUID,targetPUID,titleID,type,context);
			Response resp = req.Execute();
			if(!HResult.Succeeded(resp.Xerr))
				throw new Exception("request failed with Error " + resp.Xerr);
		}
	}
}
