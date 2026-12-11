using System;
using System.Collections.Generic;
using System.Text;
using ServerTestFramework.STFTools.ConfigFiles;

namespace ServerTestFramework.STFTools
{
    public partial class XLASTFactory
    {
        public void AddMatchAttribute(XboxLiveSubmissionProject xlast, uint attributeId)
        {
            AddMatchAttribute(xlast, "0x" + attributeId.ToString("X8"));
        }

        public void AddMatchAttribute(XboxLiveSubmissionProject xlast, string attributeId)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            if (null == xlast.GameConfigProject.Matchmaking.clsid)
            {
                CreateMatchmaking(xlast);
            }

            ServerTestFramework.STFTools.ConfigFiles.Attribute newAttrib = new ServerTestFramework.STFTools.ConfigFiles.Attribute();
            newAttrib.id = attributeId;
            xlast.GameConfigProject.Matchmaking.Schema.Add(newAttrib);
        }

        public void AddMatchConstant(XboxLiveSubmissionProject xlast, int value)
        {
            AddMatchConstant(xlast, XLASTPropertyType.Integer, value.ToString());
        }

        public void AddMatchConstant(XboxLiveSubmissionProject xlast, long value)
        {
            AddMatchConstant(xlast, XLASTPropertyType.LongInteger, value.ToString());
        }

        public void AddMatchConstant(XboxLiveSubmissionProject xlast, float value)
        {
            AddMatchConstant(xlast, XLASTPropertyType.Float, value.ToString("f6"));
        }

        public void AddMatchConstant(XboxLiveSubmissionProject xlast, double value)
        {
            AddMatchConstant(xlast, XLASTPropertyType.LongFloat, value.ToString("f6"));
        }

        public void AddMatchConstant(XboxLiveSubmissionProject xlast, DateTime value)
        {
            AddMatchConstant(xlast, XLASTPropertyType.DateTime, value.ToShortDateString());
        }

        private void AddMatchConstant(XboxLiveSubmissionProject xlast, XLASTPropertyType type, string value)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            if (null == xlast.GameConfigProject.Matchmaking.clsid)
            {
                CreateMatchmaking(xlast);
            }

            Constant newConst = new Constant();
            newConst.id = String.Format("0x{0}500{1}", (uint)type, xlast.GameConfigProject.Matchmaking.Constants.nextId.ToString("d04"));
            newConst.value = value;
            newConst.name = String.Format("MatchConstant{0:d03}", xlast.GameConfigProject.Matchmaking.Constants.nextId + 1);
            xlast.GameConfigProject.Matchmaking.Constants.Add(newConst);
            xlast.GameConfigProject.Matchmaking.Constants.nextId++;
        }

        public uint AddMatchQuery(XboxLiveSubmissionProject xlast, ushort maxResults, type2 queryType, bool qosProbe)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            if (null == xlast.GameConfigProject.Matchmaking.clsid)
            {
                CreateMatchmaking(xlast);
            }

            Query newQuery = new Query();
            newQuery.clsid = QueryCLSID;
            // The Query element is weird: the nextId attribute actually bahaves more like a maxId value.
            // Because of this, we need to use the collection count as the id.
            newQuery.id = (uint)xlast.GameConfigProject.Matchmaking.Queries.QueryCollection.Count;
            newQuery.groupBy = "0xFFFFFFFF";
            newQuery.friendlyName = String.Format("MatchQuery{0:d03}", newQuery.id + 1);
            newQuery.maxResults = maxResults;
            newQuery.type = queryType;
            newQuery.qosProbe = qosProbe;

            xlast.GameConfigProject.Matchmaking.Queries.QueryCollection.Add(newQuery);
            xlast.GameConfigProject.Matchmaking.Queries.nextId = newQuery.id;
            
            // Every query requires Game Type and Game Mode return values
            AddMatchQueryReturnValue(xlast, newQuery.id, GAME_TYPE_CONTEXT_ID, type234.Normal);
            AddMatchQueryReturnValue(xlast, newQuery.id, GAME_MODE_ID, type234.Normal);

            return newQuery.id;
        }

        public void AddMatchQueryReturnValue(XboxLiveSubmissionProject xlast, uint queryId, string id, type234 returnType)
        {
            Query query = FindQuery(xlast, queryId);
            if (query == null)
            {
                throw new StfException("Query id {0} doesn't exist in the XLAST file.", queryId);
            }

            Return newReturn = new Return();
            newReturn.id = id;
            newReturn.type = returnType;
            newReturn.ordinal = (ushort)query.Returns.Count;
            query.Returns.Add(newReturn);
        }

        public void AddMatchQueryParameter(XboxLiveSubmissionProject xlast, uint queryId, string id)
        {
        }

        private void CreateMatchmaking(XboxLiveSubmissionProject xlast)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            xlast.GameConfigProject.Matchmaking.clsid = MatchmakingCLSID;
            xlast.GameConfigProject.Matchmaking.Constants.clsid = ConstantsCLSID;
            xlast.GameConfigProject.Matchmaking.Constants.nextId = 0;
            xlast.GameConfigProject.Matchmaking.Schema.clsid = SchemaCLSID;
            AddMatchAttribute(xlast, GAME_TYPE_CONTEXT_ID);
            AddMatchAttribute(xlast, GAME_MODE_ID);
            AddMatchAttribute(xlast, GAMER_ZONE_PROPERTY_ID);
            AddMatchAttribute(xlast, GAMER_COUNTRY_PROPERTY_ID);
            AddMatchAttribute(xlast, LANGUAGE_PROPERTY_ID);
            AddMatchAttribute(xlast, GAMER_RATING_PROPERTY_ID);
            AddMatchAttribute(xlast, GAMER_MU_PROPERTY_ID);
            AddMatchAttribute(xlast, GAMER_SIGMA_PROPERTY_ID);
            AddMatchAttribute(xlast, GAMER_PUID_PROPERTY_ID);
            AddMatchAttribute(xlast, AFFILIATE_VALUE_PROPERTY_ID);
            AddMatchAttribute(xlast, GAMER_HOSTNAME_PROPERTY_ID);
            AddMatchAttribute(xlast, PLATFORM_TYPE_PROPERTY_ID);
            AddMatchAttribute(xlast, PLATFORM_LOCK_PROPERTY_ID);
            xlast.GameConfigProject.Matchmaking.Queries.clsid = QueriesCLSID;
            xlast.GameConfigProject.Matchmaking.Queries.nextId = 0;
        }

        private Query FindQuery(XboxLiveSubmissionProject xlast, uint queryId)
        {
            foreach (Query query in xlast.GameConfigProject.Matchmaking.Queries.QueryCollection)
            {
                if (query.id == queryId)
                    return query;
            }

            return null;
        }
    }
}
