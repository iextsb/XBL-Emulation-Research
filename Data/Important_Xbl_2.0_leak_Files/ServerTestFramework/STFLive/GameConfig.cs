using System;
using System.Collections;
using xonline.common.config;

namespace ServerTestFramework.LiveService
{

	public class Achievemt 
	{
		public uint  AchievementId = 0;
		public byte  Type          = 0;
		public int   Weight          = 0;
        public uint  ImageId       = 0;
		public string Title      = "";
        public string Description  = "";
		public bool ShowUnachieved=false;
		public string HowTo  = "";
        public uint[] NextIds      = null;
        public uint[] ReplaceIds      = null;

		

		
	}

	public class ContextStr
	{
		public uint ContextId;
		public string Name;
	}    


	/// <summary>
	/// Summary description for GameConfig.
	/// </summary>
    public class GameConfig
    {
        Hashtable titlesCfg = new Hashtable();
        public GameConfig()
        {
        }

        public void Load(uint[] titles)
        {

            for (int i = 0; i < titles.Length; i++)
            {
                try
                {
                    if (!titlesCfg.Contains(titles[i]))
                        titlesCfg.Add(titles[i], TitleConfig.GetTitle(titles[i]));
                }
                catch (System.Exception e)
                {
                    Global.RO.Warn(e.ToString());
                }
            }
        }

        public Hashtable GetAchivement(uint title, ushort LocaleId, bool isweb)
        {
            Hashtable retval = new Hashtable();

            if (titlesCfg.ContainsKey(title))
            {
                // convert localeid to the string representation
                string localeName = Enum.GetName(typeof(Locales), LocaleId).ToString();
                localeName = localeName.Replace("_", "-");

                TitleConfig titlecfg = (TitleConfig)titlesCfg[title];
                SortedList slist = titlecfg.Achievements;
                Achievemt[] alist = new Achievemt[slist.Count];

                IList keylst = slist.GetKeyList();
                foreach (uint key in keylst)
                {
                    TitleAchievement Temp = (TitleAchievement)slist[key];
                    Achievemt achmt = new Achievemt();
                    achmt.AchievementId = Temp.Id;
                    achmt.Type = (byte)Temp.Type;
                    achmt.Weight = Temp.Cred;
                    achmt.ImageId = Temp.ImageId;
                    achmt.Title = Temp.Title[localeName];
                    achmt.Description = Temp.Description[localeName];
                    achmt.ShowUnachieved = Temp.ShowUnachieved;
                    achmt.HowTo = Temp.Unachieved[localeName];
                    achmt.NextIds = Temp.NextIds;
                    achmt.ReplaceIds = Temp.ReplaceIds;
                    retval.Add(achmt.AchievementId, achmt);
                }
                return retval;
            }

            return null;
        }


        public string GetTitleName(uint title, ushort LocaleId)
        {
            string titlename = "";

            if (titlesCfg.ContainsKey(title))
            {
                // convert localeid to the string representation
                string localeName = Enum.GetName(typeof(Locales), LocaleId).ToString();
                localeName = localeName.Replace("_", "-");

                TitleConfig titlecfg = (TitleConfig)titlesCfg[title];
                if (titlecfg.Names.Contains(localeName.ToLower()))
                {
                    titlename = titlecfg.Names[localeName.ToLower()];
                }
                else if (titlecfg.Names.Contains("en-US"))
                {
                    titlename = titlecfg.Names["en-US"];
                }
            }

            return titlename;
        }

        public bool[] GetSupportedPlatforms(uint title)
        {
            if (titlesCfg.ContainsKey(title))
            {
                TitleConfig titlecfg = (TitleConfig)titlesCfg[title];
                return titlecfg.Platforms;
            }

            return null;
        }

        public uint GetTotalCread(uint title)
        {
            uint totalcread = 0;

            if (titlesCfg.ContainsKey(title))
            {
                TitleConfig titlecfg = (TitleConfig)titlesCfg[title];
                totalcread = (ushort)titlecfg.MaxCred;

            }

            return totalcread;
        }

        public ushort GetTotalAchievements(uint title)
        {
            ushort totalAchievements = 0;

            if (titlesCfg.ContainsKey(title))
            {
                TitleConfig titlecfg = (TitleConfig)titlesCfg[title];
                totalAchievements = (ushort)titlecfg.Achievements.Count;
            }

            return totalAchievements;
        }

        public ArrayList ContextSting(uint title, uint ContextId, ushort LocaleId)
        {
            ArrayList clist = new ArrayList();
            if (titlesCfg.ContainsKey(title))
            {
                // convert localeid to the string representation
                string localeName = Enum.GetName(typeof(Locales), LocaleId).ToString();
                localeName = localeName.Replace("_", "-");


                TitleConfig titlecfg = (TitleConfig)titlesCfg[title];

                if (titlecfg.Contexts.ContainsKey(ContextId))
                {
                    TitleContext tc = (TitleContext)titlecfg.Contexts[ContextId];

                    foreach (uint key in tc.Values.Keys)
                    {
                        ContextStr tmp = new ContextStr();
                        tmp.ContextId = ((TitleContextValue)tc.Values[key]).Id;
                        tmp.Name = ((TitleContextValue)tc.Values[key]).Name[localeName];
                        clist.Add(tmp);
                    }
                }

            }
            return clist;
        }
    }
}
