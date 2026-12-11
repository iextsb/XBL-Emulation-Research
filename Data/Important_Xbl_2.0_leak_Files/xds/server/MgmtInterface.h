//-----------------------------------------------------------------------------
//  Microsoft (R) Xbox Diagnostics Server (XDS) (tm). 
//  Copyright (C) 2002. All rights reserved.
//
//  FILE: MgmtInterface.h
//
//  Interface MgmtInterface Implementation.
//-----------------------------------------------------------------------------

#pragma once
 

//-----------------------------------------------------------------------------
// Includes
//-----------------------------------------------------------------------------

//-----------------------------------------------------------------------------
// Pre-Declarations
//-----------------------------------------------------------------------------
class CXdsMain;
class CXMgmtControlCallback;
class CMgmtInterface;


//-----------------------------------------------------------------------------
// Types/Structures
//-----------------------------------------------------------------------------
typedef HRESULT (*MgmtCmdHandler)(
    IN LPVOID lpCmdData,
    IN CMgmtInterface *pMgmtInf,
    IN DWORD dwRequestId,
    IN CXomControlResponseInterface *pResponseInterface,
    IN DWORD argc,
    IN LPCSTR argv[]
    );

typedef struct _XomMgmtCmd {
    char*           szCmdName;
    DWORD           dwCmdNameLen;
    MgmtCmdHandler  pfnCmdProc;
    char*           szCmdHelp;
    LPVOID          lpData;
} XomMgmtCmd;

//-----------------------------------------------------------------------------
// CMgmtInterface
//-----------------------------------------------------------------------------

class CMgmtInterface
{
public:
    CMgmtInterface( );
    virtual ~CMgmtInterface(void);

    // call before using.
    HRESULT Initialize( DWORD dwNumOfCmds );

    // sycn TCPIP XMGMT connection to specified address.
    HRESULT SendRequest( char *szSG, LPCSTR lpszRequest, char* szResponse, DWORD dwResponseBufferSize, DWORD *pdwBytesRecv, HRESULT *pHr );

    HRESULT RegisterCommand( XomMgmtCmd newCmd );

    DWORD   GetNumberOfRegisteredCommands() { return m_dwNumRegCmds; }

    friend CXMgmtControlCallback;

    static HRESULT MgmtCmdHelp(    
                                IN LPVOID lpCmdData,
                                IN CMgmtInterface *pMgmtInf,
                                IN DWORD dwRequestId,
                                IN CXomControlResponseInterface *pResponseInterface,
                                IN DWORD argc,
                                IN LPCSTR argv[] );

    static HRESULT MgmtCmdQueryIP(    
                                IN LPVOID lpCmdData,
                                IN CMgmtInterface *pMgmtInf,
                                IN DWORD dwRequestId,
                                IN CXomControlResponseInterface *pResponseInterface,
                                IN DWORD argc,
                                IN LPCSTR argv[] );

    static HRESULT MgmtCmdClearCache(    
                                IN LPVOID lpCmdData,
                                IN CMgmtInterface *pMgmtInf,
                                IN DWORD dwRequestId,
                                IN CXomControlResponseInterface *pResponseInterface,
                                IN DWORD argc,
                                IN LPCSTR argv[] );

    static HRESULT MgmtCmdUnBanIP(    
                                IN LPVOID lpCmdData,
                                IN CMgmtInterface *pMgmtInf,
                                IN DWORD dwRequestId,
                                IN CXomControlResponseInterface *pResponseInterface,
                                IN DWORD argc,
                                IN LPCSTR argv[] );

    static HRESULT MgmtCmdForceGatewayLookup(    
                                IN LPVOID lpCmdData,
                                IN CMgmtInterface *pMgmtInf,
                                IN DWORD dwRequestId,
                                IN CXomControlResponseInterface *pResponseInterface,
                                IN DWORD argc,
                                IN LPCSTR argv[] );

    // overrides
    void *operator new(size_t len) { return XAlloc(len); }
    void operator delete(void *pv) { XFree(pv); }
   

protected:
    CXMgmtControlCallback* m_pMgmtHandler;

    XomMgmtCmd *m_pCmdList;
    DWORD m_dwMaxCmds;
    DWORD m_dwNumRegCmds;    
    
};

