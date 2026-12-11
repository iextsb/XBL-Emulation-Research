using System;
using System.Collections.Generic;
using System.Text;
using ServerTestFramework.STFTools.ConfigFiles;

namespace ServerTestFramework.STFTools
{
    public enum XLASTPlatform
    {
        Xbox360 = 2,
        PC = 4
    }

    public enum XLASTGenre : uint
    {
        Other = 101,
        Action,             // 102
        Adventure,          // 103
        Compilations,       // 104
        Family,             // 105
        Fighting,           // 106
        Music = 108,        // 108
        Platform,           // 109
        Racing,             // 110
        RolePlaying,        // 111
        Shooter,            // 112
        Simulation,         // 113
        Sports,             // 114
        Strategy,           // 115
        DemoTitle=701       // Genre required for Demo titles
    }

    public enum XLASTArcadeGenre : uint
    {
        Arcade = 11600,     // This one is required for all Arcade titles
        ActionArcade,       // 11601
        CardAndBoard,       // 11602
        CoinOpClassics,     // 11603
        PuzzleAndWord,      // 11604
        BarSports,          // 11605
        StrategyAndSims,    // 11606
        ConsoleClassics,    // 11607
        GameShows,          // 11608
        FamilyGames,        // 11609
        Trivia,             // 11610
        SportsGames,        // 11611
        PartyGames,         // 11612
        RacingGames,        // 11613
        RolePlayingGames,   // 11614
        CameraEnabled       // 11615
    }

    public enum XLASTFeature : uint
    {
        Camera = 1,
        CoOp,
        CustomSoundtrack,
        Dolby51,
        HardDriveEnhanced,
        HardDriveRequired,
        LiveAware,
        LiveClans,
        LiveCoOp,
        LiveDownloads,
        LiveFriends,
        LiveMessaging,
        LiveMultiplayer,
        LiveScoreboard,
        LiveServiceProxy,
        LiveStats,
        LiveTournaments,
        LiveVoice,
        LiveVoiceMessaging,
        MemoryUnit,
        MultiplayerVersus,
        Peripherals,
        PremiumOffers,
        SystemLink,
        UserCreatableContent,
        Xbox2Support,
        XboxSupport
    }

    public enum XLASTRating : uint
    {
        ESRB_EC = 1,
        ESRB_E,
        ESRB_E10,
        ESRB_T,
        ESRB_M,
        ESRB_AO,
        ESRB_RP,
        PEGI_3 = 11,
        PEGI_7,
        PEGI_12,
        PEGI_16,
        PEGI_18,
        PEGIFinland_3 = 21,
        PEGIFinland_7,
        PEGIFinland_12,
        PEGIFinland_16,
        PEGIFinland_18,
        PEGIPortugal_4 = 31,
        PEGIPortugal_6,
        PEGIPortugal_12,
        PEGIPortugal_16,
        PEGIPortugal_18,
        PEGIBBFC_3 = 41,
        PEGIBBFC_U,
        PEGIBBFC_7,
        PEGIBBFC_PG,
        PEGIBBFC_12,
        PEGIBBFC_15,
        PEGIBBFC_16,
        PEGIBBFC_18,
        CERO_AllAges = 51,
        CERO_12,
        CERO_15,
        CERO_17,
        CERO_Standard,
        CERO_18,
        USK_All = 61,
        USK_6,
        USK_12,
        USK_16,
        USK_NoYouth,
        OFLCAus_G = 71,
        OFLCAus_G8,
        OFLCAus_M15,
        OFLCAus_MA15,
        OFLCAus_RC,
        OFLCNZ_G = 81,
        OFLCNZ_G8,
        OFLCNZ_M15,
        OFLCNZ_MA15,
        OFLCNZ_RC,
        KMRB_All = 91,
        KMRB_12,
        KMRB_15,
        KMRB_18,
        Brazil_All = 101,
        Brazil_12,
        Brazil_14,
        Brazil_16,
        Brazil_18,
        FPB_All = 111,
        FPB_PG,
        FPB_10,
        FPB_13,
        FPB_16,
        FPB_18
    }

    public enum XLASTRatingSystem : uint
    {
        ESRB = 0,
        PEGI,
        PEGIFinland,
        PEGIPortugal,
        PEGIBBFC,
        CERO,
        USK,
        OFLCAustralia,
        OFLCNewZealand,
        KMRB,
        Brazil,
        FPB
    }

    public partial class XLASTFactory
    {
        public void SetPlatform(XboxLiveSubmissionProject xlast, XLASTPlatform platform)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            Platform newPlatform = new Platform();
            newPlatform.name = Enum.GetName(typeof(XLASTPlatform), platform);
            newPlatform.id = (uint)platform;

            if (!xlast.GameConfigProject.ProductInformation.PlatformCollection.Contains(newPlatform))
            {
                xlast.GameConfigProject.ProductInformation.PlatformCollection.Add(newPlatform);
            }
        }

        public void AddGenre(XboxLiveSubmissionProject xlast, XLASTGenre genre)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            Genre newGenre = new Genre();
            newGenre.genreId = (uint)genre * 1000000;

            // Only add the Genre if it doesn't already exist
            if (!ContainsGenre(xlast.GameConfigProject.ProductInformation.GenreCollection, newGenre.genreId))
            {
                xlast.GameConfigProject.ProductInformation.GenreCollection.Add(newGenre);
            }
        }

        public void AddArcadeGenre(XboxLiveSubmissionProject xlast, XLASTArcadeGenre arcadeGenre)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            Genre newGenre = new Genre();
            newGenre.genreId = (uint)arcadeGenre * 10000;

            // Only add the Genre if it doesn't already exist
            if (!ContainsGenre(xlast.GameConfigProject.ProductInformation.GenreCollection, newGenre.genreId))
            {
                xlast.GameConfigProject.ProductInformation.GenreCollection.Add(newGenre);
            }
        }

        public void AddRating(XboxLiveSubmissionProject xlast, XLASTRating rating)
        {
            AddRating(xlast, rating, 0, null);
        }

        public void AddRating(XboxLiveSubmissionProject xlast, XLASTRating rating, uint imageId, string description)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            uint ratingSystem = (uint)((uint)rating / 10);
            Rating newRating = new Rating();
            newRating.ratingSystemId = ratingSystem;
            newRating.ratingId = (uint)rating;
            newRating.Description = description;
            newRating.imageId = imageId;
            if (!ContainsRating(xlast.GameConfigProject.ProductInformation.RatingCollection, newRating))
            {
                xlast.GameConfigProject.ProductInformation.RatingCollection.Add(newRating);
            }
        }

        public void AddAllRatings(XboxLiveSubmissionProject xlast)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            // Add one of each rating system
            uint[] systems = (uint[])Enum.GetValues(typeof(XLASTRatingSystem));
            foreach (uint sys in systems)
            {
                AddRating(xlast, GetRandomRating((XLASTRatingSystem)sys));
            }
        }

        public void AddFeature(XboxLiveSubmissionProject xlast, XLASTFeature feature)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            Feature newFeature = new Feature();
            newFeature.name = Enum.GetName(typeof(XLASTFeature), feature);
            newFeature.enabled = true;
            if (!ContainsFeature(xlast.GameConfigProject.ProductInformation.FeatureCollection, newFeature))
            {
                xlast.GameConfigProject.ProductInformation.FeatureCollection.Add(newFeature);
            }
        }

        public void AddFeatures(XboxLiveSubmissionProject xlast, int count)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            for (int i = 0; i < count; i++)
            {
                AddFeature(xlast, (XLASTFeature)_rnd.Next((int)XLASTFeature.Camera, (int)XLASTFeature.XboxSupport + 1));
            }
        }

        public void AddProductInformation(XboxLiveSubmissionProject xlast)
        {
            int i;
            int count;

            if (xlast.GameConfigProject.titleType == (uint)XLASTTitleType.ArcadeTitle)
            {
                string desc;
                uint imageId;

                // Genres
                count = _rnd.Next(1, 8);
                for (i = 0; i < count; i++)
                {
                    AddArcadeGenre(xlast, GetRandomArcadeGenre());
                }

                // Ratings
                count = _rnd.Next(1, 11);
                for (i = 0; i < count; i++)
                {
                    if (_rnd.Next(1, 101) > 50)
                    {
                        desc = _rnd.GenerateUnicodeString(10, 128, false);
                    }
                    else
                    {
                        desc = "";
                    }
                    imageId = (uint)_rnd.Next(0, xlast.GameConfigProject.Images.Count);
                    AddRating(xlast, GetRandomRating(GetRandomRatingSystem()), imageId, desc);
                }
            }
            else
            {
                // Genres
                if (xlast.GameConfigProject.titleType != (uint)XLASTTitleType.DemoTitle)
                {
                    count = _rnd.Next(1, 8);
                    for (i = 0; i < count; i++)
                    {
                        AddGenre(xlast, GetRandomGenre());
                    }
                }

                // Ratings
                count = _rnd.Next(1, 21);
                for (i = 0; i < count; i++)
                {
                    AddRating(xlast, GetRandomRating(GetRandomRatingSystem()));
                }
            }

            // Features
            count = _rnd.Next(1, 14);
            AddFeatures(xlast, count);
        }

        private void CreateProductInformation(XboxLiveSubmissionProject xlast)
        {
            if (xlast == null)
                throw new ArgumentNullException("xlast");

            xlast.GameConfigProject.ProductInformation.developerStringId = AddString(xlast, "Developer String");
            xlast.GameConfigProject.ProductInformation.publisherStringId = AddString(xlast, "Publisher String");
            xlast.GameConfigProject.ProductInformation.sellTextStringId = AddString(xlast, "SellText String");
            xlast.GameConfigProject.ProductInformation.genreTextStringId = AddString(xlast, "Genre String");
            xlast.GameConfigProject.ProductInformation.offlinePlayersMax = 0;
            xlast.GameConfigProject.ProductInformation.livePlayersMax = 0;
            xlast.GameConfigProject.ProductInformation.systemLinkPlayersMax = 0;
            SetPlatform(xlast, XLASTPlatform.Xbox360);

            switch (xlast.GameConfigProject.titleType)
            {
                case (uint)XLASTTitleType.ArcadeTitle:
                    xlast.GameConfigProject.ProductInformation.arcadeDescriptionStringId = AddString(xlast, "Arcade Description String");
                    AddArcadeGenre(xlast, XLASTArcadeGenre.Arcade);
                    AddArcadeGenre(xlast, GetRandomArcadeGenre());
                    break;
                case (uint)XLASTTitleType.FullGame:
                    AddGenre(xlast, GetRandomGenre());
                    break;
                case (uint)XLASTTitleType.DemoTitle:
                    AddGenre(xlast, XLASTGenre.DemoTitle);
                    break;
                case (uint)XLASTTitleType.SystemTitle:
                    break;
            }
        }

        private XLASTGenre GetRandomGenre()
        {
            int val;

            do
            {
                val = _rnd.Next((int)XLASTGenre.Other, (int)XLASTGenre.Strategy + 1);
            } while (val == 107);

            return (XLASTGenre)val;
        }

        private XLASTArcadeGenre GetRandomArcadeGenre()
        {
            return (XLASTArcadeGenre)_rnd.Next((int)XLASTArcadeGenre.ActionArcade, (int)XLASTArcadeGenre.CameraEnabled + 1);
        }

        private XLASTRating GetRandomRating(XLASTRatingSystem ratingSystem)
        {
            int rating;
            int upperBound = 1;

            switch (ratingSystem)
            {
                case XLASTRatingSystem.PEGI:
                case XLASTRatingSystem.PEGIFinland:
                case XLASTRatingSystem.PEGIPortugal:
                case XLASTRatingSystem.USK:
                case XLASTRatingSystem.OFLCAustralia:
                case XLASTRatingSystem.OFLCNewZealand:
                case XLASTRatingSystem.Brazil:
                    upperBound = 6;
                    break;
                case XLASTRatingSystem.CERO:
                case XLASTRatingSystem.FPB:
                    upperBound = 7;
                    break;
                case XLASTRatingSystem.ESRB:
                    upperBound = 8;
                    break;
                case XLASTRatingSystem.PEGIBBFC:
                    upperBound = 9;
                    break;
            }
            rating = _rnd.Next(1, upperBound);
            return (XLASTRating)(((int)ratingSystem * 10) + rating);
        }

        private XLASTRatingSystem GetRandomRatingSystem()
        {
            return (XLASTRatingSystem)_rnd.Next((int)XLASTRatingSystem.ESRB, (int)XLASTRatingSystem.FPB + 1);
        }

        private bool ContainsGenre(GenreCollection genres, uint genreId)
        {
            foreach (Genre g in genres)
            {
                if (g.genreId == genreId)
                    return true;
            }
            return false;
        }

        private bool ContainsRating(RatingCollection ratings, Rating rating)
        {
            foreach (Rating r in ratings)
            {
                if (r.ratingSystemId == rating.ratingSystemId)
                    return true;
            }
            return false;
        }

        private bool ContainsFeature(FeatureCollection features, Feature feature)
        {
            foreach (Feature f in features)
            {
                if (String.Compare(f.name, feature.name, true) == 0)
                    return true;
            }
            return false;
        }
    }
}
