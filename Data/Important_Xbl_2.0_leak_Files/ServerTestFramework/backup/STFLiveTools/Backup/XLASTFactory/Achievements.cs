using System;
using System.Collections.Generic;
using System.Text;
using ServerTestFramework.STFTools.ConfigFiles;

namespace ServerTestFramework.STFTools
{
    public partial class XLASTFactory
    {
        public void AddAchievements(XboxLiveSubmissionProject xlast, uint count, uint totalCred)
        {
            ushort credPerAchievment = (ushort)(count > 1 ? totalCred / count : totalCred);

            for (uint i = 1; i <= count; i++)
            {
                bool showUnachieved = (_rnd.Next() % 2) != 0;
                int type = _rnd.Next((int)achievementType.Completion, (int)achievementType.Other + 1);
                int imageId = _rnd.Next(1, 11);

                // Make sure we use up all the cred
                if (i == count)
                {
                    credPerAchievment += (ushort)(totalCred - (credPerAchievment * count));
                }

                AddAchievement(xlast, (achievementType)type, credPerAchievment, string.Format("AchievementImage{0:d02}.png", imageId), showUnachieved);
            }
        }

        public void AddAchievement(XboxLiveSubmissionProject xlast)
        {
            bool showUnachieved = (_rnd.Next() % 2) != 0;
            int type = _rnd.Next((int)achievementType.Completion, (int)achievementType.Other + 1);
            int imageId = _rnd.Next(1, 11);

            AddAchievement(xlast, (achievementType)type, 0, String.Format("AchievementImage{0:d02}.png", imageId), showUnachieved);
        }

        public void AddAchievement(XboxLiveSubmissionProject xlast, achievementType type, ushort cred, string imagePath, bool showUnachieved)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            Achievement ach = new Achievement();
            ach.clsid = AchievementCLSID;
            ach.id = xlast.GameConfigProject.Achievements.nextId;
            ach.achievementType = type;
            ach.cred = cred;
            ach.friendlyName = "Achievement" + ach.id.ToString("d3");
            ach.imageId = AddImage(xlast, imagePath);
            ach.titleStringId = AddString(xlast, ach.friendlyName + " Title String");
            ach.descriptionStringId = AddString(xlast, ach.friendlyName + " Description String");
            ach.showUnachieved = showUnachieved;
            if (showUnachieved)
            {
                ach.unachievedStringId = AddString(xlast, ach.friendlyName + " Unachieved String");
            }
            xlast.GameConfigProject.Achievements.Add(ach);
            xlast.GameConfigProject.Achievements.nextId++;
        }

        private void CreateAchievements(XboxLiveSubmissionProject xlast)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            xlast.GameConfigProject.Achievements.clsid = AchievementsCLSID;
            xlast.GameConfigProject.Achievements.nextId = 1;

            // If this is an Arcade title, we must provide exactly 12 Achievements with 200 cred
            if (xlast.GameConfigProject.titleType == (uint)XLASTTitleType.ArcadeTitle)
            {
                AddAchievements(xlast, 12, 200);
            }
        }
    }
}
