using ServerTestFramework;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.Notification;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace MessagingTest
{
    public class Globals
    {
        public const uint Expected_XDelay_Send       = 0;
        public const uint Expected_XDelay_GetSummary = 0;
        public const uint Expected_XDelay_GetDetails = 0;
        public const uint Expected_XDelay_SetFlags   = 0;
        public const uint Expected_XDelay_Enum       = 0;
        public const uint Expected_XDelay_Delete     = 0;
        public const uint Expected_XDelay_Revoke     = 0;

        // Initalize global PNUser creattion and manipulation stuff
        static public FriendsCommon Fc = new FriendsCommon();


        // Array of titleIds that will be used.
        private static uint[] sharedTitleIds = { 0x110, 0x220, 0x330, };

        //////////////////////////////////////
        /// <summary>
        /// Gets ID of indexed title
        /// </summary>
        /// <param name="iTitleId">Title number</param>
        /// <returns>Title Id</returns>
        public static uint DefTitle( uint iTitleId )
        {
            return sharedTitleIds[iTitleId-1];
        }

        //////////////////////////////////////
        /// <summary>
        /// Creates a new user that has no messages
        /// </summary>
        /// <param name="iTitleId">Title number (1 or 2)</param>
        /// <returns>Pristine new user, logged in and ready for action</returns>
        public static PNUser CreateCleanUser( uint iTitleId )
        {
            PNUser user = null;
            int i = 0;
            do
            {
                user = new PNUser();
                for( i = 0; i < 3; ++i )
                {
                    Fc.LogonUser( user, sharedTitleIds[ i ] );
                    UserMsgFolder folder = new UserMsgFolder( user );
                    folder.Load();
                    Fc.LogoffUser( user );
                    if( folder.Count != 0 )
                        break;
                }
            }
            while( i != 3 );
            Fc.LogonUser( user, sharedTitleIds[ iTitleId-1 ] );

            return user;
        }


        //////////////////////////////////////
        /// <summary>
        /// A user with puid 0,
        ///  and a valid FakeSG xbox that's not logged on
        /// </summary>
        public static PNUser ZeroUser
        {
            get
            {
                if( zeroUser == null )
                {
                    zeroUser = new PNUser( "StfZero", 0 );
                    zeroUser.Xbox = new PNXbox( 0, 0, 0 );
                }
                return zeroUser;
            }
            set{ zeroUser = value; }
        }
        private static PNUser zeroUser = null;


        //////////////////////////////////////
        /// <summary>
        /// A user with a (hopefully) unused puid,
        ///  and a valid FakeSG xbox that's not logged on
        /// </summary>
        public static PNUser InvalidUser
        {
            get
            {
                if( invalidUser == null )
                {
                    invalidUser = new PNUser( "StfInvalid", 0xfefe000000000000 );
                    invalidUser.Xbox = new PNXbox();
                }
                return invalidUser;
            }
            set{ invalidUser = value; }
        }
        private static PNUser invalidUser = null;
    }
}
