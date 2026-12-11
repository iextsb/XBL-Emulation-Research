using System;
using System.Collections.Generic;
using System.Text;
using ServerTestFramework.STFTools.ConfigFiles;

namespace ServerTestFramework.STFTools
{
    public partial class XLASTFactory
    {
        public uint AddImage(XboxLiveSubmissionProject xlast, string imagePath)
        {
            uint id = GetNextImageId(xlast);
            AddImage(xlast, imagePath, id, "Image" + id.ToString("d3"));
            return id;
        }

        public uint AddImage(XboxLiveSubmissionProject xlast, string imagePath, string name)
        {
            uint id = GetNextImageId(xlast);
            AddImage(xlast, imagePath, id, name);
            return id;
        }

        private void AddImage(XboxLiveSubmissionProject xlast, string imagePath, uint id, string friendlyName)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            Image newImage = new Image();
            newImage.Path = imagePath;
            newImage.id = id;
            newImage.friendlyName = friendlyName;
            xlast.GameConfigProject.Images.Add(newImage);
        }

        private void CreateImages(XboxLiveSubmissionProject xlast)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            xlast.GameConfigProject.Images.clsid = ImagesCLSID;
            AddImage(xlast, "GameImage.png", 32768, "X_IMAGEID_GAME");
            AddImage(xlast, "GameMarketplaceImage.png", 32772, "X_IMAGEID_GAME_MARKETPLACE");
        }

        private uint GetNextImageId(XboxLiveSubmissionProject xlast)
        {
            uint id = 0;
            foreach (Image img in xlast.GameConfigProject.Images.ImageCollection)
            {
                if (img.id < 32768)
                    id = Math.Max(id, img.id);
            }

            return id + 1;
        }
    }
}
