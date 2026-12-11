using System;
using System.Collections;
using System.Collections.Specialized;
using System.Xml;
using System.Xml.XPath;
using System.Data;
using System.Data.SqlClient;

namespace STF.common.config
{
    public enum ConsoleTypeEnum
    {
        Xbox1 = 0,
        XboxCom = 1,
        Xenon = 2,
        Marketplace = 3,
        PC = 4,
        Mobile = 5,
        WebGames = 6
    }

    public class TitleConfig : ConfigEventLogger
    {
        public const uint          X_STRINGID_TITLE = 0x8000;

        public enum SupportedPlatforms
        {
            Xbox360 = 0, // Xbox1 doesn't have achievements
            PC,
            Mobile,
            WebGames,
            MaxPlatforms,
        };

        public uint                TitleId;
        public string              XlastVersion;
        public string              ProjectVersion;
        public LocalizedDictionary Names;
        public SortedList          Achievements;
        public SortedList          AvatarAssets;
        public SortedList          Contexts;
        public SortedList          GameModes;
        public SortedList          Leaderboards;
        public uint                MaxCred;
        public bool[]              Platforms;

        // Key: attribute id
        public SortedList          MatchConstants;

        // use an arraylist for MatchSchema to preserve order. This is important
        // for generating SQL code for legacy xbox 1 titles
        public ArrayList           MatchSchema;

        // Key: query id
        public SortedList          MatchQueries;

        private string             _defaultLocale;

        private static Hashtable   _titleConfigs = new Hashtable();
        private static DateTime    _dtLastChange = DateTime.Now;
        private static Hashtable   _titleLocks = new Hashtable();
        private static object      _allTitlesLock = new Object();

        static TitleConfig()
        {
            Config.GameConfigChange += new GameConfigChangeEventHandler(TitleConfig.OnGameConfigChange);
        }

        public static TitleConfig GetTitle(uint titleId)
        {
            return(GetTitle(titleId, true));
        }

        public static int LoadTitleConnectionTimeout
        {
            get
            {
                const int DefaultLoadTitleConnectionTimeoutSeconds = 60;  // long enough to handle large xlast files (like Lips... 33 MB!)

                int timeoutSeconds;

                try
                {
                    timeoutSeconds = Config.GetIntSetting(Setting.config_loadTitleConnectionTimeoutSeconds);
                }
                catch (Exception) // ignore any exception, use the default timeout instead
                {
                    // We don't want LoadTitle to fail if the default loadtitle timeout config setting
                    // can't be determined, so ignore any exception and use the default timeout instead.

                    // There is no XomTrace available in the STF.common.config namespace and we don't
                    // want to create Event spam for this case.  Also, this code will change for Brandenberg
                    // in several months' time, so there is no event fired for this failure.

                    timeoutSeconds = DefaultLoadTitleConnectionTimeoutSeconds;
                }

                if (timeoutSeconds < Config.NpdbConnectionTimeout)
                {
                    timeoutSeconds = Config.NpdbConnectionTimeout; // put a floor on the timeout
                }

                return timeoutSeconds;
            }
        }

        public static TitleConfig GetTitle(uint titleId, bool throwWhenNotFound)
        {
            TitleConfig cfg;

            cfg = (TitleConfig)_titleConfigs[titleId];

            if (cfg == null) // optimize the common case (don't take a per-title lock if already non-null)
            {
                lock (_allTitlesLock) // all threads block here...
                {
                    if (_titleLocks[titleId] == null) // ensure the titleId locks exists, and if not, create it
                    {
                        _titleLocks[titleId] = new object();
                    }
                }

                lock (_titleLocks[titleId]) // only threads representing titleIds that are already loading block here...
                {
                    cfg = (TitleConfig)_titleConfigs[titleId];

                    if (cfg == null)
                    {
                        cfg = LoadTitle(titleId);

                        if (cfg == null && throwWhenNotFound)
                        {
                            throw new ApplicationException("Configuration for title id " + titleId.ToString("x") + " not found!");
                        }
                        else
                        {
                            lock (typeof(TitleConfig))
                            {
                                _titleConfigs[titleId] = cfg;
                            }
                        }
                    }
                }
            }

            return cfg;
        }

        public static Hashtable AllTitles
        {
            get
            {
                return _titleConfigs;
            }
        }



        public static TitleConfig LoadTitle(uint titleId)
        {
            TitleConfig cfg = null;

            using (SqlConnection npdbConnection = new SqlConnection(Config.NpdbConnectionStringWithTimeout(LoadTitleConnectionTimeout)))
            {
                npdbConnection.Open();

                using (SqlCommand cmd = npdbConnection.CreateCommand())
                {
                    cmd.CommandText = "p_game_get_config";
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("@i_title_id", SqlDbType.Int).Value = (int)titleId;

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            try
                            {
                                cfg = new TitleConfig(titleId, (string)reader["xml_config"]);
                            }
                            catch (Exception)
                            {
                                // eat any exception and return null.
                            }
                        }
                    }
                }
            }

            return cfg;
        }

        public static void LoadChangedTitles() {
            DateTime dtNow = DateTime.Now;

            using (SqlConnection conn = new SqlConnection(Config.NpdbConnectionStringWithTimeout(LoadTitleConnectionTimeout)))            
            {
                conn.Open();

                using (SqlCommand cmd = new SqlCommand("p_game_get_all_configs", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    SqlParameter param = new SqlParameter();

                    param.ParameterName = "@dt_changed";
                    param.Direction = ParameterDirection.Input;
                    param.DbType = DbType.Date;
                    param.Value = _dtLastChange;

                    cmd.Parameters.Add(param);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        int titleIdOrd = reader.GetOrdinal("i_title_id");
                        int xmlConfOrd = reader.GetOrdinal("xml_config");

                        while ( reader.Read() )
                        {
                            uint   titleId = (uint)reader.GetInt32( titleIdOrd );
                            string xmlConf = reader.GetString( xmlConfOrd );

                            try
                            {
                                TitleConfig cfg = new TitleConfig(titleId, xmlConf);
                                lock (typeof(TitleConfig))
                                {
                                    _titleConfigs[titleId] = cfg;
                                }
                            }
                            catch (Exception e)
                            {
                                Config.LogNtEvent(Config.ComponentName,
                                                  "Invalid title config found for title id " + titleId.ToString("x") + ":\n" + e.ToString(),
                                                  ConfigEvent.Id.COMMON_CONFIG_BAD_XLAST_FILE);

                                //Continue loading title config data after exception
                            }
                        }

                    }
                }
            }

            _dtLastChange = dtNow;
        }

        public static void OnGameConfigChange(object sender, EventArgs e)
        {
            // $QFE (jojohn): erasing all config entries causes ASP.NET queueing on requests
            LoadChangedTitles();
        }



        public TitleConfig() {}
        public TitleConfig(uint titleId, string xlastXml)
        {
            ParseXml(titleId, xlastXml);
        }

        public void ParseXml(uint titleId, string xlastXml)
        {
            // i hate namespaces
            xlastXml = xlastXml.Replace("xmlns=\"http://www.xboxlive.com/xlast\"", String.Empty);

            XmlDocument doc = new XmlDocument();
            doc.LoadXml(xlastXml);
            XPathNavigator root = doc.CreateNavigator();

            XPathNodeIterator it = root.Select("/XboxLiveSubmissionProject");
            if (it.Count == 0)
            {
                throw new ApplicationException("Invalid game config xml found for title id " + titleId.ToString("x") + ":" +
                    "Could not find /XboxLiveSubmissionProject");
            }
            if (it.Count > 1)
            {
                // we can't handle this.. is it necessary?
                throw new ApplicationException("Invalid game config xml found for title id " + titleId.ToString("x") + ":" +
                    "Too many XboxLiveSubmissionProject nodes!");
            }
            it.MoveNext();

            // grab the xlast version
            XlastVersion = it.Current.GetAttribute("Version", String.Empty);

            it = root.Select("/XboxLiveSubmissionProject/GameConfigProject");
            if (it.Count == 0)
            {
                throw new ApplicationException("Invalid game config xml found for title id " + titleId.ToString("x") + ":" +
                    "Could not find /XboxLiveSubmissionProject/GameConfigProject");
            }
            if (it.Count > 1)
            {
                // we can't handle this.. is it necessary?
                throw new ApplicationException("Invalid game config xml found for title id " + titleId.ToString("x") + ":" +
                    "Too many GameConfigProject nodes!");
            }

            // titleid
            it.MoveNext();
            TitleId = ParseUInt32(it.Current.GetAttribute("titleId", String.Empty));
            ProjectVersion = it.Current.GetAttribute("projectVersion", String.Empty);

            // locale
            //
            it = root.Select("/XboxLiveSubmissionProject/GameConfigProject/LocalizedStrings");
            if (it.Count != 1)
            {
                throw new ApplicationException("Invalid game config xml found for title id " + titleId.ToString("x") + ":" +
                    "Unexpected number of LocalilzedStrings nodes (" + it.Count + ")!");
            }


            it.MoveNext();
            _defaultLocale = it.Current.GetAttribute("defaultLocale", String.Empty);


            //
            // title names
            //
            it = root.Select("/XboxLiveSubmissionProject/GameConfigProject");
            it.MoveNext();

            Names = GetLocalizedStrings(root, (int)X_STRINGID_TITLE);

            ParseAchievements(root);
            ParseAvatarAssets(titleId, root);
            ParseContexts(root);
            ParseGameModes(root);
            ParseMatch(root);
            ParseLeaderboards(root);
            ParsePlatforms(root);

        }

        private void ParseAchievements(XPathNavigator root)
        {
            XPathNodeIterator it = root.Select("/XboxLiveSubmissionProject/GameConfigProject/Achievements/Achievement");
            XPathNodeIterator it2;
            int i;

            Achievements = new SortedList(it.Count);
            MaxCred = 0;

            while (it.MoveNext())
            {
                TitleAchievement a = new TitleAchievement();

                a.Id = ParseUInt32(it.Current.GetAttribute("id", String.Empty));
                a.Cred = XmlConvert.ToInt32(it.Current.GetAttribute("cred", String.Empty));
                a.ShowUnachieved = XmlConvert.ToBoolean(it.Current.GetAttribute("showUnachieved", String.Empty));
                a.Type = (TitleAchievementType)Enum.Parse(typeof(TitleAchievementType), it.Current.GetAttribute("achievementType", String.Empty), true);

                a.FriendlyName = it.Current.GetAttribute("titleStringId", String.Empty);
                a.Title = GetLocalizedStrings(root, XmlConvert.ToInt32(it.Current.GetAttribute("titleStringId", String.Empty)));

                if (String.IsNullOrEmpty(it.Current.GetAttribute("unachievedStringId", String.Empty)))
                    i = -1;
                else
                    i = XmlConvert.ToInt32(it.Current.GetAttribute("unachievedStringId", String.Empty));

                a.Unachieved = GetLocalizedStrings(root, i);

                a.Description = GetLocalizedStrings(root, XmlConvert.ToInt32(it.Current.GetAttribute("descriptionStringId", String.Empty)));

                if (!String.IsNullOrEmpty(it.Current.GetAttribute("imageId", String.Empty)))
                    a.ImageId = XmlConvert.ToUInt32(it.Current.GetAttribute("imageId", String.Empty));

                // next ids
                //
                it2 = it.Current.Select("Next");
                a.NextIds = new uint[it2.Count];
                i = 0;
                while (it2.MoveNext())
                {
                    a.NextIds[i++] = ParseUInt32(it2.Current.GetAttribute("id", String.Empty));
                }

                // replace ids
                //
                it2 = it.Current.Select("Replace");
                a.ReplaceIds = new uint[it2.Count];
                i = 0;
                while (it2.MoveNext())
                {
                    a.ReplaceIds[i++] = ParseUInt32(it2.Current.GetAttribute("id", String.Empty));
                }


                Achievements.Add(a.Id, a);
                MaxCred += (uint)a.Cred;
            }
        }

        private TitleAvatarAsset ParseAvatarAward(XPathNodeIterator it, XPathNavigator root,
            bool showUnachieved, LocalizedDictionary unachievedStrings, LocalizedDictionary descriptionStrings, string friendlyName, // shared attributes
            string guidAttr, string imageAttr, string displayStringAttr, string subCategoryAttr) // names of award-specific attributes
        {
            string guidValue = it.Current.GetAttribute(guidAttr, String.Empty);
            if (String.IsNullOrEmpty(guidValue) || guidValue == "0" || guidValue == "{00000000-0000-0000-0000-000000000000}")
            {
                return null;
            }

            TitleAvatarAsset a = new TitleAvatarAsset();

            a.ShowUnachieved = showUnachieved;
            a.Unachieved = unachievedStrings;
            a.Description = descriptionStrings;
            a.FriendlyName = friendlyName;

            // Create awards using award-specific fields
            a.Id = new AvatarAssetId(new Guid(guidValue));

            a.Title = GetLocalizedStrings(root, XmlConvert.ToInt32(it.Current.GetAttribute(displayStringAttr, String.Empty)));

            string imageId = it.Current.GetAttribute(imageAttr, String.Empty);
            if (!String.IsNullOrEmpty(imageId))
                a.ImageId = XmlConvert.ToUInt32(imageId);

            a.SubCategory = XmlConvert.ToUInt32(it.Current.GetAttribute(subCategoryAttr, String.Empty));

            return a;
        }

        private void ParseAvatarAssets(uint titleId, XPathNavigator root)
        {
            XPathNodeIterator it = root.Select("/XboxLiveSubmissionProject/GameConfigProject/AvatarItems/AvatarItem");
            int i;

            AvatarAssets = new SortedList(it.Count);

            while (it.MoveNext())
            {
                // Each element in the XLAST can contain 1 or 2 awards. If the item is gender-neutral, it will
                // only have 1 award. Gender-specific items can have 2 awards. Generate 1 entry in the array
                // for each award.
                //
                // Sample:
                //
                //<!-- Gender award -->
                //<AvatarAwards clsid="{5A72CE58-51F0-4AA4-980F-782210E96671}">
                //   <AvatarAward clsid="{9FE46E41-6718-4CEF-AA72-422186EF67C3}" showUnachieved="true" unachievedStringId="18" friendlyName="award" descriptionStringId="19"
                //      guid1="{00000002-0002-4101-C111-01235841089A}" imageId1="0" displayStringId1="20" subCategory1="0" binLocation1="..\avatar1.bin" imageMedLocation1="..\avatar1_128_128.png"
                //      guid2="{00000002-0002-4102-C111-01235841089A}" imageId2="0" displayStringId2="21" subCategory2="0" binLocation2="..\avatar2.bin" imageMedLocation2="..\avatar2_128_128.png"/>
                //</AvatarAwards>
                //
                //<!-- Neutral award -->
                //<AvatarAwards clsid="{5A72CE58-51F0-4AA4-980F-782210E96671}">
                //   <AvatarAward clsid="{9FE46E41-6718-4CEF-AA72-422186EF67C3}" showUnachieved="true" unachievedStringId="18" friendlyName="award" descriptionStringId="19"
                //      guid1="{00000002-0002-4103-C111-01235841089A}" imageId1="0" displayStringId1="20" subCategory1="0" binLocation1="..\avatar2.bin" imageMedLocation1="..\avatar3_128_128.png"
                //      guid2="{00000000-0000-0000-0000-000000000000}" imageId2="0" displayStringId2="21" subCategory2="0" binLocation2="0" imageMedLocation2="0"/>
                //</AvatarAwards>

                // Retrieve the shared fields
                bool showUnachieved = XmlConvert.ToBoolean(it.Current.GetAttribute("showUnachieved", String.Empty));

                string unachievedStringId = it.Current.GetAttribute("unachievedStringId", String.Empty);
                if (String.IsNullOrEmpty(unachievedStringId))
                {
                    i = -1;
                }
                else
                {
                    i = XmlConvert.ToInt32(unachievedStringId);
                }
                LocalizedDictionary unachievedStrings = GetLocalizedStrings(root, i);
                LocalizedDictionary descriptionStrings = GetLocalizedStrings(root, XmlConvert.ToInt32(it.Current.GetAttribute("descriptionStringId", String.Empty)));

                string friendlyName = it.Current.GetAttribute("friendlyName", String.Empty);

                TitleAvatarAsset a;
                a = ParseAvatarAward(it, root, showUnachieved, unachievedStrings, descriptionStrings, friendlyName, "guid1", "imageId1", "displayStringId1", "subCategory1");
                if (a != null)
                {
                    AvatarAssets.Add(new TitleAvatarAssetKey(titleId, a.Id.AwardOrdinal, a.Id.BodyTypeMask), a);
                }

                a = ParseAvatarAward(it, root, showUnachieved, unachievedStrings, descriptionStrings, friendlyName, "guid2", "imageId2", "displayStringId2", "subCategory2");
                if (a != null)
                {
                    AvatarAssets.Add(new TitleAvatarAssetKey(titleId, a.Id.AwardOrdinal, a.Id.BodyTypeMask), a);
                }
            }
        }

        private void ParseContexts(XPathNavigator root)
        {

            XPathNodeIterator it = root.Select("/XboxLiveSubmissionProject/GameConfigProject/Contexts/Context");
            XPathNodeIterator it2;

            Contexts = new SortedList(it.Count);

            while (it.MoveNext())
            {
                TitleContext c = new TitleContext();

                c.Id = ParseUInt32(it.Current.GetAttribute("id", String.Empty));

                it2 = it.Current.Select("ContextValue");
                c.Values = new SortedList(it2.Count);

                while (it2.MoveNext())
                {
                    TitleContextValue cv = new TitleContextValue();
                    cv.Id = ParseUInt32(it2.Current.GetAttribute("value", String.Empty));
                    cv.Name = GetLocalizedStrings(root, XmlConvert.ToInt32(it2.Current.GetAttribute("stringId", String.Empty)));

                    c.Values.Add(cv.Id, cv);
                }

                Contexts.Add(c.Id, c);
            }

        }

        private void ParseGameModes(XPathNavigator root)
        {

            XPathNodeIterator it = root.Select("/XboxLiveSubmissionProject/GameConfigProject/GameModes/GameMode");

            GameModes = new SortedList(it.Count);

            while (it.MoveNext())
            {
                GameMode m = new GameMode();

                m.Id = ParseUInt32(it.Current.GetAttribute("value", String.Empty));
                m.DrawProbability = ParseUInt32(it.Current.GetAttribute("drawProbability", String.Empty));
                m.Name = GetLocalizedStrings(root, XmlConvert.ToInt32(it.Current.GetAttribute("stringId", String.Empty)));

                GameModes.Add(m.Id, m);
            }
        }


        private void ParseMatch(XPathNavigator root)
        {
            ParseMatchConstants(root);
            ParseMatchSchema(root);
            ParseMatchQueries(root);
        }

        private void ParseMatchConstants(XPathNavigator root)
        {
            XPathNodeIterator it = root.Select("/XboxLiveSubmissionProject"+
                "/GameConfigProject/Matchmaking/Constants/Constant");

            MatchConstants = new SortedList(it.Count);

            while (it.MoveNext())
            {
                MatchConstant c = new MatchConstant();

                c.Id = ParseUInt32(it.Current.GetAttribute("id", String.Empty));
                c.Name = it.Current.GetAttribute("name", String.Empty);
                c.Value = it.Current.GetAttribute("value", String.Empty);

                MatchConstants.Add(c.Id, c);
            }
        }

        private void ParseMatchSchema(XPathNavigator root)
        {
            XPathNodeIterator it = root.Select("/XboxLiveSubmissionProject"+
                "/GameConfigProject/Matchmaking/Schema/Attribute");

            MatchSchema = new ArrayList(it.Count);

            while (it.MoveNext())
            {
                MatchSchemaAttribute a = new MatchSchemaAttribute();

                a.Id = ParseUInt32(it.Current.GetAttribute("id", String.Empty));

                MatchSchema.Add(a);
            }
        }

        private void ParseMatchQueries(XPathNavigator root)
        {
            XPathNodeIterator it = root.Select("/XboxLiveSubmissionProject"+
                "/GameConfigProject/Matchmaking/Queries/Query");

            MatchQueries = new SortedList(it.Count);

            while (it.MoveNext())
            {
                MatchQuery q = ParseMatchQuery(it.Current);
                MatchQueries.Add(q.Id, q);
            }
        }

        private void ParseLeaderboards(XPathNavigator root)
        {
            XPathNodeIterator it = root.Select("/XboxLiveSubmissionProject/GameConfigProject/StatsViews/StatsView");

            Leaderboards = new SortedList(it.Count);

            while (it.MoveNext())
            {
                Leaderboard lb = new Leaderboard();

                lb.Id = ParseUInt32(it.Current.GetAttribute("id", String.Empty));
                lb.MaxAttachments = ParseUInt32(it.Current.GetAttribute("maxAttachments", String.Empty));

                // todo: add all the other stuff for leaderboards..

                Leaderboards.Add(lb.Id, lb);
            }
        }

        private void ParsePlatforms(XPathNavigator root)
        {
            XPathNodeIterator it = root.Select("/XboxLiveSubmissionProject/GameConfigProject/ProductInformation/Platform");

            Platforms = new bool[(int)SupportedPlatforms.MaxPlatforms];
            for (int i = 0; i < (int)SupportedPlatforms.MaxPlatforms; i++)
            {
                Platforms[i] = false;
            }

            if (it.Count == 0)
            {
                // There's no Platform Defined, meaning it is a 360
                Platforms[(int)SupportedPlatforms.Xbox360] = true;
            }
            else
            {
                while (it.MoveNext())
                {
                    string idAttr = it.Current.GetAttribute("id", String.Empty);
                    if(idAttr.Length == 0)
                    {
                        throw new ApplicationException("Missing Platform 'id' attribute.");
                    }

                    int platId;
                    if (int.TryParse(idAttr, out platId) == false)
                    {
                        throw new ApplicationException("Non-integer Platform 'id' value ('" + idAttr + "')");
                    }

                    switch ((ConsoleTypeEnum)platId)
                    {
                        case ConsoleTypeEnum.Xenon:
                            Platforms[(int)SupportedPlatforms.Xbox360] = true;
                            break;
                        case ConsoleTypeEnum.PC:
                            Platforms[(int)SupportedPlatforms.PC] = true;
                            break;
            case ConsoleTypeEnum.Mobile:
                            Platforms[(int)SupportedPlatforms.Mobile] = true;
                            break;
            case ConsoleTypeEnum.WebGames:
                Platforms[(int)SupportedPlatforms.WebGames] = true;
                break;
                        default:
                            throw new ApplicationException("Unrecognized Platform 'id' value ('" + platId + "')");
                    }
                }
            }
        }


        private MatchQuery ParseMatchQuery(XPathNavigator query)
        {
            MatchQuery q = new MatchQuery();
            q.Id = ParseUInt32(query.GetAttribute("id", String.Empty));
            q.FriendlyName = query.GetAttribute("friendlyName", String.Empty);
            q.MaxResults = ParseUInt32(query.GetAttribute("maxResults", String.Empty));
            q.Type = query.GetAttribute("type", String.Empty);
            q.GroupBy = ParseUInt32(query.GetAttribute("groupBy", String.Empty));
            q.Parameters = ParseMatchQueryParams(query);
            q.Filters = ParseMatchQueryFilters(query);
            q.SortOps = ParseMatchQuerySortOps(query);
            q.Returns = ParseMatchQueryReturns(query);
            return q;
        }

        private ArrayList ParseMatchQueryParams(XPathNavigator query)
        {
            XPathNodeIterator it = query.Select("Parameters/Parameter");

            ArrayList paramList = new ArrayList(it.Count);

            while (it.MoveNext())
            {
                MatchQueryParam p = new MatchQueryParam();
                p.Id = ParseUInt32(it.Current.GetAttribute("id", String.Empty));
                paramList.Add(p);
            }

            return paramList;
        }

        private ArrayList ParseMatchQueryFilters(XPathNavigator query)
        {
            XPathNodeIterator it = query.Select("Filters/Filter");

            ArrayList filters = new ArrayList(it.Count);

            while (it.MoveNext())
            {
                MatchQueryFilter f = new MatchQueryFilter();
                f.Left = ParseUInt32(it.Current.GetAttribute("left", String.Empty));
                f.LeftType = it.Current.GetAttribute("leftType", String.Empty);
                f.Op = it.Current.GetAttribute("op", String.Empty);
                f.Right = ParseUInt32(it.Current.GetAttribute("right", String.Empty));
                f.RightType = it.Current.GetAttribute("rightType", String.Empty);
                filters.Add(f);
            }

            return filters;
        }

        private SortedList ParseMatchQuerySortOps(XPathNavigator query)
        {
            XPathNodeIterator it = query.Select("SortOperations/SortOperation");

            SortedList sortOps = new SortedList(it.Count);

            while (it.MoveNext())
            {
                MatchQuerySortOp s = new MatchQuerySortOp();
                s.Id = ParseUInt32(it.Current.GetAttribute("id", String.Empty));
                s.Type = it.Current.GetAttribute("type", String.Empty);
                s.Distanceid = ParseUInt32(it.Current.GetAttribute("distanceid", String.Empty));
                s.Ordinal = ParseUInt32(it.Current.GetAttribute("ordinal", String.Empty));
                sortOps.Add(s.Ordinal, s);
            }

            return sortOps;
        }

        private SortedList ParseMatchQueryReturns(XPathNavigator query)
        {
            XPathNodeIterator it = query.Select("Returns/Return");

            SortedList returns = new SortedList(it.Count);

            while (it.MoveNext())
            {
                MatchQueryReturn r = new MatchQueryReturn();
                r.Id = ParseUInt32(it.Current.GetAttribute("id", String.Empty));
                r.Type = it.Current.GetAttribute("type", String.Empty);
                r.Ordinal = ParseUInt32(it.Current.GetAttribute("ordinal", String.Empty));
                returns.Add(r.Ordinal, r);
            }

            return returns;
        }


        private LocalizedDictionary GetLocalizedStrings(XPathNavigator root, int id)
        {
            LocalizedDictionary dict = new LocalizedDictionary(_defaultLocale);
            if (id == -1)
            {
                dict.Add(_defaultLocale, String.Empty);
                return dict;
            }

            XPathNodeIterator it = root.Select("/XboxLiveSubmissionProject/GameConfigProject/LocalizedStrings/LocalizedString[@id=" + id + "]/Translation");

            if (it.Count == 0)
                throw new ApplicationException("Couldn't find localized strings with id " + id);

            while (it.MoveNext())
            {
                dict.Add(it.Current.GetAttribute("locale", String.Empty), it.Current.Value);
            }

            return dict;
        }


        private uint ParseUInt32(string str)
        {
            int fromBase = 10;

            if (str.StartsWith("0x"))
            {
                fromBase = 16;
                str = str.Substring(2);
            }

            return Convert.ToUInt32(str, fromBase);
        }
    }

    public enum TitleAchievementType
    {
        Completion = 1,
        Leveling,
        Unlock,
        Event,
        Tournament,
        Checkpoint,
        Other
    }

    public class TitleAchievement
    {
        public uint Id;
        public string FriendlyName;
        public string DefaultLocale;

        public TitleAchievementType Type;
        public int Cred;
        public bool ShowUnachieved;

        public uint[] NextIds;
        public uint[] ReplaceIds;

        public uint ImageId = 0xffffffff;
        public LocalizedDictionary Title;
        public LocalizedDictionary Unachieved;
        public LocalizedDictionary Description;
    }

    // Key for the SortedList TitleConfig.AvatarAssets, containing TitleAvatarAsset objects
    public class TitleAvatarAssetKey : IComparable
    {
        public TitleAvatarAssetKey(uint TitleId, uint Ordinal, byte BodyTypeMask)
        {
            this.TitleId = TitleId;
            this.Ordinal = Ordinal;
            this.BodyTypeMask = BodyTypeMask;
        }

        public uint TitleId;
        public uint Ordinal;
        public byte BodyTypeMask;

        public override int GetHashCode()
        {
            // Ordinal will generally be in the range 1..5, though if we use a fake title
            // to contain free downloads for the 'asset refresh' functionality, it may potentially
            // hold hundreds of assets. BodyTypeMask will be 1, 2, or 3.
            // Given the above, use 1009 as an arbitrary prime to generate a hash.
            return (int) (Ordinal + BodyTypeMask*1009 + TitleId);
        }

        public override bool Equals(object obj)
        {
            TitleAvatarAssetKey other = (TitleAvatarAssetKey)obj;

            return (TitleId == other.TitleId) && (Ordinal == other.Ordinal) && (BodyTypeMask == other.BodyTypeMask);
        }

        // Provide an order for avatar assets. This defines the order in which unawarded
        // assets are returned to a client.
        public int CompareTo(object obj)
        {
            TitleAvatarAssetKey other = (TitleAvatarAssetKey)obj;

            if (TitleId != other.TitleId)
                return TitleId.CompareTo(other.TitleId);

            if (Ordinal != other.Ordinal)
                return Ordinal.CompareTo(other.Ordinal);

            return BodyTypeMask.CompareTo(other.BodyTypeMask);
        }
    }

    public class TitleAvatarAsset
    {
        public AvatarAssetId Id;
        public string FriendlyName;
        public string DefaultLocale;

        public bool ShowUnachieved;

        public uint SubCategory;

        public uint ImageId = 0xffffffff;
        public LocalizedDictionary Title;
        public LocalizedDictionary Unachieved;
        public LocalizedDictionary Description;
    }

    public class TitleContext
    {
        public uint Id;
        public SortedList Values;
    }

    public class TitleContextValue
    {
        public uint Id;
        public LocalizedDictionary Name;
    }

    public class Leaderboard
    {
        public uint Id;
        public uint MaxAttachments;
    }

    public class GameMode
    {
        public uint Id;
        public uint DrawProbability;
        public LocalizedDictionary Name;
    }


    public class MatchConstant
    {
        public string Name;
        public uint Id;
        public string Value;
    }

    public class MatchSchemaAttribute
    {
        public uint Id;
    }

    public class MatchQuery
    {
        public uint Id;
        public string FriendlyName;
        public uint MaxResults;
        public string Type;
        // don't bother with qosProbe attribute
        public uint GroupBy;

        // order is significant in parameters for xbox 1 titles, so
        // use array list
        public ArrayList Parameters;

        // filters don't have an order, but also don't have a natural key
        // so use an array list
        public ArrayList Filters;

        // sort operations have an explicit ordering by the ordinal attribute
        // so use a sorted list
        public SortedList SortOps;

        // returns also have an explicity ordering by ordinal
        public SortedList Returns;
    }

    public class MatchQueryParam
    {
        public uint Id;
    }

    public class MatchQueryFilter
    {
        public uint Left;
        public string LeftType;
        public string Op;
        public uint Right;
        public string RightType;
    }

    public class MatchQuerySortOp
    {
        public uint Id;
        public string Type;
        public uint Distanceid;
        public uint Ordinal;
    }

    public class MatchQueryReturn
    {
        public uint Id;
        public string Type;
        public uint Ordinal;
    }

    public class LocalizedDictionary : HybridDictionary
    {
        public LocalizedDictionary(string defaultLocale)
        {
            _defaultLocale = defaultLocale.ToLower();
        }

        [Obsolete]
        public string this[int key]
        {
            get {return null;}
            set {}
        }

        public string this[string key]
        {
            set { base[key.ToLower()] = value; }
            get { return (string)(this.Contains(key.ToLower()) ? base[key.ToLower()] : base[_defaultLocale]); }
        }
        public new string this[object key]
        {
            set { base[(string)key] = value; }
            get { return (string)(this.Contains(((string)key).ToLower()) ? base[((string)key).ToLower()] : base[_defaultLocale]); }
        }

        public string this[string[] keys]
        {
            get {
                foreach (string key in keys)
                {
                    if (this.Contains(key.ToLower()))
                        return (string)base[key.ToLower()];
                }

                return (string)base[_defaultLocale];
            }
        }

        public void Add(string name, string value)
        {
            base.Add(name.ToLower(), value);
        }

        public bool ContainsKey(string key)
        {
            return base.Contains(key.ToLower());
        }


        private string _defaultLocale;
    }

    public class LocaleMapper
    {
        public static string[] LocaleIdToString(ushort locale)
        {
            string loc = Enum.GetName(typeof(Locales), locale);

            if (null == loc)
                loc = "en-us";
            else
                loc = loc.Replace("_", "-");

            return(new string[] { loc });
        }
    }


    public enum Locales
    {
        // Using Country-Specific Locales, as defined at
        // http://msdn2.microsoft.com/en-us/library/system.globalization.cultureinfo(VS.80).aspx
        // and http://msdn2.microsoft.com/en-us/library/ms776260.aspx
        // and http://www.microsoft.com/globaldev/reference/lcid-all.mspx
        zh_CHS = 0004, // Chinese (Simplified)
        zh_TW = 1028, // Chinese (Taiwan)
        da_DK = 1030, // Danish (Denmark)
        de_DE = 1031, // German (Germany)
        el_GR = 1032, // Greek (Greece)
        en_US = 1033, // English (United States)
        fi_FI = 1035, // Finnish (Finland)
        fr_FR = 1036, // French (France)
        hu_HU = 1038, // Hungarian (Hungary)
        it_IT = 1040, // Italian (Italy)
        ja_JP = 1041, // Japanese (Japan)
        ko_KR = 1042, // Korean (Korea)
        nl_NL = 1043, // Dutch (Netherlands)
        nb_NO = 1044, // Norwegian (Bokml) (Norway)
        pl_PL = 1045, // Polish (Poland)
        pt_BR = 1046, // Portuguese (Brazil)
        ru_RU = 1049, // Russian (Russian Federation)
        sv_SE = 1053, // Swedish (Sweden)
        zh_CN = 2052, // Chinese (China)
        de_CH = 2055, // German (Switzerland)
        en_GB = 2057, // English (United Kingdom)
        es_MX = 2058, // Spanish (Mexico)
        fr_BE = 2060, // French (Belgium)
        nl_BE = 2067, // Dutch (Belgium)
        pt_PT = 2070, // Portuguese (Portugal)
        zh_HK = 3076, // Chinese (Hong Kong S.A.R.)
        de_AT = 3079, // German (Austria)
        en_AU = 3081, // English (Australia)
        es_ES = 3082, // Spanish (Spain)
        fr_CA = 3084, // French (Canada)
        zh_SG = 4100, // Chinese (Singapore)
        en_CA = 4105, // English (Canada)
        fr_CH = 4108, // French (Switzerland)
        en_NZ = 5129, // English (New Zealand)
        en_IE = 6153, // English (Ireland)
        en_ZA = 7177, // English (South Africa)
        es_CO = 9226, // Spanish (Colombia)
        es_CL = 13322, // Spanish (Chile)
        en_AE = 14337, // English (United Arab Emirates)
        en_IN = 16393, // English (India)
        zh_CHT = 31748, // Chinese (Traditional)

    }

}

