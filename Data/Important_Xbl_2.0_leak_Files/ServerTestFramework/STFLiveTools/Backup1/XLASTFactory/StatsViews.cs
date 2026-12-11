using System;
using System.Collections.Generic;
using System.Text;
using ServerTestFramework.STFTools.ConfigFiles;

namespace ServerTestFramework.STFTools
{
    public partial class XLASTFactory
    {
        // This gets set to a single string ID for the required rating column in all leaderboards.
        private ushort _ratingColumnStringId = 0;

        public uint AddStatsView(XboxLiveSubmissionProject xlast, resetType reset, ushort entryExpiration, ushort maxAttachments, bool hidden, bool arbitrated, bool top100)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            if (null == xlast.GameConfigProject.StatsViews.clsid)
            {
                CreateStatsViews(xlast);
            }

            StatsView newView = new StatsView();
            newView.clsid = StatsViewCLSID;
            newView.resetType = reset;
            newView.entryExpiration = entryExpiration;
            newView.maxAttachments = maxAttachments;
            newView.hidden = hidden;
            newView.arbitrated = arbitrated;
            newView.onlineOnly = false;
            newView.topEntries = top100 ? 100 : uint.MaxValue;
            newView.id = xlast.GameConfigProject.StatsViews.nextViewId;
            newView.friendlyName = String.Format("StatsView{0:d03}", newView.id);
            newView.viewType = "Leaderboard";
            newView.stringId = AddString(xlast, String.Format("{0} Name", newView.friendlyName));
            xlast.GameConfigProject.StatsViews.Add(newView);
            xlast.GameConfigProject.StatsViews.nextViewId++;

            // Every leaderboard must have a Rank column, a Gamer Name column and a Rating column
            AddStatsViewColumn(newView, "0x10008001", type.Last, false, false, (ushort)XLASTDefaultString.X_STRINGID_RANKCOL, 65535);
            AddStatsViewColumn(newView, "0x40008002", type.Last, false, false, (ushort)XLASTDefaultString.X_STRINGID_GAMERNAMECOL, 65533);
            AddStatsViewColumn(newView, "0x" + RATING_PROPERTY_ID.ToString("X8"), type.Last, false, true, _ratingColumnStringId, 65534);

            // If this is an Arcade title, add another column to be the one required Arcade Leaderboard column
            if (xlast.GameConfigProject.titleType == (uint)XLASTTitleType.ArcadeTitle)
            {
                string propertyId = AddProperty(xlast, XLASTPropertyType.Integer);
                ushort arcadeStringId = AddString(xlast, "Arcade Leaderboard Column");
                AddStatsViewColumn(FindStatsView(xlast, newView.id), propertyId, type.Last, false, false, arcadeStringId,
                    GetNextAttributeId(newView.Columns.FieldCollection), true, ArcadeLeaderboardSortType.Ascending, arcadeStringId);
            }

            return newView.id;
        }

        /// <summary>
        /// Adds a Context field to a StatsView (leaderboard)
        /// </summary>
        /// <param name="xlast">The xlast file object.</param>
        /// <param name="viewId">The ID of the StatView to which the column will be added.</param>
        /// <param name="contextId">The ID of the existing Context to use.</param>
        /// <param name="hidden">Flag indicating whether this column is hidden.</param>
        public void AddStatsViewColumn(XboxLiveSubmissionProject xlast, uint viewId, string contextId, bool hidden)
        {
            StatsView statsView = FindStatsView(xlast, viewId);
            if (statsView == null)
            {
                throw new StfException("Unable to find a StatsView with the id {0}", viewId);
            }

            ViewFieldType newField = new ViewFieldType();
            newField.ordinal = (ushort)statsView.Columns.FieldCollection.Count;
            newField.friendlyName = String.Format("StatsViewColumn{0:d03}", newField.ordinal);
            newField.stringId = AddString(xlast, newField.friendlyName + " Name");
            newField.hidden = hidden;
            newField.Context.id = UInt32.Parse(contextId.Substring(2), System.Globalization.NumberStyles.HexNumber);
            newField.attributeId = GetNextAttributeId(statsView.Columns.FieldCollection);

            statsView.Columns.FieldCollection.Add(newField);
        }

        /// <summary>
        /// Adds a Property field to a StatsView (leaderboard)
        /// </summary>
        /// <param name="xlast">The xlast file object.</param>
        /// <param name="viewId">The ID of the StatView to which the Property will be added.</param>
        /// <param name="propertyId">The ID of the existing Property to use.</param>
        /// <param name="aggregationType">The aggregation type to use for this column.</param>
        /// <param name="hidden">A flag indicating whether this column is hidden.</param>
        /// <param name="rank">A flag indicating whether this column is used for ranking.</param>
        public void AddStatsViewColumn(XboxLiveSubmissionProject xlast, uint viewId, string propertyId, type aggregationType, bool hidden, bool rank)
        {
            StatsView statsView = FindStatsView(xlast, viewId);
            if (statsView == null)
            {
                throw new StfException("Unable to find a StatsView with the id {0}", viewId);
            }

            ushort stringId = AddString(xlast, String.Format("StatsViewColumn{0:d03}", statsView.Columns.FieldCollection.Count));
            ushort attributeId = rank ? (ushort)65534 : GetNextAttributeId(statsView.Columns.FieldCollection);
            AddStatsViewColumn(statsView, propertyId, aggregationType, hidden, rank, stringId, attributeId);
        }

        /// <summary>
        /// Adds a number of StatsViews to an XLAST file.
        /// </summary>
        /// <param name="xlast">An XLAST file object.</param>
        /// <param name="count">The number of StatsViews to add to the XLAST file object.</param>
        public void AddStatsViews(XboxLiveSubmissionProject xlast, uint count)
        {
            int reset;
            ushort entryExpiration;
            ushort maxAttachments;
            bool hidden;
            bool arbitrated;
            bool top100;
            int columnCount;
            uint viewId;

            for (int i = 0; i < count; i++)
            {
                reset = _rnd.Next((int)resetType.Weekly, (int)resetType.Never + 1);
                entryExpiration = (ushort)_rnd.Next(0, ((int)ushort.MaxValue) + 1);
                maxAttachments = (ushort)_rnd.Next(0, ((int)ushort.MaxValue) + 1);
                hidden = (_rnd.Next(1, 101) > 90);          // 10% chance of being hidden
                arbitrated = (_rnd.Next(1, 101) > 60);      // 40% chance of being arbitrated
                top100 = (_rnd.Next(1, 101) > 50);          // 50% chance of being Top 100
                columnCount = _rnd.Next(0, 11);

                viewId = AddStatsView(xlast, (resetType)reset, entryExpiration, maxAttachments, hidden, arbitrated, top100);
                AddStatsViewColumns(xlast, viewId, columnCount);
            }
        }

        /// <summary>
        /// Adds a number of columns to a specified StatsView.
        /// </summary>
        /// <param name="xlast">An XLAST file object.</param>
        /// <param name="viewId">The ID os the StatsView to which the columns will be added.</param>
        /// <param name="count">The number of columns to add.</param>
        public void AddStatsViewColumns(XboxLiveSubmissionProject xlast, uint viewId, int count)
        {
            PropertyCollection properties = FindAvailableProperties(xlast);
            ContextCollection contexts = FindAvailableContexts(xlast);
            bool hidden = (_rnd.Next(1, 101) > 90);
            int index;

            // If there are no Contexts available for use, add some
            if (contexts.Count == 0)
            {
                AddContexts(xlast, 3, 4);
                contexts = FindAvailableContexts(xlast);
            }

            // If there are no Properties available for use, add some
            if (properties.Count == 0)
            {
                AddProperties(xlast, 5);
                properties = FindAvailableProperties(xlast);
            }

            for (int i = 0; i < count; i++)
            {
                if (_rnd.Next(1, 101) > 50)
                {
                    // Create a Context column
                    index = _rnd.Next(0, contexts.Count);
                    AddStatsViewColumn(xlast, viewId, contexts[index].id, hidden);
                }
                else
                {
                    // Create a Property column
                    index = _rnd.Next(0, properties.Count);
                    type aggregationType = (type)_rnd.Next((int)type.Min, (int)type.Last + 1);
                    AddStatsViewColumn(xlast, viewId, properties[index].id, aggregationType, hidden, false);
                }
            }
        }

        // Since every new leaderboard requires two well-known columns, this is provided to specify
        // the correct string ID and attribute ID for the columns.
        private void AddStatsViewColumn(
            StatsView statsView,
            string propertyId,
            type aggregationType,
            bool hidden,
            bool rank,
            ushort stringId,
            ushort attributeId)
        {
            AddStatsViewColumn(statsView, propertyId, aggregationType, hidden, rank, stringId, attributeId, false, ArcadeLeaderboardSortType.Ascending, 0);
        }
        
        private void AddStatsViewColumn(
            StatsView statsView,
            string propertyId,
            type aggregationType,
            bool hidden,
            bool rank,
            ushort stringId,
            ushort attributeId,
            bool arcadeLeaderboard,
            ArcadeLeaderboardSortType arcadeSort,
            ushort arcadeStringId)
        {
            ViewFieldType newField = new ViewFieldType();
            newField.ordinal = (ushort)statsView.Columns.FieldCollection.Count;
            newField.friendlyName = String.Format("StatsViewColumn{0:d03}", newField.ordinal);
            newField.stringId = stringId;
            newField.hidden = hidden;
            newField.Property.id = propertyId;
            newField.Property.Aggregation.type = aggregationType;
            newField.attributeId = attributeId;
            if (arcadeLeaderboard)
            {
                newField.arcadeLeaderboard = arcadeLeaderboard;
                newField.arcadeSort = arcadeSort;
                newField.arcadeStringId = arcadeStringId;
            }

            statsView.Columns.FieldCollection.Add(newField);
        }

        private void CreateStatsViews(XboxLiveSubmissionProject xlast)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            xlast.GameConfigProject.StatsViews.clsid = StatsViewsCLSID;
            xlast.GameConfigProject.StatsViews.nextViewId = 1;

            // Add a string for the required Rating column
            _ratingColumnStringId = AddString(xlast, "RatingColumn_NAME", "Rating");

            // Arcade titles are the only ones that require a leaderboard
            if (xlast.GameConfigProject.titleType == (uint)XLASTTitleType.ArcadeTitle)
            {
                AddStatsViews(xlast, 1);
            }
        }

        private StatsView FindStatsView(XboxLiveSubmissionProject xlast, uint viewId)
        {
            foreach (StatsView view in xlast.GameConfigProject.StatsViews.StatsViewCollection)
            {
                if (view.id == viewId)
                    return view;
            }
            return null;
        }

        private ushort GetNextAttributeId(ViewFieldTypeCollection fields)
        {
            ushort attributeId = 0;
            foreach (ViewFieldType field in fields)
            {
                if ((short)field.attributeId > 0)
                    attributeId = field.attributeId;
            }
            return ++attributeId;
        }

        private ContextCollection FindAvailableContexts(XboxLiveSubmissionProject xlast)
        {
            ContextCollection contexts = new ContextCollection();

            // Walk the list of Contexts to find ones available to be leaderboard columns
            foreach (Context ctx in xlast.GameConfigProject.Contexts.ContextCollection)
            {
                uint id = UInt32.Parse(ctx.id.Substring(2), System.Globalization.NumberStyles.HexNumber);
                if ((id & 0x0000F000) == 0)
                {
                    contexts.Add(ctx);
                }
            }

            return contexts;
        }

        private PropertyCollection FindAvailableProperties(XboxLiveSubmissionProject xlast)
        {
            PropertyCollection properties = new PropertyCollection();

            // Walk the list of properties to find ones available to be leaderboard columns
            foreach (Property property in xlast.GameConfigProject.Properties.PropertyCollection)
            {
                uint id = UInt32.Parse(property.id.Substring(2), System.Globalization.NumberStyles.HexNumber);
                XLASTPropertyType type = (XLASTPropertyType)(id >> 28);
                id = id & 0x0000FFFF;
                if (id < 0x8000 && type != XLASTPropertyType.Float && type != XLASTPropertyType.DateTime)
                {
                    properties.Add(property);
                }
            }

            return properties;
        }
    }
}
