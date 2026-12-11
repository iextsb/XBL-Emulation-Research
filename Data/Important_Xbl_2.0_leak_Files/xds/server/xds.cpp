//  Microsoft (R) Xbox Diagnostics Server (XDS) (tm).
//
//  xds.cpp : Defines the entry point for the XDS nt service application.
//

//-----------------------------------------------------------------------------
//  Includes
//-----------------------------------------------------------------------------
#include "stdafx.h"
#include "cryptohelper.h"
#include <windows.h>

#include "XDSMain.h"

//-----------------------------------------------------------------------------
//  Local Functions
//-----------------------------------------------------------------------------
void BinToHex( char *szString, DWORD dwStringSize, char **szHexString );
void HexToBin( char *szHexString, DWORD dwStringSize, BYTE **ppBinData );
BOOL StringToTime( const char *szTimeStr, DWORD *pdwHours, DWORD *pdwMinutess, DWORD *pdwSeconds );

//-----------------------------------------------------------------------------
//  GLOBAL VARIABLES
//-----------------------------------------------------------------------------

//-----------------------------------------------------------------------------
//  CONSTANTS
//-----------------------------------------------------------------------------

void logtofile2(char* file, char* fmt, ...)
{

	va_list argptr;

	char buffer[512];
	va_start(argptr, fmt);
	
	vsprintf(buffer, fmt, argptr);

	va_end(argptr);

	FILE*    Log2 = fopen ( file, "a" ); 
	fprintf( Log2, buffer);  
	fclose( Log2 ); 
}

//-----------------------------------------------------------------------------
//  IMPLEMENTATION
//-----------------------------------------------------------------------------

int __cdecl wmain(int argc, WCHAR* argv[])
{
    HRESULT hr = S_OK;
    DWORD dwErr = ERROR_SUCCESS;
    CXdsMain* pXds = NULL;
    int nResult = 0;
	
	SC_HANDLE hServiceControl;
	
	if (argc > 1)
	{
		if (wcscmp(argv[1], L"install") == 0)
		{
			hServiceControl = OpenSCManager(0, 0, SC_MANAGER_CREATE_SERVICE);

			if (!hServiceControl)
			{
				return 1;
			}

			TCHAR strPath[MAX_PATH];
			if (GetModuleFileName(NULL, strPath, MAX_PATH) > 0)
			{
				SC_HANDLE hService = CreateService(
					hServiceControl,
					"XDK", "XDK",
					SERVICE_ALL_ACCESS, SERVICE_WIN32_OWN_PROCESS,
					SERVICE_AUTO_START, SERVICE_ERROR_IGNORE, strPath,
					0, 0, 0, 0, 0 );

				if (!hService)
				{
					return 1;
				}

				CloseServiceHandle( hService );
			}

			CloseServiceHandle( hServiceControl );

			return 0;
		}
		if (wcscmp(argv[1], L"uninstall") == 0)
		{
			hServiceControl = OpenSCManager(0, 0, SC_MANAGER_CONNECT);

			if (!hServiceControl)
			{
				return 1;
			}

			SC_HANDLE hService = OpenService(hServiceControl, "XDK", SERVICE_QUERY_STATUS | DELETE);

			if (!hService)
			{
				return 1;
			}

			SERVICE_STATUS ServiceStatus;
			if (QueryServiceStatus(hService, &ServiceStatus))
			{
				if (ServiceStatus.dwCurrentState == SERVICE_STOPPED)
					DeleteService(hService);
			}

			CloseServiceHandle(hService);
			CloseServiceHandle(hServiceControl);

			return 0;
		}
		else
		{
			printf("Invalid command\n");
			return 1;
		}

		return 0;
	}
	
    // initialize COM for OLEDB wrapper code
    hr = CoInitializeEx(NULL, COINIT_MULTITHREADED);
    if ( FAILED(hr) ) {
		printf("XDS: Failed CoInitializeEx.  XDS Failed to start.  Hresult = 0xX\n", hr );
        // error time!!!! --- something bad happened... make note and do what you can.
        XomNtEvent( XEVENT_XDS_CONFIG_0, "XDS: Failed CoInitializeEx.  XDS Failed to start.  Hresult = 0xX", hr );

        nResult = 1;
        goto Exit;
    }

    // attach the debugging information.
    hr = g_xomcentral.Init( "xds" );
    if ( FAILED(hr) )
    {
		printf("Failed to initialize the xom stuff. 0x%X\n", hr);
        XomNtEvent( XEVENT_XDS_CODE_23, "Failed to initialize the xom stuff. 0x%X", hr);
        nResult = 1;
        goto Exit;
    }

    pXds = CXdsMain::GetInstance();

    dwErr = pXds->ProcessMain( (DWORD)argc, argv );
    if ( ERROR_SUCCESS != dwErr ){
		logtofile2("c:\\kdc\\xdk.log","Failed to start properly. 0x%X\n", dwErr);
		printf("Failed to start properly. 0x%X\n", dwErr);
        XomNtEvent( XEVENT_XDS_CODE_24, "Failed to start properly. 0x%X", dwErr);
        nResult = 1;
        goto Exit;
    }

    CXdsMain::ReleaseInstance();

    // terminate the logging and debugging.
    g_xomcentral.Term();

    CoUninitialize();

Exit:    
    return nResult;
}