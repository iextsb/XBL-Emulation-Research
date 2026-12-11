using System;
using System.Collections.Generic;

using xonline.common.sql.webstore;
using xonline.common.config;
using Microsoft.Webstore.WstClient;

using ServerTestFramework.Utilities;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Utility for altering or creating titles directly in the database.
    /// At the moment this does not do any actual content/packages/etc for the title, there's currently just enough here for the XKDC to be happy.
    /// </summary>
    public class TitleEditor: EditorCommon
    {
        /// <summary>
        /// Title ID.  This is the only non-cached information we store about the title.
        /// </summary>
        public uint Id
        {
            get { return id; }
        }

        private uint id=0;

        // --
        #region Create an instance of TitleEditor

        /// <summary>
        /// Construct from an existing title id (does not guarentee that the title exists).
        /// </summary>
        public static TitleEditor FromId(uint titleId)
        {
            TitleEditor title=new TitleEditor();
            title.id=titleId;
            return title;
        }

        /// <summary>
        /// Constructs from a title id, creating the title in the db if it does not already exist.
        /// Titles created this way initally have a version 0 created for them. (you can remove this version and add different ones if desired)
        /// </summary>
        public static TitleEditor CreateOrUseExistingId(uint titleId)
        {
            TitleEditor title=new TitleEditor();
            title.id=titleId;
            byte consoleType=2; //xenon default

            //insert the t_titles entry if needed
            if (!UodbWS.DoesTitleExist(titleId))
            {
                UodbWS.ExecuteSQLNonQuery("insert into t_titles (i_title_id,ti_console_type_id,dt_last_modified) values ("+(int)titleId+","+(int)consoleType+", getutcdate())", null);

                //add a version and trust constants for it, so it is usable
                title.AddVersion(0, 0, 0, consoleType);
                title.SetDefaultTitleTrustConstants();
            }

            return title;
        }

        //constructor is not for public consumption.
        private TitleEditor()
        {
        }

        #endregion

        // --
        #region Lookup or alter properties of the title

        /// <summary>
        /// Whether the title actually exists in the db.
        /// </summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists=id!=0 && UodbWS.DoesTitleExist(id);
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary>
        /// Console type for this title.
        /// Note that this is ignored by most things, and the type specified in the title version is the real "console type", which allows for multiple platforms on the same title.
        /// </summary>
        public byte ConsoleType
        {
            get
            {
                if (HasCachedEntry("consoletype"))
                {
                    return (byte)cache["consoletype"];
                }

                object ret=UodbWS.ExecuteSQLScalar("select ti_console_type_id from t_titles where i_title_id="+(int)id, null);
                if (ret==null)
                {
                    throw new RowDoesNotExistException("t_titles", "i_title_id", id.ToString());
                }
                byte consoleType=(byte)ret;
                SetCacheEntry("consoletype", consoleType);
                return consoleType;
            }

            set
            {
                UodbWS.ExecuteSQLNonQuery("update t_titles set ti_console_type_id="+(int)value+" where i_title_id="+id, null);
                SetCacheEntry("consoletype", value);
            }
        }

        #endregion

        //Short descriptive useful string that doesn't require db hits
        public override string ToString()
        {
            if (id==0)
            {
                return "Nonexistant Title (id=0)";
            }
            else
            {
                return string.Format("Title 0x{0:X}", id);
            }
        }

        //Long string containing every field of the title.  This call can be expensive, as it may make db hits.
        public string FullDescription
        {
            get
            {
                if (!Exists)
                {
                    return string.Format("Nonexistant Title 0x{0:X}", id);
                }
                else
                {
                    string ret=ToString();
                    ret+="\nVersions: "+StringUtils.MakeCommaSeparatedList(GetAllVersions());
                    ret+="\nPrivileges: "+StringUtils.MakeCommaSeparatedList(GetAllPrivileges());
                    ret+="\nServices: "+StringUtils.MakeCommaSeparatedList(GetAllServices());
                    ret+="\nOffers: "+StringUtils.MakeCommaSeparatedList(GetAllOffers());
                    return ret;
                }
            }
        }

        // --
        #region Add or remove "assets" for the title

        /// <summary>
        /// Represents a specific version path.
        /// </summary>
        public class TitleVersion
        {
            public byte ConsoleType;
            public uint BaseVersion;
            public uint UpgradeVersion;
            public uint BetaVersion;

            public override string ToString()
            {
                string ret="";
                ret+="ConsoleType="+ConsoleType;
                ret+=" BaseVersion="+BaseVersion;
                ret+=" UpgradeVersion="+UpgradeVersion;
                ret+=" BetaVersion="+BetaVersion;
                return ret;
            }
        }

        /// <summary>
        /// Returns all versions of a title.
        /// </summary>
        public TitleVersion[] GetAllVersions()
        {
            List<TitleVersion> vers=new List<TitleVersion>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                ws.Partition=WstCommand.AnyPartition;
                ws.CommandSql="select ti_console_type_id,i_base_version,i_update_version,i_beta_version from t_title_versions where i_title_id="+(int)id;

                using (WstDataReader myDataReader=ws.Execute())
                {
                    while (myDataReader.Read())
                    {
                        TitleVersion v=new TitleVersion();
                        v.ConsoleType=(byte)myDataReader[0];
                        v.BaseVersion=(uint)(int)myDataReader[1];
                        v.UpgradeVersion=(uint)(int)myDataReader[2];
                        v.BetaVersion=(uint)(int)myDataReader[3];
                        vers.Add(v);
                    }
                }
            }

            return vers.ToArray();
        }

        /// <summary>
        /// Returns all versions of a title filtered by beta group.
        /// </summary>
        /// <param name="BetaGroup">Beta Group to filter</param>
        /// <returns></returns>
        public TitleVersion[] GetAllVersions(Guid BetaGroup)
        {
            List<TitleVersion> vers = new List<TitleVersion>();

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = "select ti_console_type_id,i_base_version,i_update_version,i_beta_version from t_title_versions where i_title_id=" + (int)id + "and uid_beta_group_id='" + BetaGroup.ToString() + "'";

                using (WstDataReader myDataReader = ws.Execute())
                {
                    while (myDataReader.Read())
                    {
                        TitleVersion v = new TitleVersion();
                        v.ConsoleType = (byte)myDataReader[0];
                        v.BaseVersion = (uint)(int)myDataReader[1];
                        v.UpgradeVersion = (uint)(int)myDataReader[2];
                        v.BetaVersion = (uint)(int)myDataReader[3];
                        vers.Add(v);
                    }
                }
            }

            return vers.ToArray();
        }

        /// <summary>
        /// Removes all versions for a title.
        /// </summary>
        public void RemoveAllVersions()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_title_versions where i_title_id="+(int)id, null);
        }

        /// <summary> Removes a specific base version of a title. </summary>
        public void RemoveBaseVersion(uint baseVersion)
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_title_versions where i_title_id="+(int)id+" and i_base_version="+(int)baseVersion, null);
        }

        /// <summary>
        /// Adds a version to a title.
        /// If the fully entry already exists, the call is ignored.
        /// If the base version and console type exist but the update/beta version is different, you will get an exception.
        /// </summary>
        public void AddVersion(uint baseVersion, uint updateVersion, uint betaVersion, byte consoleType)
        {
            string query="if (0=(select count(*) from t_title_versions where i_title_id="+(int)id+" and i_base_version="+(int)baseVersion+" and i_update_version="+(int)updateVersion+" and i_beta_version="+(int)betaVersion+" and ti_console_type_id="+(int)consoleType+")) \n"+
                "begin insert into t_title_versions (i_title_id, i_base_version, i_update_version, i_beta_version, ti_console_type_id) values ("+(int)id+", "+(int)baseVersion+", "+(int)updateVersion+", "+(int)betaVersion+", "+(int)consoleType+") end";
            UodbWS.ExecuteSQLNonQuery(query, null);
        }

        /// <summary>
        /// Adds a version to a title.
        /// If the fully entry already exists, the call is ignored.
        /// If the base version and console type exist but the update/beta version is different, you will get an exception.
        /// </summary>
        public void AddVersion(uint baseVersion, uint updateVersion, byte consoleType, System.Guid betaGroup)
        {
            string query="if (0=(select count(*) from t_title_versions where i_title_id="+(int)id+" and i_base_version="+(int)baseVersion+" and i_update_version="+(int)updateVersion+" and ti_console_type_id="+(int)consoleType+" and uid_beta_group_id='"+betaGroup+"')) \n"+
                "begin insert into t_title_versions (i_title_id, i_base_version, i_update_version, i_beta_version, ti_console_type_id, uid_beta_group_id) values ("+(int)id+", "+(int)baseVersion+", "+(int)updateVersion+", "+(int)updateVersion+", "+(int)consoleType+", '"+betaGroup+"') end";
            UodbWS.ExecuteSQLNonQuery(query, null);
        }

        /// <summary>
        /// Adds a version to a title.
        /// If the fully entry already exists, the call is ignored.
        /// If the base version and console type exist but the update/beta version is different, you will get an exception.
        /// </summary>
        public void AddVersion(uint baseVersion, uint updateVersion, byte consoleType, System.Guid betaGroup, System.DateTime startDate, System.DateTime endDate)
        {
            string query="if (0=(select count(*) from t_title_versions where i_title_id="+(int)id+" and i_base_version="+(int)baseVersion+" and i_update_version="+(int)updateVersion+" and ti_console_type_id="+(int)consoleType+" and uid_beta_group_id='"+betaGroup+"')) \n"+
                "begin insert into t_title_versions (i_title_id, i_base_version, i_update_version, i_beta_version, ti_console_type_id, uid_beta_group_id, dt_start_time, dt_end_time) values ("+(int)id+", "+(int)baseVersion+", "+(int)updateVersion+", "+(int)updateVersion+", "+(int)consoleType+", '"+betaGroup+"', '"+startDate+"', '"+endDate+"') end";
            UodbWS.ExecuteSQLNonQuery(query, null);
        }

        /// <summary> Represents an update package. </summary>
        public class TitleUpdatePackageData
        {
            public byte ConsoleType;
            public uint BaseVersion;
            public uint UpgradeVersion;

            public byte []UpdateSymmetricKey;
            public byte []PublicKey;
            public int    InstallSize;
            public int    PackageSize;
            public byte []ContentId;
        };

        /// <summary> Removes all update packages for this title. </summary>
        public void RemoveAllUpdatePackages()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_title_update_packages where i_title_id="+(int)id, null);
        }

        /// <summary> Adds an update package entry with dummy data. </summary>
        public void AddUpdatePackage(uint baseVersion, uint updateVersion, byte consoleType)
        {
            AddUpdatePackage(baseVersion, updateVersion, consoleType, new byte[16], new byte[284], 1234, 1234, new byte[20]);
        }

        /// <summary> Adds an update package entry. </summary>
        public void AddUpdatePackage(uint baseVersion, uint updateVersion, byte consoleType, byte []updateKey, byte []publicKey, uint installSize, uint packageSize, byte []contentId)
        {
            string query=QueryGenerator.GenerateUpdateOrInsert("t_title_update_packages",
                                                               new string[]{"i_title_id", "i_title_base_version", "i_title_update_version", "vb_update_sym_key", "vb_public_key", "i_install_size", "i_package_size", "b_content_id", "ti_console_type_id"},
                                                               new object[]{id, baseVersion, updateVersion, updateKey, publicKey, installSize, packageSize, contentId, consoleType},
                                                               new string[]{"i_title_id", "i_title_base_version", "i_title_update_version", "ti_console_type_id"}
                                                               );
            UodbWS.ExecuteSQLNonQuery(query, null);
        }

        /// <summary> Adds an update package entry. </summary>
        public void AddUpdatePackage(TitleUpdatePackageData tupd)
        {
            AddUpdatePackage(tupd.BaseVersion, tupd.UpgradeVersion, tupd.ConsoleType, tupd.UpdateSymmetricKey, tupd.PublicKey, (uint)tupd.InstallSize, (uint)tupd.PackageSize, tupd.ContentId);
        }

        /// <summary> Gets a list of title update packages. </summary>
        public TitleUpdatePackageData[] GetUpdatePackages(uint baseVersion, uint updateVersion, byte consoleType)
        {
            List<TitleUpdatePackageData> tups=new List<TitleUpdatePackageData>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                ws.Partition=WstCommand.AnyPartition;
                ws.CommandSql="select vb_update_sym_key, vb_public_key, i_install_size, i_package_size, b_content_id from t_title_update_packages where i_title_id="+(int)id+" and i_title_base_version="+(int)baseVersion+" and i_title_update_version="+(int)updateVersion+" and ti_console_type_id="+consoleType;

                using (WstDataReader reader=ws.Execute())
                {
                    while (reader.Read())
                    {
                        TitleUpdatePackageData t=new TitleUpdatePackageData();
                        t.ConsoleType=consoleType;
                        t.BaseVersion=baseVersion;
                        t.UpgradeVersion=updateVersion;
                        t.UpdateSymmetricKey=(byte[])reader[0];
                        t.PublicKey=(byte[])reader[1];
                        t.InstallSize=(int)reader[2];
                        t.PackageSize=(int)reader[3];
                        t.ContentId = (byte[])((reader[4] == DBNull.Value) ? null : reader[4]);
                        tups.Add(t);
                    }
                }
            }

            return tups.ToArray();
        }

        /// <summary> Gets a list of all title update packages. </summary>
        public TitleUpdatePackageData[] GetUpdatePackages()
        {
            List<TitleUpdatePackageData> tups=new List<TitleUpdatePackageData>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                ws.Partition=WstCommand.AnyPartition;
                ws.CommandSql="select vb_update_sym_key, vb_public_key, i_install_size, i_package_size, b_content_id, i_title_base_version, i_title_update_version, ti_console_type_id from t_title_update_packages where i_title_id="+(int)id;

                using (WstDataReader reader=ws.Execute())
                {
                    while (reader.Read())
                    {
                        TitleUpdatePackageData t=new TitleUpdatePackageData();
                        t.UpdateSymmetricKey=(byte[])reader[0];
                        t.PublicKey=(byte[])reader[1];
                        t.InstallSize=(int)reader[2];
                        t.PackageSize=(int)reader[3];
                        t.ContentId = (byte[])((reader[4] == DBNull.Value) ? null : reader[4]);
                        t.BaseVersion=(uint)(int)reader[5];
                        t.UpgradeVersion=(uint)(int)reader[6];
                        t.ConsoleType=(byte)reader[7];
                        tups.Add(t);
                    }
                }
            }

            return tups.ToArray();
        }

        /// <summary> Represents a title update packace location </summary>
        public class TitleUpdateLocationData
        {
            public byte ConsoleType;
            public uint BaseVersion;
            public uint UpgradeVersion;

            public int    Rank;
            public string Xrl;
        };

        /// <summary> Removes all update locations for this title. </summary>
        public void RemoveAllUpdateLocations()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_title_update_locations where i_title_id="+(int)id, null);
        }

        /// <summary> Adds an update location entry. </summary>
        public void AddUpdateLocation(uint baseVersion, uint updateVersion, byte consoleType, uint rank, string xrl)
        {
            string query=QueryGenerator.GenerateUpdateOrInsert("t_title_update_locations",
                                                  new string[]{"i_title_id", "i_title_base_version", "i_title_update_version", "i_location_rank", "vc_XRL", "ti_console_type_id"},
                                                  new object[]{id, baseVersion, updateVersion, rank, xrl, consoleType},
                                                  new string[]{"i_title_id", "i_title_base_version", "i_title_update_version", "i_location_rank", "ti_console_type_id"}
                                                  );
            UodbWS.ExecuteSQLNonQuery(query, null);
        }

        /// <summary> Adds an update location entry. </summary>
        public void AddUpdateLocation(TitleUpdateLocationData loc)
        {
            AddUpdateLocation(loc.BaseVersion, loc.UpgradeVersion, loc.ConsoleType, (uint)loc.Rank, loc.Xrl);
        }

        /// <summary> Gets a list of title update locations. </summary>
        public TitleUpdateLocationData[] GetUpdateLocations(uint baseVersion, uint updateVersion, byte consoleType)
        {
            List<TitleUpdateLocationData> locs=new List<TitleUpdateLocationData>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                ws.Partition=WstCommand.AnyPartition;
                ws.CommandSql="select i_location_rank, vc_XRL from t_title_update_locations where i_title_id="+(int)id+" and i_title_base_version="+(int)baseVersion+" and i_title_update_version="+(int)updateVersion+" and ti_console_type_id="+consoleType;

                using (WstDataReader reader=ws.Execute())
                {
                    while (reader.Read())
                    {
                        TitleUpdateLocationData l=new TitleUpdateLocationData();
                        l.ConsoleType=consoleType;
                        l.BaseVersion=baseVersion;
                        l.UpgradeVersion=updateVersion;
                        l.Rank=(int)reader[0];
                        l.Xrl=(string)reader[1];
                        locs.Add(l);
                    }
                }
            }

            return locs.ToArray();
        }

        /// <summary> Gets a list of all title update locations. </summary>
        public TitleUpdateLocationData[] GetUpdateLocations()
        {
            List<TitleUpdateLocationData> locs=new List<TitleUpdateLocationData>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                ws.Partition=WstCommand.AnyPartition;
                ws.CommandSql="select i_location_rank, vc_XRL, i_title_base_version, i_title_update_version, ti_console_type_id from t_title_update_locations where i_title_id="+(int)id;

                using (WstDataReader reader=ws.Execute())
                {
                    while (reader.Read())
                    {
                        TitleUpdateLocationData l=new TitleUpdateLocationData();
                        l.Rank=(int)reader[0];
                        l.Xrl=(string)reader[1];
                        l.BaseVersion=(uint)(int)reader[2];
                        l.UpgradeVersion=(uint)(int)reader[3];
                        l.ConsoleType=(byte)reader[4];
                        locs.Add(l);
                    }
                }
            }

            return locs.ToArray();
        }

        /// <summary>
        /// Adds or updates a title's trust constants to a sane value.
        /// </summary>
        public void SetDefaultTitleTrustConstants()
        {
            SetTitleTrustConstants(1, 1, 1, 1, 1, 0, 0, 0, 1, 0.25f, 2, 4, 2592000, 120, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 8, 16, 32, 64, 0, 0, 0, 1, 8, 4, 2, 1, 1, 2, 4, 8);
        }

        /// <summary>
        /// Adds or updates a title's trust constants to a specific value.
        /// </summary>
        public void SetTitleTrustConstants(float w2, float w3, float w4, float w5, float w6, float w7, float w8, float w9,
                                           float baseUserTrust, float minorityQuorum, float userCompAmp, float publisherCompAmp, int lambda, int sessionTime,
                                           float s1, float s2, float s3, float s4, float s5, float s6, float s7, float s8, float s9,
                                           long totalSessions, long sessionsDisconnect, long totalComp, long compNoShow,
                                           long sessionBase, long sessionXboxCount, long sessionSeconds, long sessionFFA, int totalUsers,
                                           float r2, float r3, float r4, float r5, float r6, float r7, float r8, float r9,
                                           float k, byte lowerBottom, byte lowerMiddle, byte lowerTop, byte middleBottom, byte middleTop, byte upperBottom, byte upperMiddle, byte upperTop)
        {
            string query="delete from t_title_trust_constants where i_title_id="+(int)id+" \n"+
                              "insert into t_title_trust_constants ([i_title_id], "+
                              "[f_W2], [f_W3], [f_W4], [f_W5], [f_W6], [f_W7], [f_W8], [f_W9], "+
                              "[f_BaseUserTrust], [f_MinorityQuorum], [f_UserCompetitionAmp], [f_PublisherCompetitionAmp], [i_Lambda], [i_BaseSessionTime], "+
                              "[f_S1], [f_S2], [f_S3], [f_S4], [f_S5], [f_S6], [f_S7], [f_S8], [f_S9], "+
                              "[bi_TotalSessions], [bi_TotalSessionDisconnects], [bi_TotalCompetitions], [bi_TotalCompetitionNoShows], "+
                              "[bi_SessionBase], [bi_SessionXboxCount], [bi_SessionSeconds], [bi_SessionFreeForAll], [i_TotalUsers], "+
                              "[f_R2], [f_R3], [f_R4], [f_R5], [f_R6], [f_R7], [f_R8], [f_R9], "+
                              "[f_K], [ti_lower_bottom], [ti_lower_mid], [ti_lower_top], [ti_mid_bottom], [ti_mid_top], [ti_upper_bottom], [ti_upper_mid], [ti_upper_top]) "+
                              "values ("+(int)id+", "+
                              w2+", "+w3+", "+w4+", "+w5+", "+w6+", "+w7+", "+w8+", "+w9+", "+
                              baseUserTrust+", "+minorityQuorum+", "+userCompAmp+", "+publisherCompAmp+", "+lambda+", "+sessionTime+", "+
                              s1+", "+s2+", "+s3+", "+s4+", "+s5+", "+s6+", "+s7+", "+s8+", "+s9+", "+
                              totalSessions+", "+sessionsDisconnect+", "+totalComp+", "+compNoShow+", "+
                              sessionBase+", "+sessionXboxCount+", "+sessionSeconds+", "+sessionFFA+", "+totalUsers+", "+
                              r2+", "+r3+", "+r4+", "+r5+", "+r6+", "+r7+", "+r8+", "+r9+", "+
                              k+", "+lowerBottom+", "+lowerMiddle+", "+lowerTop+", "+middleBottom+", "+middleTop+", "+upperBottom+", "+upperMiddle+", "+upperTop+")";

            UodbWS.ExecuteSQLNonQuery(query, null);
        }

        /// <summary>
        /// Removes all alt title IDs from a title.
        /// </summary>
        public void RemoveAllAlternateIDs()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_alternate_titleids where i_title_id="+(int)id, null);
        }
        /// <summary>
        /// Adds an alternate id to a title (or updates the existing title/region/media entry).  Each region and media can have its own set of alt IDs.  Or 0 means all.
        /// </summary>
        /// <param name="xbox1AltTitleId">Used only for xbox1, up to 4 alt IDs can be given.</param>
        /// <param name="xenonAltService">Used only for xenon and newer.  This is the service that will be remapped to the corresponding entry in xenonAltTitle.  Up to 4 can be given.</param>
        /// <param name="xenonAltTitle">Used only for xenon and newer.  This is the title mapped to a service in the corresponding entry in xenonAltService.  Up to 4 can be given.</param>
        /// <param name="liveTitleId">Who knows?  Just set it to 0 for the mainline case, since every entry in prod right now is 0.</param>
        public void AddAlternateID(uint regionID, uint mediaID, uint liveTitleId, uint []xbox1AltTitleId, uint []xenonAltService, uint []xenonAltTitle)
        {
            //make arrays exist, and verify sanity
            if (xbox1AltTitleId==null) xbox1AltTitleId=new uint[0];
            if (xenonAltService==null) xenonAltService=new uint[0];
            if (xenonAltTitle==null) xenonAltTitle=new uint[0];

            if (xbox1AltTitleId.Length>4) throw new System.Exception("xbox1AltTitleId may only have up to 4 entries.");
            if (xenonAltService.Length>4) throw new System.Exception("xenonAltService may only have up to 4 entries.");
            if (xenonAltTitle.Length>4) throw new System.Exception("xenonAltTitle may only have up to 4 entries.");
            if (xenonAltService.Length!=xenonAltTitle.Length) throw new System.Exception("xenonAltService.Length must match xenonAltTitle.Length");

            //insert
            string query="exec p_svc_set_alternate_titleids "+(int)id+", "+(int)regionID+", "+(int)mediaID+", "+liveTitleId;
            query+=", "+(xbox1AltTitleId.Length>=1?xbox1AltTitleId[0]:0);
            query+=", "+(xbox1AltTitleId.Length>=2?xbox1AltTitleId[1]:0);
            query+=", "+(xbox1AltTitleId.Length>=3?xbox1AltTitleId[2]:0);
            query+=", "+(xbox1AltTitleId.Length>=4?xbox1AltTitleId[3]:0);
            query+=", "+(xenonAltService.Length>=1?xenonAltService[0]:0);
            query+=", "+(xenonAltTitle.Length>=1?xenonAltTitle[0]:0);
            query+=", "+(xenonAltService.Length>=2?xenonAltService[1]:0);
            query+=", "+(xenonAltTitle.Length>=2?xenonAltTitle[1]:0);
            query+=", "+(xenonAltService.Length>=3?xenonAltService[2]:0);
            query+=", "+(xenonAltTitle.Length>=3?xenonAltTitle[2]:0);
            query+=", "+(xenonAltService.Length>=4?xenonAltService[3]:0);
            query+=", "+(xenonAltTitle.Length>=4?xenonAltTitle[3]:0);

            UodbWS.ExecuteSQLNonQuery(query, null);
        }

        /// <summary>
        /// Returns all privileges that the title grants.
        /// </summary>
        public byte[] GetAllPrivileges()
        {
            List<byte> privs=new List<byte>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                ws.Partition=WstCommand.AnyPartition;
                ws.CommandSql="select ti_privilege_id from t_title_privileges where i_title_id="+(int)id;

                using (WstDataReader myDataReader=ws.Execute())
                {
                    while (myDataReader.Read())
                    {
                        privs.Add((byte)myDataReader[0]);
                    }
                }
            }

            return privs.ToArray();
        }

        /// <summary>
        /// Removes all granted privileges from the title.
        /// </summary>
        public void RemoveAllPrivileges()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_title_privileges where i_title_id="+(int)id, null);
        }

        /// <summary>
        /// Adds a privilege granted by the title, if it does not already grant it.
        /// </summary>
        public void AddPrivilege (byte privilegeId)
        {
            AddPrivilege(privilegeId, 0);
        }

        /// <summary>
        /// Adds a privilege granted by the title for the specific tier, if it does not already grant it.
        /// </summary>
        public void AddPrivilege (byte privilegeId, int tier)
        {
            string query = @"
If not exists( Select null from t_title_privileges where i_title_id={0} and ti_privilege_id={1} and i_tier_id={2} ) Begin
  Insert into t_title_privileges (i_title_id, ti_privilege_id, i_tier_id) values ({0}, {1}, {2})
End
";
            query = String.Format(query, (int)id, (int)privilegeId, tier);

            UodbWS.ExecuteSQLNonQuery(query, null);
        }

        /// <summary>
        /// Returns all services that the title grants.
        /// </summary>
        public uint[] GetAllServices()
        {
            List<uint> servs=new List<uint>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                ws.Partition=WstCommand.AnyPartition;
                ws.CommandSql="select i_service_id from t_title_services where i_title_id="+(int)id;

                using (WstDataReader myDataReader=ws.Execute())
                {
                    while (myDataReader.Read())
                    {
                        servs.Add((uint)(int)myDataReader[0]);
                    }
                }
            }

            return servs.ToArray();
        }

        /// <summary>
        /// Removes all granted services from the title.
        /// </summary>
        public void RemoveAllServices()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_title_services where i_title_id="+(int)id, null);
        }

        /// <summary>
        /// Adds a service granted by the title, if it does not already grant it.
        /// </summary>
        public void AddService(uint serviceId)
        {
            string query="if (0=(select count(i_service_id) from t_title_services where i_title_id="+(int)id+" and i_service_id="+(int)serviceId+")) ";
            query+="begin insert into t_title_services (i_title_id, i_service_id) values ("+(int)id+", "+(int)serviceId+") end";
            UodbWS.ExecuteSQLNonQuery(query, null);
        }

        /// <summary>
        /// Returns all offers that the title provides.
        /// </summary>
        public ulong[] GetAllOffers()
        {
            List<ulong> offers=new List<ulong>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                ws.Partition=WstCommand.AnyPartition;
                ws.CommandSql="select bi_offer_id from t_title_offers where i_title_id="+(int)id;

                using (WstDataReader myDataReader=ws.Execute())
                {
                    while (myDataReader.Read())
                    {
                        offers.Add((ulong)(long)myDataReader[0]);
                    }
                }
            }

            return offers.ToArray();
        }

        /// <summary>
        /// Removes all allowed offers from the title.
        /// </summary>
        public void RemoveAllOffers()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_title_offers where i_title_id="+(int)id, null);
        }

        /// <summary>
        /// Adds an offer allowed by the title, if it does not already allowed for it.
        /// For xbox360 and PC, if the offer is not in this list for a title, any services and privileges and such will not be applied.
        /// For xbox1, this is not used.
        /// </summary>
        public void AddOffer(ulong offerId)
        {
            string query="if (0=(select count(bi_offer_id) from t_title_offers where i_title_id="+(int)id+" and bi_offer_id="+(long)offerId+")) ";
            query+="begin insert into t_title_offers (i_title_id, bi_offer_id) values ("+(int)id+", "+(long)offerId+") end";
            UodbWS.ExecuteSQLNonQuery(query, null);
        }

        /// <summary>
        /// Modifies the t_title_info table
        /// </summary>
        public void SetTitleInfo(byte consoleTypeId, bool fRequiresActivation)
        {
            string strRequiresActivation = fRequiresActivation ? "1" : "0";

            string query="if not exists (select null from t_title_info where i_title_id="+(int)id+" and ti_console_type_id="+(int)consoleTypeId+") ";
            query+="begin insert into t_title_info (i_title_id, ti_console_type_id, f_requires_activation) values ("+(int)id+", "+(int)consoleTypeId+", "+strRequiresActivation+") end ";
            query+="else begin update t_title_info set f_requires_activation="+strRequiresActivation+" where i_title_id="+(int)id+" and ti_console_type_id="+(int)consoleTypeId+" end ";
            UodbWS.ExecuteSQLNonQuery(query, null);
        }

        /// <summary>
        /// Contains the information from t_title_culture_details.
        /// </summary>
        public class CultureDetails
        {
            public int TitleId;
            public int CultureId;
            public string Name;
            public string SellText;
            public string Publisher;
            public string Developer;
            public string Genre;
            public DateTime ChangeTime;

            public string InsertColumns
            {
                get
                {
                    return "i_title_id, i_culture_id, vc_name, vc_sell_text, vc_publisher, vc_developer, vc_genre";
                }
            }

            public string InsertValues
            {
                get
                {
                    return string.Format("{0}, {1}, '{2}', '{3}', '{4}', '{5}', '{6}'", TitleId, CultureId,
                        ReplaceSQs(Name), ReplaceSQs(SellText), ReplaceSQs(Publisher), ReplaceSQs(Developer), ReplaceSQs(Genre));
                }
            }

            public string UpdateSet
            {
                get
                {
                    return string.Format("vc_name='{0}', vc_sell_text='{1}', vc_publisher='{2}', vc_developer='{3}', vc_genre='{4}'",
                        ReplaceSQs(Name), ReplaceSQs(SellText), ReplaceSQs(Publisher), ReplaceSQs(Developer), ReplaceSQs(Genre));
                }
            }

            private string ReplaceSQs (string s) { return (s == null ? "" : s.Replace("'", "''")); }
        }

        /// <summary>
        /// Gets the culture details for the specified culture.
        /// </summary>
        public CultureDetails GetTitleCultureDetails (uint cultureId)
        {
            string query = "Select * from t_title_culture_details where i_title_id = " + (int)id + " and i_culture_id = " + (int)cultureId;

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = query;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    if (myDataReader.Read())
                    {
                        CultureDetails ans = new CultureDetails();

                        ans.TitleId = myDataReader.GetInt32(myDataReader.GetOrdinal("i_title_id"));
                        ans.CultureId = myDataReader.GetInt32(myDataReader.GetOrdinal("i_culture_id"));
                        ans.Name = myDataReader.GetString(myDataReader.GetOrdinal("vc_name"));
                        ans.SellText = myDataReader.GetString(myDataReader.GetOrdinal("vc_sell_text"));
                        ans.Publisher = myDataReader.GetString(myDataReader.GetOrdinal("vc_publisher"));
                        ans.Developer = myDataReader.GetString(myDataReader.GetOrdinal("vc_developer"));
                        ans.Genre = myDataReader.GetString(myDataReader.GetOrdinal("vc_genre"));
                        ans.ChangeTime = myDataReader.GetDateTime(myDataReader.GetOrdinal("dt_change_datetime"));

                        return ans;
                    }
                    else
                    {
                        return null;
                    }
                }
            }
        }

        /// <summary>
        /// Sets the culture details for the specified culture.
        /// </summary>
        public void SetTitleCultureDetails (CultureDetails details)
        {
            if (details.TitleId != (int)id)
            {
                throw new ArgumentException("CultureDetails.TitleId does not match the Id of this TitleEditor.", "details");
            }

            string query = @"
If not exists (select null from t_title_culture_details where i_title_id = {0} and i_culture_id = {1}) begin
  Insert into t_title_culture_details ({2}) values ({3})
end else begin
  Update t_title_culture_details set {4} where i_title_id = {0} and i_culture_id = {1}
end
";
            query = string.Format(query, (int)id, details.CultureId, 
                details.InsertColumns, details.InsertValues, details.UpdateSet);

            UodbWS.ExecuteSQLNonQuery(query, null);
        }

        #endregion
    };
}
