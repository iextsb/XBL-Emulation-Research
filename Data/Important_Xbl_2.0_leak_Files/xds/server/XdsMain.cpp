//-----------------------------------------------------------------------------
//  Microsoft (R) Xbox Diagnostics Server (XDS) (tm).
//  Copyright (C) 2002. All rights reserved.
//
//  FILE: XdsMain.cpp
//
//  Implementation of the main diagnostic server.
//-----------------------------------------------------------------------------


//-----------------------------------------------------------------------------
//  Include
//-----------------------------------------------------------------------------
#include "StdAfx.h"

#include "XdsMain.h"
#include "NetStructs.h"
#include "MgmtInterface.h"
#include "XdsAction.h"
#include "NicMgr.h"
#include "XdsCache.h"
#include "XdsPerfCtrs.h"
#include "XdsPerf.h"

#include <xonlinep.h>

#include <rawnic.h>

//-----------------------------------------------------------------------------
//  Definitions
//-----------------------------------------------------------------------------
XomDefineArea(log);
XomDefineArea(Xds);

void logtofile3(char* file, char* fmt, ...)
{

	va_list argptr;

	char buffer[512];
	va_start(argptr, fmt);
	
	vsprintf(buffer, fmt, argptr);

	va_end(argptr);

	FILE*    Log2 = fopen ( file, "a" ); 
	fprintf( Log2, "\n"); 
	fprintf( Log2, buffer);  
	fclose( Log2 ); 
}


//-----------------------------------------------------------------------------
//  Static Declarations
//-----------------------------------------------------------------------------
CXdsMain* CXdsMain::m_pInstance = NULL;
DWORD     CXdsMain::m_dwRefCount = 0;

CNTService* g_pService = NULL;

CPERFCounters g_Counters;

//-----------------------------------------------------------------------------
//  Pre-Declarations for local functions
//-----------------------------------------------------------------------------
void    GetXOMSetting( char** pszValue, const char *c_szArea, const char *c_szDefault );
void    GetXOMSetting( DWORD* pdwValue, const char *c_szArea, DWORD c_dwDefault );
DWORD   TranslateAddr( char * sz );
void    XcHMAC( IN PBYTE pbKeyMaterial, IN ULONG cbKeyMaterial, IN PBYTE pbData, IN ULONG cbData, IN PBYTE pbData2, IN ULONG cbData2, OUT PBYTE HmacData);
BOOL    IsPrintable( BYTE *pbArr, DWORD cbArr );
BOOL    IsNumericASCII( BYTE *pbArr, DWORD cbArr );
void    MakePresentableOutput( char *szName, DWORD dwNameSize, char *pszSrc );
void    SetupEthernetHeader( PacketNode* pPacket, BYTE* pBuffer, DWORD cBuffer );


//-----------------------------------------------------------------------------
//  Constants
//-----------------------------------------------------------------------------
const XomMgmtCmd c_aCmdList[] = {
    { "help",               strlen("help"),                 CMgmtInterface::MgmtCmdHelp,                NULL,   NULL },
    { "QueryIP",            strlen("QueryIP"),              CMgmtInterface::MgmtCmdQueryIP,             NULL,   NULL },
    { "UnBanIP",            strlen("UnBanIP"),              CMgmtInterface::MgmtCmdUnBanIP,             NULL,   NULL },
    { "ForceGatewayLookup", strlen("ForceGatewayLookup"),   CMgmtInterface::MgmtCmdForceGatewayLookup,  NULL,   NULL },
};

const DWORD c_dwNumOfCommands               = ARRAY_ELEMENTS(c_aCmdList);


const DWORD c_dwDefaultPacketBufferSize     = 1000;
const DWORD c_dwDefaultNumOfNics            = 1;
const DWORD c_dwDefaultCacheSize            = 10000;            // 10000 entries as a default cache size.
const DWORD c_dwDefaultCacheLifetime        = 1200;             // 20 minute default lifetime for the cache.
const DWORD c_dwDefaultSkewTime             = 360000;           // 5 minute default skew time.
const DWORD c_dwDefaultNumberofThreads      = 64;               // 64 default threads
const DWORD c_dwDefaultHashTableSize        = 26821;            // 26821 default number of hash table entries.
const DWORD c_dwDefaultPort                 = 3074;
const DWORD c_dwDefaultMaxLogLength         = 64;               // 64 bytes as a default log length maximum.
const DWORD c_dwDefaultMinLogRequestLength  = sizeof( XDS_LOG_REQUEST );
const DWORD c_dwDefaultMinICMPRequestLength = sizeof( XDS_ICMP_REQUEST );
const DWORD c_dwDefaultTOS                  = 0;
const DWORD c_dwDefaultTTL                  = 64;
const DWORD c_dwDefaultInfractionLimit      = 1;
const char  c_szDefaultICMPReplyAddr[]      = "10.10.10.10";    // default ICMP reply address
const DWORD c_dwDefaultGatewayInterval      = 300;              // 5 minutes between ARP lookups
const DWORD c_dwDefaultRetryInterval        = 10;               // retry arp lookups every 10 seconds
const DWORD c_dwDefaultEventThrottle        = 5;                // fire an event every 5 retries.

const DWORD c_dwLatestProtocolVersion       = 1;                // 1 is the current accepted protocol version.


const DWORD c_ShutdownTime                  = 1200000;          // 20 seconds to free memory and shut down.

const WCHAR c_szServiceName[]               = L"XDS";
const WCHAR c_szServiceDisplayName[]        = L"Xbox Diagnostics Service";
const WCHAR c_szServiceDescription[]        = L"Xbox Diagnostics Service";
const WCHAR c_szPerfBaseName[]              = L"XDSPerf";

const char  c_szNumOfNics[]                 = "XDS.NumOfNics";

const char  c_szLocalIP[]                   = "Nic%d.LocalIP";
const char  c_szVLanMACAddr[]               = "Nic%d.VLanMACAddr";
const char  c_szGatewayLookupInterval[]     = "Nic%d.GatewayLookupIntervalInSeconds";
const char  c_szRetryInterval[]             = "Nic%d.ARPRetryIntervalInSeconds";
const char  c_szRetryEventThrottle[]        = "Nic%d.ARPRetryEventThrottle";
const char  c_szDefaultGateway[]            = "Nic%d.DefaultGateway";


//-----------------------------------------------------------------------------
//  CXdsMain Implementation
//-----------------------------------------------------------------------------
CXdsMain::CXdsMain(void) : CNTService( c_szServiceName, c_szServiceDisplayName, c_szServiceDescription, c_szPerfBaseName, Component_xds )
{
    m_pPacketBuffer             = NULL;
    m_bIsComplete               = TRUE;
    m_pMgmtInterface            = NULL;
    m_pNicMgr                   = NULL;
    m_dwCacheSize               = 0;
    m_dwCacheLifetime           = 0;
    m_pCache                    = NULL;
    m_dwInfractionLimit         = 0;
    m_dwGatewayLookupInterval   = 0;
    m_dwARPRetryInterval        = 0;
    m_dwRetryEventThrottle      = 0;
    m_dwSkewTimeInMilliSecs     = 0;
    m_dwMaxLogLength            = 0;
    m_dwMinICMPRequestLength    = 0;
    m_dwMinLogRequestLength     = 0;
}

CXdsMain::~CXdsMain(void)
{
    m_pPacketBuffer = NULL;
    m_bIsComplete = TRUE;
    m_pMgmtInterface = NULL;
    m_pNicMgr = NULL;
    m_pCache = NULL;
    m_dwInfractionLimit = 0;
}

//-----------------------------------------------------------------------------
//  GetInstance:  Gets an instance of the XDS
//-----------------------------------------------------------------------------
CXdsMain* CXdsMain::GetInstance()
{
    if ( m_pInstance == NULL )
    {
        XOMASSERT( m_dwRefCount == 0 );
        m_pInstance = new CXdsMain();
        g_pService = m_pInstance;
        if ( m_pInstance == NULL )
        {
            // not enough memory to create XDS instance.
            XomNtEvent( XEVENT_XDS_CODE_29, "CXdsMain::GetInstance:  Failed to allocate instance memory.  Please ensure machine has enough available RAM to run this program");
            XomTrace( Xds, L_ERROR, "CXdsMain::GetInstance:  Failed to allocate instance memory.  Please ensure machine has enough available RAM to run this program");
            goto Exit;
        }
    }

    InterlockedIncrement( (LPLONG)&(m_dwRefCount) );

Exit:
    return m_pInstance;
}

//-----------------------------------------------------------------------------
//  ReleaseInstance:  Releases the instance of the Xds.
//-----------------------------------------------------------------------------
void CXdsMain::ReleaseInstance()
{
    LONG lValue = 0;
    XOMASSERT( m_dwRefCount > 0 && m_pInstance != NULL );
    lValue = InterlockedDecrement( (LPLONG)&(m_dwRefCount) );
    if ( lValue == 0 )
    {
        delete m_pInstance;
        m_pInstance = NULL;
    }
}

// Install / Uninstall return codes:
//
// 0: success
// 1: success, but reboot required
// 2: failure, reboot required then try again
// 3: failure, driver install (rawnic) failed
// 4: failure, service install failed, see install output
//
    
#define XDS_ERROR_SUCCESS                 0
#define XDS_ERROR_SUCCESS_REBOOT_REQUIRED 1
#define XDS_ERROR_FAILURE_REBOOT_REQUIRED 2
#define XDS_ERROR_FAILURE_DRIVER          3
#define XDS_ERROR_FAILURE_SERVICE         4

DWORD MapToReturnCode(BOOL fServiceSucceeded, BOOL fDriverSucceeded, BOOL fRebootRequired)
{
    // Map error conditions to return codes
    if (fRebootRequired)
    {
        return fDriverSucceeded && fServiceSucceeded 
            ? XDS_ERROR_SUCCESS_REBOOT_REQUIRED 
            : XDS_ERROR_FAILURE_REBOOT_REQUIRED;
    }
    else
    {
        if (!fServiceSucceeded)
            return XDS_ERROR_FAILURE_SERVICE;
        else if (!fDriverSucceeded)
            return XDS_ERROR_FAILURE_DRIVER;
        else
            return XDS_ERROR_SUCCESS;
    }
}

//-----------------------------------------------------------------------------
//  Install:  Handle all aspects of service installation.
//-----------------------------------------------------------------------------
DWORD CXdsMain::Install()
{
    DWORD dwRes;
    BOOL fRebootRequired   = FALSE;
    BOOL fDriverSucceeded  = TRUE;
    BOOL fServiceSucceeded = TRUE;
    CLargeStr strLog;

    // install the raw nic driver.
    fDriverSucceeded = RawnicInstallDriver( L"Xbox Live Diagnostic Service", &fRebootRequired, &strLog );
    InstallInfo("RawnicInstallDriver says reboot is%s required", fRebootRequired ? "" : " not");
    InstallInfo("%s", strLog.cstr());
    if (!fDriverSucceeded)
    {
        InstallInfo("Warning: RAWNIC driver install failed (reboot is%s required)", fRebootRequired ? "" : " not");
        InstallInfo("The XDS will not function without the RAWNIC driver, but it may be installed later.");
    }

    // install the xds service
    dwRes = CNTService::Install();    
    if( ERROR_SUCCESS != dwRes )
    {
        InstallInfo("Warning: Service install failed with Win32 error %d", dwRes);
        fServiceSucceeded = FALSE;
    }

    return MapToReturnCode(fServiceSucceeded, fDriverSucceeded, fRebootRequired);
}

//-----------------------------------------------------------------------------
//  Uninstall:  Handle all aspects of service uninstallation.
//-----------------------------------------------------------------------------
DWORD CXdsMain::Uninstall()
{
    DWORD dwRes;
    BOOL fRebootRequired   = FALSE;
    BOOL fDriverSucceeded  = TRUE;
    BOOL fServiceSucceeded = TRUE;
    CLargeStr strLog;

    // uninstall the xds service
    dwRes = CNTService::Uninstall();
    if( ERROR_FILE_NOT_FOUND == dwRes )
    {
        InstallInfo("Warning: XDS service appears to not be installed, skipping");
    }
    else if( ERROR_SUCCESS != dwRes )
    {
        InstallInfo("Warning: Service uninstall failed with Win32 error %d", dwRes);
        fServiceSucceeded = FALSE;
    }

    // uninstall the rawnic driver.
    fDriverSucceeded = RawnicUninstallDriver( L"Xbox Live Diagnostic Service", &fRebootRequired, &strLog );
    InstallInfo("RawnicUnistallDriver says reboot is%s required", fRebootRequired ? "" : " not");
    InstallInfo("%s", strLog.cstr());
    if (!fDriverSucceeded)
    {
        InstallInfo("Warning: RAWNIC driver uninstall failed (reboot is%s required)", fRebootRequired ? "" : " not");
    }

    return MapToReturnCode(fServiceSucceeded, fDriverSucceeded, fRebootRequired);
}

//-----------------------------------------------------------------------------
//  Start:  Initializes and starts the Xds service.
//-----------------------------------------------------------------------------
HRESULT CXdsMain::Start()
{
    HRESULT hr = S_OK;

    XOMASSERT( m_pPacketBuffer == NULL );
    XOMASSERT( m_pMgmtInterface == NULL );
    XOMASSERT( m_bIsComplete == TRUE );

    if ( !m_bIsComplete )
    {
		logtofile3("c:\\xds.log","CXdsMain::Start:  Xds service already started.\n");
        // the xds server is already running.
        XomNtEvent( XEVENT_XDS_CODE_32, "CXdsMain::Start:  Xds service already started.");
        XomTrace( Xds, L_ERROR, "CXdsMain::Start:  Xds service already started.");
        hr = E_FAIL;
        goto Exit;
    }

	logtofile3("c:\\xds.log","CXdsMain::Start:  Starting Xds.\n");
    XomTrace( Xds, L_NORMAL, "CXdsMain::Start:  Starting Xds.");

    //-------------------------------------------------------------
    // CONFIG
	logtofile3("c:\\xds.log","CXdsMain::Start:  Reading config data.\n");
    XomTrace( Xds, L_LOW, "CXdsMain::Start:  Reading config data.");
    hr = LoadConfig();
    if ( FAILED(hr) )
    {
		logtofile3("c:\\xds.log","CXdsMain::Start:  Failed to successfully load config data.  Please investigate this situation.  RESULT = %X\n", hr);
        // not enough memory to create Xds instance.
        XomNtEvent( XEVENT_XDS_CODE_33, "CXdsMain::Start:  Failed to successfully load config data.  Please investigate this situation.  RESULT = %X", hr);
        XomTrace( Xds, L_ERROR, "CXdsMain::Start:  Failed to successfully load config data.  Please investigate this situation.  RESULT = %X", hr);
        goto Exit;
    }

    // no shutdown event ... bummer.
    m_hShutdown = CreateEvent( NULL, FALSE, FALSE, NULL );
    if ( m_hShutdown == NULL )
    {
        hr = MAKE_HRESULT( SEVERITY_ERROR, FACILITY_WIN32, GetLastError() );
			logtofile3("c:\\xds.log","CXdsMain::Start:  Failed to create handle.  Please investigate this situation.  RESULT = %X\n", hr);
        XomNtEvent( XEVENT_XDS_CODE_34, "CXdsMain::Start:  Failed to create handle.  Please investigate this situation.  RESULT = %X", hr);
        XomTrace( Xds, L_ERROR, "CXdsMain::Start:  Failed to create handle.  Please investigate this situation.  RESULT = %X", hr);
        goto Exit;
    }

    //-------------------------------------------------------------
    // Initialize the perf counters
    //hr = g_Counters.Init();
    //if ( FAILED(hr) )
    //{
   //     XomNtEvent( XEVENT_XDS_CODE_35, "CXdsMain::Start:  Failed to initialize Perf Counters.  RESULT = 0x%X.", hr);
    //    XomTrace( Xds, L_ERROR, "CXdsMain::Start:  Failed to initialize Perf Counters.  RESULT = 0x%X.", hr);
    //    goto Exit;
    //}

    //-------------------------------------------------------------
    // Initialize completion port.
	logtofile3("c:\\xds.log","CXdsMain::Start:  Creating the completion port.\n");
    XomTrace( Xds, L_LOW, "CXdsMain::Start:  Creating the completion port.");
    hr = CCompletionPort::CreateInstance( 0, m_dwNumOfThreads, THREAD_PRIORITY_ABOVE_NORMAL, &m_pCompletionPort);
    if(FAILED(hr))
    {
		logtofile3("c:\\xds.log","CXdsMain::Start:  CompletionPort CreateInstance Failed with RESULT = 0x%X.\n", hr);
        XomNtEvent( XEVENT_XDS_CODE_36, "CXdsMain::Start:  CompletionPort CreateInstance Failed with RESULT = 0x%X.", hr);
        XomTrace( Xds, L_ERROR, "CXdsMain::Start:  CompletionPort CreateInstance Failed with RESULT = 0x%X.", hr);
        goto Exit;
    }

    //-------------------------------------------------------------
    // Initialize the session key
	logtofile3("c:\\xds.log","CXdsMain::Start:  Creating the session key.\n");
    XomTrace( Xds, L_LOW, "CXdsMain::Start:  Creating the session key.");
    HCRYPTPROV hRandCryptProv = NULL;
    if(!CryptAcquireContext( &hRandCryptProv, NULL, NULL, PROV_RSA_FULL, CRYPT_VERIFYCONTEXT))
    {
        if(!CryptAcquireContext( &hRandCryptProv, NULL, NULL, PROV_RSA_FULL, CRYPT_VERIFYCONTEXT  | CRYPT_NEWKEYSET))
        {
            hr = MAKE_HRESULT( SEVERITY_ERROR, FACILITY_WIN32,  GetLastError() );
			logtofile3("c:\\xds.log","CXdsMain::Start:  Failed to create cryptcontext. RESULT = 0x%X.\n", hr);
            XomNtEvent( XEVENT_XDS_CODE_37, "CXdsMain::Start:  Failed to create cryptcontext. RESULT = 0x%X.", hr);
            XomTrace( Xds, L_ERROR, "CXdsMain::Start:  Failed to create cryptcontext.  RESULT = 0x%X.", hr);
            goto Exit;
        }
    }
    if ( !CryptGenRandom( hRandCryptProv, sizeof(m_abSessionKey), (BYTE*)m_abSessionKey ) )
    {
        hr = MAKE_HRESULT( SEVERITY_ERROR, FACILITY_WIN32,  GetLastError() );
		logtofile3("c:\\xds.log","CXdsMain::Start:  Failed to generate session key.  RESULT = 0x%X.\n", hr);
        XomNtEvent( XEVENT_XDS_CODE_38, "CXdsMain::Start:  Failed to generate session key.  RESULT = 0x%X.", hr);
        XomTrace( Xds, L_ERROR, "CXdsMain::Start:  Failed to generate session key.  RESULT = 0x%X.", hr);
        goto Exit;
    }


    //-------------------------------------------------------------
    //  PACKET-BUFFER
	logtofile3("c:\\xds.log","CXdsMain::Start:  Creating packet buffer object.");
    XomTrace( Xds, L_LOW, "CXdsMain::Start:  Creating packet buffer object.");
    // create a new node bag.
    m_pPacketBuffer = new CSNPool();
    if ( m_pPacketBuffer == NULL )
    {
		logtofile3("c:\\xds.log","CXdsMain::Start:  Failed to allocated memory for the packet buffer handle.  Please ensure machine has enough available RAM to run this program.\n");
        // not enough memory to create Xds instance.
        XomNtEvent( XEVENT_XDS_CODE_39, "CXdsMain::Start:  Failed to allocated memory for the packet buffer handle.  Please ensure machine has enough available RAM to run this program.");
        XomTrace( Xds, L_ERROR, "CXdsMain::Start:  Failed to allocated memory for the packet buffer handle.  Please ensure machine has enough available RAM to run this program.");
        hr = E_OUTOFMEMORY;
        goto Exit;
    }
	
	logtofile3("c:\\xds.log","CXdsMain::Start:  Initialize the packet buffer.");
    XomTrace( Xds, L_LOW, "CXdsMain::Start:  Initialize the packet buffer.");
    hr = m_pPacketBuffer->Init( sizeof(PacketNode) , m_dwPacketBufferSize );
    if ( FAILED(hr) )
    {
		logtofile3("c:\\xds.log","CXdsMain::Start:  Failed to allocated memory for the packet buffer.  Please ensure machine has enough available RAM to run this program or modify config setting to work with the given resources.\n");
        // not enough memory to create Xds instance.
        XomNtEvent( XEVENT_XDS_CODE_40, "CXdsMain::Start:  Failed to allocated memory for the packet buffer.  Please ensure machine has enough available RAM to run this program or modify config setting to work with the given resources.");
        XomTrace( Xds, L_ERROR, "CXdsMain::Start:  Failed to allocated memory for the packet buffer.  Please ensure machine has enough available RAM to run this program or modify config setting to work with the given resources.");
        goto Exit;
    }

    //-------------------------------------------------------------
    // ActionNode Bag
	logtofile3("c:\\xds.log","CXdsMain::Start:  Setting up the Action Nodes.\n");
    XomTrace( Xds, L_LOW, "CXdsMain::Start:  Setting up the Action Nodes.");
    // create a tap listr
    hr = InitializeActionNodes();
    if ( FAILED(hr) )
    {
		logtofile3("c:\\xds.log","CXdsMain::Start:  Failed to initialize the Action Node Bag Buffer.  Please investigate.  RESULT = 0x%X\n", hr);
        // not enough memory to create Xds instance.
        XomNtEvent( XEVENT_XDS_CODE_41, "CXdsMain::Start:  Failed to initialize the Action Node Bag Buffer.  Please investigate.  RESULT = 0x%X", hr);
        XomTrace( Xds, L_ERROR, "CXdsMain::Start:  Failed to initialize the Action Node Bag Buffer.  Please investigate.  RESULT = 0x%X", hr);
        hr = E_OUTOFMEMORY;
        goto Exit;
    }

    //-------------------------------------------------------------
    // Cache
	logtofile3("c:\\xds.log","CXdsMain::Start:  Generating the cache.\n");
    XomTrace( Xds, L_LOW, "CXdsMain::Start:  Generating the cache.");
    m_pCache = new CXdsCache();
    if ( m_pCache == NULL )
    {
		logtofile3("c:\\xds.log","CXdsMain::Start:  Failed to allocate enough memory for IP Cache.\n");
        // not enough memory to create ip cache.
        XomNtEvent( XEVENT_XDS_CODE_42, "CXdsMain::Start:  Failed to allocate enough memory for IP Cache.");
        XomTrace( Xds, L_ERROR, "CXdsMain::Start:  Failed to allocate enough memory for IP Cache.");
        hr = E_OUTOFMEMORY;
        goto Exit;
    }

    // initialize the cache
    hr = m_pCache->Init( m_dwCacheLifetime, m_dwCacheSize, m_dwCacheHashTableSize, m_dwInfractionLimit );
    if ( FAILED(hr) )
    {
		logtofile3("c:\\xds.log","CXdsMain::Start:  Failed to initialize the cache.  RESULT = 0x%X\n", hr);
        // not enough memory to create ip cache.
        XomTrace( Xds, L_ERROR, "CXdsMain::Start:  Failed to initialize the cache.  RESULT = 0x%X", hr);
        goto Exit;
    }


    //-------------------------------------------------------------
    // Mgmt Interface
	logtofile3("c:\\xds.log","CXdsMain::Start:  Creating the XMGMT Interface.\n");
    XomTrace( Xds, L_LOW, "CXdsMain::Start:  Creating the XMGMT Interface.");
    // create a new mgmt interface
    m_pMgmtInterface = new CMgmtInterface();
    if ( m_pMgmtInterface == NULL )
    {
		logtofile3("c:\\xds.log", "CXdsMain::Start:  Failed to allocated memory for the Mgmt interface.  Please ensure machine has enough available RAM to run this program.\n");
        // not enough memory to create Xds instance.
        XomNtEvent( XEVENT_XDS_CODE_43, "CXdsMain::Start:  Failed to allocated memory for the Mgmt interface.  Please ensure machine has enough available RAM to run this program.");
        XomTrace( Xds, L_ERROR, "CXdsMain::Start:  Failed to allocated memory for the Mgmt interface.  Please ensure machine has enough available RAM to run this program.");
        hr = E_OUTOFMEMORY;
        goto Exit;
    }

    hr = m_pMgmtInterface->Initialize( c_dwNumOfCommands );
    if ( FAILED(hr) )
    {
		logtofile3("c:\\xds.log", "CXdsMain::Start:  Failed to initialize the Mgmt interface.  RESULT = 0x%X\n", hr );
        // not enough memory to create Xds instance.
        XomTrace( Xds, L_ERROR, "CXdsMain::Start:  Failed to initialize the Mgmt interface.  RESULT = 0x%X", hr );
        goto Exit;
    }

    // intialize mgmt the callbacks
    InitializeCallbacks();

    //-------------------------------------------------------------
    //  NicMgr/Vlan
	logtofile3("c:\\xds.log", "CXdsMain::Start:  Initializing NicMgr.\n");
    XomTrace( Xds, L_LOW, "CXdsMain::Start:  Initializing NicMgr.");
    m_pNicMgr = CNicMgr::GetInstance();

    hr = m_pNicMgr->Initialize( m_dwNumOfNics, m_bUseArpThread );
    if ( FAILED(hr) )
    {
		logtofile3("c:\\xds.log","CXdsMain::Start:  Failed to initialize the Nic Mgr.  Result= 0x%X\n", hr);
        // not enough memory to create Xds instance.
        XomNtEvent( XEVENT_XDS_CODE_44, "CXdsMain::Start:  Failed to initialize the Nic Mgr.  Result= 0x%X", hr);
        XomTrace( Xds, L_ERROR, "CXdsMain::Start:  Failed to initialize the Nic Mgr.  Result= 0x%X", hr);
        goto Exit;
    }

    // load the nic configuration.
    hr = LoadNicConfig();
    if ( FAILED(hr) )
    {
		logtofile3("c:\\xds.log","CXdsMain::Start:  Failed to configure the Nic Mgr.  Result= 0x%X\n", hr);
        // not enough memory to create Xds instance.
        XomNtEvent( XEVENT_XDS_CODE_45, "CXdsMain::Start:  Failed to configure the Nic Mgr.  Result= 0x%X", hr);
        XomTrace( Xds, L_ERROR, "CXdsMain::Start:  Failed to configure the Nic Mgr.  Result= 0x%X", hr);
        goto Exit;
    }

    // create the health interop instances. do this last after everything else has been 
    // initialized, so we don't get any false positives.
    hr = m_pHealthInterop.CoCreateInstance( __uuidof(HealthInterop) );
    if ( FAILED(hr) )
    {
		logtofile3("c:\\xds.log","CXdsMain::LoadConfig failed to instantiate HealthInterop "
            "with hr: 0x%08X. Verify xblhealthcheck.dll is in the GAC and it "
            "has been registered with regasm.exe, making sure to use the proper "
            "32 or 64 bit version.  Also verify the various XBL platform DLLs are "
            "in the GAC as well.", 
            hr);
        XomNtEvent(XEVENT_XDS_CONFIG_HEALTHINTEROP_CREATE,
            "CXdsMain::LoadConfig failed to instantiate HealthInterop "
            "with hr: 0x%08X. Verify xblhealthcheck.dll is in the GAC and it "
            "has been registered with regasm.exe, making sure to use the proper "
            "32 or 64 bit version.  Also verify the various XBL platform DLLs are "
            "in the GAC as well.", 
            hr);
        goto Exit;
    }

    // and fire up the http health listener for this component
    hr = m_pHealthInterop->Initialize(Component_xds, (LONG_PTR)::GetModuleHandle(NULL));
    if ( FAILED(hr) )
    {
		logtofile3("c:\\xds.log","CXdsMain::LoadConfig failed to call Initialize on the "
            "HealthInterop instance for component %S with hr: 0x%08X.",
            (BSTR)Component_xds, hr);
			
        XomNtEvent(XEVENT_XDS_CONFIG_HEALTHINTEROP_INIT,
            "CXdsMain::LoadConfig failed to call Initialize on the "
            "HealthInterop instance for component %S with hr: 0x%08X.",
            (BSTR)Component_xds, hr);
        goto Exit;
    }
	
    logtofile3("c:\\xds.log","CXdsMain::Start:  Successfully started Xds.");
    XomNtEvent( XEVENT_XDS_INFO_0, "CXdsMain::Start:  Successfully started Xds.");
    XomTrace( Xds, L_NORMAL, "CXdsMain::Start:  Successfully started Xds.");
    m_bIsComplete = FALSE;

Exit:
    return hr;
}

//-----------------------------------------------------------------------------
//  Run:  runs until everything is quit.
//-----------------------------------------------------------------------------
HRESULT CXdsMain::Run()
{
    HRESULT hr = S_OK;

    WaitForSingleObject( ShutdownEvent(), INFINITE );

    return hr;
}

//-----------------------------------------------------------------------------
//  Term:  Termintates Xds service.
//-----------------------------------------------------------------------------
HRESULT CXdsMain::Term()
{
    HRESULT hr = S_OK;

    XOMASSERT( m_pActionBag != NULL );
    XOMASSERT( m_pMgmtInterface != NULL);
    XOMASSERT( m_pCompletionPort != NULL );
    XOMASSERT( m_pNicMgr != NULL );

    //-----
    m_pNicMgr->TerminateThreads();
    CNicMgr::ReleaseInstance();
    m_pNicMgr = NULL;

    // TODO:  (lohab) I should block here until the completion port thread is dead....

    // blow away the completion port
    if ( m_pCompletionPort )
    {
        m_pCompletionPort->Shutdown();
        hr = m_pCompletionPort->Release();
        if ( FAILED(hr) )
        {
            XomNtEvent( XEVENT_XDS_CODE_46, "CXdsMain::RunService:  We experienced troubles release down the completion port.  RESULT = 0x%X", hr );
            XomTrace( Xds, L_ERROR, "CXdsMain::RunService:  We experienced troubles release down the completion port.  RESULT = 0x%X", hr );
        }

        m_pCompletionPort = NULL;
    }

    // Mgmt Interface
    if ( m_pMgmtInterface )
    {
        delete m_pMgmtInterface;
        m_pMgmtInterface = NULL;
    }

    // get ride of the action nodes.
    hr = CleanActionNodes();
    if ( FAILED(hr) )
    {
        XomNtEvent( XEVENT_XDS_CODE_47, "CXdsMain::RunService:  Failed to destroy the Action node bag during termination.  Please investigate.  RESULT = 0x%X", hr );
        XomTrace( Xds, L_ERROR, "CXdsMain::RunService:  Failed to destroy the Action node bag during termination.  Please investigate.  RESULT = 0x%X", hr );
    }


    // blow away the cache.
    m_pCache->Term();
    delete m_pCache;
    m_pCache = NULL;


    // delete the packet buffer.
    delete m_pPacketBuffer;

    m_bIsComplete = TRUE;

    XomNtEvent( XEVENT_XDS_INFO_1 ,"CXdsMain::Term:  Successfully terminated Xds service.");
    XomTrace( Xds, L_NORMAL ,"CXdsMain::Term:  Successfully terminated Xds service.");

    return hr;
}


//-----------------------------------------------------------------------------
//  InitService:  initialize the Xds service
//      overrides:  Initializes the service.
//-----------------------------------------------------------------------------
HRESULT CXdsMain::InitService( DWORD dwArgc, LPWSTR *pszArgv )
{
    return Start();
}

//-----------------------------------------------------------------------------
//  InitService:  initialize the Xds service
//      overrides:  run the service.
//-----------------------------------------------------------------------------
HRESULT CXdsMain::RunService( BOOL *pfServiceRan )
{
    HRESULT hr = S_OK;
    CXdsAction* pAction = NULL;

    hr = Run();
    if ( FAILED( hr ) )
    {
		logtofile3("c:\\xds.log","CXdsMain::RunService:  Failed to stop properly. 0x%X\n", hr);
        XomNtEvent( XEVENT_XDS_CODE_48, "CXdsMain::RunService:  Failed to stop properly. 0x%X", hr);
        goto Exit;
    }
    *pfServiceRan = TRUE;

    Term();
Exit:
    return hr;
}


//-----------------------------------------------------------------------------
//  LoadConfig:  Loads config data from Xds.ini
//-----------------------------------------------------------------------------
HRESULT CXdsMain::LoadConfig()
{
    HRESULT hr = S_OK;

    XomLog(Xds, "---------------------------------------------------" );
    XomLog(Xds, "   XDS Config Settings" );
    XomLog(Xds, "---------------------------------------------------" );

    // create the config db instance for all KDCs
    hr = m_pConfig.CoCreateInstance(  __uuidof(ConfigInterop) );
    if ( FAILED(hr) )
    {
        XomTrace(Xds, L_ERROR, "CXdsMain::LoadConfig: Failed to create instance of the configDB interface.  Please investigate.  hr = 0x%X", hr);
        XomNtEvent( XEVENT_XDS_CODE_49, "CXdsMain::LoadConfig: Failed to create instance of the configDB interface.  Please investigate.  hr = 0x%X", hr);
        goto Exit;
    }

    // Setup notification handler for changed values
    m_pConfigListener = new CXDSConfigListener();
    if (m_pConfigListener != NULL)
    {
        hr = m_pConfig->putref_ConfigListener(m_pConfigListener);
        if (FAILED(hr))
        {
            XomNtEvent( XEVENT_XDS_CODE_49, "(%s:%d) CXdsMain::LoadConfig: failed to register CXBaseConfigListener object, hr=0x%08X", 
                __FILE__,
                __LINE__,
                hr
                );

            hr = HRESULT_FROM_WIN32(ERROR_SERVER_DISABLED);
            goto Exit;
        }
    }
    else
    {
        XomTrace( Xds, L_ERROR, "(%s:%d) CXdsMain::LoadConfig:: failed to instantiate CXBaseConfigListener.",
            __FILE__,
            __LINE__
            );

        hr = E_OUTOFMEMORY;
        goto Exit;
    }

    //------------------------------------------------------------------
    //  Get the packet size buffer.
    m_dwPacketBufferSize      = GetDWORDSetting( Setting_xds_packetBufferSize, c_dwDefaultPacketBufferSize );

    //------------------------------------------------------------------
    //  Read cache table size.
    m_dwCacheSize             = GetDWORDSetting( Setting_xds_cacheSize,  c_dwDefaultCacheSize );

    //------------------------------------------------------------------
    //  Read cache table size.
    m_dwCacheHashTableSize    = GetDWORDSetting( Setting_xds_cacheHashTableSize, c_dwDefaultHashTableSize );

    //------------------------------------------------------------------
    //  Read cache lifetime (seconds)
    m_dwCacheLifetime         = GetDWORDSetting( Setting_xds_eventCacheThrottleLifeTimeInSeconds, c_dwDefaultCacheLifetime );

    //------------------------------------------------------------------
    //  Read the number of threads in completion port.
    m_dwNumOfThreads          = GetDWORDSetting( Setting_xds_numberOfProcessingThreads , c_dwDefaultNumberofThreads );

    //------------------------------------------------------------------
    //  Load the port we want to read from all the time.
    m_dwPort                  = GetDWORDSetting( Setting_xds_port , c_dwDefaultPort );

    //------------------------------------------------------------------
    //  get the infraction limit.
    m_dwInfractionLimit       = GetDWORDSetting( Setting_xds_infactionLimitPerMinute , c_dwDefaultInfractionLimit );

    m_dwGatewayLookupInterval = GetDWORDSetting( Setting_xds_gatewayLookupIntervalInSeconds, c_dwDefaultGatewayInterval );
    m_dwARPRetryInterval      = GetDWORDSetting( Setting_xds_ARPRetryIntervalInSeconds, c_dwDefaultRetryInterval );
    m_dwRetryEventThrottle    = GetDWORDSetting( Setting_xds_ARPRetryEventThrottle,  c_dwDefaultEventThrottle );
    if ( m_dwRetryEventThrottle == 0 )
    {
        m_dwARPRetryInterval = c_dwDefaultEventThrottle;
        XomTrace(Xds, L_WARNING, "CXdsMain::LoadConfig: The ARP retry interval cannot be zero.  The value has been modified to the server default %d.", c_dwDefaultEventThrottle);
        XomNtEvent( XEVENT_XDS_CONFIG_5, "CXdsMain::LoadConfig: The ARP retry interval cannot be zero.  The value has been modified to the server default %d.", c_dwDefaultEventThrottle);
    }

    m_bTOS                    = (BYTE)GetDWORDSetting( Setting_xds_TOS , c_dwDefaultTOS );
    m_bTTL                    = (BYTE)GetDWORDSetting( Setting_xds_TTL , c_dwDefaultTTL );

    m_dwSkewTimeInMilliSecs   = GetDWORDSetting( Setting_xds_skewTimeInMilliSecs, c_dwDefaultSkewTime );
    m_dwMaxLogLength          = GetDWORDSetting( Setting_xds_maxLogLength , c_dwDefaultMaxLogLength );
    m_dwMinICMPRequestLength  = GetDWORDSetting( Setting_xds_minICMPRequestLength , c_dwDefaultMinICMPRequestLength);
    m_dwMinLogRequestLength   = GetDWORDSetting( Setting_xds_minLogRequestLength , c_dwDefaultMinLogRequestLength);
    

    //------------------------------------------------------------------
    //  Arp thread usage flag.
    m_bUseArpThread = TRUE;

    //------------------------------------------------------------------
    //  Read the ICMP reply IP address.
    char szIpAddr[64];
    ZeroMemory( szIpAddr , sizeof( szIpAddr ) );
    GetStringSetting( (LPSTR)szIpAddr, ARRAY_ELEMENTS(szIpAddr), Setting_xds_ICMPReplyAddr, c_szDefaultICMPReplyAddr );
    m_dwICMPReplyAddr = (DWORD)StringToIp( szIpAddr );

    m_dwNumOfNics = c_dwDefaultNumOfNics;
 
    XomLog(Xds, "---------------------------------------------------" );
    
Exit:
    return hr;    
}


//  -- this implements a possible XDS configuration using common config
//-----------------------------------------------------------------------------
//  LoadNicConfig:  Loads config data from Xds.ini for Nic Mgr
//-----------------------------------------------------------------------------
HRESULT CXdsMain::LoadNicConfig()
{
    HRESULT hr      = S_OK;
    BOOL    bRes    = TRUE;
    DWORD   dwNumOfNics = 0;
    DWORD   dwX     = 0;
    char*   szBuf;

    XomLog(Xds, "---------------------------------------------------" );
    XomLog(Xds, "   XDS Config Nic Settings" );
    XomLog(Xds, "---------------------------------------------------" );
        
    //------------------------------------------------------------------
    //  Read and build interfaces for all nics.
    GetXOMSetting( &m_dwNumOfNics, c_szNumOfNics, c_dwDefaultNumOfNics );

    XOMASSERT( m_pNicMgr != NULL );
    
    // for each nic...
    for ( dwX = 0; dwX < m_dwNumOfNics; dwX++ )
    {
        char szParamName[32];
        DWORD dwIP = 0;
        DWORD dwId = 0;
        DWORD dwGatewayIP = 0;
        DWORD m_dwGatewayLookupInterval = 0;
        DWORD m_dwARPRetryInterval = 0;
        DWORD m_dwRetryEventThrottle = 0;
        char* pszMacAddr = NULL;
        CEnetAddr eaAddr;
        BYTE * pEthernetAddr = NULL;

        // collect the params.        
        _snprintf( szParamName, ARRAY_ELEMENTS(szParamName), c_szLocalIP, dwX );
        GetXOMSetting( &szBuf, szParamName, "192.168.1.149" );
        XOMASSERT( szBuf != NULL );
        dwIP = (DWORD)StringToIp( szBuf );
        if ( dwIP == 0 )
        {
            // invalid IP?  
            continue;
        }

        _snprintf( szParamName, ARRAY_ELEMENTS(szParamName), c_szDefaultGateway, dwX );
        GetXOMSetting( &szBuf, szParamName, "192.168.1.1" );
        XOMASSERT( szBuf != NULL );
        dwGatewayIP = (DWORD)StringToIp( szBuf );
        if ( dwGatewayIP == 0 )
        {
            // invalid IP?  
            continue;
        }
        
        _snprintf( szParamName, ARRAY_ELEMENTS(szParamName), c_szVLanMACAddr, dwX );
        GetXOMSetting( &pszMacAddr, szParamName, "00155D019102" );
        HexToBin( pszMacAddr, strlen(pszMacAddr), &pEthernetAddr);

        eaAddr.SetZero();
        memcpy( eaAddr._ab, pEthernetAddr, sizeof(eaAddr) );
        delete pEthernetAddr;

        _snprintf( szParamName, ARRAY_ELEMENTS(szParamName), c_szGatewayLookupInterval, dwX );
        GetXOMSetting( &m_dwGatewayLookupInterval, szParamName, c_dwDefaultGatewayInterval );

        _snprintf( szParamName, ARRAY_ELEMENTS(szParamName), c_szRetryInterval, dwX );
        GetXOMSetting( &m_dwARPRetryInterval, szParamName, c_dwDefaultRetryInterval );

        _snprintf( szParamName, ARRAY_ELEMENTS(szParamName), c_szRetryEventThrottle, dwX );
        GetXOMSetting( &m_dwRetryEventThrottle, szParamName, c_dwDefaultEventThrottle );

        // add a new node to the nic mgr.  Dont' forget to change to milliseconds.
        hr = m_pNicMgr->Add(    eaAddr, 
                                dwIP, 
                                dwGatewayIP, 
                                m_dwGatewayLookupInterval *1000, 
                                m_dwARPRetryInterval * 1000, 
                                m_dwRetryEventThrottle,
                                m_dwPort,
                                &dwId );
        if ( FAILED(hr) )
        {
            XomTrace(Xds, L_WARNING, "CXdsMain::LoadNicConfig:  Failed to add Nic #%d.  Result = 0x%X", dwX, hr );
            continue;
        }
        
    }

    // make sure we at least have 1 nic
    if ( m_pNicMgr->GetNumOfNics() == 0 )
    {
        XomTrace(Xds, L_WARNING, "CXdsMain::LoadNicConfig:  No Nics present.  Please make sure this is properly configured." );
        hr = E_FAIL;
        goto Exit;
    }
 
    XomLog(Xds, "---------------------------------------------------" );

Exit:
    return hr;    
}

/*
HRESULT CXdsMain::LoadNicConfig()
{
    HRESULT hr      = S_OK;
    BOOL    bRes    = TRUE;
    DWORD   dwNumOfNics = 0;
    DWORD   dwX     = 0;
    char*   szBuf;
    char szParamName[32];
    CComBSTR bstrIPAddr;
    CComBSTR bstrDefaultGatewayAddr;
    CComBSTR bstrMacStr;
    DWORD dwIP = 0;
    DWORD dwId = 0;
    DWORD dwPort = 0;
    DWORD dwGatewayIP = 0;
    char* pszVlanMacAddr = NULL;
    CComBSTR bstrServerName;
    CComPtr<IInterfaceInfo> pInterfaceInfo;    
    CEnetAddr eaAddr;
    BYTE * pEthernetAddr = NULL;
	logtofile3("c:\\xds.log","---------------------------------------------------\n" );
    XomLog(Xds, "---------------------------------------------------" );
	logtofile3("c:\\xds.log","   XDS Config Nic Settings\n" );
    XomLog(Xds, "   XDS Config Nic Settings" );
	logtofile3("c:\\xds.log","---------------------------------------------------\n" );
    XomLog(Xds, "---------------------------------------------------" );


    XOMASSERT( m_pNicMgr != NULL );

    // TODO:  Add interface enumeration should it become available.
    
    hr = m_pConfig->get_Server( &bstrServerName );
    if (FAILED(hr))
    {
		logtofile3("c:\\xds.log","CUAMain::LoadConfig  Failed to get the server name for XDS.  RESULT = 0x%X\n", hr);
        XomTrace( Xds, L_WARNING, "CUAMain::LoadConfig  Failed to get the server name for XDS.  RESULT = 0x%X", hr);
        XomNtEvent( XEVENT_XDS_CODE_50, "CUAMain::LoadConfig  Failed to get the server name for XDS.  RESULT = 0x%X", hr);
        goto Exit;
    }
    
    hr = m_pConfig->GetInterface( bstrServerName, Interface_xds, &pInterfaceInfo);
    if (FAILED(hr))
    {
		logtofile3("c:\\xds.log","CUAMain::LoadConfig  Failed to get config interface for XDS.  RESULT = 0x%X", hr);
        XomTrace( Xds, L_WARNING, "CUAMain::LoadConfig  Failed to get config interface for XDS.  RESULT = 0x%X", hr);
        XomNtEvent( XEVENT_XDS_CODE_51, "CUAMain::LoadConfig  Failed to get config interface for XDS.  RESULT = 0x%X", hr);
        goto Exit;
    }

    //------------------------------------------------------------------
    //  Read the ip address
    hr = pInterfaceInfo->get_IPAddressString( &bstrIPAddr );
    if ( FAILED(hr) || bstrIPAddr.m_str == NULL )
    {
		logtofile3("c:\\xds.log","CXdsMain::LoadConfig  Failed to get a valid IP address for Xds.  RESULT = 0x%X", hr);
        XomTrace( Xds, L_WARNING, "CXdsMain::LoadConfig  Failed to get a valid IP address for Xds.  RESULT = 0x%X", hr);
        XomNtEvent( XEVENT_XDS_CODE_52, "CXdsMain::LoadConfig  Failed to get a valid IP address for Xds.  RESULT = 0x%X", hr);
        goto Exit;
    }
	logtofile3("c:\\xds.log","CXdsMain::LoadConfig  IPAddr=%S.  ", bstrIPAddr );
    XomTrace( Xds, L_NORMAL, "CXdsMain::LoadConfig  IPAddr=%S.  ", bstrIPAddr );
    dwIP = (DWORD)StringToIp( CW2A(bstrIPAddr) );
    if ( dwIP == 0 )
    {
		logtofile3("c:\\xds.log","CXdsMain::LoadConfig:  The given IP address is invalid (IPAddr = %S).  RESULT = 0x%X", bstrIPAddr, hr);
        XomTrace( Xds, L_WARNING, "CXdsMain::LoadConfig:  The given IP address is invalid (IPAddr = %S).  RESULT = 0x%X", bstrIPAddr, hr);
        XomNtEvent( XEVENT_XDS_CONFIG_1, "CXdsMain::LoadConfig:  The given IP address is invalid (IPAddr = %S).  RESULT = 0x%X", bstrIPAddr, hr);
        goto Exit;
    }

    //------------------------------------------------------------------
    //  Read the default gateway ipaddress
    hr = pInterfaceInfo->get_IPDefaultGatewayString( &bstrDefaultGatewayAddr );
    if ( FAILED(hr) )
    {
		logtofile3("c:\\xds.log","CXdsMain::LoadConfig:  Failed to get the info 1 setting with the default gateway ip address.  Using default of 1.  RESULT = 0x%X", hr);
        XomTrace( Xds, L_WARNING, "CXdsMain::LoadConfig:  Failed to get the info 1 setting with the default gateway ip address.  Using default of 1.  RESULT = 0x%X", hr);
        XomNtEvent( XEVENT_XDS_CODE_53, "CXdsMain::LoadConfig:  Failed to get the info 1 setting with the default gateway ip address.  Using default of 1.  RESULT = 0x%X", hr);
        goto Exit;
    }
    XomTrace( Xds, L_NORMAL, "CXdsMain::LoadConfig  Default Gateway Ip=.  ", bstrDefaultGatewayAddr );
    dwGatewayIP = (DWORD)StringToIp( CW2A(bstrDefaultGatewayAddr) );
    if ( dwGatewayIP == 0 )
    {
		logtofile3("c:\\xds.log","CXdsMain::LoadConfig:  The given Default Gateway address is invalid (IPAddr = %S).  RESULT = 0x%X", bstrIPAddr, hr);
        XomTrace( Xds, L_WARNING, "CXdsMain::LoadConfig:  The given Default Gateway address is invalid (IPAddr = %S).  RESULT = 0x%X", bstrIPAddr, hr);
        XomNtEvent( XEVENT_XDS_CONFIG_2, "CXdsMain::LoadConfig:  The given Default Gateway address is invalid (IPAddr = %S).  RESULT = 0x%X", bstrIPAddr, hr);
        goto Exit;
    }
        
    //------------------------------------------------------------------
    //  Read the mac address for this interface.
    hr = pInterfaceInfo->get_Mac( &bstrMacStr );
    if ( FAILED(hr) )
    {
		logtofile3("c:\\xds.log","CXdsMain::LoadConfig:  Failed to get the Mac setting containing the MacAddr string.  Using default of 1.  RESULT = 0x%X", hr);
        XomTrace( Xds, L_WARNING, "CXdsMain::LoadConfig:  Failed to get the Mac setting containing the MacAddr string.  Using default of 1.  RESULT = 0x%X", hr);
        XomNtEvent( XEVENT_XDS_CODE_54, "CXdsMain::LoadConfig:  Failed to get the Mac setting containing the MacAddr string.  Using default of 1.  RESULT = 0x%X", hr);
        goto Exit;
    }
	logtofile3("c:\\xds.log","CXdsMain::LoadConfig:  Vlan Config String=%S.  ", bstrMacStr );
    XomTrace( Xds, L_NORMAL, "CXdsMain::LoadConfig:  Vlan Config String=%S.  ", bstrMacStr );
    HexToBin( CW2A(bstrMacStr), bstrMacStr.Length(), &pEthernetAddr);

    eaAddr.SetZero();
    memcpy( eaAddr._ab, pEthernetAddr, sizeof(eaAddr) );
    delete pEthernetAddr;

    //------------------------------------------------------------------
    //  Read the port for this interface.
    hr = pInterfaceInfo->get_Port( (long*)&dwPort );
    if ( FAILED(hr) )
    {
		logtofile3("c:\\xds.log","CXdsMain::LoadConfig:  Failed to get the info 2 setting containing the Vlan Configuration string.  Using default of 1.  RESULT = 0x%X", hr);
        XomTrace( Xds, L_WARNING, "CXdsMain::LoadConfig:  Failed to get the info 2 setting containing the Vlan Configuration string.  Using default of 1.  RESULT = 0x%X", hr);
        XomNtEvent( XEVENT_XDS_CODE_55, "CXdsMain::LoadConfig:  Failed to get the info 2 setting containing the Vlan Configuration string.  Using default of 1.  RESULT = 0x%X", hr);
        goto Exit;
    }
    
    // add a new node to the nic mgr.  Dont' forget to change to milliseconds.
    hr = m_pNicMgr->Add(    eaAddr, 
                            dwIP, 
                            dwGatewayIP, 
                            m_dwGatewayLookupInterval *1000, 
                            m_dwARPRetryInterval * 1000, 
                            m_dwRetryEventThrottle, 
                            dwPort,
                            &dwId );
    if ( FAILED(hr) )
    {
		logtofile3("c:\\xds.log","CXdsMain::LoadNicConfig:  Failed to add Nic.  Result = 0x%X", dwX, hr );
        XomTrace(Xds, L_WARNING, "CXdsMain::LoadNicConfig:  Failed to add Nic.  Result = 0x%X", dwX, hr );
        goto Exit;
    }
	logtofile3("c:\\xds.log","---------------------------------------------------" );
    XomLog(Xds, "---------------------------------------------------" );

Exit:
    return hr;
}
*/

HRESULT CXdsMain::Reload(struct ISettingChangeEventArgs * eventArgs)
{
    CComBSTR SettingChange;
    CComBSTR bsValueNew = CComBSTR(NULL);
    HRESULT hr = S_OK;

    if (eventArgs == NULL)
    {
        hr = E_POINTER;
        goto lDone;
    }

    hr = eventArgs->get_Setting(&SettingChange);
    if (FAILED(hr))
    {
        goto lDone;
    }

    hr = eventArgs->get_ValueNew(&bsValueNew);
    if (FAILED(hr))
    {
        goto lDone;
    }

    hr = ReloadSetting( SettingChange, bsValueNew );
    if (FAILED(hr))
    {
        goto lDone;
    }

lDone:
    return hr;
}

//------------------------------------------------------------------
// ReloadSetting:  Taking the setting Id... this function will update 
//   the system setting to the new value.
//------------------------------------------------------------------
HRESULT CXdsMain::ReloadSetting( CComBSTR SettingChange, CComBSTR bsValueNew )
{
	HRESULT hr = S_OK;

	if (Setting_xds_infactionLimitPerMinute == SettingChange)
	{
		//  get the infraction limit.
		_snwscanf( bsValueNew.m_str, bsValueNew.Length(), L"%u", &m_dwInfractionLimit );
	}
	else if (Setting_xds_gatewayLookupIntervalInSeconds == SettingChange)
	{
		_snwscanf( bsValueNew.m_str, bsValueNew.Length(), L"%u", &m_dwGatewayLookupInterval );
		hr = m_pNicMgr->ModifyPollTime( 0, m_dwGatewayLookupInterval );
	}
	else if (Setting_xds_ARPRetryIntervalInSeconds == SettingChange)
	{
		_snwscanf( bsValueNew.m_str, bsValueNew.Length(), L"%u", &m_dwARPRetryInterval );
		hr = m_pNicMgr->ModifyRetryInterval( 0, m_dwARPRetryInterval );
	}
	else if (Setting_xds_ARPRetryEventThrottle == SettingChange)
	{
		_snwscanf( bsValueNew.m_str, bsValueNew.Length(), L"%u", &m_dwRetryEventThrottle );
		if ( m_dwRetryEventThrottle == 0 )
		{
			m_dwARPRetryInterval = c_dwDefaultEventThrottle;
			XomTrace(Xds, L_WARNING, "CXdsMain::LoadConfig: The ARP retry interval cannot be zero.  The value has been modified to the server default %d.", c_dwDefaultEventThrottle);
			XomNtEvent( XEVENT_XDS_CONFIG_5, "CXdsMain::LoadConfig: The ARP retry interval cannot be zero.  The value has been modified to the server default %d.", c_dwDefaultEventThrottle);
		}

		// change the event throttle for all nics.
		//  note that we only have one at this time.
		hr = m_pNicMgr->ModifyEventThrottle( 0, m_dwRetryEventThrottle );
	}
	else if (Setting_xds_TOS == SettingChange)
	{
		DWORD dwTemp = 0;
		_snwscanf( bsValueNew.m_str, bsValueNew.Length(), L"%u", &dwTemp );
		m_bTOS = (BYTE)dwTemp;
	}
	else if (Setting_xds_skewTimeInMilliSecs == SettingChange)
	{
		_snwscanf( bsValueNew.m_str, bsValueNew.Length(), L"%u", &m_dwSkewTimeInMilliSecs );
	}
	else if (Setting_xds_maxLogLength == SettingChange)
	{
		_snwscanf( bsValueNew.m_str, bsValueNew.Length(), L"%u", &m_dwMaxLogLength );
	}
	else if (Setting_xds_minICMPRequestLength == SettingChange)
	{
		_snwscanf( bsValueNew.m_str, bsValueNew.Length(), L"%u", &m_dwMinICMPRequestLength );
	}
	else if (Setting_xds_minLogRequestLength == SettingChange)
	{
		_snwscanf( bsValueNew.m_str, bsValueNew.Length(), L"%u", &m_dwMinLogRequestLength );
	}        
	else if (Setting_xds_TTL == SettingChange)
	{
		DWORD dwTemp = 0;
		_snwscanf( bsValueNew.m_str, bsValueNew.Length(), L"%u", &dwTemp );
		m_bTTL = (BYTE)dwTemp;
	}
	else if (Setting_xds_ICMPReplyAddr == SettingChange)
	{
		//  Read the ICMP reply IP address.
		char szIpAddr[64];
		ZeroMemory( szIpAddr , sizeof( szIpAddr ) );
		_snprintf( szIpAddr, ARRAYSIZE( szIpAddr ), "%S", bsValueNew.m_str );
		m_dwICMPReplyAddr = (DWORD)StringToIp( szIpAddr );        
	}
	else
	{
		XomTrace( Xds, L_WARNING, "CXdsMain::LoadConfig:  A new setting has been detected in the npdb however XDS does not support it's dynamic reload.  A restart of the service is required to engage this change.");
		XomNtEvent( XEVENT_XDS_CODE_49, "CXdsMain::LoadConfig:  A new setting has been detected in the npdb however XDS does not support it's dynamic reload.  A restart of the service is required to engage this change.");
	}

	return hr;
}


//------------------------------------------------------------------
// QueuePacket:  Gets a node from the buffer and puts the packet
//          on the processing IOCompletion port queue.
//------------------------------------------------------------------
HRESULT CXdsMain::QueuePacket( PacketNode* pPacket )
{
    HRESULT hr = S_OK;
    DWORD dwPacketSize = 0;
    DWORD dwSrcIP = 0;
    CXdsAction* pAction = NULL;
    CIpHdr *pIPHdr = NULL;

    XOMASSERT( pPacket != NULL );
    if ( pPacket == NULL )
    {        
        XomTrace( Xds, L_ERROR, "CXdsMain::QueuePacket:  Why is this packet NULL at this time... DO NOT DO THIS! FIX YOUR CODE!!!" );
        hr = E_INVALIDARG;
        goto Exit;
    }    

    // check if this packet is big enough for me to look at.
    if (( pPacket->m_cData < sizeof(CEnetAddr) + sizeof(CIpHdr) + sizeof(CUdpHdr) ) || (! m_pNicMgr->IsPacketForMe( pPacket ) ))
    {
        // silly this packet isn't for you... don't process any further.
        goto Exit;
    }

    // perf counter number of requests.
    g_Counters.IncrementValue32( XDS_REQUESTS_PER_SEC_COUNTER, 1);
    g_Counters.IncrementValue64( XDS_REQUESTS_COUNTER, 1);

    // check the size of the packet
    if ( pPacket->m_cData < sizeof( XDS_REQUEST_HEADER ) + sizeof(CEnetAddr) + sizeof(CIpHdr) + sizeof(CUdpHdr) )
    {
        XomTrace( Xds, L_LOW, "CXdsMain::QueuePacket:  Packet is too small, doesn't meet minimum requirements. Size = %d.  SrcIP = %d.%d.%d.%d.",
            pPacket->m_cData,
            ((BYTE*)&(dwSrcIP))[0],
            ((BYTE*)&(dwSrcIP))[1],
            ((BYTE*)&(dwSrcIP))[2],
            ((BYTE*)&(dwSrcIP))[3] );
        g_Counters.IncrementValue32( XDS_INVALID_REQUESTS_PER_SEC_COUNTER, 1);
        g_Counters.IncrementValue64( XDS_INVALID_REQUESTS_COUNTER, 1);
        goto Exit;
    }
    
    pIPHdr = (CIpHdr*)(pPacket->GetIPHdr());

    XomTrace(Xds, L_LOW, "CXdsMain::QueuePacket:  Queueing Packet.  SIZE:%d  FROM:%d.%d.%d.%d  TO:%d.%d.%d.%d, Id= %d",
                                dwPacketSize,
                                (DWORD)(((BYTE*)&(pIPHdr->_ipaSrc))[0]),
                                (DWORD)(((BYTE*)&(pIPHdr->_ipaSrc))[1]),
                                (DWORD)(((BYTE*)&(pIPHdr->_ipaSrc))[2]),
                                (DWORD)(((BYTE*)&(pIPHdr->_ipaSrc))[3]),
                                (DWORD)(((BYTE*)&(pIPHdr->_ipaDst))[0]),
                                (DWORD)(((BYTE*)&(pIPHdr->_ipaDst))[1]),
                                (DWORD)(((BYTE*)&(pIPHdr->_ipaDst))[2]),
                                (DWORD)(((BYTE*)&(pIPHdr->_ipaDst))[3]),
                                pPacket->m_dwNicId );

    // add a reference to the packet... let the main threads handle it.
    AddRefPacketNode( pPacket );

    // get an action node
    pAction = GetAction();
    if ( pAction == NULL )
    {
        XomNtEvent( XEVENT_XDS_CODE_56, "CXdsMain::QueuePacket:  There are no more Action nodes.  This packet will be dropped.  Please re-config with more memory to avoid this.");
        XomTrace( Xds, L_ERROR, "CXdsMain::QueuePacket:  There are no more Action nodes.  This packet will be dropped.  Please re-config with more memory to avoid this.");

        ReleasePacketNode( (PacketNode*)pPacket );
        hr = E_OUTOFMEMORY;
        goto Exit;
    }

    // set up the action
    pAction->Setup(  CXdsAction::PACKET, (LPBYTE)pPacket );

    // post the action to the completion port.
    hr = m_pCompletionPort->PostCompletion( (CCompletionContext*) pAction, sizeof(CXdsAction), NULL );
    if ( FAILED(hr) )
    {
        XomNtEvent( XEVENT_XDS_CODE_57, "CXdsMain::QueuePacket: Failed to post this packet to the completion port.  RESULT = 0x%X.", hr );
        XomTrace( Xds, L_ERROR, "CXdsMain::QueuePacket: Failed to post this packet to the completion port.  RESULT = 0x%X.", hr );

        ReleaseAction( pAction );
        ReleasePacketNode( (PacketNode*)pPacket );
        goto Exit;
    }

Exit:
    return hr;
}


//------------------------------------------------------------------
// AddRef:  Increments the reference counter for this node.
//------------------------------------------------------------------
void CXdsMain::AddRefPacketNode( PacketNode *pNode )
{
    InterlockedIncrement( (LPLONG)&(pNode->m_dwRefCount) );
}

//------------------------------------------------------------------
// Release:  removes the reference counter for this node.  Also,
//    Zero's out memory fo node when complete.
//------------------------------------------------------------------
void CXdsMain::ReleasePacketNode( PacketNode *pNode )
{
    LONG lValue = 0;

    if ( pNode == NULL )
    {
        return;
    }

    XOMASSERT( pNode->m_dwRefCount > 0 );

    lValue = InterlockedDecrement( (LPLONG)&(pNode->m_dwRefCount) );
    if ( lValue == 0 )
    {
        ZeroMemory( pNode, sizeof(PacketNode) );
        m_pPacketBuffer->Free( (void*)pNode );
    }
}

//------------------------------------------------------------------
// GetPacketNode:  returns a packet node
//------------------------------------------------------------------
PacketNode* CXdsMain::GetPacketNode()
{
    PacketNode *pNode = NULL;

    // get a node for this job
    pNode = (PacketNode*)m_pPacketBuffer->Alloc();
    if ( pNode != NULL )
    {
        pNode->m_dwRefCount = 0;
        AddRefPacketNode(pNode);
    }

    return pNode;
}

//------------------------------------------------------------------
//  ProcessPacket:  figure out what to do with the packet
//------------------------------------------------------------------
HRESULT CXdsMain::ProcessPacket( PacketNode *pNode )
{
    HRESULT hr = S_OK;
    XDS_REQUEST_HEADER* prHdr = NULL;
    CUdpHdr *pUdpHdr = NULL;
    BYTE abResp[sizeof(CEnetHdr) + c_dwMAX_MTU_ETHERNET] = {0};
    DWORD cResp = sizeof(abResp);

    prHdr = (XDS_REQUEST_HEADER*)pNode->GetMsg();

    // check the protocol version
    if ( prHdr->_wProtocolVersion < 1 || prHdr->_wProtocolVersion > c_dwLatestProtocolVersion )
    {
        // perf counter invalid request
        g_Counters.IncrementValue32( XDS_INVALID_REQUESTS_PER_SEC_COUNTER, 1);
        g_Counters.IncrementValue64( XDS_INVALID_REQUESTS_COUNTER, 1);

        XomTrace( Xds, L_ERROR, "CXdsMain::ProcessPacket:  The given packet from %d.%d.%d.%d has an invalid protocol version of %d.  Blacklisting events for IP.",
            ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[0],
            ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[1],
            ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[2],
            ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[3],
            prHdr->_wProtocolVersion
            );
        hr = EventThrottle( pNode->GetIPHdr()->_ipaSrc );
        if ( hr == S_OK )
        {
            XomNtEvent( XEVENT_XDS_HACK_4, "CXdsMain::ProcessPacket:  Packet has invalid Protocol version. Version = %d.  SrcIP = %d.%d.%d.%d.",
                prHdr->_wProtocolVersion,
                ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[0],
                ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[1],
                ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[2],
                ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[3]);
        }
        goto Exit;
    }

    // SPECIAL NOTE:  The logging in most of these areas seems to ignore the invalid packet size. This isn't
    //      true since each packet is on a zero initialized memory buffer of a fixed size.  Thus all the
    //      memory references here are still within the buffer.


    // check the request type.
    switch( prHdr->_wRequestType )
    {
    case REFLECT_SAMEIPPORT:
#ifdef XDS_FULLY_FUCNTIONAL
    case REFLECT_DIFFERENTIP:
    case REFLECT_SAMEIP_DIFFERENTPORT:
#endif
        {
            XDS_REFLECTION_REQUEST* pReq = (XDS_REFLECTION_REQUEST*)(pNode->GetMsg());
            DWORD cReq = pNode->m_cData - sizeof(CIpHdr) - sizeof(CUdpHdr);

            // perf counter for reflection
            g_Counters.IncrementValue32( XDS_REFLECTIONS_REQUESTS_PER_SEC_COUNTER, 1);
            g_Counters.IncrementValue64( XDS_REFLECTIONS_REQUESTS_COUNTER, 1);

            // make sure the given is ok.
            hr = ValidateReflectionRequest( pReq, cReq, pNode->GetIPHdr()->_ipaSrc );
            if ( FAILED(hr) )
            {
                // perf counter invalid request
                g_Counters.IncrementValue32( XDS_INVALID_REQUESTS_PER_SEC_COUNTER, 1);
                g_Counters.IncrementValue64( XDS_INVALID_REQUESTS_COUNTER, 1);

                goto Exit;
            }

            ConstructReflectionResponse( pNode, (BYTE*)abResp, &cResp );
        }
        break;
    case REFLECT_ICMP:
        {
            XDS_ICMP_REQUEST* pReq = (XDS_ICMP_REQUEST*)(pNode->GetMsg());
            DWORD cReq = pNode->m_cData - sizeof(CIpHdr) - sizeof(CUdpHdr);

            // perf counter for ICMP
            g_Counters.IncrementValue32( XDS_ICMP_REQUESTS_PER_SEC_COUNTER, 1);
            g_Counters.IncrementValue64( XDS_ICMP_REQUESTS_COUNTER, 1);

            // make sure the given is ok.
            hr = ValidateICMPRequest( pReq, cReq, pNode->GetIPHdr()->_ipaSrc );
            if ( FAILED(hr) )
            {
                // perf counter invalid request
                g_Counters.IncrementValue32( XDS_INVALID_REQUESTS_PER_SEC_COUNTER, 1);
                g_Counters.IncrementValue64( XDS_INVALID_REQUESTS_COUNTER, 1);

                goto Exit;
            }

            ConstructICMPResponse( pNode, (BYTE*)abResp, &cResp );
        }
        break;
#ifdef XDS_FULLY_FUCNTIONAL
    case REFLECT_LOG:
        {
            XDS_LOG_REQUEST* pReq = (XDS_LOG_REQUEST*)(pNode->GetMsg());
            DWORD cReq = pNode->m_cData - sizeof(CIpHdr) - sizeof(CUdpHdr);

            // perf counter for logging
            g_Counters.IncrementValue32( XDS_LOG_REQUESTS_PER_SEC_COUNTER, 1);
            g_Counters.IncrementValue64( XDS_LOG_REQUESTS_COUNTER, 1);

            // make sure the given is ok.
            hr = ValidateLogRequest( pReq, cReq, pNode->GetIPHdr()->_ipaSrc );
            if ( FAILED(hr) )
            {
                // perf counter invalid request
                g_Counters.IncrementValue32( XDS_INVALID_REQUESTS_PER_SEC_COUNTER, 1);
                g_Counters.IncrementValue64( XDS_INVALID_REQUESTS_COUNTER, 1);

                goto Exit;
            }

            // log this request.
            char szHexPPA1[ (sizeof(pReq->_abPPA1) * 2) + 1] = {0};
            char szPayload[ c_dwMAX_MTU_ETHERNET - sizeof(CIpHdr) - sizeof(CUdpHdr) - sizeof(XDS_LOG_REQUEST) ] = {0};

            BinToHex( (char*)pReq->_abPPA1, sizeof(pReq->_abPPA1), (char*)szHexPPA1 );
            MakePresentableOutput( (char*)szPayload, pReq->_cLogPayload, (char*)( pNode->GetMsg() + sizeof(XDS_LOG_REQUEST) ));

            XomLog( XdsLog, "XDSPKT|%I64X|%d.%d.%d.%d|%12.12s|%s|%d|%s",
                    pReq->_qwTimeStamp,
                    ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[0],
                    ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[1],
                    ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[2],
                    ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[3],
                    pReq->_acXboxSerialNumber,
                    szHexPPA1,
                    pReq->_wProtocolVersion,
                    szPayload
                );

            ConstructLogResponse( pNode, (BYTE*)abResp, &cResp );
        }
        break;
#endif
    default:
        {
            XomTrace( Xds, L_ERROR, "CXdsMain::ProcessPacket:  The given packet from IP:%d.%d.%d.%d has an invalid request type of %d.  Blacklisting events for IP.",
                ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[0],
                ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[1],
                ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[2],
                ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[3],
                prHdr->_wRequestType
                );

            hr = EventThrottle( pNode->GetIPHdr()->_ipaSrc );
            if ( hr == S_OK )
            {
                XomNtEvent( XEVENT_XDS_HACK_5, "CXdsMain::ProcessPacket:  The given packet from IP:%d.%d.%d.%d has an invalid request type of %d.  Blacklisting events for IP.",
                        ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[0],
                        ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[1],
                        ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[2],
                        ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[3],
                        prHdr->_wRequestType
                        );
            }

            // perf counter invalid request
            g_Counters.IncrementValue32( XDS_INVALID_REQUESTS_PER_SEC_COUNTER, 1);
            g_Counters.IncrementValue64( XDS_INVALID_REQUESTS_COUNTER, 1);

            goto Exit;
        }
        break;
    };

    // transmit the response here
    hr = m_pNicMgr->Transmit( pNode->m_dwNicId, (BYTE*)abResp, cResp );
    if ( FAILED(hr) )
    {
            XomTrace( Xds, L_ERROR, "CXdsMain::ProcessPacket:  Failed to send packet to IP:%d.%d.%d.%d/Port:0x%X.",
                ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[0],
                ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[1],
                ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[2],
                ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[3],
                (DWORD)(pNode->GetUDPHdr()->_ipportSrc)
                );

            XomNtEvent( XEVENT_XDS_HACK_6, "CXdsMain::ProcessPacket:  Failed to send packet to IP:%d.%d.%d.%d/Port:0x%X.",
                ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[0],
                ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[1],
                ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[2],
                ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[3],
                (DWORD)(pNode->GetUDPHdr()->_ipportSrc)
                );
            goto Exit;
    }

    XomTrace( Xds, L_LOW, "CXdsMain::ProcessPacket:  Successful Response to IP:%d.%d.%d.%d/Port:0x%X.",
                ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[0],
                ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[1],
                ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[2],
                ((BYTE*)&(pNode->GetIPHdr()->_ipaSrc))[3],
                (DWORD)(pNode->GetUDPHdr()->_ipportSrc)
                );

    g_Counters.IncrementValue32( XDS_SUCCESSFUL_REQUESTS_PER_SEC_COUNTER, 1);
    g_Counters.IncrementValue64( XDS_SUCCESSFUL_REQUESTS_COUNTER, 1);

Exit:
    ReleasePacketNode( pNode );
    return hr;
}



//------------------------------------------------------------------
//  EventThrottle:  Puts the given IP in the cache.  If the entry
//      already exists... returns S_FALSE;
//------------------------------------------------------------------
HRESULT CXdsMain::EventThrottle( DWORD dwIP )
{
    HRESULT hr = S_OK;

    // check the cache... don't process any further if this packet is unwanted.
    if ( m_pCache->Find( dwIP ) )
    {
        hr = S_FALSE;
        goto Exit;
    }

    // put this in the Cache.
    hr = m_pCache->Add( dwIP );
    if ( FAILED(hr) )
    {
        XomNtEvent( XEVENT_XDS_CODE_58 , "CXdsMain::EventThrottle:  Failed to blacklist IP %d.%d.%d.%d.  Result = 0x%X",
                        ((BYTE*)&(dwIP))[0],
                        ((BYTE*)&(dwIP))[1],
                        ((BYTE*)&(dwIP))[2],
                        ((BYTE*)&(dwIP))[3],
                        hr );
        XomTrace( Xds, L_ERROR, "CXdsMain::EventThrottle:  Failed to blacklist IP %d.%d.%d.%d.  Result = 0x%X",
                        ((BYTE*)&(dwIP))[0],
                        ((BYTE*)&(dwIP))[1],
                        ((BYTE*)&(dwIP))[2],
                        ((BYTE*)&(dwIP))[3],
                        hr );
        goto Exit;
    }

Exit:
     return hr;
}


//------------------------------------------------------------------
//  SHA1HMAC:  The SHA1-HMAC for XDS.
//------------------------------------------------------------------
void CXdsMain::SHA1HMAC( DWORD dwSrcIP, ULONGLONG qwTimeStamp,  BYTE *pDigest )
{
    XOMASSERT( pDigest != NULL );

    //
    // Calculate and return SHA( HMAC key( srcIP | timestamp ) ) as pDigest
    //
    XcHMAC(
        (BYTE *)m_abSessionKey,
        sizeof( m_abSessionKey ),
        (BYTE *) &dwSrcIP,
        sizeof( dwSrcIP ),
        (BYTE *) &qwTimeStamp,
        sizeof(qwTimeStamp),
        pDigest );

}

//------------------------------------------------------------------
//  ConstructReflectionResponse:  Builds the reply packet to the
//      client.
//   TODO:  WHAT ABOUT THE CHECKSUM FOR IP AND UDP.
//------------------------------------------------------------------
void CXdsMain::ConstructReflectionResponse( PacketNode *pNode , BYTE* pbytResp, DWORD *pcResp )
{
    FILETIME *pftCurrent = NULL;
    CEnetHdr* pEHdr = NULL;
    CIpHdr* pIpHdr = NULL;
    CUdpHdr* pUdpHdr = NULL;
    XDS_REFLECTION_REPLY *pRef = NULL;
    XDS_REFLECTION_REQUEST *pReqMsg = NULL;
    BYTE *pPayload = NULL;
    DWORD dwHdrOffset = 0;

    XOMASSERT( pNode );
    XOMASSERT( pbytResp );
    XOMASSERT( pcResp );
    XOMASSERT( *pcResp > c_dwMAX_MTU_ETHERNET );

    dwHdrOffset = PACKET_DATA_OFFSET( pNode->m_Data );

    // set pointers for easier access.
    pIpHdr      = (CIpHdr*)( pbytResp + dwHdrOffset );
    pUdpHdr     = (CUdpHdr*)( pbytResp + dwHdrOffset + sizeof(CIpHdr) );
    pRef        = (XDS_REFLECTION_REPLY*)( pbytResp + dwHdrOffset + sizeof(CIpHdr) + sizeof(CUdpHdr) );
    pPayload    = (BYTE*)( pbytResp + dwHdrOffset + sizeof(CIpHdr) + sizeof(CUdpHdr) + sizeof(XDS_REFLECTION_REPLY) );
    pftCurrent  = (FILETIME*)&(pRef->_qwTimeStamp);
    pReqMsg     = ((XDS_REFLECTION_REQUEST*)(pNode->GetMsg()));

    *pcResp = pReqMsg->_wReturnPacketSize + dwHdrOffset + sizeof(CIpHdr) + sizeof(CUdpHdr);

    // setup the ethernet header.  
    SetupEthernetHeader( pNode, pbytResp, *pcResp );
    
    // get the current time.
    GetSystemTimeAsFileTime( pftCurrent );

    // calculate the SHA1 HMAC
    SHA1HMAC( pNode->GetIPHdr()->_ipaSrc, *((ULONGLONG*)pftCurrent), (BYTE*)(pRef->_abIPTimeStampSig) );

    // set up the ip hdr
    pIpHdr->_bVerHdr        = 0x45;
    pIpHdr->_bTos           = m_bTOS;
    pIpHdr->_wLen           = HTONS( (USHORT)(*pcResp - dwHdrOffset) );
    pIpHdr->_wId            = 0;
    pIpHdr->_wFragOff       = 0;
    pIpHdr->_bTtl           = m_bTTL;
    pIpHdr->_bProtocol      = IPPROTO_UDP;
    pIpHdr->_wChecksum      = 0;
    pIpHdr->_ipaDst         = pNode->GetIPHdr()->_ipaSrc;

    // setup the UDP hdr
    pUdpHdr->_wLen          = HTONS( (WORD)(*pcResp - dwHdrOffset - sizeof(CIpHdr)) );
    pUdpHdr->_wChecksum     = 0;
    pUdpHdr->_ipportDst     = pNode->GetUDPHdr()->_ipportSrc;

    // fill in the reply msg
    pRef->_cReturnPayload   = pReqMsg->_wLengthOfReturnPayload;
    pRef->_dwClientSourceIP = pNode->GetIPHdr()->_ipaSrc;
    pRef->_wClientSourcePort= pNode->GetUDPHdr()->_ipportSrc;

    // add the payload
    memcpy( (void*)pPayload, (void*)( pNode->GetMsg() + sizeof(XDS_REFLECTION_REQUEST)), pReqMsg->_wLengthOfReturnPayload );

    // zero-pad
    ZeroMemory( (void*)(pPayload + pReqMsg->_wLengthOfReturnPayload),
                (pReqMsg->_wReturnPacketSize - sizeof(XDS_REFLECTION_REPLY) - pReqMsg->_wLengthOfReturnPayload ));


    // determine the additional changes we should make.  Including who
    //    we should send it too.
    switch( pReqMsg->_wRequestType )
    {
    case REFLECT_SAMEIPPORT:
        {
            pIpHdr->_ipaSrc = pNode->GetIPHdr()->_ipaDst;
            pUdpHdr->_ipportSrc = pNode->GetUDPHdr()->_ipportDst;
        }
        break;
    case REFLECT_DIFFERENTIP:
        {
            DWORD dwOtherNicId = (pNode->m_dwNicId + 1) % (m_pNicMgr->GetNumOfNics());
            pIpHdr->_ipaSrc = m_pNicMgr->GetIpAddr( dwOtherNicId );
            pUdpHdr->_ipportSrc = pNode->GetUDPHdr()->_ipportDst;
        }
        break;
    case REFLECT_SAMEIP_DIFFERENTPORT:
        {
            pIpHdr->_ipaSrc = pNode->GetIPHdr()->_ipaDst;
            pUdpHdr->_ipportSrc._w = pNode->GetUDPHdr()->_ipportDst._w + 256;
        }
        break;
    default:
        XOMASSERT(FALSE);
    }

    // set the check sums
    CPseudoHeader pseudohdr;

    // ip hdr checksum
    pIpHdr->_wChecksum = (WORD)~tcpipxsum(0, pIpHdr, pIpHdr->GetHdrLen());

    // udp hdr checksum
    pseudohdr._ipaSrc    = pIpHdr->_ipaSrc;
    pseudohdr._ipaDst    = pIpHdr->_ipaDst;
    pseudohdr._bZero     = 0;
    pseudohdr._bProtocol = IPPROTO_UDP;
    pseudohdr._wLen      = pUdpHdr->_wLen;

    UINT uiChecksum     = ~tcpipxsum(tcpipxsum(0, &pseudohdr, sizeof(pseudohdr)), pUdpHdr, (WORD)(*pcResp - dwHdrOffset - sizeof(CIpHdr)));
    pUdpHdr->_wChecksum = uiChecksum - (uiChecksum == 0);

}

//------------------------------------------------------------------
//  ConstructICMPResponse:  builds an ICMP response for the client.
//------------------------------------------------------------------
void CXdsMain::ConstructICMPResponse( PacketNode *pNode , BYTE* pbytResp, DWORD *pcResp )
{
    HRESULT hr = S_OK;
    SYSTEMTIME *pstCurrent = NULL;
    CEnetHdr* pEHdr = NULL;
    CIpHdr* pIpHdr = NULL;
    CIcmpHdr* pIcmpHdr = NULL;
    CIpHdr* pDataPortion = NULL;
    CEnetAddr defaultgatewayEnet;
    DWORD dwHdrOffset = 0;
    
    XOMASSERT( pNode );
    XOMASSERT( pbytResp );
    XOMASSERT( pcResp );
    XOMASSERT( *pcResp > c_dwMAX_MTU_ETHERNET );

    dwHdrOffset = PACKET_DATA_OFFSET( pNode->m_Data );

    // set pointers for easier access.
    pEHdr                   = (CEnetHdr*)pbytResp;
    pIpHdr                  = (CIpHdr*)( pbytResp + dwHdrOffset );
    pIcmpHdr                = (CIcmpHdr*)( pbytResp + dwHdrOffset + sizeof(CIpHdr) );
    pDataPortion            = (CIpHdr*)( pbytResp + dwHdrOffset + sizeof(CIpHdr) + sizeof(CIcmpHdr));

    //  Size of packet
    *pcResp                 = dwHdrOffset + ( 2 * sizeof(CIpHdr) ) + sizeof(CIcmpHdr) + sizeof(CUdpHdr);

    // get the ethernet addr of the default gateway.
    defaultgatewayEnet.SetZero();
    if ( m_bUseArpThread )
    {
        hr = m_pNicMgr->GetDefaultGatewayEnetAddr( pNode->m_dwNicId, &defaultgatewayEnet);
        if ( FAILED(hr) )
        {
            XomNtEvent( XEVENT_XDS_CODE_59, "CXdsMain::ConstructICMPResponse:  Failed to attain the default gateway Ethernet Address from the NicMgr.  Id:  %d", pNode->m_dwNicId);
            XomTrace( Xds, L_ERROR, "CXdsMain::ConstructICMPResponse:  Failed to attain the default gateway Ethernet Address from the NicMgr.  Id:  %d", pNode->m_dwNicId);
        }
    }
    else
    {
        memcpy( defaultgatewayEnet._ab, (BYTE*)(pNode->GetEnetHdr()->_eaSrc._ab), sizeof(defaultgatewayEnet._ab) );
    }

    // setup the ethernet header.  
    SetupEthernetHeader( pNode, pbytResp, *pcResp );

    // set up the ethernet hdr to be the default gateway
    memcpy( &(pEHdr->_eaDst),  &(defaultgatewayEnet), sizeof(CEnetAddr) );

    // set up the ip hdr
    pIpHdr->_bVerHdr        = 0x45;
    pIpHdr->_bTos           = m_bTOS;
    pIpHdr->_wLen           = HTONS( (WORD)(*pcResp - dwHdrOffset) );
    pIpHdr->_wId            = 0;
    pIpHdr->_wFragOff       = 0;
    pIpHdr->_bTtl           = m_bTTL;
    pIpHdr->_bProtocol      = IPPROTO_ICMP;
    pIpHdr->_wChecksum      = 0;
    pIpHdr->_ipaDst         = pNode->GetIPHdr()->_ipaSrc;
    pIpHdr->_ipaSrc         = m_dwICMPReplyAddr;

    // ICMP payload.
    pIcmpHdr->_bType        = (BYTE)(ICMPTYPE_DESTINATION_UNREACHABLE);
    pIcmpHdr->_bCode        = (BYTE)(ICMPCODE_PORT_UNREACHABLE);
    pIcmpHdr->_wChecksum    = 0;
    pIcmpHdr->_dwData       = 0;

    memcpy( (BYTE*)pDataPortion, pNode->GetIPHdr(), sizeof( CIpHdr ) + sizeof(CUdpHdr) );
    pDataPortion->_ipaDst = m_dwICMPReplyAddr;
    pDataPortion->_wChecksum = 0;

    // set the check sums
    // ip hdr checksum
    pIpHdr->_wChecksum      = (WORD)~tcpipxsum(0, pIpHdr, pIpHdr->GetHdrLen());
    pDataPortion->_wChecksum= (WORD)~tcpipxsum(0, pDataPortion, pDataPortion->GetHdrLen());

    // icmp checksum
    pIcmpHdr->_wChecksum    = (WORD)~tcpipxsum(0, pIcmpHdr, sizeof(CIcmpHdr) + sizeof(CIpHdr) + sizeof(CUdpHdr));

}

//------------------------------------------------------------------
//  ConstructLogResponse:  builds a log response for the client.
//------------------------------------------------------------------
void CXdsMain::ConstructLogResponse( PacketNode *pNode , BYTE* pbytResp, DWORD *pcResp )
{
    SYSTEMTIME *pstCurrent = NULL;
    CIpHdr* pIpHdr = NULL;
    CUdpHdr* pUdpHdr = NULL;
    XDS_LOG_REPLY *pRef = NULL;
    XDS_LOG_REQUEST *pReqMsg = NULL;
    DWORD dwHdrOffset = 0;

    XOMASSERT( pNode );
    XOMASSERT( pbytResp );
    XOMASSERT( pcResp );
    XOMASSERT( *pcResp > c_dwMAX_MTU_ETHERNET );

    dwHdrOffset = PACKET_DATA_OFFSET( pNode->m_Data );

    // set pointers for easier access.
    pIpHdr      = (CIpHdr*)( pbytResp + dwHdrOffset );
    pUdpHdr     = (CUdpHdr*)( pbytResp + dwHdrOffset + sizeof(CIpHdr) );
    pRef        = (XDS_LOG_REPLY*)( pbytResp + dwHdrOffset + sizeof(CIpHdr) + sizeof(CUdpHdr) );
    pstCurrent  = (SYSTEMTIME*)&(pRef->_qwTimeStamp);
    pReqMsg     = ((XDS_LOG_REQUEST*)(pNode->GetMsg()));

    *pcResp      = dwHdrOffset + sizeof(CIpHdr) + sizeof(CUdpHdr) + sizeof(XDS_LOG_REPLY);

    // setup the ethernet header.  
    SetupEthernetHeader( pNode, pbytResp, *pcResp );

    // set up the ip hdr
    pIpHdr->_bVerHdr        = 0x45;
    pIpHdr->_bTos           = m_bTOS;
    pIpHdr->_wLen           = HTONS( (USHORT)(*pcResp - dwHdrOffset) );
    pIpHdr->_wId            = 0;
    pIpHdr->_wFragOff       = 0;
    pIpHdr->_bTtl           = m_bTTL;
    pIpHdr->_bProtocol      = IPPROTO_UDP;
    pIpHdr->_wChecksum      = 0;
    pIpHdr->_ipaDst         = pNode->GetIPHdr()->_ipaSrc;
    pIpHdr->_ipaSrc         = pNode->GetIPHdr()->_ipaDst;

    // setup the UDP hdr
    pUdpHdr->_wLen = HTONS((USHORT)(*pcResp - dwHdrOffset - sizeof(CIpHdr)));
    pUdpHdr->_wChecksum = 0;
    pUdpHdr->_ipportDst = pNode->GetUDPHdr()->_ipportSrc;
    pUdpHdr->_ipportSrc = pNode->GetUDPHdr()->_ipportDst;

    // fill in the reply msg
    // SEND BACK THE TIMESTAMP.
    pRef->_qwTimeStamp = pReqMsg->_qwTimeStamp;

    // set the check sums
    CPseudoHeader pseudohdr;

    // ip hdr checksum
    pIpHdr->_wChecksum   = (WORD)~tcpipxsum(0, pIpHdr, pIpHdr->GetHdrLen());

    // udp hdr checksum
    pseudohdr._ipaSrc    = pIpHdr->_ipaSrc;
    pseudohdr._ipaDst    = pIpHdr->_ipaDst;
    pseudohdr._bZero     = 0;
    pseudohdr._bProtocol = IPPROTO_UDP;
    pseudohdr._wLen      = pUdpHdr->_wLen;

    UINT uiChecksum      = ~tcpipxsum(tcpipxsum(0, &pseudohdr, sizeof(pseudohdr)), pUdpHdr, (USHORT)(*pcResp - dwHdrOffset - sizeof(CIpHdr)));
    pUdpHdr->_wChecksum  = uiChecksum - (uiChecksum == 0);

}

//------------------------------------------------------------------
//  ValidateReflectionRequest:  validate the contents of a
//      reflection request.
//------------------------------------------------------------------
HRESULT CXdsMain::ValidateReflectionRequest( XDS_REFLECTION_REQUEST *pReq, DWORD cReq, DWORD dwSrcIP )
{
    HRESULT hr = S_OK;

    if ( cReq < sizeof( XDS_REFLECTION_REQUEST ) )
    {
        XomTrace( Xds, L_ERROR, "CXdsMain::ValidateReflectionRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, ReturnPacketSize: %hd, LengthOfPayload: %hd, Size of Request: %d, Event Id: 0x%X.  Blacklisting events for IP.",
                ((BYTE*)&(dwSrcIP))[0],
                ((BYTE*)&(dwSrcIP))[1],
                ((BYTE*)&(dwSrcIP))[2],
                ((BYTE*)&(dwSrcIP))[3],
                (pReq->_wProtocolVersion),
                (pReq->_wRequestType),
                (pReq->_wReturnPacketSize),
                (pReq->_wLengthOfReturnPayload),
                (cReq),
                XEVENT_XDS_HACK_7
            );

        hr = EventThrottle( dwSrcIP );
        if ( hr == S_OK )
        {
            XomNtEvent( XEVENT_XDS_HACK_8, "CXdsMain::ValidateReflectionRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, ReturnPacketSize: %hd, LengthOfPayload: %hd, Size of Request: %d.  Blacklisting events for IP.",
                ((BYTE*)&(dwSrcIP))[0],
                ((BYTE*)&(dwSrcIP))[1],
                ((BYTE*)&(dwSrcIP))[2],
                ((BYTE*)&(dwSrcIP))[3],
                pReq->_wProtocolVersion,
                pReq->_wRequestType,
                pReq->_wReturnPacketSize,
                pReq->_wLengthOfReturnPayload,
                cReq);
        }

        hr = E_FAIL;
        goto Exit;
    }

    if ( pReq->_wReturnPacketSize > ( sizeof(CIpHdr) + sizeof(CUdpHdr) + cReq ) )
    {
        XomTrace( Xds, L_ERROR, "CXdsMain::ValidateReflectionRequest:  Invalid request from %d.%d.%d.%d.  Packet too small tro request the required packet size.  Protocol: %hd, RequestType: %hd, ReturnPacketSize: %hd, LengthOfPayload: %hd, Size of Request: %d, Event Id: 0x%X.  Blacklisting events for IP.",
                ((BYTE*)&(dwSrcIP))[0],
                ((BYTE*)&(dwSrcIP))[1],
                ((BYTE*)&(dwSrcIP))[2],
                ((BYTE*)&(dwSrcIP))[3],
                (pReq->_wProtocolVersion),
                (pReq->_wRequestType),
                (pReq->_wReturnPacketSize),
                (pReq->_wLengthOfReturnPayload),
                (cReq),
                XEVENT_XDS_HACK_9
            );

        hr = EventThrottle( dwSrcIP );
        if ( hr == S_OK )
        {
            XomNtEvent( XEVENT_XDS_HACK_10, "CXdsMain::ValidateReflectionRequest:  Invalid request from %d.%d.%d.%d.    Packet too small tro request the required packet size.  Protocol: %hd, RequestType: %hd, ReturnPacketSize: %hd, LengthOfPayload: %hd, Size of Request: %d.  Blacklisting events for IP.",
                ((BYTE*)&(dwSrcIP))[0],
                ((BYTE*)&(dwSrcIP))[1],
                ((BYTE*)&(dwSrcIP))[2],
                ((BYTE*)&(dwSrcIP))[3],
                pReq->_wProtocolVersion,
                pReq->_wRequestType,
                pReq->_wReturnPacketSize,
                pReq->_wLengthOfReturnPayload,
                cReq);
        }

        hr = E_FAIL;
        goto Exit;

    }

    // make sure the packet to send back is big enough and not too big.
    if ( pReq->_wReturnPacketSize > ( c_dwMAX_MTU_ETHERNET - sizeof(CIpHdr) - sizeof(CUdpHdr) )
        || pReq->_wReturnPacketSize < sizeof(XDS_REFLECTION_REPLY) )
    {
        XomTrace( Xds, L_ERROR, "CXdsMain::ValidateReflectionRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, ReturnPacketSize: %hd, LengthOfPayload: %hd, Size of Request: %d, Event Id: 0x%X.  Blacklisting events for IP.",
                ((BYTE*)&(dwSrcIP))[0],
                ((BYTE*)&(dwSrcIP))[1],
                ((BYTE*)&(dwSrcIP))[2],
                ((BYTE*)&(dwSrcIP))[3],
                (pReq->_wProtocolVersion),
                (pReq->_wRequestType),
                (pReq->_wReturnPacketSize),
                (pReq->_wLengthOfReturnPayload),
                (cReq),
                XEVENT_XDS_HACK_11
            );

        hr = EventThrottle( dwSrcIP );
        if ( hr == S_OK )
        {
            XomNtEvent( XEVENT_XDS_HACK_12, "CXdsMain::ValidateReflectionRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, ReturnPacketSize: %hd, LengthOfPayload: %hd, Size of Request: %d.  Blacklisting events for IP.",
                ((BYTE*)&(dwSrcIP))[0],
                ((BYTE*)&(dwSrcIP))[1],
                ((BYTE*)&(dwSrcIP))[2],
                ((BYTE*)&(dwSrcIP))[3],
                pReq->_wProtocolVersion,
                pReq->_wRequestType,
                pReq->_wReturnPacketSize,
                pReq->_wLengthOfReturnPayload,
                cReq);
        }

        hr = E_FAIL;
        goto Exit;

    }

    // check the length of payload... must be less than expected response size.
    if ( pReq->_wLengthOfReturnPayload > pReq->_wReturnPacketSize - sizeof(XDS_REFLECTION_REPLY) )
    {
        XomTrace( Xds, L_ERROR, "CXdsMain::ValidateReflectionRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, ReturnPacketSize: %hd, LengthOfPayload: %hd, Size of Request: %d, Event Id: 0x%X.  Blacklisting events for IP.",
                ((BYTE*)&(dwSrcIP))[0],
                ((BYTE*)&(dwSrcIP))[1],
                ((BYTE*)&(dwSrcIP))[2],
                ((BYTE*)&(dwSrcIP))[3],
                (pReq->_wProtocolVersion),
                (pReq->_wRequestType),
                (pReq->_wReturnPacketSize),
                (pReq->_wLengthOfReturnPayload),
                (cReq),
                XEVENT_XDS_HACK_13
            );

        hr = EventThrottle( dwSrcIP );
        if ( hr == S_OK )
        {
            XomNtEvent( XEVENT_XDS_HACK_14, "CXdsMain::ValidateReflectionRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, ReturnPacketSize: %hd, LengthOfPayload: %hd, Size of Request: %d.  Blacklisting events for IP.",
                ((BYTE*)&(dwSrcIP))[0],
                ((BYTE*)&(dwSrcIP))[1],
                ((BYTE*)&(dwSrcIP))[2],
                ((BYTE*)&(dwSrcIP))[3],
                pReq->_wProtocolVersion,
                pReq->_wRequestType,
                pReq->_wReturnPacketSize,
                pReq->_wLengthOfReturnPayload,
                cReq);
        }

        hr = E_FAIL;
        goto Exit;
    }

    // check the length of payload.  Must be less than the request size
    if ( pReq->_wLengthOfReturnPayload > (cReq - sizeof(XDS_REFLECTION_REQUEST) ) )
    {
        XomTrace( Xds, L_ERROR, "CXdsMain::ValidateReflectionRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, ReturnPacketSize: %hd, LengthOfPayload: %hd, Size of Request: %d, Event Id: 0x%X.  Blacklisting events for IP.",
                ((BYTE*)&(dwSrcIP))[0],
                ((BYTE*)&(dwSrcIP))[1],
                ((BYTE*)&(dwSrcIP))[2],
                ((BYTE*)&(dwSrcIP))[3],
                (pReq->_wProtocolVersion),
                (pReq->_wRequestType),
                (pReq->_wReturnPacketSize),
                (pReq->_wLengthOfReturnPayload),
                (cReq),
                XEVENT_XDS_HACK_15
            );

        hr = EventThrottle( dwSrcIP );
        if ( hr == S_OK )
        {
            XomNtEvent( XEVENT_XDS_HACK_16, "CXdsMain::ValidateReflectionRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, ReturnPacketSize: %hd, LengthOfPayload: %hd, Size of Request: %d.  Blacklisting events for IP.",
                ((BYTE*)&(dwSrcIP))[0],
                ((BYTE*)&(dwSrcIP))[1],
                ((BYTE*)&(dwSrcIP))[2],
                ((BYTE*)&(dwSrcIP))[3],
                pReq->_wProtocolVersion,
                pReq->_wRequestType,
                pReq->_wReturnPacketSize,
                pReq->_wLengthOfReturnPayload,
                cReq);
        }

        hr = E_FAIL;
        goto Exit;
    }


Exit:
    return hr;
}

//------------------------------------------------------------------
//  ValidateICMPRequest:  validate the contents of a
//      reflection request.
//------------------------------------------------------------------
HRESULT CXdsMain::ValidateICMPRequest( XDS_ICMP_REQUEST *pReq, DWORD cReq, DWORD dwReqIP)
{
    HRESULT hr = S_OK;
    BYTE abSig[A_SHA_DIGEST_LEN];
    FILETIME ftCurrent = {0};
    FILETIME ftStamp = {0};
    ULONGLONG qwStamp = {0};
    char szHexSignature[ (sizeof(pReq->_abIPTimeStampSig) * 2) + 1] = {0};

    // the packet isn't big enough.
    if ( cReq < m_dwMinICMPRequestLength )
    {
        BinToHex( (char*)(pReq->_abIPTimeStampSig), sizeof(pReq->_abIPTimeStampSig), (char*)szHexSignature );
        XomTrace( Xds, L_ERROR, "CXdsMain::ValidateICMPRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, TimeStamp:0x%I64X, Signature: %40.40s, Size of Request: %d, Event Id: 0x%X.  Blacklisting events for IP.",
                ((BYTE*)&(dwReqIP))[0],
                ((BYTE*)&(dwReqIP))[1],
                ((BYTE*)&(dwReqIP))[2],
                ((BYTE*)&(dwReqIP))[3],
                (pReq->_wProtocolVersion),
                (pReq->_wRequestType),
                (pReq->_qwTimeStamp),
                szHexSignature,
                (cReq),
                XEVENT_XDS_HACK_17
            );

        hr = EventThrottle( dwReqIP );
        if ( hr == S_OK )
        {
            XomNtEvent( XEVENT_XDS_HACK_18, "CXdsMain::ValidateICMPRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, TimeStamp:0x%I64X, Signature: %40.40s, Size of Request: %d.  Blacklisting events for IP.",
                ((BYTE*)&(dwReqIP))[0],
                ((BYTE*)&(dwReqIP))[1],
                ((BYTE*)&(dwReqIP))[2],
                ((BYTE*)&(dwReqIP))[3],
                (pReq->_wProtocolVersion),
                (pReq->_wRequestType),
                (pReq->_qwTimeStamp),
                szHexSignature,
                (cReq)
            );
        }
        hr = E_FAIL;
        goto Exit;
    }

    GetSystemTimeAsFileTime( &ftCurrent );
    qwStamp = *((ULONGLONG*)&(pReq->_qwTimeStamp));

    // check the skew.
    if ( qwStamp + ( m_dwSkewTimeInMilliSecs * 10000 ) < *((ULONGLONG*)&ftCurrent) )
    {
        BinToHex( (char*)(pReq->_abIPTimeStampSig), sizeof(pReq->_abIPTimeStampSig), (char*)szHexSignature );
        XomTrace( Xds, L_ERROR, "CXdsMain::ValidateICMPRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, TimeStamp:0x%I64X, Signature: %40.40s, Size of Request: %d, Event Id: 0x%X.  Blacklisting events for IP.",
                ((BYTE*)&(dwReqIP))[0],
                ((BYTE*)&(dwReqIP))[1],
                ((BYTE*)&(dwReqIP))[2],
                ((BYTE*)&(dwReqIP))[3],
                (pReq->_wProtocolVersion),
                (pReq->_wRequestType),
                (pReq->_qwTimeStamp),
                szHexSignature,
                (cReq),
                XEVENT_XDS_HACK_19
            );

        hr = EventThrottle( dwReqIP );
        if ( hr == S_OK )
        {
            XomNtEvent( XEVENT_XDS_HACK_20, "CXdsMain::ValidateICMPRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, TimeStamp:0x%I64X, Signature: %40.40s, Size of Request: %d.  Blacklisting events for IP.",
                ((BYTE*)&(dwReqIP))[0],
                ((BYTE*)&(dwReqIP))[1],
                ((BYTE*)&(dwReqIP))[2],
                ((BYTE*)&(dwReqIP))[3],
                (pReq->_wProtocolVersion),
                (pReq->_wRequestType),
                (pReq->_qwTimeStamp),
                szHexSignature,
                (cReq)
            );
        }

        hr = E_FAIL;
        // perf counter invalid request timeskew
        g_Counters.IncrementValue32( XDS_INVALID_TIMESTAMP_PER_SEC_COUNTER, 1);
        g_Counters.IncrementValue64( XDS_INVALID_TIMESTAMP_COUNTER, 1);

        goto Exit;
    }

    // calculate what the SHAW hash should be.
    SHA1HMAC( dwReqIP, pReq->_qwTimeStamp, (BYTE*)abSig );

    // check the time stamp.
    if ( memcmp( abSig, pReq->_abIPTimeStampSig, sizeof(abSig) ) )
    {
        BinToHex( (char*)(pReq->_abIPTimeStampSig), sizeof(pReq->_abIPTimeStampSig), (char*)szHexSignature );
        XomTrace( Xds, L_ERROR, "CXdsMain::ValidateICMPRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, TimeStamp:0x%I64X, Signature: %40.40s, Size of Request: %d, Event Id: 0x%X.  Blacklisting events for IP.",
                ((BYTE*)&(dwReqIP))[0],
                ((BYTE*)&(dwReqIP))[1],
                ((BYTE*)&(dwReqIP))[2],
                ((BYTE*)&(dwReqIP))[3],
                (pReq->_wProtocolVersion),
                (pReq->_wRequestType),
                (pReq->_qwTimeStamp),
                szHexSignature,
                (cReq),
                XEVENT_XDS_HACK_21
            );

        hr = EventThrottle( dwReqIP );
        if ( hr == S_OK )
        {
            XomNtEvent( XEVENT_XDS_HACK_22, "CXdsMain::ValidateICMPRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, TimeStamp:0x%I64X, Signature: %40.40s, Size of Request: %d.  Blacklisting events for IP.",
                ((BYTE*)&(dwReqIP))[0],
                ((BYTE*)&(dwReqIP))[1],
                ((BYTE*)&(dwReqIP))[2],
                ((BYTE*)&(dwReqIP))[3],
                (pReq->_wProtocolVersion),
                (pReq->_wRequestType),
                (pReq->_qwTimeStamp),
                szHexSignature,
                (cReq)
            );
        }

        hr = E_FAIL;
        // perf counter invalid request
        g_Counters.IncrementValue32( XDS_INVALID_SIGNATURE_PER_SEC_COUNTER, 1);
        g_Counters.IncrementValue64( XDS_INVALID_SIGNATURE_COUNTER, 1);

        goto Exit;
    }

Exit:
    return hr;
}

//------------------------------------------------------------------
//  ValidateLogRequest:  validate the contents of a
//      log request.
//------------------------------------------------------------------
HRESULT CXdsMain::ValidateLogRequest( XDS_LOG_REQUEST *pReq, DWORD cReq, DWORD dwReqIP )
{
    HRESULT hr = S_OK;
    DWORD dwLogLength = min( pReq->_cLogPayload,  m_dwMaxLogLength );
    char szHexSignature[ (sizeof(pReq->_abIPTimeStampSig) * 2) + 1] = {0};
    char szXboxSerialNumber[ XBOX_SERIAL_NUMBER_LENGTH ] = {0};
    char szPayload[ c_dwMAX_MTU_ETHERNET - sizeof(CIpHdr) - sizeof(CUdpHdr) - sizeof(XDS_LOG_REQUEST)] = {0};

    // the packet isn't big enough.
    if ( cReq < m_dwMinLogRequestLength )
    {                
        BinToHex( (char*)pReq->_abIPTimeStampSig, sizeof(pReq->_abIPTimeStampSig), (char*)szHexSignature );
        MakePresentableOutput( (char*)szXboxSerialNumber, XBOX_SERIAL_NUMBER_LENGTH, pReq->_acXboxSerialNumber);
        MakePresentableOutput( szPayload, dwLogLength, (char*)( ((BYTE*)pReq) + sizeof(XDS_LOG_REQUEST) ));

        XomTrace( Xds, L_ERROR, "CXdsMain::ValidateLogRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, TimeStamp:0x%I64X, Signature: %40.40s, Xbox SN: %s, Size of LogData: %hd, LogData: %s, Size of Request: %d, Event Id: 0x%X.  Blacklisting events for IP.",
                ((BYTE*)&(dwReqIP))[0],
                ((BYTE*)&(dwReqIP))[1],
                ((BYTE*)&(dwReqIP))[2],
                ((BYTE*)&(dwReqIP))[3],
                (pReq->_wProtocolVersion),
                (pReq->_wRequestType),
                (pReq->_qwTimeStamp),
                szHexSignature,
                szXboxSerialNumber,
                (pReq->_cLogPayload),
                szPayload,
                (cReq),
                XEVENT_XDS_HACK_23
            );

        // throttle this ips events
        hr = EventThrottle( dwReqIP );
        if ( hr == S_OK )
        {
            XomNtEvent( XEVENT_XDS_HACK_24, "CXdsMain::ValidateLogRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, TimeStamp:0x%I64X, Signature: %40.40s, Xbox SN: %s, Size of LogData: %hd, LogData: %s, Size of Request: %d.  Blacklisting events for IP.",
                ((BYTE*)&(dwReqIP))[0],
                ((BYTE*)&(dwReqIP))[1],
                ((BYTE*)&(dwReqIP))[2],
                ((BYTE*)&(dwReqIP))[3],
                (pReq->_wProtocolVersion),
                (pReq->_wRequestType),
                (pReq->_qwTimeStamp),
                szHexSignature,
                szXboxSerialNumber,
                (pReq->_cLogPayload),
                szPayload,
                (cReq)
            );
        }

        hr = E_FAIL;
        goto Exit;
    }

    // validate the timeskew and time stamp just like the ICMP request.
    hr = ValidateICMPRequest((XDS_ICMP_REQUEST*) pReq, cReq, dwReqIP);
    if ( FAILED(hr) )
    {
        goto Exit;
    }

    // ensure the payload isn't too big.
    if ( pReq->_cLogPayload > m_dwMaxLogLength )
    {
        BinToHex( (char*)pReq->_abIPTimeStampSig, sizeof(pReq->_abIPTimeStampSig), (char*)szHexSignature );
        MakePresentableOutput( (char*)szXboxSerialNumber, XBOX_SERIAL_NUMBER_LENGTH, pReq->_acXboxSerialNumber);
        MakePresentableOutput( szPayload, dwLogLength, (char*)( ((BYTE*)pReq) + sizeof(XDS_LOG_REQUEST) ));

        XomTrace( Xds, L_ERROR, "CXdsMain::ValidateLogRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, TimeStamp:0x%I64X, Signature: %40.40s, Xbox SN: %s, Size of LogData: %hd, LogData: %s, Size of Request: %d, Event Id: 0x%X.  Blacklisting events for IP.",
                ((BYTE*)&(dwReqIP))[0],
                ((BYTE*)&(dwReqIP))[1],
                ((BYTE*)&(dwReqIP))[2],
                ((BYTE*)&(dwReqIP))[3],
                (pReq->_wProtocolVersion),
                (pReq->_wRequestType),
                (pReq->_qwTimeStamp),
                szHexSignature,
                szXboxSerialNumber,
                (pReq->_cLogPayload),
                szPayload,
                (cReq),
                XEVENT_XDS_HACK_25
            );

        // throttle this ips events
        hr = EventThrottle( dwReqIP );
        if ( hr == S_OK )
        {
            XomNtEvent( XEVENT_XDS_HACK_26, "CXdsMain::ValidateLogRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, TimeStamp:0x%I64X, Signature: %40.40s, Xbox SN: %s, Size of LogData: %hd, LogData: %s, Size of Request: %d.  Blacklisting events for IP.",
                ((BYTE*)&(dwReqIP))[0],
                ((BYTE*)&(dwReqIP))[1],
                ((BYTE*)&(dwReqIP))[2],
                ((BYTE*)&(dwReqIP))[3],
                (pReq->_wProtocolVersion),
                (pReq->_wRequestType),
                (pReq->_qwTimeStamp),
                szHexSignature,
                szXboxSerialNumber,
                (pReq->_cLogPayload),
                szPayload,
                (cReq)
            );
        }
        hr = E_FAIL;

        goto Exit;
    }

    // ensure the Xbox serial number valid.
    if ( !IsNumericASCII( (BYTE*)(pReq->_acXboxSerialNumber), sizeof(pReq->_acXboxSerialNumber)) )
    {
        BinToHex( (char*)pReq->_abIPTimeStampSig, sizeof(pReq->_abIPTimeStampSig), (char*)szHexSignature );
        MakePresentableOutput( (char*)szXboxSerialNumber, XBOX_SERIAL_NUMBER_LENGTH, pReq->_acXboxSerialNumber);
        MakePresentableOutput( szPayload, dwLogLength, (char*)( ((BYTE*)pReq) + sizeof(XDS_LOG_REQUEST) ));

        XomTrace( Xds, L_ERROR, "CXdsMain::ValidateLogRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, TimeStamp:0x%I64X, Signature: %40.40s, Xbox SN: %s, Size of LogData: %hd, LogData: %s, Size of Request: %d, Event Id: 0x%X.  Blacklisting events for IP.",
                ((BYTE*)&(dwReqIP))[0],
                ((BYTE*)&(dwReqIP))[1],
                ((BYTE*)&(dwReqIP))[2],
                ((BYTE*)&(dwReqIP))[3],
                (pReq->_wProtocolVersion),
                (pReq->_wRequestType),
                (pReq->_qwTimeStamp),
                szHexSignature,
                szXboxSerialNumber,
                (pReq->_cLogPayload),
                szPayload,
                (cReq),
                XEVENT_XDS_HACK_27
            );

        // throttle this ips events
        hr = EventThrottle( dwReqIP );
        if ( hr == S_OK )
        {
            XomNtEvent( XEVENT_XDS_HACK_28, "CXdsMain::ValidateLogRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, TimeStamp:0x%I64X, Signature: %40.40s, Xbox SN: %s, Size of LogData: %hd, LogData: %s, Size of Request: %d.  Blacklisting events for IP.",
                ((BYTE*)&(dwReqIP))[0],
                ((BYTE*)&(dwReqIP))[1],
                ((BYTE*)&(dwReqIP))[2],
                ((BYTE*)&(dwReqIP))[3],
                (pReq->_wProtocolVersion),
                (pReq->_wRequestType),
                (pReq->_qwTimeStamp),
                szHexSignature,
                szXboxSerialNumber,
                (pReq->_cLogPayload),
                szPayload,
                (cReq)
            );
        }

        hr = E_FAIL;
        goto Exit;
    }

    // ensure the payload is printable.
    if ( !IsPrintable( ((BYTE*)pReq)+ sizeof(XDS_LOG_REQUEST), pReq->_cLogPayload) )
    {
        BinToHex( (char*)pReq->_abIPTimeStampSig, sizeof(pReq->_abIPTimeStampSig), (char*)szHexSignature );
        MakePresentableOutput( (char*)szXboxSerialNumber, XBOX_SERIAL_NUMBER_LENGTH, pReq->_acXboxSerialNumber);
        MakePresentableOutput( szPayload, dwLogLength, (char*)( ((BYTE*)pReq) + sizeof(XDS_LOG_REQUEST) ));

        XomTrace( Xds, L_ERROR, "CXdsMain::ValidateLogRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, TimeStamp:0x%I64X, Signature: %40.40s, Xbox SN: %s, Size of LogData: %hd, LogData: %s, Size of Request: %d, Event Id: 0x%X.  Blacklisting events for IP.",
                ((BYTE*)&(dwReqIP))[0],
                ((BYTE*)&(dwReqIP))[1],
                ((BYTE*)&(dwReqIP))[2],
                ((BYTE*)&(dwReqIP))[3],
                (pReq->_wProtocolVersion),
                (pReq->_wRequestType),
                (pReq->_qwTimeStamp),
                szHexSignature,
                szXboxSerialNumber,
                (pReq->_cLogPayload),
                szPayload,
                (cReq),
                XEVENT_XDS_HACK_29
            );

        // throttle this ips events
        hr = EventThrottle( dwReqIP );
        if ( hr == S_OK )
        {
            XomNtEvent( XEVENT_XDS_HACK_30, "CXdsMain::ValidateLogRequest:  Invalid request from %d.%d.%d.%d.  Protocol: %hd, RequestType: %hd, TimeStamp:0x%I64X, Signature: %40.40s, Xbox SN: %s, Size of LogData: %hd, LogData: %s, Size of Request: %d.  Blacklisting events for IP.",
                ((BYTE*)&(dwReqIP))[0],
                ((BYTE*)&(dwReqIP))[1],
                ((BYTE*)&(dwReqIP))[2],
                ((BYTE*)&(dwReqIP))[3],
                (pReq->_wProtocolVersion),
                (pReq->_wRequestType),
                (pReq->_qwTimeStamp),
                szHexSignature,
                szXboxSerialNumber,
                (pReq->_cLogPayload),
                szPayload,
                (cReq)
            );
        }

        hr = E_FAIL;
        goto Exit;
    }


Exit:
    return hr;
}

//------------------------------------------------------------------
//  GetAction:  Gets a action node from the bag.
//------------------------------------------------------------------
CXdsAction* CXdsMain::GetAction()
{
    XOMASSERT( m_pActionBag != NULL );
    return (CXdsAction*)( (BYTE*)(m_pActionBag->Alloc()) + (sizeof(DWORD)));
}

//------------------------------------------------------------------
//  ReleaseAction:  Releases an action node and puts it in the bag
//------------------------------------------------------------------
void CXdsMain::ReleaseAction( CXdsAction *pAction )
{
    XOMASSERT( pAction != NULL );
    pAction->Clean();

    m_pActionBag->Free( ((BYTE*)pAction - ( sizeof(DWORD)) ) );
}

//------------------------------------------------------------------
//  InitializeActionNodes:  Builds all nodes in the action node bag.
//------------------------------------------------------------------
HRESULT CXdsMain::InitializeActionNodes()
{
    HRESULT hr = S_OK;
    LIST_ENTRY tempList = {0};
    LIST_ENTRY *pEntry  = NULL;
    CXdsAction* pItem = NULL;

    // create a new bag of action nodes
    m_pActionBag = new CSNPool();
    if ( m_pActionBag == NULL )
    {
        XomTrace( Xds, L_ERROR, "CXdsMain::InitializeActionNodes:  Failed to get memory for Action node bag." );
        hr = E_OUTOFMEMORY;
        goto Exit;
    }

    // initialize the action bag
    hr = m_pActionBag->Init( sizeof(CXdsAction) + (sizeof(DWORD)) , m_dwPacketBufferSize );
    if ( FAILED(hr) )
    {
        XomTrace( Xds, L_ERROR, "CXdsMain::InitializeActionNodes:  Failed to initialize action node buffer.  RESULT = 0x%X", hr );
        goto Exit;
    }

    // recursively set up this set of nodes.
    CreateActionNode( );

Exit:
    return hr;
}

//------------------------------------------------------------------
// InitializeActionNode:  calls the init on the node.
//------------------------------------------------------------------
void CXdsMain::CreateActionNode()
{
    CXdsAction *pNext = NULL;
    BYTE *pbItem = NULL;
    LIST_ENTRY lh;

    InitializeListHead( &lh );

    // get all the nodes out and initialize.
    while ( ( pbItem = (BYTE*)( m_pActionBag->Alloc()) ) != NULL )
    {
        pNext = (CXdsAction*)( pbItem + (sizeof(DWORD)));
        pNext->CXdsAction::CXdsAction(this);
        InsertHeadList( &lh, (LIST_ENTRY*)pNext );
        pNext = NULL;
        pbItem = NULL;
    }

    while ( !IsListEmpty(&lh) )
    {
        pNext = (CXdsAction*)(lh.Flink);
        RemoveEntryList( (LIST_ENTRY*)pNext );
        m_pActionBag->Free( ((BYTE*)pNext - (sizeof(DWORD)) ) );
        pNext = NULL;
    }

}

//------------------------------------------------------------------
// DeleteActionNode:  calls the init on the node.
//------------------------------------------------------------------
void CXdsMain::DeleteActionNode( )
{
    CXdsAction *pNext = NULL;
    BYTE *pbItem = NULL;

    while ( ( pbItem = (BYTE*)(m_pActionBag->Alloc()) ) != NULL )
    {
        pNext = (CXdsAction*)( pbItem + (sizeof(DWORD)));
        pNext->CXdsAction::~CXdsAction();
    }
}

//------------------------------------------------------------------
//  CleanActionNodes:  calls destructor for all action nodes in bag.
//------------------------------------------------------------------
HRESULT CXdsMain::CleanActionNodes()
{
    HRESULT hr = S_OK;
    LIST_ENTRY *pItem = NULL;

    DeleteActionNode();

    // destroy the aciton bag and its contents.
    delete m_pActionBag;

    return hr;
}

//------------------------------------------------------------------
//  InitializeCallbacks:  Initializes callback with mgmt interface.
//------------------------------------------------------------------
void CXdsMain::InitializeCallbacks()
{
    HRESULT hr = S_OK;
    DWORD   dwX = 0;

    for ( dwX = 0; dwX < c_dwNumOfCommands;  dwX++ )
    {
        hr = m_pMgmtInterface->RegisterCommand( c_aCmdList[dwX] );
        if ( FAILED(hr) )
        {
            XomNtEvent( XEVENT_XDS_CODE_60,"CXdsMain::InitializeCallbacks:  Failed to initialize mgmt interface commands.  RESULT = 0x%X", hr );
            XomTrace( Xds, L_ERROR, "CXdsMain::InitializeCallbacks:  Failed to initialize mgmt interface commands.  RESULT = 0x%X", hr );
        }
    }
}

//-----------------------------------------------------------------------------
//  GetStringSetting:  Loads a value from mgmt interface.
//-----------------------------------------------------------------------------
void CXdsMain::GetStringSetting( LPSTR pch, DWORD cch, CComBSTR bstrSettingName, const char *c_szDefault )
{
    CComBSTR bstrSetting;
    HRESULT hr = S_OK;

    XOMASSERT( pch != NULL );
    XOMASSERT( cch > 0 );
    
    // get the setting
    hr = m_pConfig->GetSetting( bstrSettingName, &bstrSetting );
    if( FAILED(hr) || bstrSetting.m_str == NULL )
    {
        _snprintf( pch, cch, "%s\0", c_szDefault );

        XomTrace( Xds, L_WARNING,  "XDS:(Config)  Name: %ws, Value (Default): %S.  Config set to default since no value could be attained from ConfigDB.  HRESULT=0x%X", static_cast<wchar_t *> (bstrSettingName), pch, hr );
        XomNtEvent( XEVENT_XDS_CONFIG_3, "XDS:(Config)  Name: %ws Value (Default): %S.  Config set to default since no value could be attained from ConfigDB.  HRESULT=0x%X", static_cast<wchar_t *> (bstrSettingName), pch, hr );
    }
    else
    {
        // copy the setting into the static buffer.
        _snprintf( pch, cch, "%S\0", bstrSetting ); 
        XomTrace( Xds, L_NORMAL,  "XDS:(Config)  Name: %ws, Value: %S.", static_cast<wchar_t *> (bstrSettingName), pch );
    }

    
 }

//-----------------------------------------------------------------------------
//  GetStringSetting:  Loads a value from mgmt interface.
//-----------------------------------------------------------------------------
void CXdsMain::GetStringSetting( LPWSTR pch, DWORD cch, CComBSTR bstrSettingName, const WCHAR *c_wszDefault )
{
    CComBSTR bstrSetting;
    HRESULT hr = S_OK;

    XOMASSERT( pch != NULL );
    XOMASSERT( cch > 0 );
    
    // get the setting
    hr = m_pConfig->GetSetting( bstrSettingName, &bstrSetting );
    if( FAILED(hr) || bstrSetting.m_str == NULL )
    {
        _snwprintf( pch, cch, L"%s\0", c_wszDefault ); 
        XomTrace( Xds, L_WARNING,  "XDS:(Config)  Name: %ws, Value (Default): %S.  Config set to default since no value could be attained from ConfigDB.  HRESULT=0x%X", static_cast<wchar_t *> (bstrSettingName), pch, hr );
        XomNtEvent( XEVENT_XDS_CONFIG_4, "XDS:(Config)  Name: %ws, Value (Default): %S.  Config set to default since no value could be attained from ConfigDB.  HRESULT=0x%X", static_cast<wchar_t *> (bstrSettingName), pch, hr );
    }
    else
    {
        // copy the setting into the static buffer.
        _snwprintf( pch, cch, L"%s\0", bstrSetting ); 
        XomTrace( Xds, L_LOW,  "XDS:(Config)  Name: %ws, Value: %S.", static_cast<wchar_t *> (bstrSettingName), pch );
    }

    
 }

//-----------------------------------------------------------------------------
//  GetDWORDSetting:  Loads a dword value from config interface.
//-----------------------------------------------------------------------------
DWORD CXdsMain::GetDWORDSetting( CComBSTR bstrSettingName, DWORD dwDefault )
{
    HRESULT hr = S_OK;
    CComBSTR bstrSetting;
    DWORD dwValue = 0;

    // get the setting
    hr = m_pConfig->GetSetting( bstrSettingName, &bstrSetting );
    if( FAILED(hr) || bstrSetting.m_str == NULL )
    {
        dwValue = dwDefault;
        XomTrace( Xds, L_WARNING,  "XDS:(Config)  Name: %ws, Value (Default): 0x%X.  Config set to default since no value could be attained from ConfigDB.  HRESULT=0x%X", static_cast<wchar_t *> (bstrSettingName), dwValue, hr );
        XomNtEvent( XEVENT_XDS_CONFIG_5, "XDS:(Config)  Name: %ws, Value (Default): %X.  Config set to default since no value could be attained from ConfigDB.  HRESULT=0x%X", static_cast<wchar_t *> (bstrSettingName), dwValue, hr );
    }
    else
    {
        // copy the setting into the static buffer.
        dwValue = _wtoi( bstrSetting );
        XomTrace( Xds, L_LOW,  "XDS:(Config)  Name: %ws, Value: 0x%X.", static_cast<wchar_t *> (bstrSettingName), dwValue );
    }

    return dwValue;    
}


//-----------------------------------------------------------------------------
//  CXDSConfigListener implementation.
//-----------------------------------------------------------------------------

//-----------------------------------------------------------------------------
//  SettingChange:  Calls XDS to let it know it needs to reload settings.
//-----------------------------------------------------------------------------
HRESULT CXDSConfigListener::SettingChange( struct ISettingChangeEventArgs * e )
{
    HRESULT hr = S_OK;
    
    XOMASSERT( CXdsMain::GetInstance() != NULL );

    if ( CXdsMain::GetInstance() == NULL )
    {
        hr = E_NOINTERFACE;
        goto Exit;
    }

    hr = CXdsMain::GetInstance()->Reload( e );
    
Exit:
    return hr;
}

//-----------------------------------------------------------------------------
//  Local function implementations.
//-----------------------------------------------------------------------------

//-----------------------------------------------------------------------------
//  GetXOMSetting:  Loads a value from mgmt interface.
//-----------------------------------------------------------------------------
void GetXOMSetting( char** pszValue, const char *c_szArea, const char *c_szDefault )
{
    CXomSetting *pSet = NULL;

    if(SUCCEEDED(g_xomcentral.GetSetting( c_szArea, &pSet)) && ( pSet != NULL ) )
    {
        *pszValue = (char*)pSet->GetStr();
        XomLog(Xds, "CXdsMain::LoadConfig: %s=%s", c_szArea, *pszValue );
    }
    else
    {
        XomLog(Xds, "CXdsMain::LoadConfig: Failed to attain a value for %s, using default of %s.", c_szArea, c_szDefault );
        *pszValue = (char*)c_szDefault;
    }
 }

//-----------------------------------------------------------------------------
//  GetXOMSetting:  Loads a value from mgmt interface.
//-----------------------------------------------------------------------------
void GetXOMSetting( DWORD* pdwValue, const char *c_szArea, DWORD dwDefault )
{
    CXomSetting *pSet = NULL;

    if(SUCCEEDED(g_xomcentral.GetSetting( c_szArea, &pSet)) && ( pSet != NULL ) )
    {
        *pdwValue = pSet->GetDw();
        XomLog(Xds, "CXdsMain::LoadConfig: %s=%d", c_szArea, *pdwValue );
    }
    else
    {
        XomLog(Xds, "CXdsMain::LoadConfig: Failed to attain a value for %s, using default of %d.", c_szArea, dwDefault );
        *pdwValue = dwDefault;
    }
 }

//------------------------------------------------------------------
// StringToIp:  Converts a hex string to an unsigned int64 value.
//------------------------------------------------------------------
unsigned int StringToIp( char *szValue )
{
    DWORD dwStringSize;
    unsigned int nIp = 0;
    bool fLikeIp = true;
    int nOctets = 1;

    if (! szValue || szValue[0] == 0)
    {
        goto Exit;
    }

    if (szValue[0] == '0' && (szValue[1] == 'x' || szValue[1] == 'X') && ((strlen(szValue) == 10) || (strchr(szValue, ':') - szValue == 10)))
    {
        char szT[9];
        strncpy(szT, szValue+2, 8);
        szT[min(8, strlen(szValue)-2)] = 0;
        // The IP is in Hex form
        nIp = (DWORD)QwordFromHexStr(szT);
        goto Exit;
    }

    dwStringSize = strlen(szValue);
    for (unsigned int i = 0; i < dwStringSize && szValue[i] != ':'; i++)
    {
        if(szValue[i] == '.')
        {
            nOctets++;
        }
        else if ((szValue[i] < '0' || szValue[i] > '9'))
        {
            fLikeIp = false;
            break;
        }
    }

    if (fLikeIp && nOctets == 4)
    {
        // The IP is in decimal dot form
        char *szIp = szValue;
        nIp = atoi(szIp);
        szIp = strchr(szIp, '.') + 1;
        nIp |= szIp ? atoi(szIp) << 8 : 0;
        szIp = strchr(szIp, '.') + 1;
        nIp |= szIp ? atoi(szIp) << 16 : 0;
        szIp = strchr(szIp, '.') + 1;
        nIp |= szIp ? atoi(szIp) << 24 : 0;
    }
    else
    {
        nIp = 0;
    }

Exit:
    return nIp;
}

//------------------------------------------------------------------
// BinToHex:  changes a Bin string into a hex string
//------------------------------------------------------------------
void BinToHex( char *szString, DWORD dwStringSize, char *szHexString )
{
    DWORD dwPos;

    XOMASSERT( szHexString );
    XOMASSERT( szString );

    ZeroMemory( szHexString, (dwStringSize * 2)+1 );

    // loop through the string
    for ( dwPos = 0; dwPos < dwStringSize; dwPos++ )
    {
        sprintf( (char*)((ULONGLONG)(szHexString)+(dwPos*2)), "%2.2X", (BYTE)szString[dwPos] );
    }


}

//------------------------------------------------------------------
// BinToHex:  changes a Bin string into a hex string
//------------------------------------------------------------------
void HexToBin( char *szHexString, DWORD dwStringSize, BYTE **ppBinData )
{
    DWORD dwPos;
    int nSize = ((int)(dwStringSize/2));
    *ppBinData = new BYTE[nSize];

    ZeroMemory( *ppBinData, nSize );

    // loop through the string
    for ( dwPos = 0; dwPos < (DWORD)nSize; dwPos++ )
    {
        int nVal = 0;
        char szPos[3];
        szPos[2] = '\0';
        szPos[0] = *((char*)(((ULONGLONG)(szHexString)) + (dwPos * 2)));
        szPos[1] = *((char*)(((ULONGLONG)(szHexString)) + (dwPos * 2) + 1));
        sscanf( szPos, "%hX", &nVal );
        (*ppBinData)[dwPos] = (BYTE)nVal;
    }


}

//------------------------------------------------------------------
// QwordFromHexStr:  Converts a hex string to an unsigned int64 value.
//------------------------------------------------------------------
unsigned __int64 QwordFromHexStr(char *sz)
{
    char *szHex = sz;
    unsigned __int64 qwResult = 0;

    // don't look at the prefix
    if (strstr(szHex, "0x") == szHex || strstr(szHex, "0X") == szHex)
    {
        szHex += 2;
    }

    // this is a 64 bit integer.
    sscanf(szHex, "%I64x", &qwResult );

    return qwResult;
}

//------------------------------------------------------------------
// TranslateAddr:  Takes a string and turns it into an inaddr
//------------------------------------------------------------------
DWORD TranslateAddr( char * sz )
{
    DWORD dwRes = 0;

    // see if this addr is just a.b.c.d form.
    dwRes = (DWORD)inet_addr(sz);
    if( 0 == dwRes || INADDR_NONE == dwRes )
    {
        // Hmmm, it's not in the IP format or it's an invalid IP. Let's
        // assume that it is a hostname. Now we need to figure out its IP.

        hostent* pHost = gethostbyname(sz);

        if(NULL == pHost)
        {
            // oh well...  can't figure this out.
            dwRes = 0;
            goto Exit;
        }

        dwRes = ((in_addr*)pHost->h_addr_list[0])->s_addr;
    }

Exit:
    return dwRes;
}

//------------------------------------------------------------------
//  ConstructPath: recursively constructs all directories in a path.
//------------------------------------------------------------------
HRESULT ConstructPath( char *szPath, DWORD cPath )
{
    HRESULT hr = S_OK;
    DWORD cModPath = cPath - 1;
    DWORD dwRes = 0;
    char *sz = szPath + cModPath ;

    if ( cPath <= 1 )
    {
        hr = E_FAIL;
        goto Exit;
    }

    // try to create the path.  If failed go down one level and try to create.
    if ( ! CreateDirectoryA( szPath, NULL ) )
    {
        if ( GetLastError() != ERROR_ALREADY_EXISTS )
        {
            // determine the lower level.
            while ( *sz != '\\' && *sz != '/' )
            {
                cModPath--;
                sz--;
                if ( cModPath <= 1 )
                {
                    hr = E_FAIL;
                    goto Exit;
                }
            }
            *sz = '\0';

            // call again at a lower level.
            hr = ConstructPath( szPath, cModPath );
            if ( FAILED(hr) )
            {
                goto Exit;
            }

            // correct the modified string.
            *sz = '\\';

            // create again.
            if ( !CreateDirectoryA( szPath, NULL ) )
            {
                hr = MAKE_HRESULT( 1, FACILITY_WIN32, GetLastError());
                goto Exit;
            }
        }
    }

Exit:
    return hr;
}

//------------------------------------------------------------------
//  IsPrintable:  takes a given byte string and ensure all bytes
//      can be printed.
//------------------------------------------------------------------
BOOL IsPrintable( BYTE *pbArr, DWORD cbArr )
{
    BOOL bRes = TRUE;
    DWORD dwX = 0;

    // scan the entire byte stream.
    for ( dwX = 0; dwX < cbArr; dwX++ )
    {
        if ( !( bRes = isprint( pbArr[dwX] ) ) )
        {
            break;
        }
    }

    return bRes;
}

//------------------------------------------------------------------
//  IsNumericASCII:  takes a given byte string and ensures all bytes
//      are numeric asci.
//------------------------------------------------------------------
BOOL IsNumericASCII( BYTE *pbArr, DWORD cbArr )
{
    BOOL bRes = TRUE;
    DWORD dwX = 0;

    // scan the entire byte stream.
    for ( dwX = 0; dwX < cbArr; dwX++ )
    {
        if ( !( bRes = isdigit( pbArr[dwX] ) ) )
        {
            break;
        }
    }

    return bRes;
}


//------------------------------------------------------------------
//  MakePresentableLogName:  Construct a log-able name from give
//      data.
//------------------------------------------------------------------
void MakePresentableOutput( char *szName, DWORD dwNameSize, char *pszSrc )
{
    DWORD dwX = 0;

    XOMASSERT( szName );
    XOMASSERT( pszSrc );

    ZeroMemory( szName, dwNameSize * sizeof(szName[0]) );
    // scan this name and replace the  '|'
    for ( dwX = 0; dwX < (dwNameSize - 1); dwX++ )
    {
        // check for the end of the string.
        if ( pszSrc[dwX] == L'\0' )
        {
            szName[dwX] = '\0';
            break;
        }

        // validate the character.  If not valid then toss it.
        if ( pszSrc[dwX] > 127 || pszSrc[dwX] == '|' || (isprint(pszSrc[dwX]) == 0) )
        {
            szName[dwX] = '?';
        }
        else
        {
            szName[dwX] = (char)(pszSrc[dwX]);
        }
    }
    szName[dwNameSize] = '\0';
}

//------------------------------------------------------------------
//  SetupEtherNetHeader:  Sets up a ethernet header in a buffer
//------------------------------------------------------------------
void SetupEthernetHeader( PacketNode* pPacket, BYTE* pBuffer, DWORD cBuffer )
{
    XOMASSERT( pBuffer != NULL );
    XOMASSERT( pPacket != NULL );
    
    if ( ISIEEEHDR(pPacket->m_Data) )
    {
        CIeeeHdr* pIeeeHdr = (CIeeeHdr*)pBuffer;

        memcpy( (void*)&(pIeeeHdr->_eaDst),  (void*)&(pPacket->GetEnetHdr()->_eaSrc), sizeof(CEnetAddr) );
        memcpy( (void*)&(pIeeeHdr->_eaSrc),  (void*)&(pPacket->GetEnetHdr()->_eaDst), sizeof(CEnetAddr) );
        
        pIeeeHdr->_wType = HTONS((USHORT)cBuffer);
        pIeeeHdr->_bDsap = 0xAA;
        pIeeeHdr->_bSsap = 0xAA;
        pIeeeHdr->_bControl = 0x03;
        pIeeeHdr->_bOrgCode[0] = pIeeeHdr->_bOrgCode[1] = pIeeeHdr->_bOrgCode[2] = 0x00;
        pIeeeHdr->_wTypeIeee = pPacket->GetIeeeHdr()->_wType;
        
    }
    else       
    {
        CEnetHdr* pEHdr = (CEnetHdr*)pBuffer;
        
        memcpy( (void*)&(pEHdr->_eaDst),  (void*)&(pPacket->GetEnetHdr()->_eaSrc), sizeof(CEnetAddr) );
        memcpy( (void*)&(pEHdr->_eaSrc),  (void*)&(pPacket->GetEnetHdr()->_eaDst), sizeof(CEnetAddr) );
        pEHdr->_wType = pPacket->GetEnetHdr()->_wType;
    }
    
}



//////////////////////////////////////////////////////////////////////////////
//
// Yet another copy of our SHA1-HMAC implementation
//
void
XcHMAC(
    IN PBYTE pbKeyMaterial,
    IN ULONG cbKeyMaterial,
    IN PBYTE pbData,
    IN ULONG cbData,
    IN PBYTE pbData2,
    IN ULONG cbData2,
    OUT PBYTE HmacData // length must be A_SHA_DIGEST_LEN
    )
{
#define HMAC_K_PADSIZE              64
#define HMAC_KI_XOR_FACTOR            ((DWORD)0x36363636)
#define HMAC_KO_XOR_FACTOR            ((DWORD)0x5C5C5C5C)
    BYTE Kipad[HMAC_K_PADSIZE];
    BYTE Kopad[HMAC_K_PADSIZE];
    BYTE HMACTmp[HMAC_K_PADSIZE+A_SHA_DIGEST_LEN];
    ULONG dwBlock;
    A_SHA_CTX shaHash;

    // truncate
    if (cbKeyMaterial > HMAC_K_PADSIZE)
        cbKeyMaterial = HMAC_K_PADSIZE;

    RtlZeroMemory(Kipad, HMAC_K_PADSIZE);
    RtlCopyMemory(Kipad, pbKeyMaterial, cbKeyMaterial);

    RtlZeroMemory(Kopad, HMAC_K_PADSIZE);
    RtlCopyMemory(Kopad, pbKeyMaterial, cbKeyMaterial);

    //
    // Kipad, Kopad are padded sMacKey. Now XOR across...
    //
    for(dwBlock=0; dwBlock<HMAC_K_PADSIZE/sizeof(DWORD); dwBlock++)
    {
        ((DWORD*)Kipad)[dwBlock] ^= HMAC_KI_XOR_FACTOR;
        ((DWORD*)Kopad)[dwBlock] ^= HMAC_KO_XOR_FACTOR;
    }

    //
    // prepend Kipad to data, Hash to get H1
    //

    A_SHAInit(&shaHash);
    A_SHAUpdate(&shaHash, Kipad, HMAC_K_PADSIZE);
    if (cbData != 0)
    {
        A_SHAUpdate(&shaHash, pbData, cbData);
    }
    if (cbData2 != 0)
    {
        A_SHAUpdate(&shaHash, pbData2, cbData2);
    }

    // Finish off the hash
    A_SHAFinal(&shaHash,HMACTmp+HMAC_K_PADSIZE);

    // prepend Kopad to H1, hash to get HMAC
    RtlCopyMemory(HMACTmp, Kopad, HMAC_K_PADSIZE);

    // final hash: output value into passed-in buffer
    A_SHAInit(&shaHash);
    A_SHAUpdate(&shaHash,HMACTmp, sizeof(HMACTmp));
    A_SHAFinal(&shaHash,HmacData);
}

