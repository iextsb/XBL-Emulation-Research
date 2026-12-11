using System;
using System.Collections.Generic;
using System.Text;
using ServerTestFramework.STFTools.ConfigFiles;

namespace ServerTestFramework.STFTools
{
    public partial class XLASTFactory
    {
        private const string GAME_MODE_ID = "0x0000800B";

        public void AddGameModes(XboxLiveSubmissionProject xlast, int count)
        {
            for (int i = 0; i < count; i++)
            {
                AddGameMode(xlast);
            }
        }

        public void AddGameMode(XboxLiveSubmissionProject xlast, string name, ushort value, byte drawProbability)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            GameMode gameMode = new GameMode();
            gameMode.friendlyName = name;
            gameMode.stringId = AddString(xlast, name + " string");
            gameMode.value = value;
            gameMode.drawProbability = drawProbability;
            xlast.GameConfigProject.GameModes.Add(gameMode);
        }

        public void SetGameModeDefaultValue(XboxLiveSubmissionProject xlast, ushort defaultValue)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            xlast.GameConfigProject.GameModes.defaultValue = defaultValue;
        }

        private ushort AddGameMode(XboxLiveSubmissionProject xlast)
        {
            ushort value = (ushort)xlast.GameConfigProject.GameModes.Count;
            byte draw = (byte)_rnd.Next(0, 101);
            AddGameMode(xlast, "GameMode" + value.ToString("d3"), value, draw);
            return value;
        }

        private void CreateGameModes(XboxLiveSubmissionProject xlast)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            xlast.GameConfigProject.GameModes.clsid = GameModesCLSID;
            SetGameModeDefaultValue(xlast, AddGameMode(xlast));
        }
    }
}
