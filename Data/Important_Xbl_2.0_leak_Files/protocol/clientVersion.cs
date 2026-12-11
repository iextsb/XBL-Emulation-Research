// 
// ClientVersion.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Client Version Data
// Xbox Online Service
// 

using xonline.common.service;


namespace xonline.common.protocol 
{
    public class ClientVersion : WireData
    {
        // Need default constructor for deserialization
        public ClientVersion()
        {
        }
        
        public ClientVersion(ulong version)
        {
            Version = version;
        }
        
        public ClientVersion(ushort wMajor, ushort wMinor, ushort wQFE, ushort wBuild)
        {
            wMajorVersion = wMajor;
            wMinorVersion = wMinor;
            wQFENumber = wQFE;
            wBuildNumber = wBuild;
        }
        
        public ushort               wMajorVersion;
        public ushort               wMinorVersion;
        public ushort               wBuildNumber;
        public ushort               wQFENumber;

        public ulong Version
        {
            get 
            { 
                return Create(wMajorVersion, wMinorVersion, wQFENumber, wBuildNumber);
            }
                
            set 
            {
                wMajorVersion = (ushort) (value >> (int)48);
                wMinorVersion = (ushort) (value >> (int)32);
                wQFENumber = (ushort) (value >> (int)16);
                wBuildNumber = (ushort) (value);
            }
        }

        public static explicit operator ulong (ClientVersion client)
        {
            return client.Version;
        }
        
        public static ulong Create(ushort wMajor, ushort wMinor, ushort wQFE, ushort wBuild)
        {
            return ((ulong)wMajor << 48) + ((ulong)wMinor << 32) + ((ulong)wQFE << 16) + ((ulong)wBuild); 
        }               
    }


    public class XboxVersion
    {
        //
        // Xenon XDK Released Clients    
        //  This data is pulled from http://teams/sites/xsoft/Release%20and%20Status/XeDKReleaseHistory.xls
        //
        public static ulong FEB_2005_ALPHA_XEDK      = ClientVersion.Create( 0, 0, 0, 1242 ); // released 1/31/2005
        public static ulong DEC_2004_ALPHA_XEDK      = ClientVersion.Create( 0, 0, 0, 1141 ); // released 12/10/2004
        public static ulong NOV_2004_ALPHA_XEDK      = ClientVersion.Create( 0, 0, 0, 1029 ); // released 10/29/2004
        public static ulong OCT_2004_ALPHA_XEDK      = ClientVersion.Create( 0, 0, 0, 0930 ); // released 9/30/2004
        public static ulong SEPT_2004_ALPHA_XEDK     = ClientVersion.Create( 0, 0, 0, 0834 ); // released 9/2/2004
        public static ulong AUG_2004_ALPHA_XEDK      = ClientVersion.Create( 0, 0, 0, 0731 ); // released 8/2/2004
        public static ulong JULY_2004_ALPHA_XEDK     = ClientVersion.Create( 0, 0, 0, 0634 ); // released 7/2/2004
        public static ulong JUNE_2004_ALPHA_XEDK_2   = ClientVersion.Create( 0, 0, 1, 0530 ); // released 6/16/2004
        public static ulong JUNE_2004_ALPHA_XEDK     = ClientVersion.Create( 0, 0, 0, 0530 ); // released 5/27/2004
        public static ulong MAY_2004_ALPHA_XEDK      = ClientVersion.Create( 0, 0, 0, 0431 ); // released 4/30/2004
        public static ulong APRIL_2004_ALPHA_XEDK    = ClientVersion.Create( 0, 0, 0, 0338 ); // released 4/2/2004
        public static ulong A6_ALPHA_XEDK            = ClientVersion.Create( 0, 0, 0, 0211 ); // released 2/20/2004
        public static ulong A5_ALPHA_XEDK            = ClientVersion.Create( 0, 0, 0, 0199 ); // released 2/6/2004


        //
        // XBOX 1 XDK Released Clients    
        //  This data is pulled from http://teams/sites/xsoft/Release%20and%20Status/Archive/XDKReleaseHistory.xls
        //
        public static ulong DEC_2003_3_XDK     = ClientVersion.Create( 0, 0, 6, 5849 );   // released 5/19/2004
        public static ulong DEC_2003_2_XDK     = ClientVersion.Create( 0, 0, 4, 5849 );   // released 4/22/2004
        public static ulong DEC_2003_XDK       = ClientVersion.Create( 0, 0, 0, 5849 );   // released 12/19/2003
        public static ulong NOV_2003_2_XDK     = ClientVersion.Create( 0, 0, 2, 5788 );   // released 11/20/2003
        public static ulong NOV_2003_XDK       = ClientVersion.Create( 0, 0, 0, 5788 );   // released 11/12/2003
        public static ulong AUG_2003_4_XDK     = ClientVersion.Create( 0, 0, 5, 5659 );   // released 11/20/2003
        public static ulong AUG_2003_3_XDK     = ClientVersion.Create( 0, 0, 4, 5659 );   // released 10/3/2003
        public static ulong AUG_2003_2_XDK     = ClientVersion.Create( 0, 0, 2, 5659 );   // released 9/30/2003
        public static ulong AUG_2003_XDK       = ClientVersion.Create( 0, 0, 0, 5659 );   // released 7/30/2003
        public static ulong JUNE_2003_3_XDK    = ClientVersion.Create( 0, 0, 4, 5558 );   // released 10/3/2003
        public static ulong JUNE_2003_2_XDK    = ClientVersion.Create( 0, 0, 2, 5558 );   // released 6/20/2003
        public static ulong JUNE_2003_XDK      = ClientVersion.Create( 0, 0, 0, 5558 );   // released 5/30/2003
        public static ulong APRIL_2003_2_XDK   = ClientVersion.Create( 0, 0, 2, 5455 );   // released 4/18/2003
        public static ulong APRIL_2003_XDK     = ClientVersion.Create( 0, 0, 0, 5455 );   // released 4/4/2003
        public static ulong FEB_2003_4_XDK     = ClientVersion.Create( 0, 0, 4, 5344 );   // released 4/9/2003
        public static ulong FEB_2003_3_XDK     = ClientVersion.Create( 0, 0, 3, 5344 );   // released 3/18/2003
        public static ulong FEB_2003_2_XDK     = ClientVersion.Create( 0, 0, 2, 5344 );   // released 2/17/2003
        public static ulong FEB_2003_XDK       = ClientVersion.Create( 0, 0, 0, 5344 );   // released 2/4/2003
        public static ulong DEC_2002_4_XDK     = ClientVersion.Create( 0, 0, 5, 5233 );   // released 4/9/2003
        public static ulong DEC_2002_3_XDK     = ClientVersion.Create( 0, 0, 4, 5233 );   // released 3/18/2003
        public static ulong DEC_2002_2_XDK     = ClientVersion.Create( 0, 0, 3, 5233 );   // released 2/17/2003
        public static ulong DEC_2002_XDK       = ClientVersion.Create( 0, 0, 0, 5233 );   // released 12/12/2002
        public static ulong NOV_2002_3_XDK     = ClientVersion.Create( 0, 0, 4, 5120 );   // released 4/9/2003
        public static ulong NOV_2002_2_XDK     = ClientVersion.Create( 0, 0, 3, 5120 );   // released 3/18/2003
        public static ulong NOV_2002_XDK       = ClientVersion.Create( 0, 0, 0, 5120 );   // released 10/31/2002
        public static ulong OCT_2002_3_XDK     = ClientVersion.Create( 0, 0, 4, 5028 );   // released 3/18/2003
        public static ulong OCT_2002_2_XDK     = ClientVersion.Create( 0, 0, 3, 5028 );   // released 10/18/2003
        public static ulong OCT_2002_XDK       = ClientVersion.Create( 0, 0, 0, 5028 );   // released 10/4/2002
        public static ulong SEPT_2002_5_XDK    = ClientVersion.Create( 0, 0, 7, 4928 );   // released 3/18/2003
        public static ulong SEPT_2002_4_XDK    = ClientVersion.Create( 0, 0, 4, 4928 );   // released 10/18/2003
        public static ulong SEPT_2002_3_XDK    = ClientVersion.Create( 0, 0, 3, 4928 );   // released 10/3/2003
        public static ulong SEPT_2002_2_XDK    = ClientVersion.Create( 0, 0, 2, 4928 );   // released 9/12/2002
        public static ulong SEPT_2002_XDK      = ClientVersion.Create( 0, 0, 0, 4928 );   // released 8/28/2002
        public static ulong AUG_2002_5_XDK     = ClientVersion.Create( 0, 0, 9, 4831 );   // released 10/18/2003
        public static ulong AUG_2002_4_XDK     = ClientVersion.Create( 0, 0, 8, 4831 );   // released 9/12/2003
        public static ulong AUG_2002_3_XDK     = ClientVersion.Create( 0, 0, 6, 4831 );   // released 8/29/2003
        public static ulong AUG_2002_2_XDK     = ClientVersion.Create( 0, 0, 5, 4831 );   // released 8/23/2002
        public static ulong AUG_2002_XDK       = ClientVersion.Create( 0, 0, 0, 4831 );   // released 7/31/2002
        public static ulong JULY_2002_XDK      = ClientVersion.Create( 0, 0, 0, 4721 );   // released 6/26/2002
        public static ulong JUNE_2002_XDK      = ClientVersion.Create( 0, 0, 0, 4627 );   // released 6/5/2002
        public static ulong MAY_2002_XDK       = ClientVersion.Create( 0, 0, 0, 4531 );   // released 4/28/2002
        public static ulong APRIL_2002_XDK     = ClientVersion.Create( 0, 0, 0, 4432 );   // released 3/29/2002
        public static ulong MAR_2002_2_XDK     = ClientVersion.Create( 0, 0, 2, 4361 );   // released 3/15/2002
        public static ulong MAR_2002_XDK       = ClientVersion.Create( 0, 0, 0, 4361 );   // released 2/28/2002
        public static ulong FEB_2002_2_XDK     = ClientVersion.Create( 0, 0, 2, 4242 );   // released 3/15/2002
        public static ulong FEB_2002_XDK       = ClientVersion.Create( 0, 0, 0, 4242 );   // released 1/30/2002
        public static ulong DEC_2001_4_XDK     = ClientVersion.Create( 0, 0, 7, 4134 );   // released 3/19/2002
        public static ulong DEC_2001_3_XDK     = ClientVersion.Create( 0, 0, 6, 4134 );   // released 1/29/2002
        public static ulong DEC_2001_2_XDK     = ClientVersion.Create( 0, 0, 2, 4134 );   // released 1/3/2002
        public static ulong DEC_2001_XDK       = ClientVersion.Create( 0, 0, 0, 4134 );   // released 12/11/2001
        public static ulong NOV_2001_4_XDK     = ClientVersion.Create( 0, 0, 5, 4039 );   // released 3/19/2002
        public static ulong NOV_2001_3_XDK     = ClientVersion.Create( 0, 0, 4, 4039 );   // released 1/29/2002
        public static ulong NOV_2001_2_XDK     = ClientVersion.Create( 0, 0, 2, 4039 );   // released 11/9/2001
        public static ulong NOV_2001_XDK       = ClientVersion.Create( 0, 0, 0, 4039 );   // released 10/30/2001
        public static ulong AUG_2001_4_XDK     = ClientVersion.Create( 0, 0, 0, 3950 );   // released 1/29/2002
        public static ulong AUG_2001_3_XDK     = ClientVersion.Create( 0, 0, 0, 3948 );   // released 11/9/2001
        public static ulong AUG_2001_2_XDK     = ClientVersion.Create( 0, 0, 0, 3941 );   // released 9/18/2001
        public static ulong AUG_2001_XDK       = ClientVersion.Create( 0, 0, 0, 3911 );   // released 8/13/2001
    }


} // namespace xonline.common.protocol
