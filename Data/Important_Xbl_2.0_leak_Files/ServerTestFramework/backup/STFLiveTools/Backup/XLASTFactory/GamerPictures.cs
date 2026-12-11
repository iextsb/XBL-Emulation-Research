using System;
using System.Collections.Generic;
using System.Text;
using ServerTestFramework.STFTools.ConfigFiles;

namespace ServerTestFramework.STFTools
{
    public partial class XLASTFactory
    {
        private const uint GAMERPIC_SMALL = 0x00010000;
        private const uint GAMERPIC_LARGE = 0x00020000;

        public void AddGamerPicture(XboxLiveSubmissionProject xlast, string smallImage, string largeImage)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            // Make sure the CLSID is set
            if (null == xlast.GameConfigProject.GamerPictures.clsid)
            {
                CreateGamerPictures(xlast);
            }

            Picture gamerPic = new Picture();
            Picture largePic = new Picture();
            uint imageId;

            // Gamer pictures start at ID 2 (for some reason)
            gamerPic.id = (uint)xlast.GameConfigProject.GamerPictures.Count + 2;
            gamerPic.friendlyName = "GamerPic" + (xlast.GameConfigProject.GamerPictures.Count + 2).ToString("d3");

            // Each Gamer Picture consists of two images - small and large
            imageId = GAMERPIC_SMALL | gamerPic.id;
            AddImage(xlast, smallImage, imageId, gamerPic.friendlyName + "_SMALL");

            imageId = GAMERPIC_LARGE | gamerPic.id;
            AddImage(xlast, largeImage, imageId, gamerPic.friendlyName + "_LARGE");

            // Finally add the GamerPic element
            xlast.GameConfigProject.GamerPictures.Add(gamerPic);
        }

        private void CreateGamerPictures(XboxLiveSubmissionProject xlast)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            xlast.GameConfigProject.GamerPictures.clsid = GamerPicturesCLSID;
        }
    }
}
