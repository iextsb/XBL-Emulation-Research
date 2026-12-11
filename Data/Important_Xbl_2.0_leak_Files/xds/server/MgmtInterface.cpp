//-----------------------------------------------------------------------------
//  Microsoft (R) Xbox Diagnostics Server (XDS) (tm). 
//  Copyright (C) 2002. All rights reserved.
//
//  FILE: MgmtInterface.cpp
//
//  Implementation of the mgmt interface.
//-----------------------------------------------------------------------------

//-----------------------------------------------------------------------------
//  Include
//-----------------------------------------------------------------------------
#include "StdAfx.h"
#include "MgmtInterface.h"

#include "XdsMain.h"
#include "XdsCache.h"
#include "NicMgr.h"

#include <xmgmt.h>
#include <XAlloc.h>
#include <Time.h>
#include <addref.h>

//-----------------------------------------------------------------------------
//  Debugging Areas
//-----------------------------------------------------------------------------
XomDefineArea(XMGMT);

//-----------------------------------------------------------------------------
//  Definitions
//-----------------------------------------------------------------------------
#define MAX_MGMT_RESPONSE_SIZE          256

//-----------------------------------------------------------------------------
//  Constant
//-----------------------------------------------------------------------------
const DWORD c_dwDefaultQueueSize        = 400;
const DWORD c_dwDefaultMaxFileSize      = 200000;

//-----------------------------------------------------------------------------
//  Local Function Declaration
//-----------------------------------------------------------------------------
BOOL                StringToTime( const char *szTimeStr, DWORD *pdwHours, DWORD *pdwMinutes, DWORD *pdwSeconds );
void                StringToLowerCase( char *szResult, char *szSrc, DWORD dwSrcSize );


//-----------------------------------------------------------------------------
// CXMgmtControlCallback provides mgmt interface for XDS service
//-----------------------------------------------------------------------------
class CXMgmtControlCallback : public CXomControlCallback
{
    IMPLEMENT_REFCOUNT_COM;

    CXMgmtControlCallback(CMgmtInterface *pMI) :
        CXomControlCallback(),
        m_pMgmtInterface(pMI)
    {
    }

    virtual ~CXMgmtControlCallback()
    {
    }

    virtual HRESULT OnControlRequest(
        LPCSTR pszRequest,
        DWORD dwRequestId,
        CXomControlResponseInterface* pResponseInterface );
    
 protected:
    HRESULT ParseArgList(
        IN  LPCSTR pszRequest,
        OUT DWORD *pdwArgc,
        OUT LPCSTR **ppArgv );
    
    CMgmtInterface* m_pMgmtInterface;
    
};


//-----------------------------------------------------------------------------
//  CMgmtInterface Implementation
//-----------------------------------------------------------------------------
CMgmtInterface::CMgmtInterface()
{
    m_dwNumRegCmds = 0;
    m_dwMaxCmds    = 0;
    m_pCmdList     = NULL;
}

CMgmtInterface::~CMgmtInterface(void)
{
    DWORD dwX = 0;

    if ( m_pCmdList )
    {        
        delete[] m_pCmdList;
    }

    m_dwNumRegCmds = 0;
    m_dwMaxCmds    = 0;
    m_pCmdList     = NULL;
}

//-----------------------------------------------------------------------------
//  Initialize:  Creates the node bag.
//-----------------------------------------------------------------------------
HRESULT CMgmtInterface::Initialize( DWORD dwNumOfCmds )
{
    HRESULT hr = S_OK;

    
    XomTrace( XMGMT, L_NORMAL, "CMgmtInterface::Initialize:  Initializing MGMT Interface.");

    // install the mgmt command handler
    m_pMgmtHandler = new CXMgmtControlCallback(this);
    if ( NULL == m_pMgmtHandler )
    {
        // not enough memory to create a mgmt control callback object.
        XomNtEvent( XEVENT_XDS_CODE_0, "CMgmtInterface::Initialize:  Failed to attain memory for the mgmt control callback handler.   Modify the configuration or add more phyical memory to this machine.");
        XomTrace( XMGMT, L_ERROR, "CMgmtInterface::Initialize:  Failed to attain memory for the mgmt control callback handler.   Modify the configuration or add more phyical memory to this machine.");
            
        hr = E_OUTOFMEMORY;
        goto Exit;
    }

    XomTrace( XMGMT, L_NORMAL, "CMgmtInterface::Initialize:  Registering mgmt control handler.");
    g_xomcentral.RegisterControlCallback(m_pMgmtHandler);

    m_dwMaxCmds = dwNumOfCmds;
    m_pCmdList = new XomMgmtCmd[dwNumOfCmds];
    m_dwNumRegCmds = 0;
    
Exit:    
    XomTrace( XMGMT, L_LOW, "CMgmtInterface::Initialize:  Complete with result = 0x%X.", hr);
    return hr;
}

//-----------------------------------------------------------------------------
//  RegisterCommand:  Registers a callback command with the interface..
//-----------------------------------------------------------------------------
HRESULT CMgmtInterface::RegisterCommand( XomMgmtCmd newCmd )
{
    HRESULT hr = S_OK;
    XOMASSERT( m_dwNumRegCmds < m_dwMaxCmds );

    // copy information into structure.
    if ( newCmd.szCmdName == NULL )
    {
        // the send request failed.
        XomTrace( XMGMT, L_ERROR, "CMgmtInterface::RegisterCommand:  Registering command must have a name.");
        XOMASSERT( FALSE );        
    }
    
    m_pCmdList[m_dwNumRegCmds].szCmdName = newCmd.szCmdName;
    m_pCmdList[m_dwNumRegCmds].dwCmdNameLen= newCmd.dwCmdNameLen;
    
    // copy pointer values
    m_pCmdList[m_dwNumRegCmds].lpData = newCmd.lpData;
    m_pCmdList[m_dwNumRegCmds].pfnCmdProc = newCmd.pfnCmdProc;

    // copy the help name
    m_pCmdList[m_dwNumRegCmds].szCmdHelp = newCmd.szCmdHelp;
    
    // increase the number of register commands.
    m_dwNumRegCmds++;
    
    return hr;
}


//------------------------------------------------------------------------------
//  MgmtCmdHelp:  help command.  Displays commands
//------------------------------------------------------------------------------
HRESULT CMgmtInterface::MgmtCmdHelp(    
                                IN LPVOID lpCmdData,
                                IN CMgmtInterface *pMgmtInf,
                                IN DWORD dwRequestId,
                                IN CXomControlResponseInterface *pResponseInterface,
                                IN DWORD argc,
                                IN LPCSTR argv[] )
{
    HRESULT hr = S_OK;

    CHAR szHelpText[MAX_MGMT_RESPONSE_SIZE];
    
    _snprintf(szHelpText, MAX_MGMT_RESPONSE_SIZE-1,
              "XMGMT commands: \n"
              );
    pResponseInterface->WriteResponse(dwRequestId, (BYTE*) szHelpText, (DWORD)-1);

    for (DWORD i=0; i < pMgmtInf->GetNumberOfRegisteredCommands(); i++)
    {
        // don't print help for the help command
        if ( 0 == _strnicmp(pMgmtInf->m_pCmdList[i].szCmdName, argv[0], pMgmtInf->m_pCmdList[i].dwCmdNameLen) )
        {
            continue;
        }
            
        if ( NULL == pMgmtInf->m_pCmdList[i].szCmdHelp )
        {
            _snprintf(szHelpText, MAX_MGMT_RESPONSE_SIZE-1,
                      "  %s\r\n",
                      pMgmtInf->m_pCmdList[i].szCmdName);
        }
        else
        {
            _snprintf(szHelpText, MAX_MGMT_RESPONSE_SIZE-1,
                      "  %s %s\r\n",
                      pMgmtInf->m_pCmdList[i].szCmdName,
                      pMgmtInf->m_pCmdList[i].szCmdHelp);
        }
        
        pResponseInterface->WriteResponse(dwRequestId, (BYTE*) szHelpText, (DWORD)-1);
    }
    
    // perform the response

    return hr;
}

 
//------------------------------------------------------------------------------
//  MgmtCmdQueryIP:  tells the program to set up a new interface.
//------------------------------------------------------------------------------
HRESULT CMgmtInterface::MgmtCmdQueryIP(    
                                IN LPVOID lpCmdData,
                                IN CMgmtInterface *pMgmtInf,
                                IN DWORD dwRequestId,
                                IN CXomControlResponseInterface *pResponseInterface,
                                IN DWORD argc,
                                IN LPCSTR argv[] )
{
    HRESULT hr = S_OK;
    char szResp[128] = {0};                         // response buffer.
    DWORD dwIPAddr = 0;
    CXdsMain *pXds = CXdsMain::GetInstance();

    XOMASSERT( pXds );
    XOMASSERT( pXds->GetCache() );
    
    // ensure we have enough args.
    if ( argc < 2 )
    {
        _snprintf( szResp, sizeof(szResp), "Usage:  QueryIP <ipaddr>   (ie. ipaddr = 157.56.12.113 )" );
        pResponseInterface->WriteResponse( dwRequestId, (BYTE*) szResp, sizeof(szResp) );
        goto Exit;
    }

    // get the IP addr in DWORD
    dwIPAddr = StringToIp( (char*)argv[1] );
        
    // get the Cache
    if ( pXds->GetCache()->Find( dwIPAddr ) )
    {
        _snprintf( szResp, sizeof(szResp), "QueryIP:  IP %s was found in cache table.  KEY = 0x%X", argv[1], dwIPAddr );        
    } 
    else
    {
        _snprintf( szResp, sizeof(szResp), "QueryIP:  IP %s is NOT currently in the Cache table or has expired.  KEY = 0x%X", argv[1], dwIPAddr );        
    }

    // output the result.
    pResponseInterface->WriteResponse( dwRequestId, (BYTE*) szResp, sizeof(szResp) );

Exit:
    CXdsMain::ReleaseInstance();
    return hr;
}


//------------------------------------------------------------------------------
//  MgmtCmdClearCache:  tells the program to set up a new interface.
//------------------------------------------------------------------------------
HRESULT CMgmtInterface::MgmtCmdClearCache(    
                                IN LPVOID lpCmdData,
                                IN CMgmtInterface *pMgmtInf,
                                IN DWORD dwRequestId,
                                IN CXomControlResponseInterface *pResponseInterface,
                                IN DWORD argc,
                                IN LPCSTR argv[] )
{
    HRESULT hr = S_OK;
    char szResp[128] = {0};                         // response buffer.
    DWORD dwIPAddr = 0;
    CXdsMain *pXds = CXdsMain::GetInstance();

    XOMASSERT( pXds );
    XOMASSERT( pXds->GetCache() );
            
    // get the Cache
    hr = pXds->GetCache()->ReInit();
    _snprintf( szResp, sizeof(szResp), "ClearCache:  Completed with RESULT = 0x%X", hr );        
 
    // output the result.
    pResponseInterface->WriteResponse( dwRequestId, (BYTE*) szResp, sizeof(szResp) );

    CXdsMain::ReleaseInstance();
    return hr;
}


//------------------------------------------------------------------------------
//  MgmtCmdUnBanIP:  tells the program to set up a new interface.
//------------------------------------------------------------------------------
HRESULT CMgmtInterface::MgmtCmdUnBanIP(    
                                IN LPVOID lpCmdData,
                                IN CMgmtInterface *pMgmtInf,
                                IN DWORD dwRequestId,
                                IN CXomControlResponseInterface *pResponseInterface,
                                IN DWORD argc,
                                IN LPCSTR argv[] )
{
    HRESULT hr = S_OK;
    char szResp[128] = {0};                         // response buffer.
    DWORD dwIPAddr = 0;
    CXdsMain *pXds = CXdsMain::GetInstance();

    XOMASSERT( pXds );
    XOMASSERT( pXds->GetCache() );
    
    // ensure we have enough args.
    if ( argc < 2 )
    {
        _snprintf( szResp, sizeof(szResp), "Usage:  UnBanIP <ipaddr>   (ie. ipaddr = 157.56.12.113 )" );
        pResponseInterface->WriteResponse( dwRequestId, (BYTE*) szResp, sizeof(szResp) );
        goto Exit;
    }

    // get the IP addr in DWORD
    dwIPAddr = StringToIp( (char*)argv[1] );
        
    // get the Cache
    if ( pXds->GetCache()->Remove( dwIPAddr ) )
    {
        _snprintf( szResp, sizeof(szResp), "UnBanIP:  IP %s was found and unbanned.  KEY = 0x%X", argv[1], dwIPAddr );        
    } 
    else
    {
        _snprintf( szResp, sizeof(szResp), "UnBanIP:  IP %s is NOT currently in the cache table.  No unbanning could take place.  KEY = 0x%X", argv[1], dwIPAddr );        
    }

    // output the result.
    pResponseInterface->WriteResponse( dwRequestId, (BYTE*) szResp, sizeof(szResp) );

Exit:
    CXdsMain::ReleaseInstance();
    return hr;
}


//------------------------------------------------------------------------------
//  MgmtCmdClearCache:  tells the program to set up a new interface.
//------------------------------------------------------------------------------
HRESULT CMgmtInterface::MgmtCmdForceGatewayLookup(    
                                IN LPVOID lpCmdData,
                                IN CMgmtInterface *pMgmtInf,
                                IN DWORD dwRequestId,
                                IN CXomControlResponseInterface *pResponseInterface,
                                IN DWORD argc,
                                IN LPCSTR argv[] )
{
    HRESULT hr = S_OK;
    char szResp[128] = {0};                         // response buffer.
    DWORD dwIPAddr = 0;
    CNicMgr* pNicMgr = CNicMgr::GetInstance();

    XOMASSERT( pNicMgr );

    // ensure we have enough args.
    if ( argc < 2 )
    {
        _snprintf( szResp, sizeof(szResp), "Usage:  ForceGatewayLookup <Nic Id>   (ie. Nic Id = 0 )" );
        pResponseInterface->WriteResponse( dwRequestId, (BYTE*) szResp, sizeof(szResp) );
        goto Exit;
    }

            
    // get the Cache
    hr = pNicMgr->SignalARPLookup( atoi(argv[1]) );
    if ( FAILED(hr) )
    {
        _snprintf( szResp, sizeof(szResp), "ForceGatewayLookup:  Failed with RESULT = 0x%X", hr );        
    }
    else
    {
        _snprintf( szResp, sizeof(szResp), "ForceGatewayLookup:  ARP thread signalled for %d.  Completed with RESULT = 0x%X", atoi(argv[1]), hr );        
    }
 
    // output the result.
    pResponseInterface->WriteResponse( dwRequestId, (BYTE*) szResp, sizeof(szResp) );

Exit:
    CNicMgr::ReleaseInstance();
    return hr;
    
}


//------------------------------------------------------------------------------
//  CXMgmtControlCallback Implementation.
//------------------------------------------------------------------------------


//------------------------------------------------------------------------------
//  ParseArgList:  Parses the arguements and calls the correct register function.
//     Code from BaseProvider.cpp
//------------------------------------------------------------------------------
HRESULT CXMgmtControlCallback::ParseArgList(
    IN  LPCSTR pszRequest,
    OUT DWORD *pdwArgc,
    OUT LPCSTR **ppArgv
    )
{
    HRESULT hr = S_OK;
    DWORD dwArgc = 0;
    LPCSTR *pArgv = NULL;

    if ( NULL == pdwArgc || NULL == ppArgv )
    {
        return E_INVALIDARG;
    }
    
    // initialize return params
    *pdwArgc = 0;
    *ppArgv = NULL;
    
    // parse the request into separate arguments
    DWORD dwCmdTextSize = strlen(pszRequest) + 1;
    LPSTR pszCmdText = (LPSTR)XAlloc(dwCmdTextSize);
    if ( NULL == pszCmdText )
    {
        XomNtEvent(XEVENT_XDS_CODE_1, "CXMgmtControlCallback::ParseArgList: Failed to allocate %d bytes.", strlen(pszRequest));
        XomTrace(XMGMT, L_ERROR, "CXMgmtControlCallback::ParseArgList: Failed to allocate %d bytes.",  strlen(pszRequest));
        
        hr = E_OUTOFMEMORY;
        goto Exit;
    }
    ZeroMemory(pszCmdText, dwCmdTextSize);
    
    // get rid of leading, trailing, and extra whitespace
    LPCSTR src = pszRequest;
    LPSTR dst = pszCmdText;

    // advance past any leading whitespace
    while ( *src && isspace(*src) )
        src++;

    // copy cmd string eliminating any extra whitespace and putting NUL chars
    // between the arguments
    while ( *src )
    {
        if ( '"' == *src )
        {
            src++;
            while ( *src && '"' != *src )
            {
                *dst++ = *src++;
            }
            
            if ( '"' != *src )
            {
                hr = E_INVALIDARG;
                goto Exit;
            }
            
            // skip any whitespace after the "
            while ( isspace(*++src) )
                ;
            
            *dst++ = '\0';
            dwArgc++;
            continue;
        }

        *dst = *src;

        if ( isspace(*src) )
        {
            *dst = '\0';
            dwArgc++;
            src++;
            while ( *src && isspace(*src) )
            {
                src++;
            }
        }
        else
        {
            src++;
        }
        dst++;
    }

    // if the last character copied wasn't whitespace, increment arg count
    if ( src > pszRequest && !isspace(*(src-1)) && '"' != *(src-1) )
    {
        dwArgc++;
    }
    
    // remove any trailing spaces
    dst = pszCmdText + strlen(pszCmdText) - 1;
    while (*dst && isspace(*dst))
    {
        dst--;
    }

    // allocate and assign the argument list
    if ( dwArgc > 0 )
    {
        DWORD dwSize = dwArgc * sizeof(pArgv[0]);
        DWORD i = 0;
        DWORD j = 0;
        LPCSTR pArg = NULL;
        
        pArgv = (LPCSTR*)XAlloc(dwSize);
        if ( NULL == pArgv )
        {
            XomNtEvent(XEVENT_XDS_CODE_2, "CXMgmtControlCallback::ParseArgList: failed to allocate %d bytes.", dwSize);
            XomTrace(XMGMT, L_ERROR, "CXMgmtControlCallback::ParseArgList: failed to allocate %d bytes.", dwSize);

            hr = E_OUTOFMEMORY;
            goto Exit;
        }
        ZeroMemory(pArgv, dwSize);

        pArg = pszCmdText;
        for ( i=0; i < dwArgc; i++ )
        {
            pArgv[i] = pArg;
            pArg = pArg + strlen(pArg) + 1;
        }
    }

    if ( !FAILED(hr) )
    {
        *pdwArgc = dwArgc;
        *ppArgv = pArgv;
    }

Exit:
    return hr;
}


//------------------------------------------------------------------------------
//  OnControlRequest:  Called when cmd received through XMGMT stuff.
//     Code from BaseProvider.cpp
//------------------------------------------------------------------------------
HRESULT CXMgmtControlCallback::OnControlRequest(
    IN  LPCSTR pszRequest,
    IN  DWORD dwRequestId,
    IN  CXomControlResponseInterface* pResponseInterface
    )
{
    HRESULT hr = S_OK;
    DWORD dwArgc = 0;
    LPCSTR *pArgv = NULL;
    DWORD i = 0;

    XOMASSERT( m_pMgmtInterface != NULL );

    hr = ParseArgList(pszRequest, &dwArgc, &pArgv);
    if ( FAILED(hr) )
    {
        CHAR szResponse[MAX_MGMT_RESPONSE_SIZE];
        _snprintf(szResponse, MAX_MGMT_RESPONSE_SIZE-1, "CXMgmtControlCallback::OnControlRequest: failed with hr = 0x%08X.\r\n", hr);
        pResponseInterface->WriteResponse(dwRequestId, (BYTE*) szResponse, (DWORD)-1);
    }
    
    for ( i=0; i < m_pMgmtInterface->GetNumberOfRegisteredCommands(); i++ )
    {
        if ( 0 == _strnicmp(pszRequest, m_pMgmtInterface->m_pCmdList[i].szCmdName, m_pMgmtInterface->m_pCmdList[i].dwCmdNameLen) )
        {
            hr = (*(m_pMgmtInterface->m_pCmdList[i].pfnCmdProc))(
                    m_pMgmtInterface->m_pCmdList[i].lpData,
                    m_pMgmtInterface,
                    dwRequestId,
                    pResponseInterface,
                    dwArgc,
                    pArgv
                    );

            
            if ( FAILED(hr) )
            {
                CHAR szResponse[MAX_MGMT_RESPONSE_SIZE];
                _snprintf(szResponse, MAX_MGMT_RESPONSE_SIZE-1, "%s: failed with hr = 0x%08X.\r\n", m_pMgmtInterface->m_pCmdList[i].szCmdName, hr);
                pResponseInterface->WriteResponse(dwRequestId, (BYTE*) szResponse, (DWORD)-1);
            }
            
            break;
        }
    }

    if ( pArgv )
    {
        if ( pArgv[0] )
        {
            XFree((LPVOID)pArgv[0]);
            pArgv[0] = NULL;
        }
        
        XFree((LPVOID)pArgv);
        pArgv = 0;
        dwArgc = 0;
    }
    
    return hr;
}


//------------------------------------------------------------------------------
//  Local Function Implementation
//------------------------------------------------------------------------------
 
//------------------------------------------------------------------
//  StringToTime:  Basic breakdown of an hours, minutes seconds
//          string into a value for hours, minutes and seconds.
//          FORMAT:  All seconds values are followed by s
//                   All minute values are followed by m
//                   All hour values are followed by h
//          Returns fales for invalid params.
//------------------------------------------------------------------
BOOL StringToTime( const char *szTimeStr, DWORD *pdwHours, DWORD *pdwMinutes, DWORD *pdwSeconds )
{
    int nStrSize = 0;
    BOOL bRes = TRUE;                                   // result value.
    int nCurValSize = 0;
    char *szPos = NULL;
    char *szStart = NULL;

    // ensure values.
    if ( szTimeStr == NULL || 
         pdwHours == NULL  || 
         pdwMinutes == NULL || 
         pdwSeconds == NULL )
    {
        bRes = FALSE;
        goto CleanUp;
    }

    // get the size of the time string.
    nStrSize = (int)strlen( szTimeStr );

    // set up values for scan
    szPos = (char*)szTimeStr;
    szStart = szPos;
    nCurValSize = 0;
    *pdwHours = 0;
    *pdwMinutes = 0;
    *pdwSeconds = 0;

    // scan the string and get what we want
    while ( *szPos != '\0' )
    {        
        if ( *szPos >= '0' && *szPos <= '9'  )
        {
            nCurValSize++;
        }
        else if ( nCurValSize > 0 && ( *szPos == 's' || *szPos == 'S' ) )
        {
            *szPos = '\0';
            *pdwSeconds = atoi(szStart);
            *szPos = 's';
            nCurValSize = 0;
            szStart = szPos;
            szStart++;
        }
        else if ( nCurValSize > 0 && ( *szPos == 'h' || *szPos == 'H' ) )
        {
            *szPos = '\0';
            *pdwHours = atoi(szStart);
            *szPos = 'h';
            nCurValSize = 0;
            szStart = szPos;
            szStart++;
        }
        else if ( nCurValSize > 0 && ( *szPos == 'm' || *szPos == 'M' ) )
        {
            *szPos = '\0';
            *pdwMinutes = atoi(szStart);
            *szPos = 'm';
            nCurValSize = 0;
            szStart = szPos;
            szStart++;
        }
        else
        {
            // I don't know what's in this buffer... just keep moving.
            szStart = szPos;
            szStart++;
            nCurValSize = 0;
        }
        szPos++;
    }

    // we got some value but we dont' know what  ... assume it means seconds.
    if ( nCurValSize > 0 )
    {
        *pdwSeconds = atoi(szStart);
    }

CleanUp:
    return bRes;

}

//------------------------------------------------------------------
// StringToLowerCase: Change string to lower case.
//------------------------------------------------------------------
void StringToLowerCase( char *szResult, char *szSrc, DWORD dwSrcSize )
{
    DWORD dwX = 0;
    XOMASSERT( szResult != NULL );
    XOMASSERT( szSrc != NULL );

    // for each element in szSrc
    for ( dwX = 0; dwX < dwSrcSize; dwX++ )
    {
        szResult[dwX] = (char)tolower((int)szSrc[dwX]);
    }    
}

