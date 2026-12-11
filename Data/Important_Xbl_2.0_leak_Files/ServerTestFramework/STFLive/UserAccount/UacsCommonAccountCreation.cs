using System;
using System.IO;
using System.Threading;
using ServerTestFramework;
using System.Collections;
using System.DirectoryServices;

using ServerTestFramework.WebWidget;
using ServerTestFramework.Utilities;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService.Billing;
using ServerTestFramework.LiveService.UserAccount.WebService2;

namespace ServerTestFramework.LiveService.UserAccount
{
    /// <summary>
    /// This class provides common UACS functionality related to XeUser creation;
    /// </summary>
    public partial class UacsCommon
    {
        public static string CreatePassportMember()
        {
            return ( ( new UacsCommon() ).CreatePassportUser( null, (byte)XeUser.Country.US ) ).MemberName;
        }

        public class XeUserCreationHelper
        {
            public enum XeUserCreationTier : int
            {
                XboxLiveSilver = 3,
                XboxLiveGold = 6
            }

            public static XeUser CreateXeSilverUser()
            {
                return CreateXeSilverUser( XeUser.Country.US, XeUser.Language.en );
            }

            public static XeUser CreateXeSilverUser( XeUser.Country countryId )
            {
                ushort languageId = CountryLanguage.GetFirstLanguageFromCountry( (byte)countryId );
                return CreateXeSilverUser( countryId, (XeUser.Language)languageId );
            }

            public static XeUser CreateXeSilverUser( XeUser.Country countryId, XeUser.Language languageId )
            {
                XeUser user = XeUserCreator.CreateXeUser( countryId, languageId );
                if ( user.UserPuid == 0 ) throw new UnexpectedTestResultException( "XeUser.Create() failed." );
                Global.RO.Info( "User 0x{0:X} ({1}) created.", user.UserPuid, user.Gamertag );

                return user;
            }

            public static XeUser CreateXeGoldUser()
            {
                return CreateGoldPPUser( XeUser.Country.US, XeUser.Language.en, Offers.BaseOffers.GoldPP1Year, false );
            }

            public static XeUser CreateGoldPPUser()
            {
                return CreateGoldPPUser( XeUser.Country.US, XeUser.Language.en, Offers.BaseOffers.GoldPP1Month, false );
            }

            public static XeUser CreateGoldPPUser( XeUser.Country countryId )
            {
                ushort languageId = CountryLanguage.GetFirstLanguageFromCountry( (byte)countryId );
                return CreateGoldPPUser( countryId, (XeUser.Language)languageId, Offers.BaseOffers.GoldPP1Year, false );
            }

            public static XeUser CreateGoldPPUser( Offers.BaseOffers offer, bool waitForCallbackCompletion )
            {
                return CreateGoldPPUser( XeUser.Country.US, XeUser.Language.en, offer, waitForCallbackCompletion );
            }

            public static XeUser CreateGoldPPUser( XeUser.Country countryId, XeUser.Language languageId, Offers.BaseOffers offer, bool waitForCallbackCompletion )
            {
                XeUser user = XeUserCreator.CreateXeUser( countryId, languageId );
                if ( user.UserPuid == 0 ) throw new UnexpectedTestResultException( "XeUser.Create() failed." );
                Global.RO.Info( "User 0x{0:X} ({1}) created.", user.UserPuid, user.Gamertag );

                UacsCommon.PurchaseTokenOffer( user, offer );
                UodbWS.WaitForQueueRemoval( user.UserPuid, waitForCallbackCompletion, UodbWS.GetUsersSubscriptionOfferId( user.UserPuid ) );

                return user;
            }

            public static XeUser CreateGoldCCUser()
            {
                return CreateGoldCCUser( XeUser.Country.US, XeUser.Language.en, Offers.BaseOffers.GoldCC1Month, false );
            }

            public static XeUser CreateGoldCCUser( XeUser.Country countryId )
            {
                ushort languageId = CountryLanguage.GetFirstLanguageFromCountry( (byte)countryId );
                return CreateGoldCCUser( countryId, (XeUser.Language)languageId, Offers.BaseOffers.GoldCC1Month, false );
            }

            public static XeUser CreateGoldCCUser( Offers.BaseOffers offer, bool waitForCallbackCompletion )
            {
                return CreateGoldCCUser( XeUser.Country.US, XeUser.Language.en, offer, waitForCallbackCompletion );
            }

            public static XeUser CreateGoldCCUser( XeUser.Country countryId, XeUser.Language languageId, Offers.BaseOffers offer, bool waitForCallbackCompletion )
            {
                XeUser user = XeUserCreator.CreateXeUser( countryId, languageId );
                if ( user.UserPuid == 0 ) throw new UnexpectedTestResultException( "XeUser.Create() failed." );
                Global.RO.Info( "User 0x{0:X} ({1}) created.", user.UserPuid, user.Gamertag );

                UacsCommon.PurchaseCCOfferPMO( user, offer );
                UodbWS.WaitForQueueRemoval( user.UserPuid, waitForCallbackCompletion, UodbWS.GetUsersSubscriptionOfferId( user.UserPuid ) );

                return user;
            }

            public static XeUser CreateLightWtUser( XeUser.Country countryId )
            {
                XeUser user = XeUserCreator.CreateXeLightWtUser( countryId );
                if ( user.UserPuid == 0 ) throw new UnexpectedTestResultException( "XeUser.Create() failed." );
                Global.RO.Info( "User 0x{0:X} ({1}) created.", user.UserPuid, user.Gamertag );

                return user;
            }

            public static XeUser CreateChildXenonUser( XeUser parent )
            {
                XeUser user = XeUserCreator.CreateMinorXeUser( parent, ParentalControlGroup.Restricted );
                if ( user.UserPuid == 0 ) throw new UnexpectedTestResultException( "Child XeUser.Create() failed for " + parent.UserPuid );
                Global.RO.Info( "Child user 0x{0:x} created with gamertag {1}.", user.UserPuid, user.Gamertag );

                return user;
            }

            public static XeUser CreatePartialChildXenonUser( XeUser parent )
            {
                XeUser user = XeUserCreator.CreatePartialMinorXeUser( parent, ParentalControlGroup.Restricted );
                if ( user.UserPuid == 0 ) throw new UnexpectedTestResultException( "Child XeUser.Create() failed for " + parent.UserPuid );
                Global.RO.Info( "Child user 0x{0:x} created with gamertag {1}.", user.UserPuid, user.Gamertag );

                return user;
            }

            public static XeUser CreateChildXenonUser( XeUser parent, XeUser.Country countryId )
            {
                XeUser user = XeUserCreator.CreateMinorXeUser( parent, ParentalControlGroup.Restricted, countryId );
                if ( user.UserPuid == 0 ) throw new UnexpectedTestResultException( "Child XeUser.Create() failed for " + parent.UserPuid );
                Global.RO.Info( "Child user 0x{0:x} created with gamertag {1}.", user.UserPuid, user.Gamertag );

                return user;
            }

            public static XeUser CreateChildXenonUserWithTier( XeUser parent, XeUserCreationTier tier )
            {
                XeUser user = CreateChildXenonUser( parent );

                if ( tier == XeUserCreationTier.XboxLiveGold )
                {
                    UacsCommon.PurchaseTokenOffer( user, Offers.BaseOffers.GoldPP1Year );
                    UacsCommon.WaitForCSAT( user.UserPuid, false );
                }

                return user;
            }

            public static XeUser CreateTeenXenonUser( XeUser parent )
            {
                XeUser user = XeUserCreator.CreateMinorXeUser( parent, ParentalControlGroup.Medium );
                if ( user.UserPuid == 0 ) throw new UnexpectedTestResultException( "Child XeUser.Create() failed for " + parent.UserPuid );
                Global.RO.Info( "Teen user 0x{0:x} created with gamertag {1}.", user.UserPuid, user.Gamertag );

                return user;
            }

            public static XeUser CreateChildXenonUser( byte[] passportSessionToken )
            {
                XeUser user = XeUserCreator.CreateMinorXeUser( passportSessionToken, ParentalControlGroup.Restricted );
                if ( user.UserPuid == 0 )
                    throw new UnexpectedTestResultException( "Child XeUser.Create() failed for PassportPuid "
                        + PassportUtilities.GetPuidFromSessionToken( passportSessionToken ) );
                Global.RO.Info( "Child user 0x{0:x} created with gamertag {1}.", user.UserPuid, user.Gamertag );

                return user;
            }

            public static XeUser CreateTeenXenonUser( byte[] passportSessionToken )
            {
                XeUser user = XeUserCreator.CreateMinorXeUser( passportSessionToken, ParentalControlGroup.Medium );
                if ( user.UserPuid == 0 )
                    throw new UnexpectedTestResultException( "Child XeUser.Create() failed for PassportPuid "
                        + PassportUtilities.GetPuidFromSessionToken( passportSessionToken ) );
                Global.RO.Info( "Teen user 0x{0:x} created with gamertag {1}.", user.UserPuid, user.Gamertag );

                return user;
            }

            public static XeUser CreateZuneUser()
            {
                return CreateZuneUser( XeUser.Country.US, XeUser.Language.en );
            }

            public static XeUser CreateZuneUser( XeUser.Country countryId )
            {
                return CreateZuneUser( countryId, (XeUser.Language)CountryLanguage.GetFirstLanguageFromCountry( (byte)countryId ) );
            }

            public static XeUser CreateZuneUser( XeUser.Country countryId, XeUser.Language languageId )
            {
                XeUser argoUser = new XeUser( true, countryId );
                argoUser.CountryId = (byte)countryId;
                argoUser.LanguageId = (ushort)languageId;

                argoUser.CreateLiveAccountEntryPoint = new XRLXeCreateLiveAccountEntryPoint();
                argoUser.CreateLiveAccountEntryPoint.ClientType = (byte)xonline.common.protocol.ClientTypeEnum.ZuneDorado;   //Dorado
                argoUser.CreateLiveAccountEntryPoint.ServiceType = (byte)xonline.common.protocol.ServiceTypeEnum.Zune;

                if ( argoUser.Create() == 0 )
                {
                    throw new UnexpectedTestResultException( "XeUser.Create() failed: " +
                                  argoUser.GetDumpString() );
                }
                return argoUser;
            }
        }
    }
}
