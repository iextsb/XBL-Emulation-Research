//-----------------------------------------------------------------------------
//  Microsoft (R) Xbox Diagnostics Server (XDS) (tm). 
//  Copyright (C) 2002. All rights reserved.
//
//  FILE: XdsMain.h
//
//  Interface for the main xds object (singleton)
//-----------------------------------------------------------------------------

#pragma once

//-----------------------------------------------------------------------------
//  Include
//-----------------------------------------------------------------------------
#include <ntservice.h>
#include <XAlloc.h>

#include "netstructs.h"
#include "snpool.h"

#include <atlbase.h>
#include <atlcom.h>
#include <atlctl.h>
#include <atlsafe.h>
#include <atlconv.h>

#include <sha.h>
#include <wincrypt.h>

using namespace ATL;

#import "CommonConfig.tlb" raw_interfaces_only, no_smart_pointers
using namespace XblConfig;

#import "XblHealthcheck.tlb" raw_interfaces_only, no_smart_pointers
using namespace XblHealthcheck;


#include <addref.h>
#include <ConfigListener.h>
#include <cutil.h>

//-----------------------------------------------------------------------------
//  Pre-Declared Classes
//-----------------------------------------------------------------------------
class CCompletionPort;
class CMgmtInterface;
class CNicMgr;
class CXdsCache;
class CXdsAction;
class CXDSConfigListener;

// ---------------------------------------------------------------------------------------
//  Doubly-linked list manipulation routines.  Implemented as macros
//  but logically these are procedures.
// ---------------------------------------------------------------------------------------

#define InitializeListHead(ListHead) (\
    (ListHead)->Flink = (ListHead)->Blink = (ListHead))
#define IsListEmpty(ListHead) \
    ((ListHead)->Flink == (ListHead))
#define RemoveHeadList(ListHead) \
    (ListHead)->Flink;\
    {RemoveEntryList((ListHead)->Flink)}
#define RemoveTailList(ListHead) \
    (ListHead)->Blink;\
    {RemoveEntryList((ListHead)->Blink)}
#define RemoveEntryList(Entry) {\
    PLIST_ENTRY _EX_Blink;\
    PLIST_ENTRY _EX_Flink;\
    _EX_Flink = (Entry)->Flink;\
    _EX_Blink = (Entry)->Blink;\
    _EX_Blink->Flink = _EX_Flink;\
    _EX_Flink->Blink = _EX_Blink;\
    }
#define InsertTailList(ListHead,Entry) {\
    PLIST_ENTRY _EX_Blink;\
    PLIST_ENTRY _EX_ListHead;\
    _EX_ListHead = (ListHead);\
    _EX_Blink = _EX_ListHead->Blink;\
    (Entry)->Flink = _EX_ListHead;\
    (Entry)->Blink = _EX_Blink;\
    _EX_Blink->Flink = (Entry);\
    _EX_ListHead->Blink = (Entry);\
    }
#define InsertHeadList(ListHead,Entry) {\
    PLIST_ENTRY _EX_Flink;\
    PLIST_ENTRY _EX_ListHead;\
    _EX_ListHead = (ListHead);\
    _EX_Flink = _EX_ListHead->Flink;\
    (Entry)->Flink = _EX_Flink;\
    (Entry)->Blink = _EX_ListHead;\
    _EX_Flink->Blink = (Entry);\
    _EX_ListHead->Flink = (Entry);\
    }

//-----------------------------------------------------------------------------
//  Global definitions
//-----------------------------------------------------------------------------

#define SYMMETRIC_KEY_LEN 16


//-----------------------------------------------------------------------------
//  types/structures
//-----------------------------------------------------------------------------
#define PACKET_DATA_OFFSET( pb ) ( ISIEEEHDR(pb) ? sizeof(CIeeeHdr) : sizeof(CEnetHdr) )

struct PacketNode
{
    LIST_ENTRY  m_Link;
    DWORD       m_dwRefCount;
    DWORD       m_dwNicId;
    DWORD       m_cData;

    BYTE        m_Data[ENET_DATA_MAXSIZE + sizeof(CIeeeHdr)];       

    FINLINE CEnetHdr*   GetEnetHdr()    { return ( (CEnetHdr*)(m_Data) ); }
    FINLINE CIeeeHdr*   GetIeeeHdr()    { return ( (CIeeeHdr*)(m_Data) ); }

    FINLINE CArpMsg*    GetArpMsg()     { return (CArpMsg*)(m_Data + ( PACKET_DATA_OFFSET( m_Data ) ) ); }

    FINLINE CIpHdr*     GetIPHdr()      { return (CIpHdr*)(m_Data + ( PACKET_DATA_OFFSET( m_Data ) ) ) ; }
    FINLINE CUdpHdr*    GetUDPHdr()     { return (CUdpHdr*)(m_Data + sizeof(CIpHdr) + ( PACKET_DATA_OFFSET( m_Data ) ) ); }
    FINLINE BYTE*       GetMsg()        { return (BYTE*)(m_Data + sizeof(CIpHdr) + sizeof(CUdpHdr) + ( PACKET_DATA_OFFSET( m_Data ) ) ); }
};

//-----------------------------------------------------------------------------
//  Global functions
//-----------------------------------------------------------------------------
extern unsigned int        StringToIp( char *szValue );
extern void                BinToHex( char *szString, DWORD dwStringSize, char *szHexString );
extern void                HexToBin( char *szHexString, DWORD dwStringSize, BYTE **ppBinData );
extern unsigned __int64    QwordFromHexStr(char *sz);
extern HRESULT             ConstructPath( char *szPath, DWORD cPath );

extern "C" UINT            tcpipxsum(UINT xsum, const void * buf, UINT buflen);


//-----------------------------------------------------------------------------
//  CXdsMain Interface
//-----------------------------------------------------------------------------

//-----------------------------------------------------------------------------
//  CXdsMain Interface
//-----------------------------------------------------------------------------
class CXdsMain : public CNTService
{
public:
    static CXdsMain*    GetInstance();
    static void         ReleaseInstance();

    // overrides:  Initializes the service.
    virtual HRESULT     InitService( DWORD dwArgc, LPWSTR *pszArgv );

    // overrides:  run the service.
    virtual HRESULT     RunService( BOOL *pfServiceRan );

    // VLan methods
    HRESULT             QueuePacket( PacketNode *pPacket );
    
    // figure out what to do with the packet
    HRESULT             ProcessPacket( PacketNode *pNode );

    // handler for reloading settings
    virtual HRESULT     Reload(struct ISettingChangeEventArgs * pEventArgs );
    
    // handler for reloading a specific setting
    virtual HRESULT     ReloadSetting( CComBSTR SettingChange, CComBSTR bsValueNew );

    // just in case someone needs to post to our completion port.
    CCompletionPort*    GetMasterCompletionPort() { return m_pCompletionPort; }

    // Action node methods
    CXdsAction*         GetAction();
    void                ReleaseAction( CXdsAction *pAction );

    // tells the xds its time to shutdown.
    void                Shutdown() { SetEvent( ShutdownEvent() ); }
    BOOL                IsComplete() { return m_bIsComplete; }

    CXdsCache*          GetCache() { return m_pCache; }

    // gets packet node memory from the pool.
    PacketNode*         GetPacketNode();
    void                ReleasePacketNode( PacketNode *pNode );
    
    // overrides
    void *operator      new(size_t len) { return XAlloc(len); }
    void operator       delete(void *pv) { XFree(pv); }

    // Handle all aspects of service installation
    virtual DWORD Install();

    // Handle all aspects of service uninstallation
    virtual DWORD Uninstall();
    
protected:
    CXdsMain(void);
    virtual ~CXdsMain(void);

    // main program 
    HRESULT             Start();
    HRESULT             Run();
    HRESULT             Term();

    // initialize xds mgmt callbacks
    void                InitializeCallbacks();

    HRESULT             InitializeActionNodes();
    HRESULT             CleanActionNodes();

    // used to keep track of packet nodes.
    void                AddRefPacketNode ( PacketNode *pNode );

    // load the config.
    HRESULT             LoadConfig();
    HRESULT             LoadNicConfig();


    // validate a reflection request.
    HRESULT             ValidateReflectionRequest( XDS_REFLECTION_REQUEST *pReq, DWORD cReq , DWORD dwReqIP );
    HRESULT             ValidateICMPRequest( XDS_ICMP_REQUEST *pReq, DWORD cReq, DWORD dwReqIP );
    HRESULT             ValidateLogRequest( XDS_LOG_REQUEST *pReq, DWORD cReq, DWORD dwReqIP );

    // construct certain packets.
    void                ConstructReflectionResponse( PacketNode *pNode , BYTE* pbytResp, DWORD *pcResp );
    void                ConstructICMPResponse( PacketNode* pPacket, BYTE* pbytResp, DWORD *pcResp );
    void                ConstructLogResponse( PacketNode* pPacket, BYTE* pbytResp, DWORD *pcResp );

    // tools to read from the config.
    DWORD GetDWORDSetting( CComBSTR bstrSettingName, DWORD dwDefault );
    void GetStringSetting( LPWSTR pch, DWORD cch, CComBSTR bstrSettingName, const WCHAR *c_wszDefault );
    void GetStringSetting( LPSTR pch, DWORD cch, CComBSTR bstrSettingName, const char *c_szDefault );


    // IP Cache methods
    HRESULT EventThrottle( DWORD dwIP );

    // calculate the SHAW1-HMAC( KSess, IP | TimeStamp )
    void SHA1HMAC( DWORD dwSrcIP, ULONGLONG qwTimeStamp,  BYTE *pDigest );

    
    // attributes
    CSNPool*            m_pPacketBuffer;
    DWORD               m_dwPacketBufferSize;
    DWORD               m_dwCacheSize;
    DWORD               m_dwCacheHashTableSize;
    DWORD               m_dwCacheLifetime;
    DWORD               m_dwNumOfThreads;
    DWORD               m_dwInfractionLimit;
    DWORD               m_dwPort;
    DWORD               m_dwICMPReplyAddr;
    DWORD               m_dwGatewayLookupInterval;
    DWORD               m_dwARPRetryInterval;
    DWORD               m_dwRetryEventThrottle;
    DWORD               m_dwSkewTimeInMilliSecs;
    BYTE                m_bTOS;    
    BYTE                m_bTTL;
    DWORD               m_dwMaxLogLength;
    DWORD               m_dwMinICMPRequestLength;
    DWORD               m_dwMinLogRequestLength;
    

    CSNPool*            m_pActionBag;

    // config properties
    DWORD               m_dwNumOfNics;
    
    // interface for mgmt stuff
    CMgmtInterface*     m_pMgmtInterface;

    // IP cache
    CXdsCache*          m_pCache;

    BYTE                m_abSessionKey[SYMMETRIC_KEY_LEN];

    // indicates whether the xds service is complete or not.
    BOOL                m_bIsComplete;

    HANDLE              m_hShutdown;                    // xds shutdown handle... fired when shutdown is complete.

    CCompletionPort*    m_pCompletionPort;              // the main completion port.

    CNicMgr*            m_pNicMgr;                      // object to manage Vlan Nics

    // config db interface for the XDS.
    CComPtr<IConfig>    m_pConfig;
    CXDSConfigListener* m_pConfigListener;

    CComPtr<IHealthInterop> m_pHealthInterop;

    BOOL                m_bUseArpThread;
    
private:
    static CXdsMain*    m_pInstance;
    static DWORD        m_dwRefCount;

    // recursive action node initializers/deleters
    void CreateActionNode( );
    void DeleteActionNode( );

};

//-----------------------------------------------------------------------------
// Listener Class for config event changes
//-----------------------------------------------------------------------------
class CXDSConfigListener : public CConfigListenerBase
{

    IMPLEMENT_REFCOUNT_COM

public:

    CXDSConfigListener()
    {
    }

    virtual ~CXDSConfigListener()
    { 
    }

    STDMETHODIMP QueryInterface( REFIID riid, void **ppObj )
    {
        HRESULT hr;

        if (ppObj == NULL)
        {
            return E_POINTER;
        }

        if (riid == IID_IUnknown)
        {
            *ppObj = (void*)(IUnknown*)this;
            AddRef();
            hr = S_OK;
        }
        else if (riid == _uuidof(IConfigListener))
        {
            *ppObj = (void*)(IConfigListener*)this;
            AddRef();
            hr = S_OK;
        }
        else
        {
            hr = E_NOINTERFACE;
        }
        return hr;
    }

    virtual HRESULT __stdcall SettingChange(
        /*[in]*/ struct ISettingChangeEventArgs * e
        );
};
