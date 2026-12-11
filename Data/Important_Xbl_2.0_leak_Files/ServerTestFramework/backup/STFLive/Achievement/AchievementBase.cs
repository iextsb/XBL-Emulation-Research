using System;
using System.IO;
using System.Threading;
using System.Collections;
using System.Data;
using System.Data.SqlClient;
using xonline.common.config;
using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Achievement;
using ServerTestFramework.LiveService.UserSettings;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Achievement
{

    public class UserAchProfile
    {
        public ulong userid;
        public uint title;
        public ArrayList AchievementsEarned = new ArrayList();
        public int LastSyncIdx = 0;
        public int LastIntSyncIdx = 0;
        public uint SortIndex = 0;  //aka the Sequence number.  Monotonically increasing, each time
                                    //an achievement is added.
        public ulong machinePuid = 0; //if zero, then do nothing.  Otherwise populate the
                                      //machinePuid slot in the request with this number.

        public UserAchProfile(ulong uid, uint _title)
        {
            userid = uid;
            title = _title;
        }

        public AchievementWD AddAchievement(uint Achid, bool earnedonline)
        {
            //Generate a new achievement
            AchievementWD AchToV = new AchievementWD(Achid, ++SortIndex, 0);
            AchievementWD tmp = null;

            if (earnedonline)
            {
                AchToV.Achieved = DateTime.UtcNow;
                AchToV.Flags = (int)(achievementflags.XACHIEVEMENT_DETAILS_ACHIEVED | achievementflags.XACHIEVEMENT_DETAILS_ACHIEVED_ONLINE | achievementflags.XACHIEVEMENT_DETAILS_SHOWUNACHIEVED);
            }
            else
            {
                DateTime minval = new DateTime(1753, 1, 1);
                AchToV.Achieved = minval;
                //                AchToV.Achieved = DateTime.UtcNow;  //we should change this;  the client now sends
                //                the client time, but always expects to receive mindate.
                AchToV.Flags = (int)(achievementflags.XACHIEVEMENT_DETAILS_ACHIEVED | achievementflags.XACHIEVEMENT_DETAILS_SHOWUNACHIEVED);
            }

            AchToV.Flags = achievementflags.SetPlatformTypeInFlags(AchToV.Flags, XOn.XPLT_XBOX360);

            foreach (AchievementWD uA in AchievementsEarned)
            {
                if (AchToV.AchievementId == uA.AchievementId)
                {
                    tmp = uA;
                    break;
                }
            }

            if (tmp != null)
            {
                AchievementsEarned.Remove(tmp);
                if (LastSyncIdx != 0)
                    LastSyncIdx--;
                if (LastIntSyncIdx != 0)
                    LastIntSyncIdx--;
            }

            if (tmp != null && tmp.Achieved.CompareTo(AchToV.Achieved) > 0)
            {
                tmp.Flags = tmp.Flags | AchToV.Flags;
                AchievementsEarned.Add(tmp);
            }
            else
            {
                tmp = AchToV;
                AchievementsEarned.Add(AchToV);
            }

            return tmp;
        }

        public UserAchProfile Copy()
        {
            UserAchProfile tmp = new UserAchProfile(userid, title);

            for (int i = 0; i < AchievementsEarned.Count; i++)
            {

                tmp.AchievementsEarned.Add((AchievementWD)AchievementsEarned[i]);
            }
            tmp.LastSyncIdx = LastSyncIdx;
            tmp.LastIntSyncIdx = LastIntSyncIdx;

            return tmp;
        }
    }


	/// <summary>
	/// Summary description for AchievementBase.
	/// </summary>
    public class AchivementBase : PCBase
    {
        public uint _Title = 0;
        public ulong UWoner = 0;
        public GamerScore UWonerScore = new GamerScore();
        public ushort locale = 1033;
        public static GameConfig gconfig = new GameConfig();
        Hashtable AchievementsToVerify = new Hashtable();

        public AchivementBase()
        {
        }

        public AchivementBase(uint title)
            : base(title)
        {
            _Title = title;
        }

        public AchivementBase(uint title, ulong user)
            : base(title)
        {
            _Title = title;
            UWoner = user;
        }

        public void ClearAchivement(ulong user)
        {
            ProgressWS.ResetUserAchievements(user);
            ProfileWS.ResetUserSetttings(user);
            ProgressWS.ResetUsertitles(user);
        }

        public void ClearExpectedAchievements()
        {
            AchievementsToVerify = new Hashtable(); //clear out what we expect as well.
        }

        public DateTime LoadAchievement(int count, DateTime version)
        {
            return LoadAchievement(count, version, 0);
        }

        public DateTime LoadAchievement(int count, DateTime version, uint SqNum)
        {
            DateTime retval = version;
            int newCount = 0;
            int iteration = 0;
            if (count < AchievConst.MAX_Achievement)
            {
                newCount = count;
                iteration = 1;
            }
            else
            {
                iteration = (count / AchievConst.MAX_Achievement) + 1;
            }

            for (int idx = 0; idx < iteration; idx++)
            {
                if (iteration > 1)
                {
                    if (idx < (iteration - 1))
                        newCount = AchievConst.MAX_Achievement;
                    else
                        newCount = count - (AchievConst.MAX_Achievement * idx);
                }

                Hashtable titleAchievements = gconfig.GetAchivement(_Title, locale, false);
                AchievementWD[] lalist = new AchievementWD[newCount];
                for (int i = 0; i < lalist.Length; i++)
                {
                    uint id = (uint)((AchievConst.MAX_Achievement * idx) + i + 1);

                    Achievemt titleAchievement = (Achievemt)titleAchievements[id];

                    if (SqNum == 0)
                        lalist[i] = new AchievementWD(id, id);
                    else
                        lalist[i] = new AchievementWD(id, (uint)SqNum);

                    if (titleAchievement.ShowUnachieved)
                    {
                        lalist[i].Flags |= (int)achievementflags.XACHIEVEMENT_DETAILS_SHOWUNACHIEVED;
                    }

                    AddAchievementsToVerify(UWoner, _Title, lalist[i]);
                }

                XRLSyncAchievements req = new XRLSyncAchievements(_Title, UWoner, lalist, retval);
                SyncAchievementsResponse resp = req.Execute();
                if (SqNum == 0)
                    verify(resp, null, (AchievConst.MAX_Achievement * idx), newCount, true);
                else
                    verifySingleWrite(resp, null, (AchievConst.MAX_Achievement * idx), newCount);
                retval = resp.Version;
            }

            return retval;
        }

        public DateTime LoadAchievementByIndex(int startIndex, int count, DateTime version)
        {
            uint[] indices = new uint[count];
            for (int i = 0; i < count; ++i)
            {
                uint id = (uint)(startIndex + i + 1);
                indices[i] = id;
            }

            return LoadAchievementsByIds(indices, version);
        }

        public DateTime LoadAchievementsByIds(uint[] ids, DateTime version)
        {
            AchievementWD[] achievements = new AchievementWD[ids.Length];
            for (int i = 0; i < achievements.Length; ++i)
            {
                achievements[i] = new AchievementWD(ids[i], ids[i]);

                AddAchievementsToVerify(UWoner, _Title, achievements[i]);
            }

            XRLSyncAchievements req = new XRLSyncAchievements(_Title, UWoner, achievements, version);
            SyncAchievementsResponse resp = req.Execute();

            verify(resp, null, 0, achievements.Length, true);

            return resp.Version;
        }

        public SyncAchievementsResponse AchievementsEarned(UserAchProfile user, uint AchievementId, bool earnedonline, DateTime version)
        {
            return AchievementsEarned(user, AchievementId, earnedonline, version, true);

        }
        public SyncAchievementsResponse AchievementsEarned(UserAchProfile user, uint AchievementId, bool earnedonline, DateTime version, bool SyncToServer)
        {
            SyncAchievementsResponse resp = null;
            TitleKey key = new TitleKey(user.userid, user.title);

            if (AchievementId > 0)
            {
                user.AddAchievement(AchievementId, earnedonline);

            }

            if (earnedonline && SyncToServer)
            {

                ArrayList Alist = new ArrayList();
                if (AchievementsToVerify.ContainsKey(key))
                    Alist = (ArrayList)AchievementsToVerify[key];
                else
                    AchievementsToVerify.Add(key, Alist);

                int icount = user.AchievementsEarned.Count - user.LastIntSyncIdx;
                for (int i = 0; i < icount; i++)
                {
                    AchievementWD tmp = (AchievementWD)user.AchievementsEarned[user.LastIntSyncIdx + i];
                    if (!Alist.Contains(tmp))
                        Alist.Add(tmp);
                }
                user.LastIntSyncIdx = user.AchievementsEarned.Count;

                if (SyncToServer)
                {
                    int count = user.AchievementsEarned.Count - user.LastSyncIdx;
                    AchievementWD[] achs = new AchievementWD[count];
                    for (int i = 0; i < count; i++)
                    {
                        achs[i] = (AchievementWD)user.AchievementsEarned[user.LastSyncIdx + i];
                        if (!Alist.Contains(achs[i]))
                            Alist.Add(achs[i]);
                    }

                    XRLSyncAchievements req = new XRLSyncAchievements(user.title, user.userid, achs, version);
                    if (user.machinePuid != 0)
                    {
                        req.ManualPopulateSlot();
                        req.Slot.machinePuid = user.machinePuid;
                    }

                    resp = req.Execute();
                    user.LastSyncIdx = user.AchievementsEarned.Count;
                }
            }

            return resp;
        }

        public void EarnedLAchievement(UserAchProfile user, uint AchievementId)
        {
            AchievementWD tmp = null;
            TitleKey key = new TitleKey(user.userid, user.title);

            if (AchievementId > 0)
            {
                tmp = user.AddAchievement(AchievementId, true);

            }
            ProgressWS.AddLegacyAchievementRow(user.userid, (int)user.title, (int)tmp.AchievementId, (int)tmp.SortIndex, tmp.Achieved);

            ArrayList Alist = new ArrayList();
            if (AchievementsToVerify.ContainsKey(key))
                Alist = (ArrayList)AchievementsToVerify[key];
            else
                AchievementsToVerify.Add(key, Alist);

            if (!Alist.Contains(tmp))
                Alist.Add(tmp);

        }

        public void AddAchievementsToVerify(ulong user, uint title, AchievementWD ach)
        {
            TitleKey key = new TitleKey(user, title);

            if (AchievementsToVerify.ContainsKey(key))
            {
                ArrayList Alist = (ArrayList)AchievementsToVerify[key];
                if (!Alist.Contains(ach))
                    Alist.Add(ach);
                else
                {
                    Alist.Remove(ach);
                    Alist.Add(ach);
                }
            }
            else
            {
                ArrayList Alist = new ArrayList();
                Alist.Add(ach);
                AchievementsToVerify.Add(key, Alist);
            }
        }

        public void verify(SyncAchievementsResponse resp, uint[] ExpectedAchievIDs, int stidx, int count)
        {
            verify(resp, ExpectedAchievIDs, stidx, count, false);
        }

        public void verify(SyncAchievementsResponse resp, uint[] ExpectedAchievIDs, int stidx, int count, bool ignoreSyncresp)
        {
            verifySync(UWoner, _Title, resp, ExpectedAchievIDs, ignoreSyncresp);

            // enumerate and make sure that the request has correct values.

            XRLEnumAchievement req = new XRLEnumAchievement(_Title, UWoner, UWoner, locale, (ushort)stidx, (ushort)count);
            AchievementEnumResponse enumresp = req.Execute();
            verifyEnum(UWoner, _Title, locale, false, enumresp, stidx, count, UWonerScore);
            // add code to make sure the  gamer profile is updated.
        }

        public void verifyGamerScore()
        {
            // title =  _Title, user = UWoner, gamerscore = UWonerScore

            //--read settings and enum title and verify.
            uint[] settings = new uint[4];
            settings[0] = ProfileDefs.GAMER_CRED;
            settings[1] = ProfileDefs.ACHIEVEMENTS_EARNED;
            settings[2] = ProfileDefs.TITLE_CRED_EARNED;
            settings[3] = ProfileDefs.TITLE_ACHIEVEMENTS_EARNED;

            ReadSettingsRequest req = new ReadSettingsRequest(_Title, UWoner, new ulong[] { UWoner }, settings);
            ReadSettingsResponse resp = req.Execute();
            TitleScore tscore = UWonerScore.GetGameScore(_Title);
            foreach (UserSetting us in resp.Settings)
            {
                if (us.Value.Length == 0)
                    continue;
                BinaryReader red = new System.IO.BinaryReader(new MemoryStream(us.Value));
                int Respvalue = red.ReadInt32();

                if (us.SettingId == ProfileDefs.GAMER_CRED)
                {
                    if (Respvalue != UWonerScore.total)
                        throw new Exception("Expected GAMER_CRED: " + UWonerScore.total + " but Received: " + Respvalue);
                }
                else if (us.SettingId == ProfileDefs.ACHIEVEMENTS_EARNED)
                {
                    if (Respvalue != UWonerScore.totalAchievements)
                        throw new Exception("Expected ACHIEVEMENTS_EARNED: " + UWonerScore.totalAchievements + " but Received: " + Respvalue);
                }
                else if (us.SettingId == ProfileDefs.TITLE_CRED_EARNED)
                {
                    if (Respvalue != tscore.score)
                        throw new Exception("Expected TITLE_CRED_EARNED: " + tscore.score + " but Received: " + Respvalue);

                }
                else if (us.SettingId == ProfileDefs.TITLE_ACHIEVEMENTS_EARNED)
                {
                    if (Respvalue != tscore.NoOfAchievements)
                        throw new Exception("Expected TITLE_ACHIEVEMENTS_EARNED: " + tscore.NoOfAchievements + " but Received: " + Respvalue);
                }
            }

            // enum title and verify the  values are consistant.
            EnumTitlesRequest etreq = new EnumTitlesRequest(UWoner, UWoner, 0, 32);
            EnumTitlesResponse etresp = etreq.Execute();

            if (etresp.XError != 0)
                throw new Exception("EnumTitlesRequest failed with hr " + etresp.XError);

            for (int i = 0; i < etresp.Titles.Length; i++)
            {
                UserTitle utitle = (UserTitle)etresp.Titles[i];

                TitleScore tscore1 = UWonerScore.GetGameScore(utitle.TitleId);
                if (tscore1 == null)
                    throw new Exception("unexpected Title " + utitle.TitleId);

                if (tscore1.score != utitle.NumCreds)
                    throw new Exception("Expected TITLE_CRED_EARNED: " + tscore1.score + " but Received: " + utitle.TotalCred);
                else if (tscore1.NoOfAchievements != utitle.NumAchievements)
                    throw new Exception("Expected TITLE_ACHIEVEMENTS_EARNED: " + tscore1.NoOfAchievements + " but Received: " + utitle.TotalAchievements);
            }
        }

        public void verify(SyncAchievementsResponse resp, uint[] ExpectedAchievIDs, int stidx, int count, GamerScore score)
        {
            verifySync(UWoner, _Title, resp, ExpectedAchievIDs);

            // enumerate and make sure that the request has correct values.

            XRLEnumAchievement req = new XRLEnumAchievement(_Title, UWoner, UWoner, locale, (ushort)stidx, (ushort)count);
            AchievementEnumResponse enumresp = req.Execute();
            verifyEnum(UWoner, _Title, locale, false, enumresp, stidx, count, score);
            // add code to make sure the  gamer profile is updated.
        }

        public void verifySingleWrite(SyncAchievementsResponse resp, uint[] ExpectedAchievIDs, int stidx, int count)
        {
            verifySync(UWoner, _Title, resp, ExpectedAchievIDs);

            // enumerate and make sure that the request has correct values.

            XRLEnumAchievement req = new XRLEnumAchievement(_Title, UWoner, UWoner, locale, (ushort)stidx, (ushort)count);
            AchievementEnumResponse enumresp = req.Execute();
            verifyEnumSingleUpdate(UWoner, _Title, locale, false, enumresp, stidx, count);
        }

        public void verifySingleWrite(SyncAchievementsResponse resp, uint[] ExpectedAchievIDs)
        {
            verifySync(UWoner, _Title, resp, ExpectedAchievIDs);

            // enumerate and make sure that the request has correct values.

            XRLEnumAchievement req = new XRLEnumAchievement(_Title, UWoner, UWoner, locale, 0, AchievConst.MAX_Achievement);
            AchievementEnumResponse enumresp = req.Execute();
            verifyEnumSingleUpdate(UWoner, _Title, locale, false, enumresp, 0, -1);
        }

        public void verify(SyncAchievementsResponse resp, uint[] ExpectedAchievIDs)
        {
            verifySync(UWoner, _Title, resp, ExpectedAchievIDs);

            // enumerate and make sure that the request has correct values.

            XRLEnumAchievement req = new XRLEnumAchievement(_Title, UWoner, UWoner, locale, 0, AchievConst.MAX_Achievement);
            AchievementEnumResponse enumresp = req.Execute();
            verifyEnum(UWoner, _Title, locale, false, enumresp);
        }

        public void verifySync(ulong user, uint title, SyncAchievementsResponse resp, uint[] ExpectedAchievIds)
        {
            verifySync(user, title, resp, ExpectedAchievIds, true);
        }

        public void verifySync(ulong user, uint title, SyncAchievementsResponse resp, uint[] ExpectedAchievIds, bool verifySync)
        {
            if (resp.xResult != HResult.S_OK)
                throw new Exception("Unexpected XError returned by server:  " + resp.xResult);

            TitleKey key = new TitleKey(user, title);

            if (verifySync && ExpectedAchievIds == null && resp.AchievementsCount > 0)
                throw new Exception("SyncAchievement returned " + resp.AchievementsCount + " records but the client was expecting 0");
            if (AchievementsToVerify.ContainsKey(key) && ExpectedAchievIds != null && ExpectedAchievIds.Length > 0)
            {
                ArrayList Alist = (ArrayList)AchievementsToVerify[key];

                if (ExpectedAchievIds.Length != resp.AchievementsCount)
                    throw new Exception("Achievement count does not match. Expected: " + ExpectedAchievIds.Length + " Received: " + resp.AchievementsCount);

                for (int respidx = 0; respidx < resp.AchievementsCount; respidx++)
                {
                    bool achfound = false;
                    int Alistidx = 0;
                    for (; Alistidx < Alist.Count; Alistidx++)
                    {
                        if (((AchievementWD)Alist[Alistidx]).AchievementId == resp.Achievements[respidx].AchievementId)
                        {
                            achfound = true;
                            break;
                        }
                    }

                    if (achfound)
                    {
                        AchievementWD client = (AchievementWD)Alist[Alistidx];
                        AchievementWD server = resp.Achievements[respidx];
                        bool foundid = false;
                        int i = 0;
                        for (; i < ExpectedAchievIds.Length; i++)
                        {
                            if (ExpectedAchievIds[i] == server.AchievementId)
                            {
                                foundid = true;
                                break;
                            }
                        }
                        if (!foundid)
                            throw new Exception("Unexpected AchiviementID. Expected: " + ExpectedAchievIds[i] + " Received: " + server.AchievementId);

                        if (client.Achieved.ToString() != server.Achieved.ToString())
                            throw new Exception("Invalid Achieved Date. Expected: " + client.Achieved + " Received: " + server.Achieved);
                        if (client.Flags != server.Flags)
                            throw new Exception("Invalid Flags. Expected: " + client.Flags + " Received: " + server.Flags);

                        Hashtable schema = gconfig.GetAchivement(title, locale, false);
                        Achievemt tmp = (Achievemt)schema[client.AchievementId];

                        if (server.Type != 1)
                            throw new Exception("Invalid Type. Expected: " + tmp.Type + " Received: " + server.Type);
                        if (tmp.Weight != server.Cred)
                            throw new Exception("Invalid Cred. Expected: " + tmp.Weight + " Received: " + server.Cred);
                        if (tmp.ImageId != server.ImageId)
                            throw new Exception("Invalid ImagePath. Expected: " + tmp.ImageId + " Received: " + server.ImageId);
                        if (tmp.Title != server.Title)
                            throw new Exception("Invalid Title. Expected: " + tmp.Title + " Received: " + server.Title);
                        if (tmp.Description != server.Description)
                            throw new Exception("Invalid Description. Expected: " + tmp.Description + " Received: " + server.Description);
                        if (tmp.NextIds.Length != server.NextIdsLen)
                            throw new Exception("Invalid NextIdsLen. Expected: " + tmp.NextIds.Length + " Received: " + server.NextIdsLen);
                        for (int j = 0; j < tmp.NextIds.Length; j++)
                        {
                            if (tmp.NextIds[j] != server.NextIds[j])
                                throw new Exception("Invalid NextIds. Expected: " + tmp.NextIds + " Received: " + server.NextIds + " at index " + j);
                        }
                        if (tmp.ReplaceIds.Length != server.ReplaceIdsLen)
                            throw new Exception("Invalid ReplaceIdsLen. Expected: " + tmp.ReplaceIds.Length + " Received: " + server.ReplaceIdsLen);

                        for (int j = 0; j < tmp.ReplaceIds.Length; j++)
                        {
                            if (tmp.ReplaceIds[j] != server.ReplaceIds[j])
                                throw new Exception("Invalid ReplaceIds. Expected: " + tmp.ReplaceIds + " Received: " + server.ReplaceIds + " at index " + j);
                        }
                    }
                    else
                        throw new Exception("Invalid Achievement ID " + resp.Achievements[respidx].AchievementId);
                }
            }
            else
            {
                if (ExpectedAchievIds != null && ExpectedAchievIds.Length > 0)
                    throw new Exception("Achievement for title " + title + " and user " + user + " not found.");
            }
        }

        public void verifyEnum(ulong user, uint title, ushort locale, bool isweb, AchievementEnumResponse resp)
        {

            verifyEnum(user, title, locale, isweb, resp, 0, -1, UWonerScore);
        }

        public void verifyEnum(ulong user, uint title, ushort locale, bool isweb, AchievementEnumResponse resp, int startidx, int count, GamerScore score)
        {
            AchievementWD[] results = buildEnumResult(user, title, locale, isweb, score);

            if (results == null)
            {
                if (resp.AchievementsLen == 0)
                    return;
                else
                    throw new Exception("(Fall bug # 53567)Achievement count does not match. Expected: 0 Received: " + resp.AchievementsLen);
            }

            if (count == -1 && startidx == 0)
            {
                if (results.Length <= AchievConst.MAX_Achievement)
                    count = results.Length;
                else
                    count = AchievConst.MAX_Achievement;
            }

            int resultsidx = startidx;

            if (count != resp.AchievementsLen)
                throw new Exception("Achievement count  does not match Expected :" + count + " server returned" + resp.AchievementsLen);

            if ((resultsidx + count) > results.Length)
                throw new Exception("Invalid Achievement list");

            for (int respidx = 0; (respidx < resp.AchievementsLen && resultsidx < results.Length); respidx++, resultsidx++)
            {
                AchievementWD server = resp.Achievements[respidx];
                AchievementWD client = results[resultsidx];

                if (client.AchievementId != server.AchievementId)
                    throw new Exception("Invalid AchievedID, or ID out of order. Expected: " + client.AchievementId + " Received: " + server.AchievementId);
                if (client.Achieved.ToString() != server.Achieved.ToString())
                    throw new Exception("Invalid Achieved Date. Expected: " + client.Achieved + " Received: " + server.Achieved);
                // Check the flags leaving out the platforms
                if ((client.Flags & ~achievementflags.XACHIEVEMENT_DETAILS_PLATFORM_MASK) != (server.Flags & ~achievementflags.XACHIEVEMENT_DETAILS_PLATFORM_MASK))
                    throw new Exception("Invalid Flags. Expected: " + client.Flags + " Received: " + server.Flags);
                if (server.Type != 1)
                    throw new Exception("Invalid Type. Expected: 1 Received: " + server.Type);
                if (client.Cred != server.Cred)
                    throw new Exception("Invalid Cred. Expected: " + client.Cred + " Received: " + server.Cred);
                if (client.ImageId != server.ImageId)
                    throw new Exception("Invalid ImagePath. Expected: " + client.ImageId + " Received: " + server.ImageId);
                if (client.Title != server.Title)
                    throw new Exception("Invalid Title. Expected: " + client.Title + " Received: " + server.Title);
                if (client.Description != server.Description)
                    throw new Exception("Invalid Description. Expected: " + client.Description + " Received: " + server.Description);
                if (client.NextIds.Length != server.NextIdsLen)
                    throw new Exception("Invalid NextIdsLen. Expected: " + client.NextIds.Length + " Received: " + server.NextIds);
                for (int j = 0; j < client.NextIds.Length; j++)
                {
                    if (client.NextIds[j] != server.NextIds[j])
                        throw new Exception("Invalid NextIds. Expected: " + client.NextIds[j] + " Received: " + server.NextIds[j] + " at index " + j);
                }
                if (client.ReplaceIds.Length != server.ReplaceIdsLen)
                    throw new Exception("Invalid ReplaceIdsLen. Expected: " + client.ReplaceIds.Length + " Received: " + server.ReplaceIdsLen);

                for (int j = 0; j < client.ReplaceIdsLen; j++)
                {
                    if (client.ReplaceIds[j] != server.ReplaceIds[j])
                        throw new Exception("Invalid ReplaceIds. Expected: " + client.ReplaceIds[j] + " Received: " + server.ReplaceIds[j] + " at index " + j);
                }
            }

            verifyGamerScore();
        }

        public void verifyEnumSingleUpdate(ulong user, uint title, ushort locale, bool isweb, AchievementEnumResponse resp, int startidx, int count)
        {
            Hashtable results = GetEnumHashTb(user, title, locale, isweb);
            if (count == -1 && startidx == 0)
            {
                if (results.Count <= AchievConst.MAX_Achievement)
                    count = results.Count;
                else
                    count = AchievConst.MAX_Achievement;
            }

            int resultsidx = startidx;

            if (count != resp.AchievementsLen)
                throw new Exception("Achievement count does not match. Expected: " + count + " Received: " + resp.AchievementsLen);

            if ((resultsidx + count) > results.Count)
                throw new Exception("Invalid Achievement list");

            for (int respidx = 0; (respidx < resp.AchievementsLen && resultsidx < results.Count); respidx++, resultsidx++)
            {
                AchievementWD server = resp.Achievements[respidx];
                AchievementWD client = (AchievementWD)results[server.AchievementId];

                if (client.AchievementId != server.AchievementId)
                    throw new Exception("Invalid AchievedID. Expected: " + client.AchievementId + " Received: " + server.AchievementId);
                if (client.Achieved.ToString() != server.Achieved.ToString())
                    throw new Exception("Invalid Achieved Date. Expected: " + client.Achieved + " Received: " + server.Achieved);
                if (client.Flags != server.Flags)
                    throw new Exception("Invalid Flags. Expected: " + client.Flags + " Received: " + server.Flags);
                if (server.Type != 1)
                    throw new Exception("Invalid Type. Expected: 1 Received: " + server.Type);
                if (client.Cred != server.Cred)
                    throw new Exception("Invalid Cred. Expected: " + client.Cred + " Received: " + server.Cred);
                if (client.ImageId != server.ImageId)
                    throw new Exception("Invalid ImagePath. Expected: " + client.ImageId + " Received: " + server.ImageId);
                if (client.Title != server.Title)
                    throw new Exception("Invalid Title. Expected: " + client.Title + " Received: " + server.Title);
                if (client.Description != server.Description)
                    throw new Exception("Invalid Description. Expected: " + client.Description + " Received: " + server.Description);
                if (client.NextIds.Length != server.NextIdsLen)
                    throw new Exception("Invalid NextIdsLen. Expected: " + client.NextIds.Length + " Received: " + server.NextIds);
                for (int j = 0; j < client.NextIds.Length; j++)
                {
                    if (client.NextIds[j] != server.NextIds[j])
                        throw new Exception("Invalid NextIds. Expected: " + client.NextIds[j] + " Received: " + server.NextIds[j] + " at index " + j);
                }
                if (client.ReplaceIds.Length != server.ReplaceIdsLen)
                    throw new Exception("Invalid ReplaceIdsLen. Expected: " + client.ReplaceIds.Length + " Received: " + server.ReplaceIdsLen);

                for (int j = 0; j < client.ReplaceIdsLen; j++)
                {
                    if (client.ReplaceIds[j] != server.ReplaceIds[j])
                        throw new Exception("Invalid ReplaceIds. Expected: " + client.ReplaceIds[j] + " Received: " + server.ReplaceIds[j] + " at index " + j);
                }
            }
        }

        //GetEnumHashTb
        public Hashtable GetEnumHashTb(ulong user, uint title, ushort locale, bool isweb)
        {
            Hashtable schema = gconfig.GetAchivement(title, locale, isweb);
            Hashtable retval = new Hashtable();
            int retIdx = 0;
            TitleKey key = new TitleKey(user, title);

            if (AchievementsToVerify.ContainsKey(key))
            {
                ArrayList Alist = (ArrayList)AchievementsToVerify[key];
                Alist.Sort(new AchievementEnumComparer());
                for (int i = 0; i < Alist.Count; i++, retIdx++)
                {
                    Achievemt tmp = (Achievemt)schema[((AchievementWD)Alist[i]).AchievementId];
                    AchievementWD AchToV = (AchievementWD)Alist[i];
                    AchievementWD Achievtmp = new AchievementWD(AchToV.AchievementId, AchToV.SortIndex);
                    Achievtmp.Type = tmp.Type;
                    Achievtmp.Description = tmp.Description;
                    Achievtmp.HowTo = tmp.HowTo;
                    Achievtmp.Title = tmp.Title;
                    Achievtmp.ImageId = tmp.ImageId;
                    Achievtmp.NextIds = tmp.NextIds;
                    Achievtmp.ReplaceIds = tmp.ReplaceIds;
                    Achievtmp.Cred = tmp.Weight;
                    Achievtmp.Achieved = AchToV.Achieved;

                    retval.Add(Achievtmp.AchievementId, Achievtmp);
                }
            }

            int countAchived = retIdx;
            uint[] Achievkey = new uint[schema.Keys.Count];
            schema.Keys.CopyTo(Achievkey, 0);

            for (int idx = Achievkey.Length - 1; idx >= 0; idx--)
            {
                Achievemt tmp = (Achievemt)schema[Achievkey[idx]];

                if (retval.ContainsKey(tmp.AchievementId))
                {
                    AchievementWD Achievtmp = (AchievementWD)retval[tmp.AchievementId];
                    if (tmp.ShowUnachieved)
                    {
                        Achievtmp.Flags = Achievtmp.Flags | (int)achievementflags.XACHIEVEMENT_DETAILS_SHOWUNACHIEVED;
                    }
                }
                else
                {
                    AchievementWD Achievtmp = new AchievementWD();
                    Achievtmp.AchievementId = tmp.AchievementId;
                    Achievtmp.Type = tmp.Type;
                    //Achievtmp.Flags = ConvertFirstTitleConfigPlatformToFlags(gconfig.GetSupportedPlatforms(title));
                    if (tmp.ShowUnachieved)
                    {
                        Achievtmp.Flags |= (int)achievementflags.XACHIEVEMENT_DETAILS_SHOWUNACHIEVED;
                    }
                    Achievtmp.Description = tmp.Description;
                    Achievtmp.HowTo = tmp.HowTo;
                    Achievtmp.Title = tmp.Title;
                    Achievtmp.ImageId = tmp.ImageId;
                    Achievtmp.NextIds = tmp.NextIds;
                    Achievtmp.ReplaceIds = tmp.ReplaceIds;
                    Achievtmp.Cred = tmp.Weight;

                    retval.Add(Achievtmp.AchievementId, Achievtmp);
                    retIdx++;
                }
            }

            return retval;
        }

        public enum TitleConfigSupportedPlatform
        {
            Xbox360 = 0,
            PC = 1,
            Mobile = 2,
            WebGames = 3,
            MaxPlatforms = 4,
        }

        public int ConvertFirstTitleConfigPlatformToFlags(bool[] supportedPlatforms)
        {
            for (int iPlatform = 0; iPlatform < supportedPlatforms.Length; iPlatform++)
            {
                if (supportedPlatforms[iPlatform])
                {
                    switch (iPlatform)
                    {
                        case (int)TitleConfigSupportedPlatform.Xbox360:
                            return (int)XOn.XACHIEVEMENT_DETAILS_PLATFORM_360;

                        case (int)TitleConfigSupportedPlatform.PC:
                            return (int)XOn.XACHIEVEMENT_DETAILS_PLATFORM_PC;

                        case (int)TitleConfigSupportedPlatform.Mobile:
                            return (int)XOn.XACHIEVEMENT_DETAILS_PLATFORM_MOBILE;

                        case (int)TitleConfigSupportedPlatform.WebGames:
                            return (int)XOn.XACHIEVEMENT_DETAILS_PLATFORM_WEB_GAMES;
                    }
                }
            }

            return 0;
        }

        public AchievementWD[] buildEnumResult(ulong user, uint title, ushort locale, bool isweb, GamerScore score)
        {
            Hashtable schema = gconfig.GetAchivement(title, locale, isweb);
            if (schema == null)
                return null;
            AchievementWD[] retval = new AchievementWD[schema.Count];
            int retIdx = 0;
            TitleKey key = new TitleKey(user, title);

            long tscore = 0;
            int AchiveCount = 0;

            if (AchievementsToVerify.ContainsKey(key))
            {
                ArrayList Alist = (ArrayList)AchievementsToVerify[key];
                Alist.Sort(new AchievementEnumComparer());
                for (int i = 0; i < Alist.Count; i++, retIdx++)
                {
                    Achievemt tmp = (Achievemt)schema[((AchievementWD)Alist[i]).AchievementId];
                    AchievementWD AchToV = (AchievementWD)Alist[i];
                    retval[retIdx] = new AchievementWD(AchToV.AchievementId, AchToV.SortIndex);
                    retval[retIdx].Flags = AchToV.Flags;
                    retval[retIdx].Type = tmp.Type;
                    retval[retIdx].Description = tmp.Description;
                    retval[retIdx].HowTo = tmp.HowTo;
                    retval[retIdx].Title = tmp.Title;
                    retval[retIdx].ImageId = tmp.ImageId;
                    retval[retIdx].NextIds = tmp.NextIds;
                    retval[retIdx].ReplaceIds = tmp.ReplaceIds;
                    retval[retIdx].Cred = tmp.Weight;
                    retval[retIdx].Achieved = AchToV.Achieved;

                    tscore += (long)tmp.Weight;
                    AchiveCount += 1;
                }
            }

            score.AddGameScore(title, tscore, AchiveCount);
            int countAchived = retIdx;
            uint[] Achievkey = new uint[schema.Keys.Count];
            schema.Keys.CopyTo(Achievkey, 0);

            for (int idx = Achievkey.Length - 1; idx >= 0; idx--)
            {
                Achievemt tmp = (Achievemt)schema[Achievkey[idx]];
                bool found = false;
                for (int i = 0; i < countAchived; i++)
                {
                    if (retval[i].AchievementId == tmp.AchievementId)
                    {
                        found = true;
                        if (tmp.ShowUnachieved)
                        {
                            retval[i].Flags = retval[i].Flags | (int)achievementflags.XACHIEVEMENT_DETAILS_SHOWUNACHIEVED;
                        }
                    }
                }

                if (!found)
                {
                    retval[retIdx] = new AchievementWD();
                    retval[retIdx].AchievementId = tmp.AchievementId;
                    retval[retIdx].Type = tmp.Type;
                    if (tmp.ShowUnachieved)
                    {
                        retval[retIdx].Flags = (int)achievementflags.XACHIEVEMENT_DETAILS_SHOWUNACHIEVED;
                    }
                    retval[retIdx].Description = tmp.Description;
                    retval[retIdx].HowTo = tmp.HowTo;
                    retval[retIdx].Title = tmp.Title;
                    retval[retIdx].ImageId = tmp.ImageId;
                    retval[retIdx].NextIds = tmp.NextIds;
                    retval[retIdx].ReplaceIds = tmp.ReplaceIds;

                    retval[retIdx].Cred = tmp.Weight;

                    retIdx++;
                }
            }
            return retval;
        }
    }

	public class  TitleScore
	{
		public long score=0;
		public int NoOfAchievements=0;
		public TitleScore(long s,int count)
		{
			score=s;
			NoOfAchievements=count;
		}
	}

	public class GamerScore
	{
		public long total=0;
		public long totalAchievements=0;
		private Hashtable TitlesPlayed = new Hashtable();

		public void AddGameScore(uint title, long score, int NoOfAch)
		{
			if(TitlesPlayed.Contains(title))
			{
				TitleScore tmp = (TitleScore)TitlesPlayed[title];;
				total=total-tmp.score;
				totalAchievements=totalAchievements-tmp.NoOfAchievements;
				TitlesPlayed.Remove(title);
			}
			TitlesPlayed.Add(title,new TitleScore(score,NoOfAch));
			total+=score;
			totalAchievements+=NoOfAch;
		}

		public TitleScore GetGameScore(uint title)
		{
			if(TitlesPlayed.Contains(title))
			{
				return (TitleScore)TitlesPlayed[title];
			}

			return null;
		}
		public uint[] Gettitles()
		{
			uint[] ttitles = new uint[TitlesPlayed.Keys.Count];
			int i=0;
			foreach(uint title in TitlesPlayed.Keys)
			{
				ttitles[i++]=title;
			}

			return ttitles;
		}
	}

	class TitleKey
	{
		ulong user;
		uint title;
		
		public TitleKey(ulong _user,uint _title)
		{
			user=_user;
			title=_title;
		}

		public override bool Equals(object obj)
		{
			return (user == ((TitleKey)obj).user)
				&& (title == ((TitleKey)obj).title);
		}
        
		public override int GetHashCode()
		{
			return (int)(title + user);
		}
	}
}
