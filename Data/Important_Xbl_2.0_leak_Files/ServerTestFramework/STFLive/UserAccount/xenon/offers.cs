using System;
using ServerTestFramework.Database;
using System.Collections;
using System.Data;
using System.Data.SqlClient;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Billing
{
    public class Offers
    {
        public enum BaseOffers
        {
            SilverFreeTrial,
            GoldMigration,
            GoldSignup,
            GoldCC1Month,
            GoldCC3Month,
            GoldCC1Year,
            GoldCC1YearDiscount,
            GoldPP1Month,
            GoldPP3Month,
            GoldPP1Year,
            GoldPP13Month,
            GamertagChange,
			FreeGamertagChange,
			ZuneFreeGamertagChange,
			GFWLFreeGamertagChange,
            ZuneGamertagChange,
            GoldWH1Month,
            GoldWH1Year,
            GoldBobo,
            FamilyGoldCC1Year,
            FamilyGoldPP1Year
        };

        public static Guid GetLiveSubCatalogOfferGuid(BaseOffers offer)
        {
            Guid offerGuid;
            switch (offer)
            {
                case BaseOffers.FamilyGoldCC1Year: 
                    offerGuid = new Guid("8000004A-0000-4000-8000-0000FFFE07D1");
                    break;
                case BaseOffers.FamilyGoldPP1Year: 
                    offerGuid = new Guid("8000005A-0000-4000-8000-0000FFFE07D1");
                    break;
                case BaseOffers.GoldCC1Month: 
                    offerGuid = new Guid("80000008-0000-4000-8000-0000FFFE07D1");
                    break;
                case BaseOffers.GoldCC3Month: 
                    offerGuid = new Guid("80000009-0000-4000-8000-0000FFFE07D1");
                    break;
                case BaseOffers.GoldCC1Year: 
                    offerGuid = new Guid("8000000A-0000-4000-8000-0000FFFE07D1");
                    break;
                case BaseOffers.GoldSignup: 
                    offerGuid = new Guid("80000003-0000-4000-8000-0000FFFE07D1");
                    break;
                case BaseOffers.GoldPP1Month:
                    offerGuid = new Guid("80000018-0000-4000-8000-0000FFFE07D1");
                    break;
                case BaseOffers.GoldPP3Month:
                    offerGuid = new Guid("80000019-0000-4000-8000-0000FFFE07D1");
                    break;
                case BaseOffers.GoldPP1Year:
                    offerGuid = new Guid("8000001A-0000-4000-8000-0000FFFE07D1");
                    break;
                case BaseOffers.GoldPP13Month:
                    offerGuid = new Guid("8000001B-0000-4000-8000-0000FFFE07D1");
                    break;
                default:
                    throw new Exception("The specified BaseOffer has not been defined.");
            }
            return offerGuid;
        }

        public static ulong GetBaseOfferId(BaseOffers offer)
        {
            ulong offerId = 0;
            switch (offer)
            {
                case BaseOffers.SilverFreeTrial: offerId = 0xFFFE07D180000011;
                    break;
                case BaseOffers.GoldMigration:   offerId = 0xFFFE07D180000001;
                    break;
                case BaseOffers.GoldSignup:      offerId = 0xFFFE07D180000003;
                    break;
                case BaseOffers.GoldCC1Month:    offerId = 0xFFFE07D180000008;
                    break;
                case BaseOffers.GoldCC3Month:    offerId = 0xFFFE07D180000009;
                    break;
                case BaseOffers.GoldCC1Year:     offerId = 0xFFFE07D18000000A;
                    break;
                case BaseOffers.GoldCC1YearDiscount:     offerId = 0xFFFE07D18000002A;
                    break;
                case BaseOffers.GoldPP1Month:    offerId = 0XFFFE07D180000018;
                    break;
                case BaseOffers.GoldPP3Month:    offerId = 0XFFFE07D180000019;
                    break;
                case BaseOffers.GoldPP1Year:     offerId = 0XFFFE07D18000001A;
                    break;
                case BaseOffers.GoldPP13Month:   offerId = 0XFFFE07D18000001B;
                    break;
                case BaseOffers.GoldWH1Month:    offerId = 0XFFFE07D18000001C;
                    break;
                case BaseOffers.GoldWH1Year:     offerId = 0XFFFE07D18000001D;
                    break;
                case BaseOffers.GamertagChange:  offerId = 0xFFFE07D10AA00001;
                    break;
				case BaseOffers.FreeGamertagChange:  offerId = 0xFFFE07D10AA00002;
					break;
				case BaseOffers.ZuneFreeGamertagChange:  offerId = 0xFFFE07D10AA00005;
					break;
				case BaseOffers.GFWLFreeGamertagChange:  offerId = 0xFFFE07D10AA00004;
					break;
                case BaseOffers.ZuneGamertagChange: offerId = 0xFFFE07770AA00002;
                    break;
                case BaseOffers.GoldBobo:  offerId = 0xfffe07d18c000001;
                    break;
                case BaseOffers.FamilyGoldCC1Year: offerId = 0xFFFE07D18000004A;
                    break;
                case BaseOffers.FamilyGoldPP1Year: offerId = 0xFFFE07D18000005A;
                    break;
                default:
                    throw new Exception("The specified BaseOffer has not been defined.");
            }

            return offerId;
        }


        public static string GetBaseOfferPrepaidVoucherCode(BaseOffers offer)
        {
            string voucher = "";
            switch (offer)
            {
                // todo -- dan holt will update the matrix and those updates will need to be reflected in here.
                case BaseOffers.GoldPP1Month:  voucher = "CRYCP-BM9W4-KH3B6-6MRQT-HHGBF";
                    break;
                case BaseOffers.GoldPP3Month:  voucher = "MBYVH-KCWDH-7HXBB-HT7F7-7QTH8";
                    break;
                case BaseOffers.GoldPP1Year:   voucher = "89R44-J8JBF-TJQQB-8QCQC-HW8BF";
                    break;
                case BaseOffers.GoldPP13Month: voucher = "V28YB-4F6MW-YMMWY-QX8G4-BPGBK";
                    break;
                default:
                    throw new Exception("The specified BaseOffer does not have an associated prepaid voucher code.");
            }

            return voucher;
        }

        public static string GetBaseOfferPrepaidMixTokenCode(BaseOffers offer)
        {
            string token = "";
            switch (offer)
            {

                case BaseOffers.GoldPP3Month: token = "XRGRP-H3764-RRQPH-KPTX2-67R9Z";
                    break;
                default:
                    throw new Exception("The specified BaseOffer does not have an associated prepaid voucher code.");
            }

            return token;
        }


        public static string GetBaseOfferStarterKitVoucherCode(BaseOffers offer)
        {
            string voucher = "";
            switch (offer)
            {
                // todo -- dan holt will update the matrix and those updates will need to be reflected in here.
                // dholt to provide this voucher code
                case BaseOffers.GoldPP1Month:  voucher = "";
                    break;
                case BaseOffers.GoldPP3Month:  voucher = "GTTD6-QBX3P-T8BTK-83X83-H72HQ";
                    break;
                case BaseOffers.GoldPP1Year:   voucher = "7HYVD-9H8Y2-88QBJ-Y6BYX-6MCCV";
                    break;
                // dholt to provide this voucher code
                case BaseOffers.GoldPP13Month: voucher = "";
                    break;
                default:
                    throw new Exception("The specified BaseOffer does not have an associated prepaid voucher code.");
            }

            return voucher;
        }


        // --------------------------------------------------
        // Premium Subs

        public enum PremiumSubsOffers
        {
            CC1Month,
            CC3Month,
            CC1Year,
            PP1Month,
            PP3Month,
            PP1Year,
        };

        public static Guid GetPremiumSubsOfferGuid( PremiumSubsOffers offer )
        {
            Guid offerGuid;
            switch ( offer )
            {
            case PremiumSubsOffers.CC3Month:
                offerGuid = new Guid( "88000001-0000-4000-8000-0000FFFF0095" );
                break;
            default:
                throw new Exception( "The specified Premium Subscription Offer has not been defined." );
            }
            return offerGuid;
        }

        public static ulong GetPremiumSubsOfferId(PremiumSubsOffers offer)
        {
            ulong offerId = 0;
            switch (offer)
            {
                case PremiumSubsOffers.CC1Month: offerId = 0xFFFF009588000000;
                    break;
                case PremiumSubsOffers.CC3Month: offerId = 0xFFFF009588000001;
                    break;
                case PremiumSubsOffers.CC1Year:  offerId = 0xFFFF009588000002;
                    break;
                case PremiumSubsOffers.PP1Month: offerId = 0xFFFF009588000010;
                    break;
                case PremiumSubsOffers.PP3Month: offerId = 0xFFFF009588000011;
                    break;
                case PremiumSubsOffers.PP1Year:  offerId = 0xFFFF009588000012;
                    break;
                default:
                    throw new Exception("The specified PremiumSubsOffer has not been defined.");
            }

            return offerId;
        }

        public static string GetPremiumSubsOfferPrepaidCode(PremiumSubsOffers offer)
        {
            string voucher = "";
            switch (offer)
            {
                case PremiumSubsOffers.PP1Month: voucher = "FYK74-XVBD8-G36BG-9C4Y7-HQB8Q";
                    break;
                case PremiumSubsOffers.PP3Month: voucher = "C3H7B-P7J86-BRH4V-XK789-CBMPD";
                    break;
                case PremiumSubsOffers.PP1Year:  voucher = "BTQY7-KGW67-Y7JRJ-RBPQ8-MPHF6";
                    break;
                default:
                    throw new Exception("The specified PremiumSubsOffer does not have an associated prepaid voucher code.");
            }

            return voucher;
        }

        // --------------------------------------------------
        // PSU Subs

        public enum PSUSubsOffers
        {
            PSUGuardiansLicenseOneMonthCC,
            PSUGuardiansLicenseOneMonthPP,
        };

        public static Guid GetPSUSubsOfferGuid( PSUSubsOffers offer )
        {
            Guid offerGuid;
            switch ( offer )
            {
            case PSUSubsOffers.PSUGuardiansLicenseOneMonthCC:
                offerGuid = new Guid( "00000000-0000-4088-8000-0000534507E3" );
                break;
            case PSUSubsOffers.PSUGuardiansLicenseOneMonthPP:
                offerGuid = new Guid( "00000000-0000-4088-8000-0001534507E3" );
                break;
            default:
                throw new Exception( "The specified PSU Offer has not been defined." );
            }
            return offerGuid;
        }

        public static ulong GetPSUSubsOfferId( PSUSubsOffers offer )
        {
            ulong offerId = 0;
            switch ( offer )
            {
            case PSUSubsOffers.PSUGuardiansLicenseOneMonthCC: offerId = 0x534507E388000000;
                break;
            case PSUSubsOffers.PSUGuardiansLicenseOneMonthPP: offerId = 0x534507E388000001;
                break;
            default:
                throw new Exception( "The specified PSU Offer has not been defined." );
            }
            return offerId;
        }

        /// <summary>
        /// MusicNet subscriptions
        /// </summary>
        public enum MusicNetOffers : ulong
        {
            MonthlyCC,
            QuarterlyCC,
            YearlyCC,
            MonthlyPP,
            QuarterlyPP,
            TrialCC_14Days,
            TrialPP_14Days,
            TrialPP_1Day
        }

        public static bool IsCreditCardRequired(MusicNetOffers offer)
        {
            switch (offer)
            {
                case MusicNetOffers.MonthlyCC:
                case MusicNetOffers.QuarterlyCC:
                    return true;
                case MusicNetOffers.MonthlyPP:
                case MusicNetOffers.QuarterlyPP:
                case MusicNetOffers.TrialPP_14Days:
                case MusicNetOffers.TrialPP_1Day:
                    return false;
                default:
                    throw new Exception("Unknown MusicNet offer " + offer);
            }
        }

        public static Guid GetMusicNetOfferGuid( MusicNetOffers offer )
        {
            Guid offerGuid;
            switch ( offer )
            {
            case MusicNetOffers.QuarterlyCC:
                offerGuid = new Guid( "88000001-0000-4000-8000-0000FFFE0777" );
                break;
            default:
                throw new Exception( "The specified MusicNet Offer has not been defined." );
            }
            return offerGuid;
        }

        public static ulong GetOfferId(MusicNetOffers offer)
        {
            ulong offerId = 0;
            switch (offer)
            {
                case MusicNetOffers.MonthlyCC: offerId = 0xFFFE077788000000; break;
                case MusicNetOffers.QuarterlyCC: offerId = 0xFFFE077788000001; break;
                case MusicNetOffers.MonthlyPP: offerId = 0xFFFE077788000010; break;
                case MusicNetOffers.YearlyCC: offerId = 0xFFFE077788000014; break;
                case MusicNetOffers.QuarterlyPP: offerId = 0xFFFE077788000011; break;
                case MusicNetOffers.TrialCC_14Days: offerId = 0xFFFE077788000013; break;
                case MusicNetOffers.TrialPP_14Days: offerId = 0xFFFE07778800001A; break;
                case MusicNetOffers.TrialPP_1Day: offerId = 0xFFFE07778800001B; break;
                default:
                    throw new Exception("The specified MusicNet offer does not have an associated offer ID.");
            }
            return offerId;
        }

        public static string GetPrepaidVoucherCode(MusicNetOffers offer)
        {
            string voucher = "";
            switch (offer)
            {
                case MusicNetOffers.MonthlyPP: voucher = "D6B9M-TQVGM-HP892-WR382-626G8"; break;
                case MusicNetOffers.QuarterlyPP: voucher = "3MYR3-HRBR3-PXP2X-89499-FWBD3"; break;
                case MusicNetOffers.TrialPP_14Days: voucher = "7W2FB-YPVQJ-DMCPF-TWPW9-CPFGQ"; break;
                case MusicNetOffers.TrialPP_1Day: voucher = "PT9X9-6VD8D-93XPT-YBFPQ-MHQ9Q"; break;
                default:
                    throw new Exception("The specified MusicNet offer does not have an associated prepaid voucher code.");
            }
            return voucher;
        }

        public enum XNAOffers : ulong
        {
            FourMonthCC = 0x584E07D109900001,
            YearlyCC = 0x584E07D109900002,
            FourMonthPP = 0x584E07D109900011,
            YearlyPP = 0x584E07D109900012,
        }

        public static string GetPrepaidVoucherCode(XNAOffers offer)
        {
            string voucher = "";
            switch (offer)
            {
                case XNAOffers.FourMonthPP: voucher = "4F7YQ-DTQXQ-2VD9F-TR93P-G8TGT"; break;
                case XNAOffers.YearlyPP: voucher = "PCVB9-JQCF8-P8V6X-TXXQR-FCYTD"; break;
                default:
                    throw new Exception("The specified XNA offer does not has an associated prepaid voucher code.");
            }
            return voucher;
        }

        public enum Gameplay48HourOffers : ulong
        {
            Standard = 0xFFFE07D10990000A,
        }

        public static string GetPrepaidVoucherCode(Gameplay48HourOffers offer)
        {
            string voucher = "";
            switch (offer)
            {
                case Gameplay48HourOffers.Standard: voucher = "xaaaa-aaaaa-aaaaa-aaaaa-aaaaa"; break;
                default:
                    throw new Exception("The specified 48-hour Gameplay offer does not has an associated prepaid voucher code.");
            }
            return voucher;
        }

        public enum FreeGameOffers : ulong
        {
            FreeGame1 = 0xFFFE084600000057,
        }

        // --------------------------------------------------
        // Points offers

        public enum PointsOffers
        {
            CC400US,
            CC500GB,
            CC500US,
            CC1000GB,
            CC1000US,
            CC2000GB,
            CC2000US,
            CC5000GB,
            CC5000US,
            PP100,
            PP160,
            PP700,
            PP1250,
            PP1400,
            PP1500,
            PP1600,
            PP2100,
            PP3000,
            PP3500,
            PP4000,
            PP4100,
            ZuneCC400,
            ZuneCC1200,
            ZuneCC2000,
            ZuneCC4000,
            ZunePP400,
            ZunePP1200,
            ZunePP2000,
            ZunePP4000,
            Promo100,
            Promo200,
            Promo300,
            Promo400,
            Promo500,
            WH5000US,
            WH5000CN,
            WH1000CN,
            NZPP3000
        };


        public static ulong GetPointsOfferId(PointsOffers offer)
        {
            ulong offerId = 0;

            switch (offer)
            {
                case PointsOffers.CC400US: offerId = 0xFFFE07D10FF00119;
                    break;
                case PointsOffers.CC500GB: offerId = 0XFFFE07D10FF00003;
                    break;
                case PointsOffers.CC500US:    offerId = 0xFFFE07D10FF00003;
                    break;
                case PointsOffers.CC1000US:   offerId = 0xFFFE07D10FF00005;
                    break;
                case PointsOffers.CC2000US:   offerId = 0xFFFE07D10FF00007;
                    break;
                case PointsOffers.CC5000US:   offerId = 0xFFFE07D10FF00009;
                    break;
                case PointsOffers.CC1000GB:   offerId = 0xFFFE07D10FF0000B;
                    break;
                case PointsOffers.CC2000GB:   offerId = 0XFFFE07D10FF0000D;
                    break;
                case PointsOffers.CC5000GB:   offerId = 0XFFFE07D10FF00010;
                    break;
                case PointsOffers.PP100:      offerId = 0xFFFE07D10FF00033;
                    break;
                case PointsOffers.PP160: offerId = 0xFFFE07D10FF00050;
                    break;
                case PointsOffers.PP700: offerId = 0xFFFE07D10FF00013;
                    break;
                case PointsOffers.PP1250:      offerId = 0xFFFE07D10FF00015;
                        break;
                case PointsOffers.PP1400:      offerId = 0xFFFE07D10FF00017;
                        break;
                case PointsOffers.PP1500:      offerId = 0xFFFE07D10FF00019;
                        break;
                case PointsOffers.PP1600:      offerId = 0xFFFE07D10FF00021;
                        break;
                case PointsOffers.PP2100:      offerId = 0xFFFE07D10FF00023;
                        break;
                case PointsOffers.PP3000:      offerId = 0xFFFE07D10FF00025;
                        break;
                case PointsOffers.PP3500:      offerId = 0xFFFE07D10FF00027;
                        break;
                case PointsOffers.PP4000:      offerId = 0xFFFE07D10FF00029;
                        break;
                case PointsOffers.PP4100:      offerId = 0xFFFE07D10FF00031;
                        break;
                case PointsOffers.WH5000US:    offerId = 0xFFFE07D10FF00037;
                        break;
                case PointsOffers.WH5000CN:    offerId = 0xFFFE07D10FF00039;
                        break;
                case PointsOffers.WH1000CN:    offerId = 0xFFFE07D10FFC0001;
                        break;
                case PointsOffers.ZuneCC400:      offerId = 0xFFFE07770FF00000;
                        break;
                case PointsOffers.ZuneCC1200:      offerId = 0xFFFE07770FF00002;
                        break;
                case PointsOffers.ZuneCC2000:      offerId = 0xFFFE07770FF00006;
                        break;
                case PointsOffers.ZuneCC4000:      offerId = 0xFFFE07770FF00008;
                        break;
                case PointsOffers.ZunePP400:      offerId = 0xFFFE07770FF00010;
                        break;
                case PointsOffers.ZunePP1200:      offerId = 0xFFFE07770FF00012;
                        break;
                case PointsOffers.ZunePP2000:      offerId = 0xFFFE07770FF00014;
                        break;
                case PointsOffers.ZunePP4000:      offerId = 0xFFFE07770FF00016;
                        break;
                case PointsOffers.Promo100: offerId = 0xFFFE07D102000501;
                    break;
                case PointsOffers.Promo200: offerId = 0xFFFE07D102000502;
                    break;
                case PointsOffers.Promo300: offerId = 0xFFFE07D102000503;
                    break;
                case PointsOffers.Promo400: offerId = 0xFFFE07D102000504;
                    break;
                case PointsOffers.Promo500: offerId = 0xFFFE07D102000505 ;
                    break;
                case PointsOffers.NZPP3000: offerId = 0xFFFE07D10FF00025;
                    break;
                default:
                    throw new Exception("The specified points offer has not been defined.");
            }

            return offerId;
        }


        public static string GetPointsOfferVoucherCode(PointsOffers offer)
        {
            string voucher = "";
            switch (offer)
            {
                case PointsOffers.PP100:      voucher = "7WM36-GHCJB-X6WX2-VTTBR-Y6KCG";
                    break;
                case PointsOffers.PP160: voucher = "DJ444-2FBTG-F4BQ7-3JCTJ-MRHXQ";
                    break;
                case PointsOffers.PP700: voucher = "BFK8M-QHG36-C2QG8-CF27V-B9JXM";
                    break;
                case PointsOffers.PP1250:      voucher = "7CJJ9-28BG6-4HRC4-WHWRR-44BBP";
                        break;
                case PointsOffers.PP1400:      voucher = "84WXT-D2WJ6-277JQ-YGV9H-PQYMC";
                        break;
                case PointsOffers.PP1500:      voucher = "HWMRM-MMBHD-639CP-HXKQM-KQWG7";
                        break;
                case PointsOffers.PP1600:      voucher = "JJ39Q-P6FJY-XYBQ9-YG3Y8-JH6WR";
                        break;
                case PointsOffers.PP2100:      voucher = "9H6Y9-CHPVF-42WQ2-D9JCX-96F4C";
                //case PointsOffers.PP2100:    voucher = "6RCXQ-MWQ4M-7YGY6-8WC27-YTR8T";
                    break;
                case PointsOffers.PP3000:      voucher = "J6XK4-8W3G4-M4XM7-9B32H-4Y2CT";
                        break;
                case PointsOffers.PP3500:      voucher = "WDV7G-4X3XM-PKCKH-VKT3R-J873M";
                        break;
                case PointsOffers.PP4000:      voucher = "RPQQJ-KWXGM-JV8KV-Q8RVX-VQCD3";
                        break;
                case PointsOffers.PP4100:      voucher = "HXBG8-X7PK3-7JGWK-6X9HP-JYFP2";
                        break;
                case PointsOffers.ZunePP400: voucher = "BMF36-J22CJ-3QF7C-MTTVJ-C69VH"; //"HYQCP-V6FMX-36WYX-64M4X-6PWHV";
                        break;
                case PointsOffers.ZunePP1200: voucher = "36JCF-WVFPR-C7878-QDDFK-JYWPJ"; //"6G28G-BH8XM-W9P66-KH2M4-WQB63";
                        break;
                case PointsOffers.ZunePP2000: voucher = "GRQYW-MKR7Y-DVVQV-82H49-9FVW7"; //"MKC7J-D8YDP-FBRGY-7QF6G-DXH23";
                        break;
                case PointsOffers.ZunePP4000: voucher = "JFB8W-2TX2Y-TR236-QV4XQ-HDCPV"; //"QRKHB-TGDTR-92YTH-GPCMW-MDJWW";
                        break;

                case PointsOffers.Promo100: voucher = "X1111-11111-11111-11111-11111";
                    break;
                case PointsOffers.Promo200: voucher = "X2222-22222-22222-22222-22222";
                    break;
                case PointsOffers.Promo300: voucher = "X3333-33333-33333-33333-33333";
                    break;
                case PointsOffers.Promo400: voucher = "X4444-44444-44444-44444-44444";
                    break;
                case PointsOffers.Promo500: voucher = "X5555-55555-55555-55555-55555";
                    break;
                case PointsOffers.NZPP3000: voucher = "38e84d91-674d-41dc-8a43-4280f1c17de1";
                    break;
                default:
                    throw new Exception("The specified points offer does not have a voucher code.");
            }

            return voucher;
        }


        public enum MigrationOffers : ulong
        {
            XboxLiveMigraiton = 0xFFFE07D180000045,
            ZunePassMigration = 0xFFFE077788000018,
        }

        ///
        /// Here, we should be in sync with what's in RawCatalogDB
        /// 
        public static ulong GetMigraionOffer(ulong offerId)
        {
            uint titleId = (uint)(offerId >> 32);  
            ulong migrationOfferId = 0;
            switch(titleId)
            {
                case XOn.XENON_DASH_TITLE_ID:                     
                    migrationOfferId = (ulong)MigrationOffers.XboxLiveMigraiton;                    
                    break;
                case XOn.CRUX_TITLE_ID:
                    migrationOfferId = (ulong)MigrationOffers.ZunePassMigration;
                    break;
                default:
                    break;
            }
             return migrationOfferId;
        }
    }
}
