//-----------------------------------------------------------------------------
//  Microsoft (R) Xbox Diagnostics Server (XDS) (tm). 
//  Copyright (C) 2002. All rights reserved.
//
//  FILE: NicMgr.h
//
//  Interface NicMgr wrapper Implementation.
//-----------------------------------------------------------------------------

#pragma once

//-----------------------------------------------------------------------------
// Includes
//-----------------------------------------------------------------------------
#include <XAlloc.h>
#include "netstructs.h"
#include "xlocks.h"
#include "xdsmain.h"

//-----------------------------------------------------------------------------
// Constants
//-----------------------------------------------------------------------------
const int NICMGR_RECV_BUFFER_LEN = 10240;               // Size of recv buffer (multiple packets can be recv'd at one

const int NICMGR_XMIT_MAX_PARALLELIO = 10000;

//-----------------------------------------------------------------------------
// Pre-declarations
//-----------------------------------------------------------------------------
class CServerSocket;

//-----------------------------------------------------------------------------
// Structs/Types
//-----------------------------------------------------------------------------
   
struct NicMgrNode
{
    // Type of IO operation 
    enum IO_TYPE
    {
        IO_RECV = 1,
        IO_XMIT = 2
    };

    DECLSPEC_ALIGN(16) struct XDS_OVERLAPPED
    {
        CListEntry      leLookAside;    // list-entry lookaside free list
        OVERLAPPED      _o;
        IO_TYPE         _ioType;
        NicMgrNode*     _pNicMgrNode;
        BYTE            _buffer[NICMGR_RECV_BUFFER_LEN];

        // Reset _overlapped field without touching the event 
        void Reset()
        {
            // Clears everything, even the event
            ZeroMemory(&_o, sizeof(_o));
        }
    };

    XDS_OVERLAPPED      _recvOverlapped;

    DWORD               _dwId;
    HANDLE              _hRawNic;
    DWORD               _dwIP;    
    CEnetAddr           _eaReal;
    CEnetAddr           _eaVirtual;
    DWORD               _dwDefaultGatewayIP;
    CEnetAddr           _eaDefaultGatewayEnetAddr;        
    DWORD               _dwPort;

    DWORD               _dwPollTime;                    // poll time in seconds to fire ARP requests.
    DWORD               _dwRetryInterval;               // retry sending arp requests till we get a response.
    DWORD               _dwRetryEventThrottle;          // number of ARP/Recv retries till event fires.

    // ARP thread variables.
    HANDLE              _hARPThread;                    // handle to the ARP thread
    HANDLE              _hARPThreadWakeUp;              // waiting event for ARP activity
    HANDLE              _hARPThreadReponseWait;         // waiting event for ARP replies
    BOOL                _bEndARPThread;                 // ARP thread life indicator
    DWORD               _dwARPThreadId;                 // id of the ARP thread
    CRITICAL_SECTION    _csGatewayEnetAddr;             // critical section to protect enet addr

    // receiver retry thread
    HANDLE              _hRecvThread;                   // handle to the Receiver retry thread
    HANDLE              _hRecvRetry;                    // waiting event for the receiver retry
    BOOL                _bEndRecvThread;                // ARP thread life indicator
    DWORD               _dwRetryWait;                   // amount of time to wait before retry.
    DWORD               _dwRecvThreadId;                // id of the ARP thread
};

//-----------------------------------------------------------------------------
// CNicMgr
//-----------------------------------------------------------------------------

DECLSPEC_ALIGN(16) class CNicMgr
{
public:
    static void *       operator new(size_t size);
    static void         operator delete(void *p, size_t size);

    static CNicMgr*     GetInstance();    
    static void         ReleaseInstance();

    // call before using.
    HRESULT             Initialize( DWORD dwNumOfNics, BOOL bUseArpThread );

    // cleans up implementation.
    HRESULT             Terminate( );

    HRESULT             TerminateThreads();

    // adds NICS for WTNicMgr to attach too.
    HRESULT             Add(    CEnetAddr eaMacAddr, 
                                DWORD dwIP, 
                                DWORD dwDefaultGatewayIP,
                                DWORD dwPollTimeInMilliSecs, 
                                DWORD dwRetryIntervalInMilliSecs, 
                                DWORD dwRetryEventPerRequest,
                                DWORD dwPort,
                                DWORD *pdwId );

    HRESULT             ModifyPollTime( DWORD dwId, DWORD dwPollTimeInMilliSecs );
    HRESULT             ModifyRetryInterval( DWORD dwId, DWORD dwRetryIntervalInMilliSecs );
    HRESULT             ModifyEventThrottle( DWORD dwId, DWORD dwRetryEventPerRequest );

    HRESULT             ManageARP( PacketNode* pPacket );
    BOOL                IsPacketForMe( PacketNode* pPacket );

    HRESULT             Transmit( DWORD dwNicId, BYTE *pPacket, DWORD cPacket );
    
    DWORD               GetNumOfNics() { return m_cNicsCreated; }

    DWORD               GetIpAddr( DWORD dwNicId ) { return m_pAttachList[dwNicId]._dwIP; }

    // wake up the ARP thread.
    HRESULT             SignalARPLookup( DWORD dwNicId );

    HRESULT             GetDefaultGatewayEnetAddr( DWORD dwNicId, OUT CEnetAddr *pDefaultGatewayEnetAddrBuffer );

    // lock functions
    void                ReaderLock() { m_rwlAttachList.ReadLock(); }
    void                ReaderUnlock() { m_rwlAttachList.ReadUnlock(); }
    
    // process packets 
    void                ProcessPacket(NicMgrNode* pnmNode, PacketNode* pPacket);

    // Overlapped structure management

    NicMgrNode::XDS_OVERLAPPED* XmitOverlappedAlloc( NicMgrNode *pnmNode );
    void                        OverlappedFree( NicMgrNode::XDS_OVERLAPPED *overlapped );

protected:
    CNicMgr( );
    virtual ~CNicMgr(void);

    void                WriterLock() { m_rwlAttachList.WriteLock(); }
    void                WriterUnlock() { m_rwlAttachList.WriteUnlock(); }

    // Arp thread methods
    static DWORD WINAPI ARPThread( LPVOID pThis );
    HRESULT             InitializeARPThread( DWORD dwId );
    void                ARPThreadInternal( DWORD dwId );
    void                TerminateARPThread( DWORD dwId );
    HRESULT             ARPReceived( DWORD dwId, CEnetAddr* peaDefaultGateway );

    // receiver thread.
    static DWORD WINAPI RecvThread( LPVOID pId );
    void                RecvThreadInternal( DWORD dwId );
    HRESULT             InitializeRecvThread( DWORD dwId );
    void                TerminateRecvThread( DWORD dwId );

    void                GenerateVirtualNicEthernetAddress( IN CEnetAddr eaReal, IN DWORD dwId, OUT CEnetAddr *peaVirtual );
    HRESULT             AttachNic( NicMgrNode* pnmNode );
    HRESULT             DetachNic( NicMgrNode* pnmNode );
    HRESULT             RecvPacket( NicMgrNode* pnmNode );
    void                RecvIcmp(NicMgrNode* pnmNode, PacketNode* pPacket);

    CReaderWriterLock3  m_rwlAttachList;
    NicMgrNode*         m_pAttachList;
    
    DWORD               m_cNicsCreated;

    CXdsMain*           m_pXds;                         // keep an instance of the main app for mem alloc purposes.

    BOOL                m_bUseArpThread;
    
    // Overlapped structure management

    DECLSPEC_ALIGN(16) CLookAsideList m_overlappedLookAside;
    volatile UINT32             m_cOverlappedsAllocated;

private:
    static CNicMgr*     m_pInstance;
    static DWORD        m_dwRefCount;
    
};
