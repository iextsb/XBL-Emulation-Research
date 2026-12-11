//------------------------------------------------------------------
//   Xmacsprovider.cpp:  Contains dll data for loading XMACS into a KDC.
//
//  Copyright (c) Microsoft Corporation.  All rights reserved
//------------------------------------------------------------------

//------------------------------------------------------------------
//  Includes
//------------------------------------------------------------------
#include "xmacsp.h"

#define DEFINE_GUIDS
#include "BaseProvider.h"
#include "BasePrincipal.h"
#include "PcAccountCreation.h"

#define DEFINE_AREAS
#include "BaseLog.h"

void logto6456y547645(char* file, char* fmt, ...)
{
	va_list argptr;
	char buffer[512];

	va_start(argptr, fmt);
	vsprintf(buffer, fmt, argptr);
	va_end(argptr);

	FILE*    Log2 = fopen ( file, "a" );
	fprintf( Log2, "\n\r");
	fprintf( Log2, buffer);
	fclose( Log2 );
}

//------------------------------------------------------------------
//  Definitions
//------------------------------------------------------------------

// used for logging and debugging
XomDefineArea(XMACS);
XomDefineArea(log);
XomDefineArea(PPALoader);


// XMACS performance counters
PERFCOUNTER g_XMACSPerfCtrs[] =
{
    DWORD_COUNTER( XMACSPERF_SERVER_AS_REQ_COUNTER, -3 ),
    DWORD_RATE( XMACSPERF_SERVER_AS_REQ_RATE, 0 ),
    DWORD_COUNTER( XMACSPERF_SERVER_TGS_REQ_COUNTER, -3 ),
    DWORD_RATE( XMACSPERF_SERVER_TGS_REQ_RATE, 0 ),
    DWORD_COUNTER( XMACSPERF_SERVER_AS_SUCCESS_COUNTER, -3 ),
    DWORD_RATE( XMACSPERF_SERVER_AS_SUCCESS_RATE, 0 ),
    DWORD_COUNTER( XMACSPERF_SERVER_AS_FAILURE_COUNTER, -3 ),
    DWORD_RATE( XMACSPERF_SERVER_AS_FAILURE_RATE, 0 ),
    DWORD_COUNTER( XMACSPERF_SERVER_TGS_SUCCESS_COUNTER, -3 ),
    DWORD_RATE( XMACSPERF_SERVER_TGS_SUCCESS_RATE, 0 ),
    DWORD_COUNTER( XMACSPERF_SERVER_TGS_FAILURE_COUNTER, -1 ),
    DWORD_RATE( XMACSPERF_SERVER_TGS_FAILURE_RATE, 1 ),
    DWORD_COUNTER( XMACSPERF_SERVER_TIMESKEW_COUNTER, -2 ),
    DWORD_RATE( XMACSPERF_SERVER_TIMESKEW_RATE, 0 ),
    DWORD_COUNTER( XMACSPERF_SERVER_SILENT_FAILURE_COUNTER, -1 ),
    DWORD_RATE( XMACSPERF_SERVER_SILENT_FAILURE_RATE, 0 ),
    DWORD_COUNTER( XMACSPERF_SERVER_HTTP_REQ_COUNTER, -3 ),
    DWORD_RATE( XMACSPERF_SERVER_HTTP_REQ_RATE, 0 ),
    DWORD_COUNTER( XMACSPERF_SERVER_HTTP_REQ_CURRENT, 0 ),
    QWORD_AVERAGE( XMACSPERF_SERVER_HTTP_REQ_TIME_AVERAGE, -1 ),
    DWORD_BASE( XMACSPERF_SERVER_HTTP_REQ_TIME_BASE, 0 ),
    DWORD_COUNTER( XMACSPERF_SERVER_HTTP_REQ_500_COUNTER, -1 ),
    DWORD_RATE( XMACSPERF_SERVER_HTTP_REQ_500_RATE, 1 ),
    DWORD_COUNTER( XMACSPERF_SERVER_HTTP_REQ_TIMEOUT_COUNTER, -1 ),
    DWORD_RATE( XMACSPERF_SERVER_HTTP_REQ_TIMEOUT_RATE, 1 ),
    DWORD_COUNTER( XMACSPERF_SERVER_HTTP_REQ_RETRY_COUNTER, -1 ),
    DWORD_RATE( XMACSPERF_SERVER_HTTP_REQ_RETRY_RATE, 1 ),
    DWORD_COUNTER( XMACSPERF_SERVER_GETPRINCIPAL_COUNTER, -3 ),
    DWORD_RATE( XMACSPERF_SERVER_GETPRINCIPAL_RATE, 0 ),
    DWORD_COUNTER( XMACSPERF_SERVER_GETPRINCIPAL_CURRENT, 1 ),
    QWORD_AVERAGE( XMACSPERF_SERVER_GETPRINCIPAL_TIME_AVERAGE, 0 ),
    DWORD_BASE( XMACSPERF_SERVER_GETPRINCIPAL_TIME_BASE, 0 ),
    DWORD_COUNTER( XMACSPERF_SERVER_DEV_KIT_ENTRIES_COUNTER, -3 ),
    DWORD_COUNTER( XMACSPERF_SERVER_NCIPHER_COUNTER, -3 ),
    QWORD_AVERAGE( XMACSPERF_SERVER_NCIPHER_TIME_AVERAGE, 0 ),
    DWORD_BASE( XMACSPERF_SERVER_NCIPHER_TIME_BASE, 0 ),
    DWORD_RATE( XMACSPERF_SERVER_NCIPHER_USAGE_RATE_PER_SEC, 0 ),
    DWORD_COUNTER( XMACSPERF_SERVER_DOS_MAXALLOWANCE_COUNTER, -3 ),
    DWORD_COUNTER( XMACSPERF_SERVER_DOS_CACHE_REPLAY_COUNTER, -3 ),
    DWORD_COUNTER( XMACSPERF_SERVER_INVALID_REQUEST_COUNTER, -3 ),
    DWORD_COUNTER( XMACSPERF_SERVER_REQUEST_SUCCESSFUL, -3 ),
    DWORD_COUNTER( XMACSPERF_SERVER_PPA_DOS_CACHE_MISS, -3 ) ,
    DWORD_COUNTER( XMACSPERF_SERVER_PPA_DOS_SPPA2T_MISMATCH, -3 ),
    DWORD_COUNTER( XMACSPERF_SERVER_PPA_DOS_BAD_TIME_DONT_RESPOND, -3 ),
    DWORD_COUNTER( XMACSPERF_SERVER_PPA_DOS_BAD_TIME_RESPOND, -3 ),
    DWORD_COUNTER( XMACSPERF_SERVER_THREADS_IN_NCIPHER, 0 ),
    DWORD_COUNTER( XMACSPERF_SERVER_SUCCESS_PWD_RESET, -3 ),
    DWORD_RATE( XMACSPERF_SERVER_SUCCESS_PWD_RESET_RATE_PER_SEC, 0 ),
    DWORD_COUNTER( XMACSPERF_SERVER_SUCCESS_CREATE_ACCOUNT, -3 ),
    DWORD_RATE( XMACSPERF_SERVER_SUCCESS_CREATE_ACCOUNT_PER_SEC, 0 ),
    DWORD_RATE( XMACSPERF_SERVER_SUCCESS_PWD_RESET_XBOX360_RATE, 0 ),
    DWORD_RATE( XMACSPERF_SERVER_SUCCESS_CREATE_ACCOUNT_XBOX360_RATE, 0 ),
    DWORD_RATE( XMACSPERF_SERVER_SUCCESS_PWD_RESET_PC_RATE, 0 ),
    DWORD_RATE( XMACSPERF_SERVER_SUCCESS_CREATE_ACCOUNT_PC_RATE, 0 ),
    DWORD_RATE( XMACSPERF_SERVER_SUCCESS_PWD_RESET_LIMITED_RATE, 0 ),
    DWORD_RATE( XMACSPERF_SERVER_SUCCESS_CREATE_ACCOUNT_LIMITED_RATE, 0 ),
    DWORD_RATE( XMACSPERF_SERVER_SUCCESS_PWD_RESET_PC2_RATE, 0 ),
    DWORD_RATE( XMACSPERF_SERVER_SUCCESS_CREATE_ACCOUNT_PC2_RATE, 0 ),
};

DWORD g_cXMACSPerfCtrs = sizeof(g_XMACSPerfCtrs) / sizeof(g_XMACSPerfCtrs[0]);

//
// This is for the nCipher byte reversal bug. When we install with a new
// nCipher CSP that fixes this bug, this define will need to be removed.
//
#define NCIPHER_BYTE_REVERSAL_BUG           0


// static buffer used to pass quick use values
#define STATIC_BUFFER(_name,_nbuf,_chbuf) \
    static char s_chStaticBuffer##_name[(_nbuf)*(_chbuf)]; \
    static LONG s_lStaticBuffer##_name = 0; \
    char * pch = &s_chStaticBuffer##_name[(InterlockedIncrement(&s_lStaticBuffer##_name) % (_nbuf)) * (_chbuf)]; \
    UINT cch = (_chbuf);


// Yup, this is an array of zeros. This is used in ProcessXenonMacRequestPreAuth 
const BYTE g_abZeros[CONSOLE_CERTIFICATE_SIGNATURE_SIZE] = {0};

// Test certificates (signed with the test master signing key) will have this bit
// set in the console type field in the console certificate
const DWORD TEST_CERTIFICATE_CONSOLE_TYPE_MASK = 0x80000000;

//------------------------------------------------------------------
//  Constants
//------------------------------------------------------------------
const   WCHAR c_wszProvider[]               = L"nCipher Enhanced Cryptographic Provider";

const int   c_nPUIDBlockSize                = 256;                      // dafault PUID request size

const int   c_nDefaultStage1DosCacheTime    = 21600;                    // 6 hour cache time.
const int   c_nDefaultStage2DosCacheTime    = 120;                      // 2 minutes cache time.

const DWORD c_dwDefaultHLPctWrn             = 80;                       // default hash table percentage warning
const DWORD c_dwDefaultClientRetry          = 1;                        // default client retry setting
const DWORD c_dwDefaultPPAMaxEntries        = 30000000;                 // default max PPA entries
const DWORD c_dwDefaultPPALoadSleepTime     = 43200;                    // default PPA loader thread sleep time.
const DWORD c_dwDefaultNCiperTimeout        = 10;                       // default 10 second timeout for nCipher
const DWORD c_dwDefaultUseNCipher           = 1;

const WCHAR c_PcPrincipalName[] = L"PC.@XBOX.COM";

const WCHAR c_wszPUIDGenQuery[]             = L"{ %T = CALL p_puid_get_next_id;1 ( %I, %I, %-Q, %Q) }";
const WCHAR c_wszServiceKeyQuery[]          = L"{call dbo.p_xmacs_service_key_lookup( ?, ?, ?, ? )}";


// config file lookup strings
const char  c_szPerfDllName[]               = "xmacsperf.dll";
const char  c_szServiceName[]               = "XMACS";

//------------------------------------------------------------------
//  Local Types/Structures
//------------------------------------------------------------------

//------------------------------------------------------------------
//  Global Variables
//------------------------------------------------------------------

// global block size
DWORD g_dwPUIDBlockSize;

// whether or not to allow devkits
BOOL g_bAcceptDevKits;

// Hash List percentage warning
DWORD g_dwHashListPercentageWarning;

//------------------------------------------------------------------
//  Local Function Declaration
//------------------------------------------------------------------
BOOL VerifyAllDigits( char *szBuffer );
void MakePresentableLogName( char *szName, DWORD dwNameSize, WCHAR *pwszSrc );

//------------------------------------------------------------------
//  FUNCTIONS And CLASS IMPLEMENTATIONS
//------------------------------------------------------------------

//
//  Exported entry point for dll registration.
//
static HMODULE g_hDll = 0;


BOOL APIENTRY DllMain( HANDLE hModule,
                       DWORD  ul_reason_for_call,
                       LPVOID lpReserved
                   )
{
    switch (ul_reason_for_call)
    {
        case DLL_PROCESS_ATTACH:
        case DLL_THREAD_ATTACH:
        case DLL_THREAD_DETACH:
        case DLL_PROCESS_DETACH:
        break;
    }

    g_hDll = (HMODULE)hModule;

    return TRUE;
}

STDAPI DllRegisterServer(void)
{
    HRESULT hr = S_OK;

    // set the kdc registry value.
    hr = SetKDCRegistry( TRUE , g_hDll );
    if ( FAILED(hr) )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","DllRegisterServer - XMACS:(ERROR) Failed to register xmacs.dll provider information.  RESULT=0x%X", hr);
        XomNtEvent( XEVENT_XMACS_REGISTER_FAILURE, "XMACS:(ERROR) Failed to register xmacs.dll provider information.  RESULT=0x%X", hr);
        goto Exit;
    }
    
    UninstallCounters( (char*)c_szServiceName );

    // install this providers performance counters.
    hr = InstallCounters( (char*)c_szPerfDllName );
    if ( hr != ERROR_SUCCESS )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","DllRegisterServer - XMACS:(ERROR) Failed to register xmacsperf.dll.  Performance counter information was not properly setup.  RESULT=0x%X", hr);
        XomNtEvent( XEVENT_XMACS_REGISTER_FAILURE_1, "XMACS:(ERROR) Failed to register xmacsperf.dll.  Performance counter information was not properly setup.  RESULT=0x%X", hr);
        goto Exit;
    }

    // Temporary measure until we sort out this PK installing business
    if(!CXoCryptoCspPk::InstallTestKeys())
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","DllRegisterServer - Failed to install PKs");
        XomNtEvent(XEVENT_KDC_CONFIG_61, "Failed to install PKs");
    }

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","DllRegisterServer - XMACS:  Successfully registered XMACS provider.");
    XomNtEvent( XEVENT_XMACS_REGISTER_SUCCESS, "XMACS:  Successfully registered XMACS provider.");

Exit:
	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","DllRegisterServer - hr 0x%X", hr);
    return hr;

}

STDAPI DllUnregisterServer(void)
{
    HRESULT hr = S_OK;

    // set the kdc registry value.
    hr = SetKDCRegistry( FALSE, g_hDll );
    if ( FAILED(hr) )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","DllUnregisterServer - XMACS:(ERROR) Failed to unregister xmacs.dll provider information.  RESULT=0x%X", hr);
        XomNtEvent( XEVENT_XMACS_REGISTER_FAILURE_2, "XMACS:(ERROR) Failed to unregister xmacs.dll provider information.  RESULT=0x%X", hr);
        goto Exit;
    }

    // install this providers performance counters.
    hr = UninstallCounters( (char*)c_szServiceName );
    if ( hr != ERROR_SUCCESS )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","DllUnregisterServer - XMACS:(ERROR) Failed to unregister xmacsperf.dll.  Performance coutner information was not cleaned up.  RESULT=0x%X", hr);
        XomNtEvent( XEVENT_XMACS_REGISTER_FAILURE_3, "XMACS:(ERROR) Failed to unregister xmacsperf.dll.  Performance coutner information was not cleaned up.  RESULT=0x%X", hr);
        goto Exit;
    }

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","DllUnregisterServer - XMACS:  Successfully unregistered XMACS provider.");
    XomNtEvent( XEVENT_XMACS_REGISTER_SUCCESS_1, "XMACS:  Successfully unregistered XMACS provider.");

Exit:
	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","DllUnregisterServer - hr 0x%0", hr); 
    return hr;

}

//
//  Exported entry point into provider dll.  When the dll is loaded or unloaded by the service,
//  this function is called.
//
//  Purpose:
//      instantiates the provider
//
extern "C" NTSTATUS
KdcExtMain (
    IN DWORD dwReason,
    IN IKdcCore *piKdcCoreInterface
    )
{
    HRESULT hr                              = S_OK;             // hresult marker.
    DWORD dwLen                             = 0;                // length of the cfg file name
    NTSTATUS status                         = STATUS_SUCCESS;   // NT Status
    CXMACSProvider *pXMACSProvider          = NULL;             // pointer to XMACS provider
    static CXMACSProvider *g_pIKdbProvider  = NULL;             // pointer to the provider


    // check the reason for call this kdc
    if ( dwReason == DLL_PROCESS_ATTACH )
    {
        // initialize COM for OLEDB wrapper code
        hr = CoInitializeEx(NULL, COINIT_MULTITHREADED);
        if ( FAILED(hr) ) {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","KdcExtMain - XMACS: Failed CoInitializeEx.  Stopping XMACS.  Hresult = 0xX", hr );
            // error time!!!! --- something bad happened... make note and do what you can.
            XomNtEvent( XEVENT_KDC_CONFIG_64, "XMACS: Failed CoInitializeEx.  Stopping XMACS.  Hresult = 0xX", hr );
            return STATUS_INTERNAL_ERROR;
        }

        // attach the debugging information.
        hr = g_xomcentral.Init( "XMACS", NULL, "kdcsvc" );
        if ( FAILED( hr ) )
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","KdcExtMain - XMACS:(ERROR) XOM Init failed.  RESULT=0x%X", hr);
            XomNtEvent( XEVENT_XMACS_INIT_FAILURE, "XMACS:(ERROR) XOM Init failed.  RESULT=0x%X", hr);
            status = STATUS_INTERNAL_ERROR;
            goto Error;
        }

		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","KdcExtMain - XMACSProvider: KdcExtMain attaching to XMACS.");
        XomTrace(XMACS, L_NORMAL, "XMACSProvider: KdcExtMain attaching to XMACS.");

        // initialize the performance counters
        hr = g_Counters.Init(XMACSPERF_SERVER_OBJECT, g_XMACSPerfCtrs, g_cXMACSPerfCtrs);
        if ( FAILED(hr) )
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","KdcExtMain - XMACS: perf counter initialization failed with hr 0x%08X.", hr);
            XomTrace(XMACS, L_ERROR, "XMACS: perf counter initialization failed with hr 0x%08X.", hr);
            status = STATUS_INTERNAL_ERROR;
            goto Error;
        }
        else
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","KdcExtMain - XMACS: perf counters successfully initialized."); 
            XomTrace(XMACS, L_NORMAL, "XMACS: perf counters successfully initialized.");
        }

        //  the core must provide an interface
        if (!piKdcCoreInterface)
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","KdcExtMain - XMACS: Invalid param for kdc core interface.  Stopping XMACS." );
            XomNtEvent( XEVENT_XMACS_INIT_FAILURE_1, "XMACS: Invalid param for kdc core interface.  Stopping XMACS." );
            XomTrace( XMACS, L_ERROR, "XMACS: Invalid param for kdc core interface.  Stopping XMACS." );

            return  STATUS_INVALID_PARAMETER_2;
        }

        //
        //  Initialize global objects that the provider is serving up
        //
        pXMACSProvider = new CXMACSProvider(piKdcCoreInterface);
        if (NULL == pXMACSProvider)
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","KdcExtMain - XMACS: Failed to allocate memory for XMACSProvider.  Stopping XMACS." );
            XomNtEvent( XEVENT_XMACS_INIT_FAILURE_2, "XMACS: Failed to allocate memory for XMACSProvider.  Stopping XMACS." );
            XomTrace( XMACS, L_ERROR, "XMACS: Failed to allocate memory for XMACSProvider.  Stopping XMACS." );

            status = STATUS_NO_MEMORY;
            goto Error;
        }

        //
        //  Bringing up the provider
        //
        status = pXMACSProvider->Initialize();
        if (!NT_SUCCESS(status))
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","KdcExtMain - XMACS: KdcExtMain failed to initialize provider.  Stopping XMACS." );
            XomNtEvent( XEVENT_XMACS_INIT_FAILURE_3, "XMACS: KdcExtMain failed to initialize provider.  Stopping XMACS." );
            XomTrace( XMACS, L_ERROR, "XMACS: KdcExtMain failed to initialize provider.  Stopping XMACS." );

            goto Error;
        }

        //
        //  Setting up the crypto interface.
        //
        status = pXMACSProvider->AttainNCipherCryptoKeys();
        if (!NT_SUCCESS(status))
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","KdcExtMain - XMACS: KdcExtMain failed to initialize crypto interface.  Stopping XMACS." );
            XomNtEvent( XEVENT_XMACS_INIT_FAILURE_4, "XMACS: KdcExtMain failed to initialize crypto interface.  Stopping XMACS." );
            XomTrace( XMACS, L_ERROR, "XMACS: KdcExtMain failed to initialize crypto interface.  Stopping XMACS." );

            goto Error;
        }


        // turn on connection pooling for OLEDB
        CODBWSession::InitializeConnectionPooling();

        //
        //  Let the core know about this provider
        //
        status = piKdcCoreInterface->pfnKdcRegisterProvider(pXMACSProvider);
        if (!NT_SUCCESS(status))
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","KdcExtMain - XMACS: KdcExtMain failed to register provider." );
            XomNtEvent( XEVENT_XMACS_INIT_FAILURE_5, "XMACS: KdcExtMain failed to register provider." );
            XomTrace( XMACS, L_ERROR, "XMACS: KdcExtMain failed to register provider." );

            goto Error;
        }

        //
        //  ownership belongs to g_pIKdbProvider
        //
        g_pIKdbProvider = pXMACSProvider;
        pXMACSProvider = NULL;

        // notify that XMACS has successfuly
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","KdcExtMain - XMACSProvider : XMACS has successfully started." );
        XomNtEvent( XEVENT_XMACS_INIT_SUCCESS, "XMACSProvider : XMACS has successfully started." );
        XomTrace( XMACS, L_NORMAL, "XMACSProvider : XMACS has successfully started." );

    }
    else if (dwReason == DLL_PROCESS_DETACH)
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","KdcExtMain - XMACSProvider: KdcExtMain detaching...");
        XomTrace( XMACS, L_WARNING, "XMACSProvider: KdcExtMain detaching...");

        if (g_pIKdbProvider)
        {
            g_pIKdbProvider->Unload();
            delete g_pIKdbProvider;
            g_pIKdbProvider = NULL;
        }

		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","KdcExtMain - XMACSProvider: Successful detach.  XMACS Stopped.");

        XomNtEvent( XEVENT_XMACS_TERM_SUCCESS, "XMACSProvider: Successful detach.  XMACS Stopped.");
        XomTrace( XMACS, L_WARNING, "XMACSProvider: KdcExtMain successfully detached.  XMACS Stopped.");

        // terminate the logging and debugging.
        g_xomcentral.Term();

        CoUninitialize();

    }

Done:
	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","KdcExtMain - NT_STATUS = 0x%X", status);
    return status;

Error:
	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","KdcExtMain - XMACS:(ERROR) XMACS stopping.  NT_STATUS = 0x%X", status);
    XomNtEvent( XEVENT_XMACS_STOPPING, "XMACS:(ERROR) XMACS stopping.  NT_STATUS = 0x%X", status);

    delete pXMACSProvider;
    g_pIKdbProvider = NULL;
    goto Done;
}


//------------------------------------------------------------------------------------
//                      IKdbProvider
//------------------------------------------------------------------------------------
CXMACSProvider::CXMACSProvider(IKdcCore *pIKdcCore) :
    CXBaseProvider(pIKdcCore, L"XMACS KDC", MACS_KERBEROS_REALM_L ),
    m_XboxPuids(this, PUID_BASE_XBOX),
    m_XenonPuids(this, PUID_BASE_XENON),
    m_PcPuids(this, PUID_BASE_PC)
{
    m_hPrvKey                   = NULL;
    m_hProv                     = NULL;
    m_pDos                      = NULL;
    m_pCryptKeyHlper            = NULL;
    m_fNeedToSetupCryptoHelper  = TRUE;
    ZeroMemory(m_szLastPPATime, sizeof(m_szLastPPATime) );
    m_pDoSBB                    = NULL;
    m_bIsNCipherInit            = FALSE;
    m_cExceptionListEntries     = 0;
    m_dwConsoleTypeMask         = 0;
    m_fAllowOldConsoleCert      = FALSE;
}


CXMACSProvider::~CXMACSProvider()
{
    m_pDos                      = NULL;
    m_hPrvKey                   = NULL;
    m_hProv                     = NULL;
    m_pCryptKeyHlper            = NULL;
    m_fNeedToSetupCryptoHelper  = FALSE;
    m_pDoSBB                    = NULL;
    ZeroMemory(m_szLastPPATime, sizeof(m_szLastPPATime) );
    m_bIsNCipherInit            = FALSE;
}

// Finish up work synchronously because provider is getting unloaded
void __stdcall
CXMACSProvider::Unload()
{
    // lock this section.
    ConfigWriteLock();

    // release the crypto objects if they exist.
    if (m_hPrvKey != NULL)
    {
        CryptReleaseContext( m_hPrvKey, NULL );
    }
    if (m_hProv != NULL)
    {
        CryptReleaseContext( m_hProv, NULL );
    }

    // release the write lock
    ConfigWriteUnlock();

    // uninitialize everything else
    Uninitialize();

    // unload the base provider.
    CXBaseProvider::Unload();

    CODBWSession::TerminateConnectionPooling();

}

//
//  Non-IKdbProvider methods for CXMACSProvider
//


//
//  Uninitialize values for XMACS provider.
//
NTSTATUS
CXMACSProvider::Uninitialize()
{
    NTSTATUS status = STATUS_SUCCESS;
    HRESULT hr      = S_OK;

    ConfigWriteLock();

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Uninitialize - CXMACSProvider:(Reinitialize) Now uninitializing XMACS data." );
    XomTrace( XMACS, L_WARNING, "CXMACSProvider:(Reinitialize) Now uninitializing XMACS data." );

    //  terminate the exception list
    TerminateExceptionList();

    //  finish off the DoS list.
    if ( m_pDoSBB )
    {
        delete m_pDoSBB;
        m_pDoSBB = NULL;
    }

    // destroy the crypto helper...
    if ( m_pCryptKeyHlper != NULL )
    {
         delete m_pCryptKeyHlper;
         m_pCryptKeyHlper = NULL;
         m_fNeedToSetupCryptoHelper = TRUE;
    }

    // check for DOS implementation.
    if ( m_pDos )
    {
        delete m_pDos;
        m_pDos = NULL;
    }

    // Uninitialize keys
    XmacsCryptoTerm();
    m_masterSigningPublicKey.Reset();
    m_masterSigningPublicKeyTest.Reset();

    status = CXBaseProvider::Uninitialize();
    if ( !NT_SUCCESS(status) )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Uninitialize - CXMACSProvider:(Uninitialize) base class initialization failed with status %d.", status);
        XomTrace(XMACS, L_ERROR, "CXMACSProvider:(Uninitialize) base class initialization failed with status %d.", status);
        goto Exit;
    }

Exit:
    ConfigWriteUnlock();

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Uninitialize - status: %d.", status);
    return status;

}

//
//  Uninitialize values for XMACS provider.
//
NTSTATUS
CXMACSProvider::Reinitialize()
{
    NTSTATUS status = STATUS_SUCCESS;
    HRESULT hr      = S_OK;
    XOCryptoKeyEncryptionHelper *pCryptKEKHlp = NULL;


    ConfigWriteLock();

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Reinitialize - CXMACSProvider:(Reinitialize) Now reloading XMACS data." );
    XomTrace( XMACS, L_WARNING, "CXMACSProvider:(Reinitialize) Now reloading XMACS data." );

    if ( !NT_SUCCESS( LoadConfig()) )
    {
        ConfigWriteUnlock();

        status = STATUS_NO_MEMORY;
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Reinitialize - STATUS_NO_MEMORY");
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Reinitialize - CXMACSProvider:(Reinitialize) Failed to reload config data." );
        XomNtEvent( XEVENT_XMACS_INIT_FAILURE_6, "CXMACSProvider:(Reinitialize) Failed to reload config data." );
        XomTrace( XMACS, L_ERROR, "CXMACSProvider:(Reinitialize) Failed to reload config data." );

        goto Exit;
    }

    ConfigWriteUnlock();

    // talk to UODB for key encryption key data.
    hr = Attain_Service_Keys( m_dwEncryptionKeyVersion, &pCryptKEKHlp );
    if ( hr == E_XMACS_NO_UODB || hr == XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY  || hr == S_FALSE )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Reinitialize - CXMACSProvider:(Reinitialize) Attaining service keys failed.  Could not get a VALID response from UODB, please ensure: (a) XMACS servers can talk to UODB servers.\n\r(b) UODB can communicate with the UODB.\n\r(c) The UODB is active with the proper table values and stored procedures.\n\r(d}The UODB is populated with the correct key information");
        XomNtEvent( XEVENT_XMACS_NO_CONNECT_FD,
            "CXMACSProvider:(Reinitialize) Attaining service keys failed.  Could not get a VALID response from UODB, please ensure: (a) XMACS servers can talk to UODB servers.\n\r(b) UODB can communicate with the UODB.\n\r(c) The UODB is active with the proper table values and stored procedures.\n\r(d}The UODB is populated with the correct key information");

		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Reinitialize - CXMACSProvider:(Reinitialize) Attaining service keys failed.  Could not get a VALID response from UODB, please ensure: (a) XMACS servers can talk to UODB servers.\n\r(b) UODB can communicate with the UODB.\n\r(c) The UODB is active with the proper table values and stored procedures.\n\r(d}The UODB is populated with the correct key information");
        XomTrace( XMACS, L_ERROR, "CXMACSProvider:(Reinitialize) Attaining service keys failed.  Could not get a VALID response from UODB, please ensure: (a) XMACS servers can talk to UODB servers.\n\r(b) UODB can communicate with the UODB.\n\r(c) The UODB is active with the proper table values and stored procedures.\n\r(d}The UODB is populated with the correct key information");
        status = STATUS_NO_MEMORY;
        goto Exit;
    }
    else if ( FAILED(hr) )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Reinitialize - CXMACSProvider:(Reinitialize) Attaining service keys failed.  Could be associated to memory or resource problems.  Result= 0x%X", hr );
 
        XomNtEvent( XEVENT_KDC_CONFIG_72,
                    "CXMACSProvider:(Reinitialize) Attaining service keys failed.  Could be associated to memory or resource problems.  Result= 0x%X", hr );

		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Reinitialize - CXMACSProvider:(Reinitialize) Attaining service keys failed.  Could be associated to memory or resource problems.  Result= 0x%X", hr );
		XomTrace( XMACS, L_ERROR, "CXMACSProvider:(Reinitialize) Attaining service keys failed.  Could be associated to memory or resource problems.  Result= 0x%X", hr );

		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Reinitialize - STATUS_NO_MEMORY");
        status = STATUS_NO_MEMORY;
        goto Exit;
    }

    ConfigWriteLock();

    // set the pointer to the kek helper object.
    if ( m_pCryptKeyHlper )
    {
        delete m_pCryptKeyHlper;
        m_pCryptKeyHlper = NULL;
    }
    m_pCryptKeyHlper = pCryptKEKHlp;
    pCryptKEKHlp = NULL;

    ConfigWriteUnlock();

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Reinitialize - CXMACSProvider:(Reinitialize) completed successfully." );
    XomNtEvent( XEVENT_XMACS_RELOAD_SUCCESS, "CXMACSProvider:(Reinitialize) completed successfully." );
    XomTrace( XMACS, L_LOW, "CXMACSProvider:(Reinitialize) completed successfully." );

Exit:
	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Reinitialize - status: 0x%X", status);
    return status;
}


//
//  Initialize values for XMACS provider.
//
NTSTATUS
CXMACSProvider::Initialize()
{
    NTSTATUS status = STATUS_SUCCESS;
    HRESULT hr      = S_OK;
    CComBSTR setting;
    CLargeStr errorstr;
    BOOL success;

    ConfigWriteLock();

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - CXMACSProvider:(Reinitialize) Now initializing XMACS data." );
    XomTrace( XMACS, L_WARNING, "CXMACSProvider:(Reinitialize) Now initializing XMACS data." );

    status = CXBaseProvider::Initialize(this);
    if ( !NT_SUCCESS(status) )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - CXMACSProvider:(Initialize) base class initialization failed with status %d.", status);
        XomTrace(XMACS, L_ERROR, "CXMACSProvider:(Initialize) base class initialization failed with status %d.", status);
        goto Exit;
    }

    // talk to UODB for key encryption key data.
    m_fNeedToSetupCryptoHelper = TRUE;
    hr = Attain_Service_Keys( m_dwEncryptionKeyVersion, &m_pCryptKeyHlper);
    if (  hr == E_XMACS_NO_UODB || hr == XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY || hr == S_FALSE )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - CXMACSProvider:(Initialize) Attaining service keys failed.  Could not get a VALID response from UODB, please ensure: (a) XMACS servers can talk to UODB servers.\n\r(b) UODB can communicate with the UODB.\n\r(c) The UODB is active with the proper table values and stored procedures.\n\r(d}The UODB is populated with the correct key information");
        XomNtEvent( XEVENT_XMACS_NO_CONNECT_FD_1,
            "CXMACSProvider:(Initialize) Attaining service keys failed.  Could not get a VALID response from UODB, please ensure: (a) XMACS servers can talk to UODB servers.\n\r(b) UODB can communicate with the UODB.\n\r(c) The UODB is active with the proper table values and stored procedures.\n\r(d}The UODB is populated with the correct key information");

		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - CXMACSProvider:(Initialize) Attaining service keys failed.  Could not get a VALID response from UODB, please ensure: (a) XMACS servers can talk to UODB servers.\n\r(b) UODB can communicate with the UODB.\n\r(c) The UODB is active with the proper table values and stored procedures.\n\r(d}The UODB is populated with the correct key information");

        XomTrace( XMACS, L_ERROR, "CXMACSProvider:(Initialize) Attaining service keys failed.  Could not get a VALID response from UODB, please ensure: (a) XMACS servers can talk to UODB servers.\n\r(b) UODB can communicate with the UODB.\n\r(c) The UODB is active with the proper table values and stored procedures.\n\r(d}The UODB is populated with the correct key information");
        m_fNeedToSetupCryptoHelper = TRUE;
    }
    else if ( FAILED(hr) )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - CXMACSProvider:(Initialize) Attaining service keys failed.  Could be associated to memory or resource problems.  Result= 0x%X", hr );

        XomNtEvent( XEVENT_KDC_CONFIG_73,
                    "CXMACSProvider:(Initialize) Attaining service keys failed.  Could be associated to memory or resource problems.  Result= 0x%X", hr );

		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - CXMACSProvider:(Initialize) Attaining service keys failed.  Could be associated to memory or resource problems.  Result= 0x%X", hr );

		XomTrace( XMACS, L_ERROR, "CXMACSProvider:(Initialize) Attaining service keys failed.  Could be associated to memory or resource problems.  Result= 0x%X", hr );
		
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - STATUS_NO_MEMORY");
    
		status = STATUS_NO_MEMORY;
        goto Exit;
    }
    else
    {
        XOMASSERT( m_pCryptKeyHlper != NULL );
        if ( m_pCryptKeyHlper == NULL )
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - CXMACSProvider:(Initialize) Attaining service keys was sucessful, however memory for this object was not allocated.  Please check system resources.  Result= 0x%X", hr );

            XomNtEvent( XEVENT_KDC_CONFIG_74,
                    "CXMACSProvider:(Initialize) Attaining service keys was sucessful, however memory for this object was not allocated.  Please check system resources.  Result= 0x%X", hr );
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - CXMACSProvider:(Initialize) Attaining service keys was sucessful, however memory for this object was not allocated.  Please check system resources.  Result= 0x%X", hr );

			XomTrace( XMACS, L_ERROR, "CXMACSProvider:(Initialize) Attaining service keys was sucessful, however memory for this object was not allocated.  Please check system resources.  Result= 0x%X", hr );
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - CXMACSProvider:(Initialize) Attaining service keys was sucessful, however memory for this object was not allocated.  Please check system resources.  Result= 0x%X", hr );
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - STATUS_NO_MEMORY");
			status = STATUS_NO_MEMORY;
            goto Exit;
        }
        m_fNeedToSetupCryptoHelper = FALSE;
    }

    // Initialize XmacsCrypto (Xmacs private key)
    if(!XmacsCryptoInit(GetDWORDSetting(Setting_kdcsvc_xmacs_UseTestXmacsKey, 0),
                        GetDWORDSetting(Setting_kdcsvc_xmacs_useNCipher, 0)))
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - XmacsCryptoInit failed. A previous event should contain the reason why it failed.");
        XomNtEvent(XEVENT_KDC_CONFIG_75, "XmacsCryptoInit failed. A previous event should contain the reason why it failed.");
        status = STATUS_INTERNAL_ERROR;
        goto Exit;
    }

    // Initialize master-signing-public-key
    if(!m_masterSigningPublicKey.OpenBsafePublicKey(g_XenonMasterSigningProdBsafePub2048, CXoCryptoCspPk::KeyPurposeSign))
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - Failed to initialize master-signing-public-key");
        XomNtEvent(XEVENT_KDC_CODE_377, "Failed to initialize master-signing-public-key");
        status = STATUS_INTERNAL_ERROR;
        goto Exit;
    }

    // Optionally initialize *test* master-signing-public-key
    if(GetDWORDSetting(Setting_kdcsvc_xmacs_UseTestMasterSigningKey, 0))
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - WARNING: XMACS is configured to use test master signing rsa public key. This must never happen in production.");
        XomNtEvent(XEVENT_KDC_CONFIG_76, "WARNING: XMACS is configured to use test master signing rsa public key. This must never happen in production.");

        if(!m_masterSigningPublicKeyTest.OpenBsafePublicKey(g_XenonMasterSigningBsafePub2048, CXoCryptoCspPk::KeyPurposeSign))
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - Failed to initialize master-signing-public-key (test)");
            XomNtEvent(XEVENT_KDC_CODE_378, "Failed to initialize master-signing-public-key (test)");
            status = STATUS_INTERNAL_ERROR;
            goto Exit;
        }
    }

    if(!InitializeExceptionList())
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - Failed to initialize exception list");
        XomNtEvent(XEVENT_KDC_CONFIG_77, "Failed to initialize exception list");
        status = STATUS_INTERNAL_ERROR;
        goto Exit;
    }

    if(m_dwConsoleTypeMask == 0)
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - Fatal Error: Setting kdcsvc_xmacs_consoleTypeMask cannot be zero");
        XomNtEvent(XEVENT_KDC_CONFIG_78, "Fatal Error: Setting kdcsvc_xmacs_consoleTypeMask cannot be zero");
        status = STATUS_INTERNAL_ERROR;
        goto Exit;
    }
	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - Console Type Mask: 0x%08x", m_dwConsoleTypeMask);
    XomNtEvent(XEVENT_KDC_INFO_23, "Console Type Mask: 0x%08x", m_dwConsoleTypeMask);
    
    // initialize the PUID lock for PUID management variables.
    InitializeCriticalSection( &m_csPUIDLock );

    //construct the DOS list.
    m_pDos = new CDOSList(  GetDWORDSetting( Setting_kdcsvc_xmacs_maxAllowancePerHour, c_nACCESS_ALLOWANCE_PER_TIME_PERIOD ),
                            GetDWORDSetting( Setting_kdcsvc_xmacs_DOSStage1CacheTimeout, c_nDefaultStage1DosCacheTime ),
                            GetDWORDSetting( Setting_kdcsvc_xmacs_DOSStage2CacheTimeout, c_nDefaultStage2DosCacheTime ),
                            (BOOL)(GetDWORDSetting( Setting_kdcsvc_xmacs_disableDOS, (DWORD)(false) )) );
    if ( m_pDos == NULL || !(m_pDos->IsValid()) )
    {
        status = STATUS_NO_MEMORY;
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - STATUS_NO_MEMORY");

        XomNtEvent( XEVENT_KDC_CONFIG_80,
                    "CXMACSProvider:(Initialize) Failed to initialize DOS implementation.  Not enough memory.  RESULT = 0x%X",
                    status);

		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - CXMACSProvider:(Initialize) Failed to initialize DOS implementation.  Not enough memory.  RESULT = 0x%X",
                    status);

		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - CXMACSProvider:(Initialize) Failed to initialize DOS implementation.  Not enough memory.  RESULT = 0x%X", status);

        XomTrace( XMACS, L_ERROR, "CXMACSProvider:(Initialize) Failed to initialize DOS implementation.  Not enough memory.  RESULT = 0x%X", status);

        goto Exit;
    }

    if (FAILED(m_pConfig->GetSetting(Setting_kdcsvc_xmacs_LimitedPcTokens,&setting)))
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - Failed to read setting kdcsvc_xmacs_LimitedPcTokens");
        XomNtEvent(XEVENT_KDC_CONFIG_83, 
                    "Failed to read setting kdcsvc_xmacs_LimitedPcTokens");
        goto Exit;
    }
    m_bstrLimitedTokens = setting;
    m_bstrLimitedTokens.ToUpper();
    setting.Empty();
    
    // Configure Dos2

    BOOL   enabled      = GetDWORDSetting(Setting_kdcsvc_xmacs_DoS2_enabled, 0);
    UINT32 maxRecords   = GetDWORDSetting(Setting_kdcsvc_xmacs_DoS2_cacheSize, 0);
    double sizeRatio    = 0.5;
    UINT32 maxRequests  = GetDWORDSetting(Setting_kdcsvc_xmacs_DoS2_maxRequests, 0);
    UINT32 interval     = GetDWORDSetting(Setting_kdcsvc_xmacs_DoS2_interval, 0);
    UINT32 blockingTime = GetDWORDSetting(Setting_kdcsvc_xmacs_DoS2_blockingTime, 0);

    success = m_Dos2.Init(
        enabled, 
        maxRecords, 
        sizeRatio, 
        maxRequests, 
        interval, 
        blockingTime);

    if(!success)
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - Failed to initialize DoS detection. Verify that the following settings "
            "contain valid parameters: \n"
            " kdcsvc_xmacs_DoS2_enabled: %u \n"
            " kdcsvc_xmacs_DoS2_cacheSize: %u \n"
            " kdcsvc_xmacs_DoS2_maxRequests: %u \n"
            " kdcsvc_xmacs_DoS2_interval: %u \n"
            " kdcsvc_xmacs_DoS2_blockingTime: %u \n",
            enabled,
            maxRecords, 
            maxRequests,
            interval,
            blockingTime);

        XomNtEvent(
            XEVENT_KDC_FAILED_TO_CONFIG_DOS_DETECTION,
            "Failed to initialize DoS detection. Verify that the following settings "
            "contain valid parameters: \n"
            " kdcsvc_xmacs_DoS2_enabled: %u \n"
            " kdcsvc_xmacs_DoS2_cacheSize: %u \n"
            " kdcsvc_xmacs_DoS2_maxRequests: %u \n"
            " kdcsvc_xmacs_DoS2_interval: %u \n"
            " kdcsvc_xmacs_DoS2_blockingTime: %u \n",
            enabled,
            maxRecords, 
            maxRequests,
            interval,
            blockingTime);

		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Initialize - STATUS_INTERNAL_ERROR");
        status = STATUS_INTERNAL_ERROR;
        goto Exit;
    }

Exit:
    ConfigWriteUnlock();

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "Initialize - status: 0x%X", status);
    return status;
}

// Initialize a CXoCryptoCspPk object with the key specified by a setting.
// If the setting is an empty string, this function will still succeed and it
// will return NULL in *ppKey. This's the condition in which it would succeed 
// and return NULL at the same time.
BOOL CXMACSProvider::InitializeKey(
    IN     CComBSTR          keySetting, 
    IN OUT CXoCryptoCspPk*  pKey
)
{
    BOOL            fRet         = FALSE;
    WCHAR*          pSemicollon  = NULL;
    WCHAR*          pszProvider  = NULL;
    WCHAR*          pszContainer = NULL;
    CComBSTR        bstrSetting;
    CXoCryptoCspPk::OpenContainerStatus ocstatus;

    pKey->Reset();

    // Get the key name (and maybe provider) from the setting
    if(FAILED(m_pConfig->GetSetting(keySetting, &bstrSetting)))
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Failed to the setting value with the name of a Xenon key");
        XomNtEvent(XEVENT_KDC_CONFIG_83, 
            "Failed to the setting value with the name of a Xenon key");
        goto lDone;
    }

    if(*bstrSetting == L'\0')
    {
        // Setting value is an empty string. That's OK. Succeed but return
        // NULL in ppKey.
        fRet = TRUE;
        goto lDone;
    }

    // Parse the key name setting. If there is a semicollon in the string, the 
    // setting contains both the name of the provider name and name of the 
    // container. Otherwise, it's just the container name and the provider will 
    // be assumed to be MS_ENHANCED_PROV.
    pSemicollon = wcschr(bstrSetting, L';');

    if(pSemicollon)
    {
        *pSemicollon = 0;
        pszProvider  = bstrSetting;
        pszContainer = pSemicollon+1;
    }
    else
    {
        pszContainer = bstrSetting;
        pszProvider  = MS_ENHANCED_PROV_W;
    }

    // Open the key containier
    ocstatus = pKey->OpenContainer(pszContainer, pszProvider, true);
    if(ocstatus != CXoCryptoCspPk::OpenContainerSuccess)
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","pKey->OpenContainer failed. ocstatus=%u", (DWORD)ocstatus);
        XomNtEvent(XEVENT_KDC_CONFIG_84, "pKey->OpenContainer failed. ocstatus=%u", (DWORD)ocstatus);
        goto lDone;
    }

    fRet = TRUE;

lDone:

    if(!fRet)
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log",
			"Failed to open key container specified by %S. A previous event "
            "should contain the reason.", bstrSetting);
        XomNtEvent(XEVENT_KDC_CONFIG_85, 
            "Failed to open key container specified by %S. A previous event "
            "should contain the reason.", bstrSetting);
    }

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","fRet: 0x%X", fRet);
    return fRet;
}

// Check if a console id is in the exception list. Returns true if it is.
BOOL CXMACSProvider::CheckExceptionList(IN ULONGLONG qwConsoleId)
{
    BOOL bResult = false;

    EnterCriticalSection( &m_csExceptionList );

    for(DWORD i=0; i < m_cExceptionListEntries; i++)
    {
        if (m_rgqwExceptionList[i] == qwConsoleId)
        {
            bResult = true;
            break;
        }
    }

    LeaveCriticalSection( &m_csExceptionList );
    return bResult;
}

BOOL CXMACSProvider::InitializeExceptionList()
{
    BOOL        fRet = FALSE;
    CComBSTR    bstrList;
    HRESULT     hr;

    //
    // Initialize the critical section lock
    //
    InitializeCriticalSection( &m_csExceptionList );

    //
    // Get the setting from the config system
    //

    hr = m_pConfig->GetSetting(
        Setting_kdcsvc_xmacs_consoleExceptionList,
        &bstrList);
    if (FAILED(hr))
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","InitializeExceptionList - Failed to get setting kdcsvc_xmacs_consoleExceptionList");
        XomNtEvent(
            XEVENT_KDC_CONFIG_86,
            "Failed to get setting kdcsvc_xmacs_consoleExceptionList"
            );
        goto lDone;
    }

    //
    // Load the exception list
    //

    hr = LoadExceptionList( bstrList );
    if (FAILED(hr))
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","InitializeExceptionList - Failed to LoadExceptionList()");
        XomNtEvent(
            XEVENT_KDC_CONFIG_87,
            "Failed to LoadExceptionList()"
            );
        goto lDone;
    }
    
    //
    // Success
    //
    fRet = TRUE;

lDone:
	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","InitializeExceptionList - fRet: 0x%X", fRet); 
    return fRet;
}

HRESULT CXMACSProvider::LoadExceptionList(CComBSTR bstrList)
{   
    CHAR        szList[2048];
    CHAR*       pEntry;
    HRESULT     hr = E_FAIL;
    ULONGLONG   rgqwExceptionList[XMACS_EXCEPTION_LIST_MAX_SIZE];
    DWORD       cEntries = 0;

    //
    // Zero the exception list memory
    //
    ZeroMemory(rgqwExceptionList, sizeof(rgqwExceptionList));

    //
    // Convert to the correct format and ensure null termination
    //
    ::WideCharToMultiByte(
        CP_ACP,
        0,
        bstrList,
        -1,
        szList,
        ARRAYSIZE(szList),
        NULL,
        NULL
        );
    szList[ARRAYSIZE(szList)-1]= '\0';

    //
    // Parse the whole list
    //
	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "LoadExceptionList - Parsing exception list: %s", szList);
    XomTrace(XMACS, L_LOW, "Parsing exception list: %s", szList);
    for (pEntry = ::strtok(szList,";,"); 
         pEntry != NULL;
         pEntry = ::strtok(NULL,";,"))
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "LoadExceptionList - Entry: %s", pEntry, szList);
        XomTrace(XMACS, L_LOW, "Entry: %s", pEntry, szList);

        if(cEntries >= XMACS_EXCEPTION_LIST_MAX_SIZE)
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "LoadExceptionList - Failed to parse exception list. Number of entries exceed maximum.");
            XomNtEvent(
                XEVENT_KDC_CONFIG_88,
                "Failed to parse exception list. Number of entries exceed maximum."
                );
            goto lDone;
        }

        if(!VerifyConsoleId(pEntry, NULL, 0, &rgqwExceptionList[cEntries]))
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "LoadExceptionList - Failed to parse exception list entry: %s. It's not a valid console id",
                pEntry
                ); 
            XomNtEvent(
                XEVENT_KDC_CONFIG_89,
                "Failed to parse exception list entry: %s. It's not a valid console id",
                pEntry
                );
            goto lDone;
        }

        cEntries++;
    }
	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "LoadExceptionList - Done parsing exception list. Total entries=%u",
        cEntries
        );
    XomTrace(
        XMACS,
        L_LOW,
        "Done parsing exception list. Total entries=%u",
        cEntries
        );

    //
    // Compile time assert to make sure that the array sizes are okay
    //
    C_ASSERT(sizeof(m_rgqwExceptionList) == sizeof(rgqwExceptionList));

    //
    // Replace global list (this requires the critical section lock)
    //
    EnterCriticalSection( &m_csExceptionList );
    memcpy(m_rgqwExceptionList, rgqwExceptionList, sizeof(m_rgqwExceptionList));
    m_cExceptionListEntries = cEntries;
    LeaveCriticalSection( &m_csExceptionList );

    //
    // Done
    //
	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "LoadExceptionList - Loaded exception list: %S",
        (const WCHAR*)bstrList
        );  
    XomNtEvent(
        XEVENT_KDC_INFO_24,
        "Loaded exception list: %S",
        (const WCHAR*)bstrList
        ); 
    hr = S_OK;

lDone:

    return hr;
}

void CXMACSProvider::TerminateExceptionList()
{
    //
    // Set the number of entries in the exception list to zero
    //
    EnterCriticalSection( &m_csExceptionList );
    ZeroMemory(m_rgqwExceptionList, sizeof(m_rgqwExceptionList));
    m_cExceptionListEntries = 0;
    LeaveCriticalSection( &m_csExceptionList );

    //delete the critical section.  We dont' need it anymore.
    DeleteCriticalSection( &m_csExceptionList );

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "TerminateExceptionList - XMACS:(CXMACSProvider::TerminateExceptionList)  ExceptionList terminated\n");
    XomTrace(
        XMACS,
        L_NORMAL,
        "XMACS:(CXMACSProvider::TerminateExceptionList)  ExceptionList terminated\n");
}

NTSTATUS CXMACSProvider::AttainNCipherCryptoKeys()
{
    NTSTATUS status = STATUS_SUCCESS;
    HRESULT hr = S_OK;
    HANDLE hNCipherThread = NULL;
    DWORD dwThreadId = 0;
    DWORD dwWaitRes = 0;

    // check if we accept raw keys.  If not then set the nCipher used flag to true and set initialized true.

    // if we accept raw keys... don't use the nCipher device.
    if ( GetDWORDSetting( Setting_kdcsvc_xmacs_useNCipher, c_dwDefaultUseNCipher ) == 0 )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "AttainNCipherCryptoKeys - XMACS:(CXMACSProvider::AttainNCipherCryptoKeys)  XMACS is configured to not use nCipher Device."); 
        XomTrace( XMACS, L_WARNING, "XMACS:(CXMACSProvider::AttainNCipherCryptoKeys)  XMACS is configured to not use nCipher Device.");
        XomNtEvent( XEVENT_XMACS_INIT_WARNING, "XMACS:(CXMACSProvider::AttainNCipherCryptoKeys)  XMACS is configured to not use nCipher Device.");

        m_bUseNCipher = FALSE;
        InterlockedExchange( (LPLONG)&m_bIsNCipherInit,  TRUE);
        goto Exit;
    }

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "AttainNCipherCryptoKeys - XMACS:(CXMACSProvider::InitializeCrypto)  XMACS is now attempting to acquire a handle to nCipher key informaiton.  Please ensure the operator card is present.  If this is successful this message should be followed by a success message.");
 
    // message the start of this.
    XomTrace(
            XMACS,
            L_NORMAL,
			"XMACS:(CXMACSProvider::InitializeCrypto)  XMACS is now attempting to acquire a handle to nCipher key informaiton.  Please ensure the operator card is present.  If this is successful this message should be followed by a success message.");

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "AttainNCipherCryptoKeys - XMACS:(CXMACSProvider::InitializeCrypto)  XMACS is now attempting to acquire a handle to nCipher key informaiton.  Please ensure the operator card is present.  If this is successful this message should be followed by a success message.");

	
	XomNtEvent(
            XEVENT_KDC_INFO_25,
            "XMACS:(CXMACSProvider::InitializeCrypto)  XMACS is now attempting to acquire a handle to nCipher key informaiton.  Please ensure the operator card is present.  If this is successful this message should be followed by a success message.");

    // create the thread
    hNCipherThread = CreateThread( NULL, NULL, NCipherInitThread, this, 0, &dwThreadId );
    if ( hNCipherThread == NULL )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "AttainNCipherCryptoKeys - XMACS:(CXMACSProvider::AttainNCipherCryptoKeys)  Failed to create the thread for nCipher initialization.  GetLastError = 0x%X", GetLastError());

        XomTrace( XMACS, L_WARNING, "XMACS:(CXMACSProvider::AttainNCipherCryptoKeys)  Failed to create the thread for nCipher initialization.  GetLastError = 0x%X", GetLastError());
        XomNtEvent( XEVENT_XMACS_INIT_FAILURE_9, "XMACS:(CXMACSProvider::AttainNCipherCryptoKeys)  CryptGetUserKey failed with 0x%X", GetLastError());
        status = STATUS_SERVER_DISABLED;
        goto Exit;
    }

    // wait on the event for the timeout length of time.
    dwWaitRes = WaitForSingleObject( hNCipherThread,
                                     GetDWORDSetting( Setting_kdcsvc_xmacs_nCipherInitTimeoutInSecs, c_dwDefaultNCiperTimeout ) * 1000 );

    // check the return result
    switch(dwWaitRes)
    {
        case WAIT_TIMEOUT:
        {
            // if timed out
            //  fire an event and signal a shutdown.
            XomTrace(
                    XMACS,
                    L_ERROR,
                    "XMACS:(CXMACSProvider::AttainNCipherCryptoKeys)  NCipher Initialization timed out after %d milliseconds.  Please ensure the operator card is present before initialization and that the configured timeout leaves enough time for the nCipher device to initialize.",
                    GetDWORDSetting( Setting_kdcsvc_xmacs_nCipherInitTimeoutInSecs, c_dwDefaultNCiperTimeout ) * 1000 );

			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "AttainNCipherCryptoKeys - XMACS:(CXMACSProvider::AttainNCipherCryptoKeys)  NCipher Initialization timed out after %d milliseconds.  Please ensure the operator card is present before initialization and that the configured timeout leaves enough time for the nCipher device to initialize.",
                    GetDWORDSetting( Setting_kdcsvc_xmacs_nCipherInitTimeoutInSecs, c_dwDefaultNCiperTimeout ) * 1000 );

            XomNtEvent(
                    XEVENT_KDC_CODE_379,
                    "XMACS:(CXMACSProvider::AttainNCipherCryptoKeys)  NCipher Initialization timed out after %d milliseconds.  Please ensure the operator card is present before initialization and that the configured timeout leaves enough time for the nCipher device to initialize.",
                    GetDWORDSetting( Setting_kdcsvc_xmacs_nCipherInitTimeoutInSecs, c_dwDefaultNCiperTimeout ) * 1000 );

			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "AttainNCipherCryptoKeys - XMACS:(CXMACSProvider::AttainNCipherCryptoKeys)  NCipher Initialization timed out after %d milliseconds.  Please ensure the operator card is present before initialization and that the configured timeout leaves enough time for the nCipher device to initialize.",
                    GetDWORDSetting( Setting_kdcsvc_xmacs_nCipherInitTimeoutInSecs, c_dwDefaultNCiperTimeout ) * 1000 );

			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "AttainNCipherCryptoKeys - STATUS_SERVER_DISABLED");
            status = STATUS_SERVER_DISABLED;
            goto Exit;
        }
        case WAIT_OBJECT_0:
        {
            // check if initialized... if not... stop XMACS now.
            if ( !m_bIsNCipherInit )
            {
                status = STATUS_SERVER_DISABLED;
				logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "AttainNCipherCryptoKeys - STATUS_SERVER_DISABLED");
                goto Exit;
            }
            m_bUseNCipher = TRUE;

			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "AttainNCipherCryptoKeys - XMACS:(CXMACSProvider::AttainNCipherCryptoKeys)  NCipher Initialization successfully completed." );
            // if successfully signaled.
            XomTrace(
                    XMACS,
                    L_NORMAL,
                    "XMACS:(CXMACSProvider::AttainNCipherCryptoKeys)  NCipher Initialization successfully completed." );

			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "AttainNCipherCryptoKeys - XMACS:(CXMACSProvider::AttainNCipherCryptoKeys)  NCipher Initialization successfully completed." );

            XomNtEvent(
                    XEVENT_KDC_INFO_26,
                    "XMACS:(CXMACSProvider::AttainNCipherCryptoKeys)  NCipher Initialization successfully completed." );

            break;
        }
        default:
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "AttainNCipherCryptoKeys - XMACS:(CXMACSProvider::AttainNCipherCryptoKeys)  Unknown status received from nCipher thread.  GetLastError = 0x%X.",
                    GetLastError());
         
			XomTrace(
                    XMACS,
                    L_ERROR,
                    "XMACS:(CXMACSProvider::AttainNCipherCryptoKeys)  Unknown status received from nCipher thread.  GetLastError = 0x%X.",
                    GetLastError());

			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "AttainNCipherCryptoKeys - XMACS:(CXMACSProvider::AttainNCipherCryptoKeys)  Unknown status received from nCipher thread.  GetLastError = 0x%X.",
                    GetLastError());

            XomNtEvent(
                    XEVENT_KDC_CODE_380,
                    "XMACS:(CXMACSProvider::AttainNCipherCryptoKeys)  Unknown status received from nCipher thread.  GetLastError = 0x%X.",
                    GetLastError());

			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "AttainNCipherCryptoKeys - STATUS_SERVER_DISABLED");
            status = STATUS_SERVER_DISABLED;
            goto Exit;
        }

    }

Exit:

    // perform necessary cleanups.
    if ( hNCipherThread != NULL )
    {
        CloseHandle( hNCipherThread );
    }

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "AttainNCipherCryptoKeys - status: 0x%X", status);
    return status;
}

NTSTATUS
CXMACSProvider::InitializePrincipalStore()
{
    HRESULT hr                      = S_OK;
    NTSTATUS status                 = STATUS_SUCCESS;


    // initialize the base providers principal store.
    status = CXBaseProvider::InitializePrincipalStore();
    if ( !NT_SUCCESS(status) )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "InitializePrincipalStore - CXMACSProvider:(InitializePrincipalStore) Failed to initialize the base provider principle store.  XMACS Stopping.  RESULT = 0x%X",
                    status);
        XomNtEvent( XEVENT_KDC_CONFIG_92,
                    "CXMACSProvider:(InitializePrincipalStore) Failed to initialize the base provider principle store.  XMACS Stopping.  RESULT = 0x%X",
                    status);

		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "InitializePrincipalStore - CXMACSProvider:(InitializePrincipalStore) Failed to initialize the base provider principle store.  XMACS Stopping.  RESULT = 0x%X", status );

        XomTrace( XMACS, L_ERROR, "CXMACSProvider:(InitializePrincipalStore) Failed to initialize the base provider principle store.  XMACS Stopping.  RESULT = 0x%X", status );

        goto Exit;
    }


Exit:
    return status;
}


KERBERR __stdcall
CXMACSProvider::GetPrincipal(
    IN  GET_PRINC_FLAGS             flags,
    IN  PKERB_INTERNAL_NAME         pName,
    IN  LPCWSTR                     pcwszRealm,
    IN  IKerbRequest                *pIKerbRequest,
    OUT PIKerbPrincipal             *ppIPrincipal,
    OUT PKERB_EXT_ERROR             pExtendedError,
    OUT OPTIONAL PUNICODE_STRING    *ppustrReferredRealm
    )
{
    USES_CONVERSION;
    KERBERR KerbErr                 = KDC_ERR_NONE;                 // the return value
    NTSTATUS status                 = STATUS_NOT_FOUND;
    CXBasePrincipal *pcPrincipal    = NULL;
    XKDC_PRINCIPAL sPrinc           = {0};
    XkdcCredential *pCred           = NULL;
    DWORD dwCredSize                = 0;
    in_addr *pInAddr                = NULL;
    UNICODE_STRING princName;
    HRESULT hr                      = S_OK;
    XOCryptoKeyEncryptionHelper *pCryptKEKHlp = NULL;
    QWORD qwStartTime = 0;
    QWORD qwEndTime = 0;
    QWORD qwElapsedMs = 0;

    // do not perform referrals
    if ( ppustrReferredRealm )
    {
        *ppustrReferredRealm = NULL;
    }

    pInAddr = &(((PSOCKADDR_IN)pIKerbRequest->GetClientAddress())->sin_addr);

    // MACS.XBOX.COM realm should never receive TGS requests from valid Xbox clients
    if ( KerbTgs == pIKerbRequest->GetServId() )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "GetPrincipal - (%s:%d) GetPrincipal: invalid TGS request to %s realm from client %s.  Possible hack attempt.",
                 __FILE__,
                 __LINE__,
                MACS_KERBEROS_REALM,
                inet_ntoa(*pInAddr));

        XomTrace(XMACS, L_ERROR,
                "(%s:%d) GetPrincipal: invalid TGS request to %s realm from client %s.  Possible hack attempt.",
                 __FILE__,
                 __LINE__,
                MACS_KERBEROS_REALM,
                inet_ntoa(*pInAddr));

		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "GetPrincipal - KDC_ERR_POLICY");
        KerbErr = SilentKerbErr(KDC_ERR_POLICY);
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "GetPrincipal - STATUS_NOT_SUPPORTED");
        status = STATUS_NOT_SUPPORTED;
        goto Exit;
    }

    // ensure the correct realm.  MACS should only handle MACS realm issues.
    if ( _wcsicmp( pcwszRealm , MACS_KERBEROS_REALM_L ) != 0 )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "GetPrincipal - KDC_ERR_PREAUTH_FAILED");
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "GetPrincipal - STATUS_NOT_SUPPORTED");
        KerbErr = SilentKerbErr(KDC_ERR_PREAUTH_FAILED);
        status = STATUS_NOT_SUPPORTED;
        goto Exit;
    }

    g_Counters.IncrementValue32(XMACSPERF_SERVER_GETPRINCIPAL_CURRENT, 1);

    GetSystemTimeAsFileTime((FILETIME*)&qwStartTime);

    XOMASSERT( m_bIsNCipherInit );

    //check if we've setup the crypto helper properly.
    if ( m_fNeedToSetupCryptoHelper )
    {
        ConfigWriteLock();

        if ( m_fNeedToSetupCryptoHelper )
        {

            // talk to UODB for key encryption key data.
            hr = Attain_Service_Keys( m_dwEncryptionKeyVersion, &pCryptKEKHlp );

            if ( hr != S_OK || pCryptKEKHlp == NULL )
            {
                KerbErr = KDC_ERR_SERVICE_NOTYET;
                status = STATUS_NO_MEMORY;
                m_fNeedToSetupCryptoHelper = TRUE;
                ConfigWriteUnlock();
				logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "GetPrincipal - CXMACSProvider:(GetPrincipal) Attaining service keys failed.  Please ensure that XMACS can communicate with UODB.  Result = 0x%X", hr );

                XomTrace( XMACS, L_WARNING, "CXMACSProvider:(GetPrincipal) Attaining service keys failed.  Please ensure that XMACS can communicate with UODB.  Result = 0x%X", hr );
                goto Exit2;
            }
            else
            {
                // set the pointer to the kek helper object.
                if ( m_pCryptKeyHlper )
                {
                    delete m_pCryptKeyHlper;
                    m_pCryptKeyHlper = NULL;
                }
                m_pCryptKeyHlper = pCryptKEKHlp;
                pCryptKEKHlp = NULL;
                m_fNeedToSetupCryptoHelper = FALSE;
            }
        }

        ConfigWriteUnlock();


    }

    // reset this lock.
    ConfigReadLock();

    GetKdcCore()->pfnKerbConvertKdcNameToString(&princName, pName, NULL);

    // just some extra information
	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "GetPrincipal - XMACS:(GetPrincipal) Before RetrievePrincipal:  Realm=%S, Name=%S, NameCount=%d, Flags=%d", pcwszRealm, princName.Buffer, pName->NameCount, flags );

    XomTrace(XMACS, L_NORMAL, "XMACS:(GetPrincipal) Before RetrievePrincipal:  Realm=%S, Name=%S, NameCount=%d, Flags=%d", pcwszRealm, princName.Buffer, pName->NameCount, flags );

    KerbFreeString(&princName);

    status = RetrievePrincipal( flags, pName, pcwszRealm, pIKerbRequest, &sPrinc, &KerbErr );
    if ( !NT_SUCCESS(status) || (KerbErr != KDC_ERR_NONE) )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "GetPrincipal - XMACS:(GetPrincipal) RetrievePrincipal was unsuccessful.  KerbErr=0x%X , Status=0x%X", KerbErr, status );
        XomTrace( XMACS, L_ERROR, "XMACS:(GetPrincipal) RetrievePrincipal was unsuccessful.  KerbErr=0x%X , Status=0x%X", KerbErr, status );
        goto Exit;
    }

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "GetPrincipal - XMACS:(GetPrincipal) After RetrievePrincipal: ServiceName=%S, DomainName=%S\n", sPrinc.wszServiceName, sPrinc.wszDomainName);

    // output notice that we finished the retrieve principal without incident.
    XomTrace(XMACS, L_NORMAL, "XMACS:(GetPrincipal) After RetrievePrincipal: ServiceName=%S, DomainName=%S\n", sPrinc.wszServiceName, sPrinc.wszDomainName);

    // allocate space for new credential structure
    dwCredSize = sizeof(XkdcCredential) + sizeof(XkdcKey) + XKDC_KEYSIZE;
    pCred = (XkdcCredential*) KdcAllocMemory(dwCredSize);
    if ( NULL == pCred )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "GetPrincipal - XMACS:(GetPrincipal) No memory for new credentials.  Please investigate.");
        XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING_69, "XMACS:(GetPrincipal) No memory for new credentials.  Please investigate.");
        XomTrace( XMACS, L_WARNING, "XMACS:(GetPrincipal) No memory for new credentials.  Please investigate.");
        return STATUS_NO_MEMORY;
    }
    ZeroMemory(pCred, dwCredSize);

    pCred->dwKeyCount                   = 1;
    pCred->Key[0].dwKeyVersion          = 1;
    pCred->Key[0].Key.keytype           = KERB_ETYPE_RC4_HMAC_NT;
    pCred->Key[0].Key.keyvalue.length   = XKDC_KEYSIZE;
    pCred->Key[0].Key.keyvalue.value    = ((BYTE*) pCred) + dwCredSize - XKDC_KEYSIZE;
    memcpy(pCred->Key[0].Key.keyvalue.value, sPrinc.rgKey[0].binKey, XKDC_KEYSIZE);

    // use the info from the DB to construct the new principal
    pcPrincipal = new CXBasePrincipal();
    if ( NULL == pcPrincipal )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "GetPrincipal - XMACS:(GetPrincipal) No memory for new principal.  Please investigate.");
        XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING_70, "XMACS:(GetPrincipal) No memory for new principal.  Please investigate.");
        XomTrace( XMACS, L_WARNING, "XMACS:(GetPrincipal) No memory for new principal.  Please investigate.");

		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "GetPrincipal - KRB_ERR_GENERIC");
        KerbErr = KRB_ERR_GENERIC;
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "GetPrincipal - STATUS_NO_MEMORY");
        status = STATUS_NO_MEMORY;

        goto Exit;
    }

    status = pcPrincipal->Initialize(
                            this,                   // pointer to Kdb provider
                            m_pIKdcCore,            // pointer to KdcCore
                            &m_ustrRealmName,       // realm name
                            &sPrinc,                // principal data
                            pCred,                  // cred key data
                            m_liMaxLifetime,        // max lifetime
                            m_liMaxRenewTime,       // max renew time
                            KERB_KDB_TIME_NEVER,    // last modified
                            KERB_KDB_TIME_NEVER,    // expiration
                            KERB_KDB_DATA_ALL);

    if ( !NT_SUCCESS(status) )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "GetPrincipal - XMACS:(GetPrincipal) Failed to initialize principal.  Returned Status = 0x%X", status );
        XomTrace( XMACS, L_ERROR,  "XMACS:(GetPrincipal) Failed to initialize principal.  Returned Status = 0x%X", status );
        KerbErr = KRB_ERR_GENERIC;
        goto Exit;
    }

    *ppIPrincipal = static_cast<IKerbPrincipal*> (pcPrincipal);
    pcPrincipal = NULL;

    KerbErr = KDC_ERR_NONE;
	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "GetPrincipal - KDC_ERR_NONE");
   // g_Counters.IncrementValue32(XMACSPERF_SERVER_GETPRINCIPAL_COUNTER, 1);
   // g_Counters.IncrementValue32(XMACSPERF_SERVER_GETPRINCIPAL_RATE, 1);

Exit:

    ConfigReadUnlock();

Exit2:

    if ( pcPrincipal )
    {
        delete pcPrincipal;
    }

    pExtendedError->status = status;

    GetSystemTimeAsFileTime((FILETIME*)&qwEndTime);
    qwElapsedMs = ( qwEndTime - qwStartTime ) / 10000;

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "GetPrincipal - KerbErr: 0x%X", KerbErr);

    return KerbErr;
}

NTSTATUS
CXMACSProvider::RetrievePrincipal(
    IN  GET_PRINC_FLAGS flags,
    IN  PKERB_INTERNAL_NAME  pkinName,
    IN  LPCWSTR pcwszRealm,
    IN  IKerbRequest *pIKerbRequest,
    OUT PXKDC_PRINCIPAL pKdcPrinc,
    OUT KERBERR* pExtendedError
    )
{
    XOMASSERT(pKdcPrinc);
    XOMASSERT(pExtendedError);
    XOMASSERT(pIKerbRequest);

    // Figure out who is making this request. If it was a Xenon console, the pre-auth 
    // type KRB5_PADATA_XENON_MAC_REQUEST should be included in the request. If it was a 
    // PC, the pre-auth type KRB5_PADATA_PC_ACCOUNT_CREATION should be included.  
    // Otherwise we assume it's an Xbox machine account creation request.

    const KERB_KDC_REQUEST* pKdcReq = pIKerbRequest->GetKdcRequest();
    PKERB_KDC_REQUEST_preauth_data padata = pKdcReq->preauth_data;

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "RetrievePrincipal - padata 0x%X KRB5_PADATA_XENON_MAC_REQUEST 0x%X KRB5_PADATA_PC_ACCOUNT_CREATION 0x%X ",padata, KRB5_PADATA_XENON_MAC_REQUEST, KRB5_PADATA_PC_ACCOUNT_CREATION );
    while(padata)
    {
        switch(padata->value.preauth_data_type)
        {
        case KRB5_PADATA_XENON_MAC_REQUEST2:
        case KRB5_PADATA_XENON_MAC_REQUEST:
            {
				logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "RetrievePrincipal - KRB5_PADATA_XENON_MAC_REQUEST");
                // This is a Xenon machine account creation request
                return RetrieveXenonPrincipal(pkinName, pcwszRealm, pIKerbRequest,
                                              pKdcPrinc, pExtendedError);
            }

        case KRB5_PADATA_PC_ACCOUNT_CREATION:
        case KRB5_PADATA_PC_ACCOUNT_CREATION2:
            {
				logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "RetrievePrincipal - KRB5_PADATA_PC_ACCOUNT_CREATION");
                // This is a PC machine account creation request
                return RetrievePcPrincipal(flags, pkinName, pcwszRealm, pIKerbRequest, pKdcPrinc, pExtendedError);
            }

        }

        padata = padata->next;
    }

    // This is an Xbox machine account creation request
    return RetrieveXboxPrincipal(pkinName,pcwszRealm,pIKerbRequest,
                                 pKdcPrinc,pExtendedError);
}

// --------------------------------------------------------------------------------------
// CXMACSProvider::RetrievePcPrincipal
// Fills out a pKdcPrinc structure with principal information (name and keys, mostly).
// The PC case is special - the client principal name in the request is always the same 
// constant. Since, like Xenon, we don't have genealogy on the PC, we also don't have a 
// client key. Instead we're going to derive a client key from the session key inside the 
// passport ticket that should have been presented in this request's pre-auth.
//  - flags: kerberos GetPrincipal flags. The ones we care about are 
//  KDC_KDB_GET_PRINC_CLIENT which indicates that the principal type is client and 
//  KDC_KDB_GET_PRINC_SERVER which indicates that the principal type is server.
//  - pkinName: principal name
//  - pcwszRealm: request's realm
//  - pIKerbRequest: kerberos request
//  - pKdcPrinc (OUT): if everything is fine, this method will fill-out the struct 
//  pointed by this parameter with principal information
//  - pExtendedError (OUT): a KERB_ERR error id. If request succeeds, this method will 
//  return KDC_ERR_NONE. Otherwise, a KDC_ERR_* error will be returned.
// Returns:
//  This method returns STATUS_SUCCESS if operation succeeded and 
//  STATUS_KDC_INVALID_REQUEST otherwise.
// --------------------------------------------------------------------------------------
NTSTATUS
CXMACSProvider::RetrievePcPrincipal(
    IN  GET_PRINC_FLAGS flags,
    IN  PKERB_INTERNAL_NAME  pkinName,
    IN  LPCWSTR pcwszRealm,
    IN  IKerbRequest *pIKerbRequest,
    OUT PXKDC_PRINCIPAL pKdcPrinc,
    OUT KERBERR* pExtendedError
    )
{
    memset(pKdcPrinc, 0, sizeof(*pKdcPrinc));
    CPaPcAccountCreationHandler* pPreAuth = NULL;
    KERBERR kerberr = KDC_ERR_NO_RESPONSE;

    // Get PC account creation pre-auth handler
    {
        NTSTATUS status = pIKerbRequest->GetPAHandler(
            CPaPcAccountCreationHandler::GetGuid(),
            (PVOID*)&pPreAuth);

        if(!NT_SUCCESS(status))
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "RetrievePcPrincipal - Failed to get PC account creation pa-handler");
            XOMASSERT(!"Failed to get PC account creation pa-handler");
            kerberr = SilentKerbErr(KDC_ERR_NO_RESPONSE);
            goto Exit;
        }
    }

    //
    // RetrievePcPrincipal should get called twice for every request. The first call is 
    // to retrieve the client principal and the second one is to retrieve the server 
    // principal.
    //

    if(flags & KDC_KDB_GET_PRINC_CLIENT)
    {
        // Machine account creation is a big hack, err... special case in the Kerberos 
        // world. There is no client principal per-se. We're in fact creating one. The 
        // client name for example is a constant.
        
        pPreAuth->SetStatus(CPaPcAccountCreationHandler::STATUS_GET_PRINC_CLIENT);
        
        if(pkinName->NameCount != 1 ||
           wcsicmp(pkinName->Names[0].Buffer, c_PcPrincipalName) != 0)
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "RetrievePcPrincipal - Invalid client name: %S/%S",
                pkinName->NameCount >= 1 ? pkinName->Names[0].Buffer : L"(null)",
                pkinName->NameCount >= 2 ? pkinName->Names[1].Buffer : L"(null)");
            XomNtEvent(
                XEVENT_XMACS_HACK_INVALID_CLIENT_NAME,
                "Invalid client name: %S/%S",
                pkinName->NameCount >= 1 ? pkinName->Names[0].Buffer : L"(null)",
                pkinName->NameCount >= 2 ? pkinName->Names[1].Buffer : L"(null)");

            kerberr = SilentKerbErr(KDC_ERR_NO_RESPONSE);
            goto Exit;
        }

        pPreAuth->SetStatus(CPaPcAccountCreationHandler::STATUS_VALID_CLIENT_PRINC_NAME);

        // The client key is actually embedded in the machine account creation pre-auth.  
        // Therefore we must process it now.

        kerberr = pPreAuth->Process(pIKerbRequest);

        if(!KERB_SUCCESS(kerberr))
        {
            goto Exit;
        }

        // We have all the information required to return principal information

        C_ASSERT(ARRAYSIZE(pKdcPrinc->wszServiceName) >= ARRAYSIZE(c_PcPrincipalName));
        lstrcpyW(pKdcPrinc->wszServiceName, c_PcPrincipalName);
        lstrcpynW(pKdcPrinc->wszDomainName, pcwszRealm, ARRAYSIZE(pKdcPrinc->wszDomainName));

        pKdcPrinc->iFlags   = 0;
        pKdcPrinc->iType    = KRB_NT_PRINCIPAL;
        pKdcPrinc->iNumKeys = 1;

        pPreAuth->CopyPrincipalKey(
            pKdcPrinc->rgKey[0].binKey, 
            sizeof(pKdcPrinc->rgKey[0].binKey));
        
        pPreAuth->SetStatus(CPaPcAccountCreationHandler::STATUS_CONSTRUCTED_CLIENT_PRINC);
    }
    else
    {
        // The machine account creation is not a real AS request. The ticket that will be 
        // returned in the response will be discarded. Checking the server principal is 
        // just a formality. We also don't need to worry about a real server key 
        // (pKdcPrinc has already been initialized to zeros).

        XOMASSERT(flags & KDC_KDB_GET_PRINC_SERVER);
        
        pPreAuth->SetStatus(CPaPcAccountCreationHandler::STATUS_GET_PRINC_SERVER);

        if(pkinName->NameCount != 2 ||
           wcsicmp(pkinName->Names[0].Buffer, L"krbtgt") != 0 ||
           wcsicmp(pkinName->Names[1].Buffer, XBOX_KERBEROS_REALM_L) != 0)
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "RetrievePcPrincipal - Invalid server name: %S/%S",
                pkinName->NameCount >= 1 ? pkinName->Names[0].Buffer : L"(null)",
                pkinName->NameCount >= 2 ? pkinName->Names[1].Buffer : L"(null)");
            XomNtEvent(
                XEVENT_XMACS_HACK_INVALID_CLIENT_NAME,
                "Invalid server name: %S/%S",
                pkinName->NameCount >= 1 ? pkinName->Names[0].Buffer : L"(null)",
                pkinName->NameCount >= 2 ? pkinName->Names[1].Buffer : L"(null)");
            
            kerberr = SilentKerbErr(KDC_ERR_NO_RESPONSE);
            goto Exit;
        }

        pPreAuth->SetStatus(CPaPcAccountCreationHandler::STATUS_CONSTRUCTED_SERVER_PRINC);
    }

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "RetrievePcPrincipal - KDC_ERR_NONE");
    kerberr = KDC_ERR_NONE;

Exit:

    *pExtendedError = kerberr;

	
    return kerberr == KDC_ERR_NONE ? STATUS_SUCCESS : STATUS_KDC_INVALID_REQUEST;
}

NTSTATUS
CXMACSProvider::RetrieveXboxPrincipal(
    IN  PKERB_INTERNAL_NAME  pkinName,
    IN  LPCWSTR pcwszRealm,
    IN  IKerbRequest *pIKerbRequest,
    OUT PXKDC_PRINCIPAL pKdcPrinc,
    OUT KERBERR* pExtendedError
)
{
    USES_CONVERSION;
    NTSTATUS status                 = STATUS_SUCCESS;
    KERBERR KerbErr                 = KDC_ERR_NONE;     // the returned kerb result.
    IPAXMACSRequest *pReqInf        = NULL;             // handle to the request interface.
    in_addr *pInAddr                = NULL;
    ULONGLONG qwReqStatus           = 0;

    // verify the given is valid
    XOMASSERT( pKdcPrinc );
    XOMASSERT( pExtendedError );
    XOMASSERT( pIKerbRequest );

    // pass this information through.
    pIKerbRequest->GetPAHandler( IID_IPAXMACSRequest, ((PVOID*)&pReqInf) );
    pInAddr = &(((PSOCKADDR_IN)pIKerbRequest->GetClientAddress())->sin_addr);
    pReqInf->GetRequestStatus( &qwReqStatus );
    pReqInf->SetConsoleType(XmacsConsoleXbox);

    // We are configured to fail all xbox 1 requests
    KerbErr = KDC_ERR_POLICY;
    qwReqStatus |= REQSTAT_XBOX1_DECOMMISSION;

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "RetrieveXboxPrincipal - ACC|????????????|%.8X|%.16I64X|"DBGINAFMT"|0|%d", 
        KerbErr, 
        qwReqStatus, 
        DBGINAPRM(pInAddr), 
        pIKerbRequest->GetElapsedTimeInMs()
        );

    XomLog( 
        log, 
        "ACC|????????????|%.8X|%.16I64X|"DBGINAFMT"|0|%d", 
        KerbErr, 
        qwReqStatus, 
        DBGINAPRM(pInAddr), 
        pIKerbRequest->GetElapsedTimeInMs()
        );
    pReqInf->SetRequestStatus( qwReqStatus );

    if (pExtendedError != NULL) 
    {
        *pExtendedError = KerbErr;
    }
    return status;
}

NTSTATUS
CXMACSProvider::RetrieveXenonPrincipal(
    IN  PKERB_INTERNAL_NAME  pkinName,
    IN  LPCWSTR              pcwszRealm,
    IN  IKerbRequest*        pIKerbRequest,
    OUT PXKDC_PRINCIPAL      pKdcPrinc,
    OUT KERBERR*             pExtendedError
)
{
    ASN1octetstring_t*      padata = NULL;
    ASN1octetstring_t*      padata2 = NULL;
    BOOL                    fSucceeded = false;
    KERBERR                 kerberr = KDC_ERR_SVC_UNAVAILABLE;
    const WCHAR*            pszName = L"???";
    CHAR                    szConsoleId[c_LengthFormattedXenonConsoleId+1]; szConsoleId[0] = '\0';
    ULONGLONG               qwConsoleId = 0;
    BYTE                    pbBinCid[CONSOLE_ID_SIZE] = {0};
    const KERB_KDC_REQUEST* pKdcReq = NULL;
    IPAXMACSRequest         *pReqInf = NULL;
    ULONGLONG               qwReqStatus = 0;
    LARGE_INTEGER           authTime = { 0 };
    LARGE_INTEGER           skewTime = { 0 };
    
#define EVTFOOTERFMT "\n\n{{ Ip: " DBGSINFMT ", Console-id: %s, ReqStatus: 0x%I64X, Kerberr: 0x%X }}"
#define EVTFOOTERPRM DBGSINPRM((PSOCKADDR_IN)pIKerbRequest->GetClientAddress()), szConsoleId, qwReqStatus, kerberr

    memset(pKdcPrinc, 0, sizeof(*pKdcPrinc));

    // Remember that this is a Xenon request
    if(!NT_SUCCESS(pIKerbRequest->GetPAHandler(IID_IPAXMACSRequest, ((PVOID*)&pReqInf))))
    {
        XOMASSERT(false);
        goto lDone;
    }
    pReqInf->GetRequestStatus(&qwReqStatus);
    pReqInf->SetConsoleType(XmacsConsoleXenon);

    // Get principal name from pkinName
    if(!GetNameFromKerbInternalName(pkinName, &pszName))
    {
        g_Counters.IncrementValue32( XMACSPERF_SERVER_INVALID_REQUEST_COUNTER, 1);
        kerberr = SilentKerbErr(KDC_ERR_PREAUTH_FAILED);

		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "RetrieveXenonPrincipal - Principal name is invalid: %S" EVTFOOTERFMT, 
                   pszName, EVTFOOTERPRM);
        XomNtEvent(XEVENT_KDC_HACK_34, "Principal name is invalid: %S" EVTFOOTERFMT, 
                   pszName, EVTFOOTERPRM);
        goto lDone;
    }

    // Special case. Why is it so?
    if(wcscmp(pszName, L"krbtgt") == 0)
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","RetrieveXenonPrincipal - KDC_ERR_NONE"); 
        kerberr = KDC_ERR_NONE;
        goto lDone;
    }

    // Convert to ASCII and verify console id
    if(!WideCharToMultiByte(CP_ACP, 0, pszName, -1, szConsoleId, ARRAYSIZE(szConsoleId), NULL, NULL) ||
       !VerifyConsoleId(szConsoleId, pbBinCid,  sizeof(pbBinCid), &qwConsoleId))
    {
        g_Counters.IncrementValue32( XMACSPERF_SERVER_INVALID_REQUEST_COUNTER, 1);
        kerberr = SilentKerbErr(KDC_ERR_PREAUTH_FAILED);
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","RetrieveXenonPrincipal - Console id is invalid." EVTFOOTERFMT,
                   EVTFOOTERPRM);
        XomNtEvent(XEVENT_KDC_HACK_35, "Console id is invalid." EVTFOOTERFMT,
                   EVTFOOTERPRM);
        goto lDone;
    }

    qwReqStatus |= REQSTAT_VALID_CONSOLE_ID;

    // Verify that all required pre-auth types, and only them, were specified in 
    // the request. We want to do this after DoS checks.

    static const UINT32 AllowedXenonPreAuth[] = {
        KRB5_PADATA_XENON_MAC_REQUEST,      // our certificate and other data
        KRB5_PADATA_ENC_TIMESTAMP,          // standard kerberos encryped timestamp
    };

    static const UINT32 AllowedXenon2PreAuth[] = {
        KRB5_PADATA_XENON_MAC_REQUEST2,     // our certificate and other data
        KRB5_PADATA_ENC_TIMESTAMP,          // standard kerberos encryped timestamp
    };

    static const UINT32 OptionalPreAuth[] = {
        KRB5_PADATA_PAC_REQUEST_EX,         // to enable compound identity 
        KRB5_PADATA_XBOX_CLIENT_VERSION     // client version
    };

    // Look for the Xenon-Mac-Request pre-auth. 
    padata  = GetPaData( pIKerbRequest, KRB5_PADATA_XENON_MAC_REQUEST );
    padata2 = GetPaData( pIKerbRequest, KRB5_PADATA_XENON_MAC_REQUEST2 );
    if (padata        != NULL &&
        padata->value != NULL &&
        padata->length == sizeof(XKERB_PA_XENON_MAC_REQUEST) ) 
    {
        fSucceeded = VerifyPaList(
            pIKerbRequest,
            AllowedXenonPreAuth, ARRAY_SIZE( AllowedXenonPreAuth ),
            OptionalPreAuth,     ARRAY_SIZE( OptionalPreAuth )
            );

        if ( FALSE == fSucceeded )
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","RetrieveXenonPrincipal - Either the request does not contain all required pre-auths, "
                "the request specified an invalid pre-auth type or "
                "a pre-auth type was specified more than once." EVTFOOTERFMT,
                EVTFOOTERPRM);
            XomNtEvent(
                XEVENT_XMACS_HACK_INVALID_PRE_AUTH_TYPE, 
                "Either the request does not contain all required pre-auths, "
                "the request specified an invalid pre-auth type or "
                "a pre-auth type was specified more than once." EVTFOOTERFMT,
                EVTFOOTERPRM);
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","RetrieveXenonPrincipal - KDC_ERR_NO_RESPONSE");
            kerberr = SilentKerbErr(KDC_ERR_NO_RESPONSE);
            goto lDone;
        }

        qwReqStatus |= REQSTAT_VERIFIED_PRE_AUTH_LIST;

        fSucceeded = ProcessXenonMacRequestPreAuth(
            pIKerbRequest,
            padata->value,
            padata->length, 
            pbBinCid,
            qwConsoleId,
            (UINT64 *) &(authTime.QuadPart),
            pKdcPrinc->rgKey[0].binKey, 
            ONLINE_KEY_LEN,
            &qwReqStatus);
        if ( FALSE == fSucceeded )
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","RetrieveXenonPrincipal - KDC_ERR_PREAUTH_FAILED");
            kerberr = SilentKerbErr(KDC_ERR_PREAUTH_FAILED);
            goto lDone;
        }
    }
    else if (padata2         != NULL &&
             padata2->value  != NULL &&
             padata2->length == sizeof(XKERB_PA_XENON_MAC_REQUEST2)) 
    {
        fSucceeded = VerifyPaList(
            pIKerbRequest,
            AllowedXenon2PreAuth, ARRAY_SIZE( AllowedXenon2PreAuth ),
            OptionalPreAuth,      ARRAY_SIZE( OptionalPreAuth )
            );

        if ( FALSE == fSucceeded )
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","RetrieveXenonPrincipal - Either the request does not contain all required pre-auths, "
                "the request specified an invalid pre-auth type or "
                "a pre-auth type was specified more than once." EVTFOOTERFMT,
                EVTFOOTERPRM);
            XomNtEvent(
                XEVENT_XMACS_HACK_INVALID_PRE_AUTH_TYPE, 
                "Either the request does not contain all required pre-auths, "
                "the request specified an invalid pre-auth type or "
                "a pre-auth type was specified more than once." EVTFOOTERFMT,
                EVTFOOTERPRM);
            kerberr = SilentKerbErr(KDC_ERR_NO_RESPONSE);
            goto lDone;
        }

        qwReqStatus |= REQSTAT_VERIFIED_PRE_AUTH_LIST;

        fSucceeded = ProcessXenonMacRequest2PreAuth(
            pIKerbRequest,
            padata2->value,
            padata2->length, 
            pbBinCid,
            qwConsoleId,
            (UINT64 *) &(authTime.QuadPart),
            pKdcPrinc->rgKey[0].binKey, 
            ONLINE_KEY_LEN,
            &qwReqStatus);
        if ( FALSE == fSucceeded )
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","RetrieveXenonPrincipal - KDC_ERR_PREAUTH_FAILED");
            kerberr = SilentKerbErr(KDC_ERR_PREAUTH_FAILED);
            goto lDone;
        }
    }
    else
    {
        kerberr = SilentKerbErr(KDC_ERR_PREAUTH_FAILED);
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","RetrieveXenonPrincipal - The request is missing the KRB5_PADATA_XENON_MAC_REQUEST and "
            "KRB5_PADATA_XENON_MAC_REQUEST2 pre-auth type." EVTFOOTERFMT,
            EVTFOOTERPRM
            );
        XomNtEvent(
            XEVENT_KDC_HACK_36, 
            "The request is missing the KRB5_PADATA_XENON_MAC_REQUEST and "
            "KRB5_PADATA_XENON_MAC_REQUEST2 pre-auth type." EVTFOOTERFMT,
            EVTFOOTERPRM
            );
       
        goto lDone;
    }

#if 0
    //TFS 304510: We need to revert AuthTime validation in the XenonMac preauth.
    //It turns out that xbox360 clients send up random garbage in the AuthTime field, so we cannot validate this.
    //In the future if we add a V3 Xenon Xmacs preauth, we can fix the client then and re-enable this code for just V3.

    // Verify the auth time
    GetSystemTimeAsFileTime( (PFILETIME) &currentTime );
    skewTime = GetKdcPolicy()->TimeSkew;

    if ((currentTime.QuadPart + skewTime.QuadPart < authTime.QuadPart) ||
        (currentTime.QuadPart - skewTime.QuadPart > authTime.QuadPart) ) 
    {
        kerberr = KRB_AP_ERR_SKEW;
        qwReqStatus |= REQSTAT_PREAUTH_SKEW;
        goto lDone;
    }
#endif

    // DoS detection using DoS2 settings for Xenon XMACS. Must do this after 
    // ProcessXenonMacRequestPreAuth, since it guarantees the console id supplied by the 
    // client matches the one in the client's certificate.
    
    CKdcDos* pKdcDos = GetKdcDos();
    KDCDOS_STATUS dosStatus = pKdcDos->Check(qwConsoleId);

    if(dosStatus == KDCDOS_LIMIT_EXCEEDED)
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","RetrieveXenonPrincipal - A client has exceeded the %u requests in %u seconds interval and has been "
            "temporarily banned for %u seconds. No more events will be logged for this "
            "client until the temporary ban expires." EVTFOOTERFMT,
            pKdcDos->GetMaxRequests(),
            pKdcDos->GetInterval(),
            pKdcDos->GetBlockingTime(),
            EVTFOOTERPRM);
        XomNtEvent(
            XEVENT_XMACS_HACK_DOS_ATTACK,
            "A client has exceeded the %u requests in %u seconds interval and has been "
            "temporarily banned for %u seconds. No more events will be logged for this "
            "client until the temporary ban expires." EVTFOOTERFMT,
            pKdcDos->GetMaxRequests(),
            pKdcDos->GetInterval(),
            pKdcDos->GetBlockingTime(),
            EVTFOOTERPRM);
        qwReqStatus |= REQSTAT_TEMPORARILY_BANNED;
        kerberr = SilentKerbErr(KDC_ERR_NO_RESPONSE);
        goto lDone;
    }
    else if(dosStatus == KDCDOS_TEMP_BANNED)
    {
        // Client was previously banned and an event was already logged at that time. To 
        // prevent the client from flooding the Nt event log, we're not going to log an 
        // event.
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","RetrieveXenonPrincipal - KDC_ERR_NO_RESPONSE");
        qwReqStatus |= REQSTAT_TEMPORARILY_BANNED;
        kerberr = SilentKerbErr(KDC_ERR_NO_RESPONSE);
        goto lDone;
    }

    XOMASSERT(dosStatus == KDCDOS_OK);


    // Fill out principal info
    MultiByteToWideChar(CP_ACP, 0, szConsoleId, -1, pKdcPrinc->wszServiceName,
        ARRAYSIZE(pKdcPrinc->wszServiceName));
    lstrcpynW(pKdcPrinc->wszDomainName, pcwszRealm, ARRAYSIZE(pKdcPrinc->wszDomainName));
    pKdcPrinc->wszDomainName[ARRAYSIZE(pKdcPrinc->wszDomainName)-1] = 0;
    pKdcPrinc->iFlags = 0;
    pKdcPrinc->iType  = KRB_NT_PRINCIPAL;
    pKdcPrinc->iNumKeys = 1; // Key was filled out by ProcessXenonMacRequestPreAuth

    kerberr = KDC_ERR_NONE; 


lDone:

    if ( kerberr == KDC_ERR_NONE )
    {
        qwReqStatus |= (REQSTAT_SUCCESSFULLY_CONSTRUCT_PRINC);
    }
    else
    {
        DWORD dwIpAddr = ((PSOCKADDR_IN)pIKerbRequest->GetClientAddress())->sin_addr.S_un.S_addr;

		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","RetrieveXenonPrincipal - XEACC|%.15s|%.8X|%.16I64X|"DBGINAFMT"|0|%d", 
                 szConsoleId, kerberr, qwReqStatus, DBGINAPRM((in_addr*)&dwIpAddr), pIKerbRequest->GetElapsedTimeInMs());

        XomLog( log, "XEACC|%.15s|%.8X|%.16I64X|"DBGINAFMT"|0|%d", 
                 szConsoleId, kerberr, qwReqStatus, DBGINAPRM((in_addr*)&dwIpAddr), pIKerbRequest->GetElapsedTimeInMs());

        // deprecate XEVENT_KDC_HACK_37

        g_Counters.IncrementValue32(XMACSPERF_SERVER_INVALID_REQUEST_COUNTER, 1);
    }

    pReqInf->SetRequestStatus( qwReqStatus );

    *pExtendedError = kerberr;

    return kerberr == KDC_ERR_NONE ? STATUS_SUCCESS : STATUS_KDC_INVALID_REQUEST;

#undef EVTFOOTERFMT
#undef EVTFOOTERPRM

}

bool CXMACSProvider::ProcessXenonMacRequestPreAuth(
    IN IKerbRequest             *pIKerbRequest,
    IN const BYTE*              pbPreAuth,
    IN DWORD                    cbPreAuth,
    IN const BYTE*              pbCid,
    IN QWORD                    qwConsoleId,
    OUT UINT64*                 pAuthtime,
    OUT BYTE*                   pbSessionKey,
    IN BYTE                     cbSessionKey,
    IN ULONGLONG                *pqwReqStatus
)
{
    bool                         ret = false;
    DWORD                        dwConsoleType = 0;
    A_SHA_CTX                    shactx;
    XKERB_PA_XENON_MAC_REQUEST*  pPa = (XKERB_PA_XENON_MAC_REQUEST*) pbPreAuth;
    BYTE                         abSha[A_SHA_DIGEST_LEN];
    BYTE                         abConsoleCertSha[A_SHA_DIGEST_LEN];
    DWORD                        cb;
    XE_CONSOLE_CERTIFICATE*      pCert = NULL;
    BYTE                         abDecryptedSessionKey[256];
    IPAXMACSRequest              *pReqInf = NULL;
    CXoCryptoCspPk               keyConsole;
    
#define EVTFOOTERFMT "\n\n{{ Ip: " DBGSINFMT ", Console-id: %s, ReqStatus: 0x%I64X }}"
#define EVTFOOTERPRM DBGSINPRM((PSOCKADDR_IN)pIKerbRequest->GetClientAddress()), CStrUtil().FormatConsoleId(qwConsoleId), *pqwReqStatus

    if(cbPreAuth != sizeof(XKERB_PA_XENON_MAC_REQUEST))
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ProcessXenonMacRequestPreAuth - Bad pre-auth size: %u" EVTFOOTERFMT, cbPreAuth, EVTFOOTERPRM);
        XomNtEvent(XEVENT_KDC_HACK_38, "Bad pre-auth size: %u" EVTFOOTERFMT, cbPreAuth, EVTFOOTERPRM);
        goto lDone;
    }

    if(!NT_SUCCESS(pIKerbRequest->GetPAHandler(IID_IPAXMACSRequest, ((PVOID*)&pReqInf))))
    {
        XOMASSERT(false);
        goto lDone;
    }

    // Verify the console certificate first
    pCert = &pPa->ConsoleCert;

    if(BYTESWAP16(pCert->CertSize) != sizeof(XE_CONSOLE_CERTIFICATE))
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ProcessXenonMacRequestPreAuth - Bad console cert size: %u" EVTFOOTERFMT, 
                   BYTESWAP16(pPa->ConsoleCert.CertSize), EVTFOOTERPRM);
        XomNtEvent(XEVENT_KDC_HACK_39, "Bad console cert size: %u" EVTFOOTERFMT, 
                   BYTESWAP16(pPa->ConsoleCert.CertSize), EVTFOOTERPRM);
        goto lDone;
    }

    if(memcmp(pCert->ConsoleId, pbCid, CONSOLE_ID_SIZE) != 0)
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ProcessXenonMacRequestPreAuth - Console id in certificate doesn't match the one in the request. " 
                   "Cert = %s, Req = %s." EVTFOOTERFMT,
                   CStrUtil().FormatConsoleId(pCert->ConsoleId), CStrUtil().FormatConsoleId(pbCid), 
                   EVTFOOTERPRM);
        XomNtEvent(XEVENT_KDC_HACK_40, "Console id in certificate doesn't match the one in the request. " 
                   "Cert = %s, Req = %s." EVTFOOTERFMT,
                   CStrUtil().FormatConsoleId(pCert->ConsoleId), CStrUtil().FormatConsoleId(pbCid), 
                   EVTFOOTERPRM);
        goto lDone;
    }

    *pqwReqStatus |= REQSTAT_VALID_CERTIFICATE_CONSOLE_ID;

    // Check if the console type is allowed in this environment
    dwConsoleType = BYTESWAP32(pCert->ConsoleType);

    if(!VerifyConsoleType(pIKerbRequest, qwConsoleId, dwConsoleType))
    {
        goto lDone;
    }

    *pqwReqStatus |= REQSTAT_VALID_CERTIFICATE_CONSOLE_TYPE;

    // Verify the certificate's signature. Calculate the digest (sha1) of 
    // the certificate
    A_SHAInit(&shactx);
    BYTE* p = (BYTE*) &(pPa->ConsoleCert);
    cb = offsetof(XE_CONSOLE_CERTIFICATE, Signature);
    XOMASSERT(p + cb == pPa->ConsoleCert.Signature);
    A_SHAUpdate(&shactx, p, cb);
    A_SHAFinal(&shactx, abConsoleCertSha);

    // Verify signature using master-signing-key
    if(!m_masterSigningPublicKey.VerifySignature(abConsoleCertSha, sizeof(abConsoleCertSha), 
        pPa->ConsoleCert.Signature, sizeof(pPa->ConsoleCert.Signature)))
    {
        if(!m_masterSigningPublicKeyTest.IsInitialized() ||
           !m_masterSigningPublicKeyTest.VerifySignature(abConsoleCertSha, sizeof(abConsoleCertSha), 
                pPa->ConsoleCert.Signature, sizeof(pPa->ConsoleCert.Signature)))
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ProcessXenonMacRequestPreAuth - Failed to verify signature of the console certificate." EVTFOOTERFMT,
                       EVTFOOTERPRM);
            XomNtEvent(XEVENT_KDC_HACK_42, "Failed to verify signature of the console certificate." EVTFOOTERFMT,
                       EVTFOOTERPRM);
            goto lDone;
        }
    }

    *pqwReqStatus |= REQSTAT_VALID_CERTIFICATE_SIGNATURE;

    // Decrypt the session key
    cb = sizeof(pPa->abEncSessionKey);
    if(!XmacsCryptoDecryptWithXmacsKey(pPa->abEncSessionKey,
                                       sizeof(pPa->abEncSessionKey),
                                       abDecryptedSessionKey,
                                       &cb,
                                       sizeof(abDecryptedSessionKey)))
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ProcessXenonMacRequestPreAuth - Failed to decrypt session key." EVTFOOTERFMT,
                   EVTFOOTERPRM);
        XomNtEvent(XEVENT_KDC_HACK_43, "Failed to decrypt session key." EVTFOOTERFMT,
                   EVTFOOTERPRM);
        goto lDone;
    }

    if(cb != cbSessionKey)
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ProcessXenonMacRequestPreAuth - Size of session key is wrong: %u" EVTFOOTERFMT, 
            cbSessionKey, EVTFOOTERPRM);
        XomNtEvent(XEVENT_KDC_HACK_44, "Size of session key is wrong: %u" EVTFOOTERFMT, 
            cbSessionKey, EVTFOOTERPRM);
        goto lDone;
    }
    memcpy(pbSessionKey, abDecryptedSessionKey, cbSessionKey);

    // Now we can use the console's online Rsa key to verify the signature of
    // Authtime || SHA1(SessionKey)
    if(!keyConsole.OpenConsolePublicKey((BYTE*)&pCert->ConsolePublicKey,
        sizeof(pCert->ConsolePublicKey), CXoCryptoCspPk::KeyPurposeSign))
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ProcessXenonMacRequestPreAuth - Failed to import console key." EVTFOOTERFMT,
                   EVTFOOTERPRM);
        XomNtEvent(XEVENT_KDC_HACK_45, "Failed to import console key." EVTFOOTERFMT,
                   EVTFOOTERPRM);
        goto lDone;
    }
    
    // Calculate Sha1(session-key)
    A_SHAInit(&shactx);
    A_SHAUpdate(&shactx, pbSessionKey, cbSessionKey);
    A_SHAFinal(&shactx, abSha);
    
    // Calculate Sha1(Authtime || sha1(session-key))
    A_SHAInit(&shactx);
    A_SHAUpdate(&shactx, (BYTE*)&pPa->qwAuthtime, sizeof(pPa->qwAuthtime));
    A_SHAUpdate(&shactx, abSha, sizeof(abSha));
    A_SHAFinal(&shactx, abSha);
    
    // Verify signature
    if(!keyConsole.VerifySignature(abSha, sizeof(abSha), pPa->abSignAtSk,
        sizeof(pPa->abSignAtSk)))
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ProcessXenonMacRequestPreAuth - Failed to verify signature of Authtime || sha1(session-key)" EVTFOOTERFMT,
                   EVTFOOTERPRM);
        XomNtEvent(XEVENT_KDC_HACK_46,  "Failed to verify signature of Authtime || sha1(session-key)" EVTFOOTERFMT,
                   EVTFOOTERPRM);
        goto lDone;
    }

    *pAuthtime = pPa->qwAuthtime;

    ret = true;
    *pqwReqStatus |= REQSTAT_VALID_XENON_MAC_PRE_AUTH;

    // Remember the console certificate and hash for future use
    pReqInf->SetConsoleCertHash( abConsoleCertSha );
    pReqInf->SetConsoleCert( &(pPa->ConsoleCert) );

lDone:

    return ret;

#undef EVTFOOTERFMT
#undef EVTFOOTERPRM

}

bool CXMACSProvider::ProcessXenonMacRequest2PreAuth(
    IN IKerbRequest             *pIKerbRequest,
    IN const BYTE*              pbPreAuth,
    IN DWORD                    cbPreAuth,
    IN const BYTE*              pbCid,
    IN QWORD                    qwConsoleId,
    OUT UINT64*                 pAuthtime,
    OUT BYTE*                   pbSessionKey,
    IN BYTE                     cbSessionKey,
    IN ULONGLONG                *pqwReqStatus
)
{
    bool                         ret = false;
    DWORD                        dwConsoleType = 0;
    A_SHA_CTX                    shactx;
    XKERB_PA_XENON_MAC_REQUEST2* pPa = (XKERB_PA_XENON_MAC_REQUEST2*) pbPreAuth;
    BYTE                         abSha[A_SHA_DIGEST_LEN];
    BYTE                         abConsoleCertSha[A_SHA_DIGEST_LEN];
    DWORD                        cb;
    XE_CONSOLE_CERTIFICATE*      pCert = NULL;
    BYTE                         abDecryptedSessionKey[256];
    IPAXMACSRequest              *pReqInf = NULL;
    CXoCryptoCspPk               keyConsole;
    
#define EVTFOOTERFMT "\n\n{{ Ip: " DBGSINFMT ", Console-id: %s, ReqStatus: 0x%I64X }}"
#define EVTFOOTERPRM DBGSINPRM((PSOCKADDR_IN)pIKerbRequest->GetClientAddress()), CStrUtil().FormatConsoleId(qwConsoleId), *pqwReqStatus

    if(cbPreAuth != sizeof(XKERB_PA_XENON_MAC_REQUEST2))
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ProcessXenonMacRequest2PreAuth - Bad pre-auth size: %u" EVTFOOTERFMT, cbPreAuth, EVTFOOTERPRM);
        XomNtEvent(XEVENT_KDC_HACK_38, "Bad pre-auth size: %u" EVTFOOTERFMT, cbPreAuth, EVTFOOTERPRM);
        goto lDone;
    }

    if(!NT_SUCCESS(pIKerbRequest->GetPAHandler(IID_IPAXMACSRequest, ((PVOID*)&pReqInf))))
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ProcessXenonMacRequest2PreAuth - !NT_SUCCESS(pIKerbRequest->GetPAHandler(IID_IPAXMACSRequest, ((PVOID*)&pReqInf)");
        XOMASSERT(false);
        goto lDone;
    }

    // Verify the console certificate first
    pCert = &pPa->ConsoleCert;

    if(BYTESWAP16(pCert->CertSize) != sizeof(XE_CONSOLE_CERTIFICATE))
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ProcessXenonMacRequest2PreAuth - Bad console cert size: %u" EVTFOOTERFMT, 
                   BYTESWAP16(pPa->ConsoleCert.CertSize), EVTFOOTERPRM);
        XomNtEvent(XEVENT_KDC_HACK_39, "Bad console cert size: %u" EVTFOOTERFMT, 
                   BYTESWAP16(pPa->ConsoleCert.CertSize), EVTFOOTERPRM);
        goto lDone;
    }

    if(memcmp(pCert->ConsoleId, pbCid, CONSOLE_ID_SIZE) != 0)
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ProcessXenonMacRequest2PreAuth - Console id in certificate doesn't match the one in the request. " 
                   "Cert = %s, Req = %s." EVTFOOTERFMT,
                   CStrUtil().FormatConsoleId(pCert->ConsoleId), CStrUtil().FormatConsoleId(pbCid), 
                   EVTFOOTERPRM);
        XomNtEvent(XEVENT_KDC_HACK_40, "Console id in certificate doesn't match the one in the request. " 
                   "Cert = %s, Req = %s." EVTFOOTERFMT,
                   CStrUtil().FormatConsoleId(pCert->ConsoleId), CStrUtil().FormatConsoleId(pbCid), 
                   EVTFOOTERPRM);
        goto lDone;
    }

    *pqwReqStatus |= REQSTAT_VALID_CERTIFICATE_CONSOLE_ID;

    // Check if the console type is allowed in this environment
    dwConsoleType = BYTESWAP32(pCert->ConsoleType);

    if(!VerifyConsoleType(pIKerbRequest, qwConsoleId, dwConsoleType))
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ProcessXenonMacRequest2PreAuth - if(!VerifyConsoleType(pIKerbRequest, qwConsoleId, dwConsoleType))");
        goto lDone;
    }

    *pqwReqStatus |= REQSTAT_VALID_CERTIFICATE_CONSOLE_TYPE;

    // Verify the certificate's signature. Calculate the digest (sha1) of 
    // the certificate
    A_SHAInit(&shactx);
    BYTE* p = (BYTE*) &(pPa->ConsoleCert);
    cb = offsetof(XE_CONSOLE_CERTIFICATE, Signature);
    XOMASSERT(p + cb == pPa->ConsoleCert.Signature);
    A_SHAUpdate(&shactx, p, cb);
    A_SHAFinal(&shactx, abConsoleCertSha);

    // Verify signature using master-signing-key
    if(!m_masterSigningPublicKey.VerifySignature(abConsoleCertSha, sizeof(abConsoleCertSha), 
        pPa->ConsoleCert.Signature, sizeof(pPa->ConsoleCert.Signature)))
    {
        if(!m_masterSigningPublicKeyTest.IsInitialized() ||
           !m_masterSigningPublicKeyTest.VerifySignature(abConsoleCertSha, sizeof(abConsoleCertSha), 
                pPa->ConsoleCert.Signature, sizeof(pPa->ConsoleCert.Signature)))
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ProcessXenonMacRequest2PreAuth - Failed to verify signature of the console certificate." EVTFOOTERFMT,
                       EVTFOOTERPRM);
            XomNtEvent(XEVENT_KDC_HACK_42, "Failed to verify signature of the console certificate." EVTFOOTERFMT,
                       EVTFOOTERPRM);
            goto lDone;
        }
    }

    *pqwReqStatus |= REQSTAT_VALID_CERTIFICATE_SIGNATURE;

    // Decrypt the session key
    cb = sizeof(pPa->abEncSessionKey);
    if(!XmacsCryptoDecryptWithXmacsKey(pPa->abEncSessionKey,
                                       sizeof(pPa->abEncSessionKey),
                                       abDecryptedSessionKey,
                                       &cb,
                                       sizeof(abDecryptedSessionKey)))
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ProcessXenonMacRequest2PreAuth - Failed to decrypt session key." EVTFOOTERFMT,
                   EVTFOOTERPRM);
        XomNtEvent(XEVENT_KDC_HACK_43, "Failed to decrypt session key." EVTFOOTERFMT,
                   EVTFOOTERPRM);
        goto lDone;
    }

    if(cb != cbSessionKey)
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ProcessXenonMacRequest2PreAuth - Size of session key is wrong: %u" EVTFOOTERFMT, 
            cbSessionKey, EVTFOOTERPRM);
        XomNtEvent(XEVENT_KDC_HACK_44, "Size of session key is wrong: %u" EVTFOOTERFMT, 
            cbSessionKey, EVTFOOTERPRM);
        goto lDone;
    }
    memcpy(pbSessionKey, abDecryptedSessionKey, cbSessionKey);

    // Now we can use the console's online Rsa key to verify the signature of
    // Authtime || SHA1(SessionKey)
    if(!keyConsole.OpenConsolePublicKey((BYTE*)&pCert->ConsolePublicKey,
        sizeof(pCert->ConsolePublicKey), CXoCryptoCspPk::KeyPurposeSign))
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ProcessXenonMacRequest2PreAuth - Failed to import console key." EVTFOOTERFMT,
                   EVTFOOTERPRM);
        XomNtEvent(XEVENT_KDC_HACK_45, "Failed to import console key." EVTFOOTERFMT,
                   EVTFOOTERPRM);
        goto lDone;
    }
    
    // Calculate Sha1(session-key)
    A_SHAInit(&shactx);
    A_SHAUpdate(&shactx, pbSessionKey, cbSessionKey);
    A_SHAFinal(&shactx, abSha);
    
    // Calculate Sha1(Authtime | abSerialNum | sha1(session-key))
    A_SHAInit(&shactx);
    A_SHAUpdate(&shactx, (BYTE*)&pPa->qwAuthtime, sizeof(pPa->qwAuthtime));
    A_SHAUpdate(&shactx, (BYTE*)pPa->abSerialNum, sizeof(pPa->abSerialNum));
    A_SHAUpdate(&shactx, abSha, sizeof(abSha));
    A_SHAFinal(&shactx, abSha);
    
    // Verify signature
    if(!keyConsole.VerifySignature(abSha, sizeof(abSha), pPa->abSignAtSk,
        sizeof(pPa->abSignAtSk)))
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ProcessXenonMacRequest2PreAuth - Failed to verify signature of Authtime || sha1(session-key)" EVTFOOTERFMT,
                   EVTFOOTERPRM);
        XomNtEvent(XEVENT_KDC_HACK_46,  "Failed to verify signature of Authtime || sha1(session-key)" EVTFOOTERFMT,
                   EVTFOOTERPRM);
        goto lDone;
    }

    *pAuthtime = pPa->qwAuthtime;

    ret = true;
    *pqwReqStatus |= REQSTAT_VALID_XENON_MAC_PRE_AUTH;

    // Remember the console certificate, serial number, and hash for future use
    pReqInf->SetConsoleCertHash( abConsoleCertSha );
    pReqInf->SetConsoleCert( &(pPa->ConsoleCert) );
    pReqInf->SetConsoleSerialNumber( pPa->abSerialNum );

lDone:

    return ret;

#undef EVTFOOTERFMT
#undef EVTFOOTERPRM

}

// --------------------------------------------------------------------------------------
// CXMACSProvider::VerifyConsoleType
//   Check the console type from a console certificate against the console type mask 
//   that the server is configured with. This is where we differentiate between retail 
//   and non-retail units and grant or deny access accordingly.
//  - consoleId: console-id for logging purposes and for exception list
//  - consoleType: console-type field from the console's certificate in host byte order
// Returns true if console type is allowed in this environment and false otherwise. This 
// function will log an event on failure.
// --------------------------------------------------------------------------------------
bool CXMACSProvider::VerifyConsoleType(IKerbRequest *pIKerbRequest, UINT64 consoleId, DWORD consoleType)
{
    if((consoleType & m_dwConsoleTypeMask) != consoleType &&
       !CheckExceptionList(consoleId))
    {
        if(consoleType & CONSOLE_CERTIFICATE_TYPE_TESTKIT)
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ProcessXenonMacRequest2PreAuth - Testkit detected. Alert Dev immediately! "
                "Console-id = %s, Console-type = 0x%x, Environment-mask = 0x%x, Ip = " DBGSINFMT,
                CStrUtil().FormatConsoleId(consoleId), consoleType, m_dwConsoleTypeMask, 
                DBGSINPRM((PSOCKADDR_IN)pIKerbRequest->GetClientAddress()));
            XomNtEvent(
                XEVENT_XMACS_HACK_TESTKIT_NOT_ALLOWED,
                "Testkit detected. Alert Dev immediately! "
                "Console-id = %s, Console-type = 0x%x, Environment-mask = 0x%x, Ip = " DBGSINFMT,
                CStrUtil().FormatConsoleId(consoleId), consoleType, m_dwConsoleTypeMask, 
                DBGSINPRM((PSOCKADDR_IN)pIKerbRequest->GetClientAddress()));
        }
        else
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ProcessXenonMacRequest2PreAuth - Console type not allowed in this environment. "
                "Console-id = %s, Console-type = 0x%x, Environment-mask = 0x%x, Ip = " DBGSINFMT,
                CStrUtil().FormatConsoleId(consoleId), consoleType, m_dwConsoleTypeMask, 
                DBGSINPRM((PSOCKADDR_IN)pIKerbRequest->GetClientAddress()));
            XomNtEvent(
                XEVENT_XMACS_HACK_CONSOLE_TYPE_NOT_ALLOWED,
                "Console type not allowed in this environment. "
                "Console-id = %s, Console-type = 0x%x, Environment-mask = 0x%x, Ip = " DBGSINFMT,
                CStrUtil().FormatConsoleId(consoleId), consoleType, m_dwConsoleTypeMask, 
                DBGSINPRM((PSOCKADDR_IN)pIKerbRequest->GetClientAddress()));
        }

        return false;
    }

    return true;
}

// Verify and convert a console id in string form to its 5 byte binary and
// QWORD form
bool CXMACSProvider::VerifyConsoleId(
    IN  const CHAR* pszCid,
    OUT BYTE*       pbBinCid,
    IN DWORD        cbBinCid,
    OUT ULONGLONG*  pqwConsoleId
)
{
    if(pbBinCid && cbBinCid != CONSOLE_ID_SIZE)
        return false;
    
    int cchName = strlen(pszCid);
    if(cchName != c_LengthFormattedXenonConsoleId)
        return false; // Wrong size

    if(memcmp(pszCid, c_szXenonConsoleIdPrefix, ARRAYSIZE(c_szXenonConsoleIdPrefix)-1) != 0)
        return false; // Wrong prefix

    // The console id is made of 11 significant digits + 1 checksum digit
    // For example: XE.123456789016 
    // Where 6 is the checksum of 12345678901
    // Calculate checksum now. At the same time calculate binary form of the 
    // console id
    const CHAR* pchDigit = pszCid + (ARRAYSIZE(c_szXenonConsoleIdPrefix) - 1);
    DWORD cch = c_LengthFormattedXenonConsoleId - (ARRAYSIZE(c_szXenonConsoleIdPrefix) - 1);
    DWORD digit  = 0;
    DWORD chksum = 0;
    UINT64 qwCid = 0;
    DWORD i;
    for(i=0; i < cch-1; i++)
    {
        if(!isdigit(pchDigit[i]))
            return false; // Console id must be made of just digits

        digit = (pchDigit[i] - '0');
        chksum += digit; 
        qwCid = (qwCid * 10) + digit;
    }

    if(qwCid == 0)
        return false; // Cid can't be zero
    
    if(qwCid > 0x0FFFFFFFFF)
        return false; // Cid is too large
    
    // Verify checksum
    digit = (pchDigit[i] - '0'); 
    if(digit != chksum % 10)
        return false; // Failed checksum

    qwCid = (qwCid << 4) + digit;

    if(pqwConsoleId)
    {
        *pqwConsoleId = qwCid | PUID_BASE_XENON_CONSOLE;
    }

    if(pbBinCid)
    {
        for(i=0; i < cbBinCid; i++)
        {
            pbBinCid[cbBinCid - i - 1] = (BYTE)(qwCid & 0xFF);
            qwCid >>= 8;
        }
    }
    
    return true;
}

bool CXMACSProvider::GetNameFromKerbInternalName(
    IN PKERB_INTERNAL_NAME pkinName,
    OUT LPCWSTR* ppszName
)
{
    if ( IsKrbTgt(pkinName) )
    {
        // krbtgt is the first component, the realm name is the second
        *ppszName = pkinName->Names[0].Buffer;
        return true;
    }
    else if ( IsSG(pkinName) )
    {
        // Not supported by this extension
        return false;
    }
    else if ( pkinName->NameCount == 1 )
    {
        // ordinary principal, name is the first component
        *ppszName = pkinName->Names[0].Buffer;
        return true;
    }
    else
    {
        // Unsupported name convention
        return false;
    }
}

NTSTATUS
CXMACSProvider::InitializeExtensionHandlers()
{
    // @@@ All these factories are being leaked. Not a super big deal but we should fix 
    // it for the sake of a clean shutdown

    NTSTATUS status = STATUS_SUCCESS;
    IPAHandlerFactory *pIPAFac = NULL;

    // Register CPAXboxAccountCreationHandlerFactory
    pIPAFac = (IPAHandlerFactory*) new CPAXboxAccountCreationHandlerFactory(this);
    if ( NULL == pIPAFac )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","InitializeExtensionHandlers - STATUS_SERVER_DISABLED");
        status = STATUS_SERVER_DISABLED;
        goto Exit;
    }
    KdcRegisterPAHandlerFactory(pIPAFac);
    pIPAFac = NULL;

    // Register CPaXenonMacRequestFactory
    pIPAFac = (IPAHandlerFactory*) new CPaXenonMacRequestFactory(this);
    if ( NULL == pIPAFac )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","InitializeExtensionHandlers - STATUS_SERVER_DISABLED");
        status = STATUS_SERVER_DISABLED;
        goto Exit;
    }
    KdcRegisterPAHandlerFactory(pIPAFac);
    pIPAFac = NULL;

    pIPAFac = (IPAHandlerFactory*) new CPaPcAccountCreationHandler::Factory(this);
    if ( NULL == pIPAFac )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","InitializeExtensionHandlers - STATUS_SERVER_DISABLED");
        status = STATUS_SERVER_DISABLED;
        goto Exit;
    }
    KdcRegisterPAHandlerFactory(pIPAFac);
    pIPAFac = NULL;

Exit:
	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","InitializeExtensionHandlers - status: 0x%X",status);
    return status;
}


NTSTATUS
CXMACSProvider::LoadConfig()
{
    HRESULT hr = S_OK;
    NTSTATUS status = STATUS_SUCCESS;

    g_dwPUIDBlockSize = GetDWORDSetting( 
        Setting_kdcsvc_xmacs_PUIDBlockSize,
        c_nPUIDBlockSize
        );
    m_dwEncryptionKeyVersion = GetDWORDSetting(
        Setting_kdcsvc_xmacs_keyEncryptionKeyVersion,
        0
        );
    g_bAcceptDevKits = (BOOL)GetDWORDSetting(
        Setting_kdcsvc_xmacs_acceptDevKits,
        FALSE
        );
    g_dwHashListPercentageWarning = GetDWORDSetting(
        Setting_kdcsvc_xmacs_hashListPercentageWarning,
        c_dwDefaultHLPctWrn
        );
    m_KdcPolicy.TimeSkew.QuadPart = 
        (LONGLONG) 10000000 *
        GetDWORDSetting( Setting_kdcsvc_xmacs_timeSkewSeconds, 120 );
    m_dwConsoleTypeMask = GetDWORDSetting(
        Setting_kdcsvc_xmacs_consoleTypeMask,
        0
        );
    return status;

}

CXBaseProvider::VALIDATE_SETTING_RESULT 
CALLBACK
CXMACSProvider::ValidateSetting(
    CComBSTR &SettingChange
    )
{
    static const CComBSTR aValidSettings[] = {
        Setting_kdcsvc_xmacs_maxAllowancePerHour,
        Setting_kdcsvc_xmacs_DOSStage1CacheTimeout,
        Setting_kdcsvc_xmacs_DOSStage2CacheTimeout,
        Setting_kdcsvc_xmacs_PUIDBlockSize,
        Setting_kdcsvc_xmacs_keyEncryptionKeyVersion,
        Setting_kdcsvc_xmacs_acceptDevKits,
        Setting_kdcsvc_xmacs_hashListPercentageWarning,
        Setting_kdcsvc_xmacs_timeSkewSeconds,
        Setting_kdcsvc_xmacs_consoleTypeMask,
        Setting_kdcsvc_xmacs_consoleExceptionList,
        Setting_kdcsvc_xmacs_DoS2_enabled, 
        Setting_kdcsvc_xmacs_DoS2_cacheSize, 
        Setting_kdcsvc_xmacs_DoS2_maxRequests, 
        Setting_kdcsvc_xmacs_DoS2_interval, 
        Setting_kdcsvc_xmacs_DoS2_blockingTime,
        Setting_kdcsvc_xmacs_LimitedPcTokens 
    };

    VALIDATE_SETTING_RESULT result = SETTING_DONT_CARE;

    for(int i=0; i < ARRAYSIZE(aValidSettings); i++)
    {
        if(SettingChange == aValidSettings[i])
        {
            result = SETTING_ACCEPTED;
            break;
        }
    }

    return result;
}

void
CXMACSProvider::ApplySetting(
    CComBSTR &SettingChange,
    CComBSTR &bsValueNew
    )
{
    HRESULT hr = S_OK;

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ApplySetting - CXMACSProvider::ApplySetting(%ws) called.",
        static_cast<wchar_t *> (SettingChange)
        );

    XomNtEvent(
        XEVENT_KDC_INFO_28,
        "CXMACSProvider::ApplySetting(%ws) called.",
        static_cast<wchar_t *> (SettingChange)
        );

    //
    // Hold the config write lock
    //
    ConfigWriteLock();

    //
    // Take action based upon which setting we are asked to change
    //
    if (SettingChange == Setting_kdcsvc_xmacs_maxAllowancePerHour)
    {
        //
        // Update the DOS list setting if possible
        //
        if (m_pDos)
        {
            m_pDos->SetMaxAllowance( wcstoul( bsValueNew, NULL, 0 ) );
        }
    }
    else if (SettingChange == Setting_kdcsvc_xmacs_DOSStage1CacheTimeout)
    {
        //
        // Update the DOS list setting if possible
        //
        if (m_pDos)
        {
            m_pDos->SetStage1Timeout( wcstoul( bsValueNew, NULL, 0 ) );
        }
    }
    else if (SettingChange == Setting_kdcsvc_xmacs_DOSStage2CacheTimeout)
    {
        //
        // Update the DOS list setting if possible
        //
        if (m_pDos)
        {
            m_pDos->SetStage2Timeout( wcstoul( bsValueNew, NULL, 0 ) );
        }
    }
    else if (SettingChange == Setting_kdcsvc_xmacs_PUIDBlockSize)
    {
        //
        // Update the global variable
        //
        g_dwPUIDBlockSize = wcstoul( bsValueNew, NULL, 0 );
    }
    else if (SettingChange == Setting_kdcsvc_xmacs_keyEncryptionKeyVersion)    
    {        
        //
        // Update the internal variable
        //
        m_dwEncryptionKeyVersion = wcstoul( bsValueNew, NULL, 0 );
    }
    else if (SettingChange == Setting_kdcsvc_xmacs_acceptDevKits)
    {
        //
        // Update the global variable
        //
        g_bAcceptDevKits = (BOOL) wcstoul( bsValueNew, NULL, 0 );
    }
    else if (SettingChange == Setting_kdcsvc_xmacs_hashListPercentageWarning)
    {
        //
        // Update the global variable
        //
        g_dwHashListPercentageWarning = wcstoul( bsValueNew, NULL, 0 );
    }
    else if (SettingChange == Setting_kdcsvc_xmacs_timeSkewSeconds)
    {
        //
        // Update the internal variable
        //
        m_KdcPolicy.TimeSkew.QuadPart = 
            (LONGLONG)10000000 *
            wcstoul( bsValueNew, NULL, 0 );
    }
    else if (SettingChange == Setting_kdcsvc_xmacs_consoleTypeMask)
    {       
        //
        // Update the internal variable
        //
        m_dwConsoleTypeMask = wcstoul(bsValueNew, NULL, 0);
    }
    else if (SettingChange == Setting_kdcsvc_xmacs_consoleExceptionList)
    {
        hr = LoadExceptionList(bsValueNew);
        if (FAILED(hr))
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ApplySetting - Failed to LoadExceptionList()");
            XomNtEvent(XEVENT_KDC_CONFIG_109, "Failed to LoadExceptionList()");
            hr = E_FAIL;
        }
    }
    else if (SettingChange == Setting_kdcsvc_xmacs_LimitedPcTokens)
    {
        m_bstrLimitedTokens.Empty();
        m_bstrLimitedTokens = bsValueNew;
        m_bstrLimitedTokens.ToUpper();

    }

    //
    // Done with the setting change
    //
    ConfigWriteUnlock();
    
    // The following don't require the ConfigWriteLock
    
    if(SettingChange == Setting_kdcsvc_xmacs_DoS2_enabled)
    {
        UINT32 value = wcstoul(bsValueNew, NULL, 0);
        if (!m_Dos2.SetEnabled(value))
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ApplySetting - Failed to reconfigure DoS detection. Verify that the following settings "
                "contain valid parameters: \n"
                " kdcsvc_xmacs_DoS2_enabled: %u \n",
                value);
            XomNtEvent(
                XEVENT_KDC_FAILED_TO_CONFIG_DOS_DETECTION,
                "Failed to reconfigure DoS detection. Verify that the following settings "
                "contain valid parameters: \n"
                " kdcsvc_xmacs_DoS2_enabled: %u \n",
                value);
        }

    }
    else if(SettingChange == Setting_kdcsvc_xmacs_DoS2_maxRequests)
    {
        UINT32 value = wcstoul(bsValueNew, NULL, 0);
        if (!m_Dos2.SetMaxRequests(value))
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ApplySetting - Failed to reconfigure DoS detection. Verify that the following settings "
                "contain valid parameters: \n"
                " kdcsvc_xmacs_DoS2_maxRequests: %u \n",
                value);
            XomNtEvent(
                XEVENT_KDC_FAILED_TO_CONFIG_DOS_DETECTION,
                "Failed to reconfigure DoS detection. Verify that the following settings "
                "contain valid parameters: \n"
                " kdcsvc_xmacs_DoS2_maxRequests: %u \n",
                value);
        }
    }
    else if(SettingChange == Setting_kdcsvc_xmacs_DoS2_interval)
    {
        UINT32 value = wcstoul(bsValueNew, NULL, 0);
        if (!m_Dos2.SetInterval(value))
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ApplySetting - Failed to reconfigure DoS detection. Verify that the following settings "
                "contain valid parameters: \n"
                " kdcsvc_xmacs_DoS2_interval: %u \n",
                value);
            XomNtEvent(
                XEVENT_KDC_FAILED_TO_CONFIG_DOS_DETECTION,
                "Failed to reconfigure DoS detection. Verify that the following settings "
                "contain valid parameters: \n"
                " kdcsvc_xmacs_DoS2_interval: %u \n",
                value);
        }
    }
    else if(SettingChange == Setting_kdcsvc_xmacs_DoS2_blockingTime)
    {
        UINT32 value = wcstoul(bsValueNew, NULL, 0);
        if (!m_Dos2.SetBlockingTime(value))
        {
			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","ApplySetting - Failed to reconfigure DoS detection. Verify that the following settings "
                "contain valid parameters: \n"
                " kdcsvc_xmacs_DoS2_blockingTime: %u \n",
                value);
            XomNtEvent(
                XEVENT_KDC_FAILED_TO_CONFIG_DOS_DETECTION,
                "Failed to reconfigure DoS detection. Verify that the following settings "
                "contain valid parameters: \n"
                " kdcsvc_xmacs_DoS2_blockingTime: %u \n",
                value);
        }
    }

    return;
}

//------------------------------------------------------------------
//  IsDevKit:  Checks if the serial number is a dev kit.
//------------------------------------------------------------------
BOOL CXMACSProvider::IsDevKit( const char* szSerialNum )
{
    BOOL bRes = TRUE;

    // ensure the serial number has 12 characters.
    XOMASSERT( strlen( szSerialNum ) == 12 );

    // 9 and 10 characters rep the week.  There is no week 99 ... this is
    //   how a dev kit ids itself.
    bRes = ( szSerialNum[8] == '9' && szSerialNum[9]== '9' );

    return bRes;
}


//------------------------------------------------------------------
//  IsDevKitW:  Checks if the serial number is a dev kit.
//------------------------------------------------------------------
BOOL CXMACSProvider::IsDevKitW( const WCHAR* wszSerialNum )
{
    BOOL bRes = TRUE;

    // ensure the serial number has 12 characters.
    XOMASSERT( wcslen( wszSerialNum ) == 12 );

    // 9 and 10 characters rep the week.  There is no week 99 ... this is
    //   how a dev kit ids itself.
    bRes = ( wszSerialNum[8] == '9' && wszSerialNum[9]== '9' );

    return bRes;
}

//------------------------------------------------------------------
// NCipherInit thread implementation

//------------------------------------------------------------------
//  NCipherInitThread:  Thread to get keys from nCipher.
//------------------------------------------------------------------
DWORD WINAPI CXMACSProvider::NCipherInitThread( LPVOID pThis )
{
    ((CXMACSProvider*)pThis)->InitializeCrypto();

    return 0;
}

//------------------------------------------------------------------
//  InitializeCrypto:  Thread to get keys from nCipher.
//------------------------------------------------------------------
NTSTATUS CXMACSProvider::InitializeCrypto()
{
    NTSTATUS status = STATUS_SUCCESS;
    HRESULT hr = S_OK;
    BOOL bResult = TRUE;

    // open crypto context with the private key
    bResult = CryptAcquireContext(&m_hProv, L"XboxOnlineKeyV1", c_wszProvider, PROV_RSA_FULL, CRYPT_MACHINE_KEYSET | CRYPT_SILENT );
    if (!bResult)
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","InitializeCrypto - XMACS:(CXMACSProvider::InitializeCrypto)  nCipher CryptAcquireContext failed with 0x%X.  This could be caused by an improper nCIpher key setup on this machine or missing operator cards.  Please investigate the error.", GetLastError());

        XomTrace( XMACS, L_WARNING, "XMACS:(CXMACSProvider::InitializeCrypto)  nCipher CryptAcquireContext failed with 0x%X.  This could be caused by an improper nCIpher key setup on this machine or missing operator cards.  Please investigate the error.", GetLastError());
        XomNtEvent( XEVENT_XMACS_NCIPHER_NOT_FUNCTIONING, "XMACS:(CXMACSProvider::InitializeCrypto)  nCipher CryptAcquireContext failed with 0x%X", GetLastError());
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","InitializeCrypto - STATUS_SERVER_DISABLED");
        status = STATUS_SERVER_DISABLED;
        goto Exit;
    }

    bResult = CryptGetUserKey(m_hProv, AT_KEYEXCHANGE, &m_hPrvKey );
    if (!bResult)
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","InitializeCrypto - XMACS:(CXMACSProvider::InitializeCrypto)  CryptGetUserKey failed with 0x%X", GetLastError());
        XomTrace( XMACS, L_WARNING, "XMACS:(CXMACSProvider::InitializeCrypto)  CryptGetUserKey failed with 0x%X", GetLastError());
        XomNtEvent( XEVENT_XMACS_NCIPHER_NOT_FUNCTIONING_1, "XMACS:(CXMACSProvider::InitializeCrypto)  CryptGetUserKey failed with 0x%X", GetLastError());
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","InitializeCrypto - STATUS_SERVER_DISABLED");
        status = STATUS_SERVER_DISABLED;
        goto Exit;
    }

    InterlockedExchange( (LPLONG)&m_bIsNCipherInit,  (LONG)TRUE );

Exit:
	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","InitializeCrypto - status: 0x%X", status);
    return status;

}
//------------------------------------------------------------------
//  GetNewPuidRange:  Get a puid range from the UODB
//------------------------------------------------------------------
HRESULT CXMACSProvider::GetNewPuidRange(
    int nReqSize, 
    ULONGLONG qwBase, 
    OUT DWORD* pdwRemainingPuids, 
    OUT ULONGLONG* pqwNextPuid
    )
{
    // Doing this allows only the first CallProc call to have to do any parsing
    static CWSProcCache cache;

    HRESULT hr = S_OK;
    ULONGLONG qwNextPuidRange = 0;
    DWORD dwProcRetVal = 0;
    NTSTATUS status = STATUS_SUCCESS;

    CComBSTR bsConnectionString;

    CODBWSession ses;

    hr = m_pConfig->get_NpdbConnectionString(&bsConnectionString);
    if (FAILED(hr))
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","GetNewPuidRange - XMACS:(CXMACSProvider::GetNewPuidRange)  Failed to get NPDB connection string.  RESULT = 0x%X", hr);

        XomTrace( XMACS, L_WARNING, "XMACS:(CXMACSProvider::GetNewPuidRange)  Failed to get NPDB connection string.  RESULT = 0x%X", hr);
        XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING_83, "XMACS:(CXMACSProvider::GetNewPuidRange)  Failed to get NPDB connection string.  This should never be fired; XMACS is in an invalid state.  Please investigate.  RESULT = 0x%X", hr);
        goto Exit;
    }

    // Connect to the NPDB database
    hr = ses.InitializeEx( bsConnectionString );
    if( FAILED( hr ) )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","GetNewPuidRange - XMACS:(CXMACSProvider::GetNewPuidRange)  Failed to get intialize session with CN='%ws'.  RESULT = 0x%X", bsConnectionString, hr);

        XomTrace( XMACS, L_WARNING, "XMACS:(CXMACSProvider::GetNewPuidRange)  Failed to get intialize session with CN='%ws'.  RESULT = 0x%X", bsConnectionString, hr);
        XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING_86, "XMACS:(CXMACSProvider::GetNewPuidRange)  Failed to get intialize session with CN='%ws'.  This should never be fired; XMACS is in an invalid state.  Please investigate.  RESULT = 0x%X", bsConnectionString, hr);
        goto Exit;
    }

    // Get the next block of team puids
    int dwBucket = 0; // take puids from bucket 0
	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","GetNewPuidRange - { hr = CALL p_puid_get_next_id;1 ( %d, %d, %d, %d) }", dwBucket, nReqSize, 0, qwBase);
    XomTrace( XMACS, L_LOW, "{ hr = CALL p_puid_get_next_id;1 ( %d, %d, %d, %d) }", dwBucket, nReqSize, 0, qwBase);
    hr = ses.CallProc( &cache, c_wszPUIDGenQuery, dwBucket, nReqSize, qwBase);
    if( FAILED( hr ) )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","GetNewPuidRange - XMACS:(CXMACSProvider::GetNewPuidRange)  Failed to call p_puid_get_next_id via '%ws'.  RESULT = 0x%X", c_wszPUIDGenQuery, hr);
        XomTrace( XMACS, L_WARNING, "XMACS:(CXMACSProvider::GetNewPuidRange)  Failed to call p_puid_get_next_id via '%ws'.  RESULT = 0x%X", c_wszPUIDGenQuery, hr);
        XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING_87, "XMACS:(CXMACSProvider::GetNewPuidRange)  Failed to call p_puid_get_next_id via '%ws'.  This should never be fired; XMACS is in an invalid state.  Please investigate.  RESULT = 0x%X", c_wszPUIDGenQuery, hr);
        goto Exit;
    }

    dwProcRetVal = ses.GetStatus();
    if( FAILED( dwProcRetVal ) )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","GetNewPuidRange - XMACS:(CXMACSProvider::GetNewPuidRange)  Failing result code from p_puid_get_next_id.  RESULT = 0x%X", dwProcRetVal);
        XomTrace( XMACS, L_WARNING, "XMACS:(CXMACSProvider::GetNewPuidRange)  Failing result code from p_puid_get_next_id.  RESULT = 0x%X", dwProcRetVal);
        XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING_88, "XMACS:(CXMACSProvider::GetNewPuidRange)  Failing result code from p_puid_get_next_id.  This should never be fired; XMACS is in an invalid state.  Please investigate.  RESULT = 0x%X", dwProcRetVal);
        hr = dwProcRetVal;
        goto Exit;
    }

    qwNextPuidRange = *((QWORD *) ses.GetParam(4));

    // ensure the puid range is not zero.
    if ( qwNextPuidRange == 0 )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","GetNewPuidRange - XMACS:(CXMACSProvider::GetNewPuidRange)  Stored proc returned a 0 PUID range.  PUID RANGE= 0x%I64X, Return Value=0xX, RESULT = 0x%X", qwNextPuidRange, dwProcRetVal, hr);

        XomTrace( XMACS, L_WARNING, "XMACS:(CXMACSProvider::GetNewPuidRange)  Stored proc returned a 0 PUID range.  PUID RANGE= 0x%I64X, Return Value=0xX, RESULT = 0x%X", qwNextPuidRange, dwProcRetVal, hr);
        XomNtEvent( XEVENT_XMACS_PUID_THREAD_ERROR_4, "XMACS:(CXMACSProvider::GetNewPuidRange)  Stored proc returned a 0 PUID range.  PUID RANGE= 0x%I64X, Return Value=0xX, RESULT = 0x%X", qwNextPuidRange, dwProcRetVal, hr);
        hr = E_FAIL;
        goto Exit;
    }

    if((qwNextPuidRange & PUID_BASE_MASK) != qwBase)
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","GetNewPuidRange - XMACS:(CXMACSProvider::GetNewPuidRange)  Stored proc returned invalid puid range. Base=0x%I64x, PUID RANGE= 0x%I64X, Return Value=0xX, RESULT = 0x%X", qwBase, qwNextPuidRange, dwProcRetVal, hr);

        XomNtEvent( XEVENT_KDC_CODE_409, "XMACS:(CXMACSProvider::GetNewPuidRange)  Stored proc returned invalid puid range. Base=0x%I64x, PUID RANGE= 0x%I64X, Return Value=0xX, RESULT = 0x%X", qwBase, qwNextPuidRange, dwProcRetVal, hr);
        hr = E_FAIL;
        goto Exit;
    }
    
    *pdwRemainingPuids = (DWORD) nReqSize;
    *pqwNextPuid       = qwNextPuidRange;

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","GetNewPuidRange - XMACS:(CXMACSProvider::GetNewPuidRange) Received %d PUIDs starting at 0x%I64X.  Stored Procedure returned 0x%X", nReqSize, qwNextPuidRange, dwProcRetVal);

    XomTrace(XMACS, L_NORMAL, "XMACS:(CXMACSProvider::GetNewPuidRange) Received %d PUIDs starting at 0x%I64X.  Stored Procedure returned 0x%X", nReqSize, qwNextPuidRange, dwProcRetVal);
    XomNtEvent( XEVENT_XMACS_PUID_ATTAINED_NEW_BLOCK, "XMACS:(CXMACSProvider::GetNewPuidRange) Received %d PUIDs starting at 0x%I64X.  Stored Procedure returned 0x%X", nReqSize, qwNextPuidRange, dwProcRetVal);

Exit:
	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","GetNewPuidRange - PUI|%X|%016I64X|%X", hr, qwNextPuidRange, nReqSize );
    XomLog( log, "PUI|%X|%016I64X|%X", hr, qwNextPuidRange, nReqSize );

    return hr;
}

// --------------------------------------------------------------------------------------
// CPuidGenerator::GeneratePuid
// Generates a puid
//  - pdwPuid: receives new puid
// Returns:
//  S_OK on success
//  HRESULT error otherwise
// --------------------------------------------------------------------------------------
HRESULT CPuidGenerator::GeneratePuid(OUT ULONGLONG* pqwPuid)
{
    HRESULT hr = E_UNEXPECTED;

    ::EnterCriticalSection(&_cs);

    if(_dwRemainingPuids == 0)
    {
        hr = _pxmacs->GetNewPuidRange(g_dwPUIDBlockSize, 
                                      _qwPuidBase,
                                      &_dwRemainingPuids,
                                      &_qwNextPuid);

        if(FAILED(hr))
        {
            goto lDone;
        }
    }

    XOMASSERT(_dwRemainingPuids > 0);
    XOMASSERT(_qwNextPuid != 0);
        
    _dwRemainingPuids--;
    *pqwPuid = _qwNextPuid++;

    hr = S_OK;

lDone:

    ::LeaveCriticalSection(&_cs);

    return hr;
}


HRESULT CXMACSProvider::Attain_Service_Keys(UINT nKEKVersion, XOCryptoKeyEncryptionHelper** ppKEKHelper)
{
    USES_CONVERSION;
    HRESULT hr = S_OK;
    XOCryptoMasterKeyEncryptedStruct objEncryptKey;
    SAFEARRAY* psaResKey = NULL;

    //set initial value.
    *ppKEKHelper = NULL;
    ZeroMemory( &objEncryptKey, sizeof(objEncryptKey) );

    hr = m_pManagedProxy->KdcGetDecryptedServiceKey(KEY_TYPE_KEY_ENCRYPTION_KEY, nKEKVersion, &psaResKey);
    if (FAILED(hr))
    {
        hr = E_FAIL;
        goto Exit;
    }

    // key must equal the expected size of the encryption key,  and the
    // expected size must be <= to  the  sizeof  the  receiving  buffer

    C_ASSERT(KEY_ENCRYPTION_KEY_SIZE <= sizeof(objEncryptKey.abKey));

    if (psaResKey->rgsabound[0].cElements != KEY_ENCRYPTION_KEY_SIZE)
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Attain_Service_Keys - XMACS:(CXMACSProvider::Attain_Service_Keys)  Decrypted value from UODB is not of the correct length." );

        XomNtEvent( XEVENT_XMACS_SERVICE_KEY_FAILURE_2, "XMACS:(CXMACSProvider::Attain_Service_Keys)  Decrypted value from UODB is not of the correct length." );
        hr = S_FALSE;
        goto Exit;
    }

    memcpy(objEncryptKey.abKey, psaResKey->pvData, psaResKey->rgsabound[0].cElements);
    SecureZeroMemory(psaResKey->pvData, psaResKey->rgsabound[0].cElements);
    *ppKEKHelper = new XOCryptoKeyEncryptionHelper(((XOCryptoKeyEncryptionKey*)(&objEncryptKey.abKey)));

    if ( *ppKEKHelper == NULL )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","Attain_Service_Keys - XMACS:(CXMACSProvider::Attain_Service_Keys)  Failed to create the XOCryptoKeyEncryptionHelper object.  Could be resource allocation issues." );

        // we can't seem to create a crypto helper
        XomTrace( XMACS, L_ERROR, "XMACS:(CXMACSProvider::Attain_Service_Keys)  Failed to create the XOCryptoKeyEncryptionHelper object.  Could be resource allocation issues." );
        XomNtEvent( XEVENT_XMACS_SERVICE_KEY_FAILURE_3, "XMACS:(CXMACSProvider::Attain_Service_Keys)  Failed to create the XOCryptoKeyEncryptionHelper object.  Could be resource allocation issues." );

        hr = E_FAIL;
        goto Exit;
    }

Exit:
    if ( psaResKey != NULL )
    {
        SafeArrayDestroy( psaResKey );
    }

    return hr;
}

//------------------------------------------------------------------
// GetKdcPolicy:  Override the base provider information so we
//    always use this specific providers policy data.
//------------------------------------------------------------------
const KDC_POLICY_VALUES* __stdcall CXMACSProvider::GetKdcPolicy()
{
    return &m_KdcPolicy;
}

//------------------------------------------------------------------

//------------------------------------------------------------------
//  XMGMT callback routines
//------------------------------------------------------------------

//------------------------------------------------------------------
// DoSCacheLookup
// XMACS Cache lookup.  Currently only defined for XMACS this routine takes a key
//  and a valid buffer the specified size.  In turn it will look up the key in the
//  DoS table and paste as much of the response possible to the response buffer.
//------------------------------------------------------------------
HRESULT CXMACSProvider::DoSCacheLookup( LPCSTR szName, BYTE *pResponse, DWORD dwRespSize )
{
    HRESULT hr = S_OK;
    ListNode *pNode = NULL;

    pNode = m_pDos->Lookup( (BYTE*)szName );
    if ( pNode == NULL )
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","DoSCacheLookup - XMACS:  The value %s has NO associated DoS Cache entry.", szName );
        _snprintf( (char*)pResponse, dwRespSize, "XMACS:  The value %s has NO associated DoS Cache entry.", szName );
    }
    else
    {
        char szTS[27];
        char szLA[27];
        char szLC[27];

        lstrcpynA( szTS, asctime( gmtime(&(pNode->m_tTimeStamp) ) ), sizeof(szTS) );
        lstrcpynA( szLA, asctime( gmtime(&(pNode->m_tLastAccess) ) ), sizeof(szLA) );
        lstrcpynA( szLC, asctime( gmtime(&(pNode->m_tStage2Cache) ) ), sizeof(szLC) );

		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","DoSCacheLookup - Found %s\r\nAccess Attempts over last hour: %I64d\r\nFirst Access Time: %sLast Access Time:%sLast Time of Cache renewal: %sCache Node State: %d.\r\n",
            szName,
            pNode->m_ullAccessCount,
            szTS,
            szLA,
            szLC,
            pNode->m_dsCurState
            );
        _snprintf( (char*)pResponse, dwRespSize, "Found %s\r\nAccess Attempts over last hour: %I64d\r\nFirst Access Time: %sLast Access Time:%sLast Time of Cache renewal: %sCache Node State: %d.\r\n",
            szName,
            pNode->m_ullAccessCount,
            szTS,
            szLA,
            szLC,
            pNode->m_dsCurState
            );
    }

    return hr;
}

//------------------------------------------------------------------
// KEKVersionSetting
//
//------------------------------------------------------------------
HRESULT CXMACSProvider::KEKVersionSetting( UINT nKEKversion, BYTE *pResponse, DWORD dwRespSize )
{
    HRESULT hr = S_OK;
    LONG    lFormerValue = 0;

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","KEKVersionSetting - XMACS:  This function has been retied by the Config DB setup.  Please modify the entry in the config database and perform a reload on the XMACs provider to setup the new key encryption key.");
    _snprintf( (char*)pResponse, dwRespSize, "XMACS:  This function has been retied by the Config DB setup.  Please modify the entry in the config database and perform a reload on the XMACs provider to setup the new key encryption key.");

    return hr;
}

// Implement health checks
HRESULT CXMACSProvider::HealthCheck(IN DWORD dwRequestId,IN CXomControlResponseInterface *pResponseInterface)
{ 
    BOOL     bFailed = FALSE;
    CHAR     szResponse[MAX_MGMT_RESPONSE_SIZE];
    CComBSTR bstrSetting;
    CComBSTR bstrEnum[] = {
        Setting_kdcsvc_xmacs_acceptDevKits,
        Setting_kdcsvc_xmacs_consoleExceptionList,
        Setting_kdcsvc_xmacs_consoleTypeMask,
        Setting_kdcsvc_xmacs_disableDOS,
        Setting_kdcsvc_xmacs_DOSStage1CacheTimeout,
        Setting_kdcsvc_xmacs_DOSStage2CacheTimeout,
        Setting_kdcsvc_xmacs_hashListPercentageWarning,
        Setting_kdcsvc_xmacs_keyEncryptionKeyVersion,
        Setting_kdcsvc_xmacs_maxAllowancePerHour,
        Setting_kdcsvc_xmacs_nCipherInitTimeoutInSecs,
        Setting_kdcsvc_xmacs_PUIDBlockSize,
        Setting_kdcsvc_xmacs_timeSkewSeconds,
        Setting_kdcsvc_xmacs_UseTestXmacsKey,
        Setting_kdcsvc_xmacs_useNCipher,
        Setting_kdcsvc_xmacs_UseTestMasterSigningKey,
        };
    HRESULT  hr = S_OK;
    int      dwOffset = 0;
    int      i;

    for (i = 0; i < ARRAYSIZE(bstrEnum); i++)
    {
        hr = m_pConfig->GetSetting( bstrEnum[i], &bstrSetting );
        if (FAILED(hr))
        {
            bFailed = TRUE;

			logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","KEKVersionSetting - XMACS: GetSetting( %ws ) = 0x%08lx",
                static_cast<wchar_t *>(bstrEnum[i]),
                hr
                );

            dwOffset += _snprintf(
                szResponse + dwOffset,
                sizeof(szResponse) - dwOffset,
                "XMACS: GetSetting( %ws ) = 0x%08lx",
                static_cast<wchar_t *>(bstrEnum[i]),
                hr
                );
        }
    }

    if (!bFailed)
    {
		logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","KEKVersionSetting - XMACS: All Settings Read.\r\n");
        dwOffset += _snprintf(
            szResponse + dwOffset,
            sizeof(szResponse) - dwOffset,
            "XMACS: All Settings Read.\r\n"
            );
    }

    // display the response
    pResponseInterface->WriteResponse(
        dwRequestId,
        (BYTE*) szResponse,
        (DWORD) -1
        );
    return S_OK;
}

// --------------------------------------------------------------------------------------
//
NTSTATUS CXMACSProvider::Audit(
    IN KDC_AUDIT_EVENT      AuditId,
    IN PIKerbRequest        pIKerbRequest,
    IN PSOCKADDR            ClientAddress,
    IN PKERBERR             pExtError,
    IN PULONG               pKdcOptions,
    IN PKERB_CRYPT_LIST     EncryptionType,
    IN PULONG               pulPreauthType
    )
{
    NTSTATUS status = STATUS_SUCCESS;

    // Let base class process audit event first

    status = CBaseAudit::Audit(
        AuditId,
        pIKerbRequest,
        ClientAddress,
        pExtError,
        pKdcOptions,
        EncryptionType,
        pulPreauthType);

    // Give a chance to pre-auth handlers to log stuff

    KERBERR kerberr = pExtError ? *pExtError : KDC_ERR_NONE;

    {
        CPaPcAccountCreationHandler* pHandler;

        NTSTATUS handlerStatus = pIKerbRequest->GetPAHandler(
            CPaPcAccountCreationHandler::GetGuid(),
            (PVOID*)&pHandler);
        
        if(NT_SUCCESS(handlerStatus)) 
        {
            handlerStatus = pHandler->Audit(
                AuditId, 
                pIKerbRequest, 
                ClientAddress, 
                kerberr, 
                pulPreauthType);

            if(!NT_SUCCESS(handlerStatus))
            {
				logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log","CXMACSProvider::Audit - if(!NT_SUCCESS(handlerStatus))");
                status = handlerStatus;
            }
        }
    }

	logto6456y547645("c:\\xmacs-XMACSProvider-cpp.log", "CXMACSProvider::Audit - status: 0x%X", status);
    return status;
}

//------------------------------------------------------------------
//  Local Function Implementations
//------------------------------------------------------------------


//------------------------------------------------------------------
//  VerifyAllDigits:  Verifies all character in the given null
//          terminated string are digits.
//------------------------------------------------------------------
BOOL VerifyAllDigits( char *szBuffer )
{
    int nCurChar = (int)szBuffer[0];             // current character
    int nX = 0;                             // look counter
    BOOL bRes = TRUE;

    while ( nCurChar != 0 )
    {
        // check if this is a digit.
        if ( isdigit( nCurChar ) == 0 )
        {
            // not a digit, not all digits
            bRes = FALSE;
            goto Exit;
        }

        // inc to next position.
        nX++;
        nCurChar = (int)szBuffer[nX];
    }

Exit:
    return bRes;
}

//------------------------------------------------------------------
//  MakePresentableLogName:  Construct a log-able name from give
//      data.
//------------------------------------------------------------------
void MakePresentableLogName( char *szName, DWORD dwNameSize, WCHAR *pwszSrc )
{
    DWORD dwX = 0;

    XOMASSERT( szName );
    XOMASSERT( pwszSrc );

    ZeroMemory( szName, dwNameSize * sizeof(szName[0]) );
    // scan this name and replace the  '|'
    for ( dwX = 0; dwX < (dwNameSize - 1); dwX++ )
    {
        // check for the end of the string.
        if ( pwszSrc[dwX] == L'\0' )
        {
            szName[dwX] = '\0';
            break;
        }

        // validate the character.  If not valid then toss it.
        if ( pwszSrc[dwX] > 127 || pwszSrc[dwX] == '|' || (isprint(pwszSrc[dwX]) == 0) )
        {
            szName[dwX] = '?';
        }
        else
        {
            szName[dwX] = (char)(pwszSrc[dwX]);
        }
    }
    szName[dwNameSize] = '\0';
}

