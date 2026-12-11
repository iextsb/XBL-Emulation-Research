//-----------------------------------------------------------------------------
//  Microsoft (R) Xbox Diagnostics Server (XDS) (tm). 
//  Copyright (C) 2002. All rights reserved.
//
//  FILE: NicMgr.cpp
//
//  Implementation of the Nic mgr!!!!
//-----------------------------------------------------------------------------


//-----------------------------------------------------------------------------
//  Include
//-----------------------------------------------------------------------------
#include "StdAfx.h"
#include "NicMgr.h"
#include <XAlloc.h>
#include <rawnic.h>

//-----------------------------------------------------------------------------
//  Log Area
//-----------------------------------------------------------------------------

//  TODO : Should I define a log area for here?
XomDefineArea(NicMgr);

//-----------------------------------------------------------------------------
//  Callback Declaration
//-----------------------------------------------------------------------------
void CALLBACK PacketIoComplete(DWORD dwErr, DWORD cb, LPOVERLAPPED lpo);
void PacketXmitComplete(DWORD dwErr, DWORD cb, NicMgrNode* pnmNode);
void PacketRecvComplete(DWORD dwErr, DWORD cb, NicMgrNode* pnmNode);

//-----------------------------------------------------------------------------
//  Static Declarations
//-----------------------------------------------------------------------------
CNicMgr* CNicMgr::m_pInstance = NULL;
DWORD CNicMgr::m_dwRefCount = 0;

//-----------------------------------------------------------------------------
//  Defines
//-----------------------------------------------------------------------------
#define STATIC_BUFFER(_name,_nbuf,_chbuf) \
    static char s_chStaticBuffer##_name[(_nbuf)*(_chbuf)]; \
    static LONG s_lStaticBuffer##_name = 0; \
    char * pch = &s_chStaticBuffer##_name[(InterlockedIncrement(&s_lStaticBuffer##_name) % (_nbuf)) * (_chbuf)]; \
    UINT cch = (_chbuf);


//-----------------------------------------------------------------------------
//  CNicMgr Implementation
//-----------------------------------------------------------------------------
CNicMgr::CNicMgr(): m_pAttachList(NULL), m_cNicsCreated(0)
{
}

CNicMgr::~CNicMgr(void)
{
    if ( m_pAttachList != NULL )
    {
        Terminate();
    }
    
    m_cNicsCreated = 0;
    m_pAttachList = NULL;
    m_dwRefCount = 0;
}

//-----------------------------------------------------------------------------
// We need 16-byte aligned allocations for SLIST_HEADER on 64-bit
//-----------------------------------------------------------------------------
void * CNicMgr::operator new(size_t size)
{
    if (size != sizeof(CNicMgr))
        return ::operator new(size);

    return _aligned_malloc(size, 16);
}

//-----------------------------------------------------------------------------
// We need 16-byte aligned allocations for SLIST_HEADER on 64-bit
//-----------------------------------------------------------------------------
void CNicMgr::operator delete(void *p, size_t size)
{
    if (p == 0)
        return;

    if (size != sizeof(CNicMgr))
    {
        ::operator delete(p);
        return;
    }

    free(p);
}


//-----------------------------------------------------------------------------
//  GetInstance:  Gets an instance of the xds
//-----------------------------------------------------------------------------
CNicMgr* CNicMgr::GetInstance()
{
    if ( m_pInstance == NULL )
    {
        XOMASSERT( m_dwRefCount == 0 );
        m_pInstance = new CNicMgr();
        if ( m_pInstance == NULL )
        {
            // not enough memory to create xds instance.
            XomTrace( NicMgr, L_ERROR, "CNicMgr::GetInstance:  Failed to allocate instance memory.  Please ensure machine has enough available RAM to run this program");
            goto Exit;
        }
    }

    InterlockedIncrement( (LPLONG)&(m_pInstance->m_dwRefCount) );

Exit:
    return m_pInstance;
}

//-----------------------------------------------------------------------------
//  ReleaseInstance:  Releases the instance of the xds.
//-----------------------------------------------------------------------------
void CNicMgr::ReleaseInstance()
{
    LONG lValue = 0;
    XOMASSERT( m_pInstance != NULL && m_pInstance->m_dwRefCount > 0  );
    lValue = InterlockedDecrement( (LPLONG)&(m_pInstance->m_dwRefCount) );
    if ( lValue == 0 )
    {
        XomTrace( NicMgr, L_NORMAL, "CNicMgr::ReleaseInstance:  Releasing instance of NicMgr Wrapper.");
        delete m_pInstance;
        m_pInstance = NULL;
    }
}

//-----------------------------------------------------------------------------
//  Initialize:  setup up NicMgr and attachment list.
//-----------------------------------------------------------------------------
HRESULT CNicMgr::Initialize( DWORD dwNumOfNics, BOOL bUseArpThread  )
{
    HRESULT hr = S_OK;   

    CMemAlloc::Init();

    m_pXds = CXdsMain::GetInstance();
    if ( m_pXds == NULL )
    {
        // no xds object.   We can't continue.
        hr = E_NOINTERFACE;
        goto Exit;
    }

    m_pAttachList = new NicMgrNode[ dwNumOfNics ];
    if ( m_pAttachList == NULL )
    {
        XomTrace( NicMgr, L_ERROR, "CNicMgr::Initialize:  Not enough memory for list of NICs.");
        hr = E_OUTOFMEMORY;
        goto Exit;
    }
    ZeroMemory( m_pAttachList, sizeof( NicMgrNode ) * dwNumOfNics );
    
    // Initialize lookaside list of overlapped structures
    
    m_overlappedLookAside.Init(sizeof(NicMgrNode::XDS_OVERLAPPED), NICMGR_XMIT_MAX_PARALLELIO);
    m_cOverlappedsAllocated = 0;
    
    // initialize NicMgr
    if ( NO_ERROR != RawnicDetectDriver() )
    {
        XomTrace( NicMgr, L_ERROR, "CNicMgr::Initialize:  Failed to intialize RawNic.");
        hr = E_ABORT;        
        goto Exit;
    }

    m_bUseArpThread = bUseArpThread;

Exit:
    return hr;
}

//-----------------------------------------------------------------------------
//  Terminate:  cleans up vlan implementation.
//-----------------------------------------------------------------------------
HRESULT CNicMgr::Terminate()
{
    HRESULT hr = S_OK;
    DWORD dwX = 0;

    WriterLock();

    // just in case no one else did... let's stop the threads.
    hr = TerminateThreads();
    
    // go through the list and remove everything.
    for ( dwX = 0; dwX < m_cNicsCreated ; dwX ++ )
    {
        if (FAILED(DetachNic( (NicMgrNode*)&(m_pAttachList[dwX]) )) )
        {
            XomTrace(  NicMgr, 
                        L_ERROR, 
                        "CNicMgr::Terminate:  Failed to detach Nic id=%d, EA=%X%X%X%X%X%X, IP=%d.%d.%d.%d", 
                        m_pAttachList[dwX]._dwId,
                        DWORD(m_pAttachList[dwX]._eaReal._ab[0]),
                        DWORD(m_pAttachList[dwX]._eaReal._ab[1]),
                        DWORD(m_pAttachList[dwX]._eaReal._ab[2]),
                        DWORD(m_pAttachList[dwX]._eaReal._ab[3]),
                        DWORD(m_pAttachList[dwX]._eaReal._ab[4]),
                        DWORD(m_pAttachList[dwX]._eaReal._ab[5]),
                        ((BYTE*)&(m_pAttachList[dwX]._dwIP))[0],
                        ((BYTE*)&(m_pAttachList[dwX]._dwIP))[1],
                        ((BYTE*)&(m_pAttachList[dwX]._dwIP))[2],
                        ((BYTE*)&(m_pAttachList[dwX]._dwIP))[3]
                     );            
        }
        else
        {
            XomTrace(  NicMgr, 
                        L_NORMAL, 
                        "CNicMgr::Terminate:  Detached Nic id=%d, EA=%X%X%X%X%X%X, IP=%d.%d.%d.%d", 
                        m_pAttachList[dwX]._dwId,
                        DWORD(m_pAttachList[dwX]._eaReal._ab[0]),
                        DWORD(m_pAttachList[dwX]._eaReal._ab[1]),
                        DWORD(m_pAttachList[dwX]._eaReal._ab[2]),
                        DWORD(m_pAttachList[dwX]._eaReal._ab[3]),
                        DWORD(m_pAttachList[dwX]._eaReal._ab[4]),
                        DWORD(m_pAttachList[dwX]._eaReal._ab[5]),
                        ((BYTE*)&(m_pAttachList[dwX]._dwIP))[0],
                        ((BYTE*)&(m_pAttachList[dwX]._dwIP))[1],
                        ((BYTE*)&(m_pAttachList[dwX]._dwIP))[2],
                        ((BYTE*)&(m_pAttachList[dwX]._dwIP))[3]
                     );            
        }

    }

    // give the threads time to finish off.
    Sleep( 2000 );

    // delete the attach list.    
    delete m_pAttachList;
    m_pAttachList = NULL;
    m_cNicsCreated = 0;

    m_overlappedLookAside.Term();

    WriterUnlock();
    
    return hr;
}

//-----------------------------------------------------------------------------
//  TerminateThreads:  Stop and clean all threads.
//-----------------------------------------------------------------------------
HRESULT CNicMgr::TerminateThreads()
{
    HRESULT hr = S_OK;
    DWORD dwX = 0;
    
    // go through the list and terminate all threads
    for ( dwX = 0; dwX < m_cNicsCreated ; dwX ++ )
    {
        // kill our arp threads
        TerminateARPThread( dwX );
    }

    return hr;
}

//-----------------------------------------------------------------------------
//  Add:  Adds another nic to the NicMgr.
//-----------------------------------------------------------------------------
HRESULT CNicMgr::Add(   CEnetAddr eaMacAddr, 
                        DWORD dwIP, 
                        DWORD dwDefaultGatewayIP,                        
                        DWORD dwPollTimeInMilliSecs, 
                        DWORD dwRetryIntervalInMilliSecs, 
                        DWORD dwRetryEventPerRequest,
                        DWORD dwPort,
                        DWORD *pdwId )
{
    HRESULT hr = S_OK;

    XOMASSERT( pdwId != NULL );

    WriterLock();

    // fill in the node
    m_pAttachList[m_cNicsCreated]._dwIP = dwIP;
    m_pAttachList[m_cNicsCreated]._dwId = m_cNicsCreated;
    *pdwId = m_cNicsCreated;
    
    // set teh default gateway ip.
    m_pAttachList[m_cNicsCreated]._dwDefaultGatewayIP   = dwDefaultGatewayIP;
    
    // set initial default gateway ethernet addr value
    ZeroMemory( &(m_pAttachList[m_cNicsCreated]._eaDefaultGatewayEnetAddr), sizeof( CEnetAddr ) );

    // set the thread timer variables.
    m_pAttachList[m_cNicsCreated]._dwPollTime           = dwPollTimeInMilliSecs;
    m_pAttachList[m_cNicsCreated]._dwRetryInterval      = dwRetryIntervalInMilliSecs;    
    m_pAttachList[m_cNicsCreated]._dwRetryEventThrottle = dwRetryEventPerRequest;
    m_pAttachList[m_cNicsCreated]._dwPort               = dwPort;
    m_pAttachList[m_cNicsCreated]._eaReal               = eaMacAddr;

    // generate the virtual address.
    GenerateVirtualNicEthernetAddress(  m_pAttachList[m_cNicsCreated]._eaReal,  
                                        m_pAttachList[m_cNicsCreated]._dwId,
                                        &(m_pAttachList[m_cNicsCreated]._eaVirtual));

    // fill in recv overlapped structs
    
    m_pAttachList[m_cNicsCreated]._recvOverlapped.Reset();
    m_pAttachList[m_cNicsCreated]._recvOverlapped._ioType = NicMgrNode::IO_RECV;
    m_pAttachList[m_cNicsCreated]._recvOverlapped._pNicMgrNode = &m_pAttachList[m_cNicsCreated];

    // attach to Vlan...
    hr = AttachNic( &(m_pAttachList[m_cNicsCreated]));
    if ( FAILED(hr) )
    {
        XomTrace( NicMgr, L_ERROR, "CNicMgr::Add:  Failed to attach VLAN to %s.  Please ensure setting is correct.  Id=%d", 
                                    eaMacAddr.Str(),  
                                    m_pAttachList[m_cNicsCreated]._dwId ); 
        hr = E_FAIL;        
        goto Exit;
    }

    XomTrace( NicMgr, L_LOW, "CNicMgr::Add:  Added new RawNic connection %s.  Ethernet Addr= %X-%X-%X-%X-%X-%X.  Ip = %d.%d.%d.%d", 
            eaMacAddr.Str(),
            m_pAttachList[m_cNicsCreated]._eaVirtual._ab[0],
            m_pAttachList[m_cNicsCreated]._eaVirtual._ab[1],
            m_pAttachList[m_cNicsCreated]._eaVirtual._ab[2],
            m_pAttachList[m_cNicsCreated]._eaVirtual._ab[3],
            m_pAttachList[m_cNicsCreated]._eaVirtual._ab[4],
            m_pAttachList[m_cNicsCreated]._eaVirtual._ab[5],
            ((BYTE*)&(m_pAttachList[m_cNicsCreated]._dwIP))[0],
            ((BYTE*)&(m_pAttachList[m_cNicsCreated]._dwIP))[1],
            ((BYTE*)&(m_pAttachList[m_cNicsCreated]._dwIP))[2],
            ((BYTE*)&(m_pAttachList[m_cNicsCreated]._dwIP))[3]
            ); 

    
    // create ARP thread
    hr = InitializeARPThread( m_cNicsCreated );
    if ( FAILED(hr) )
    {
        XomTrace(  NicMgr, 
                     L_ERROR, 
                     "CNicMgr::Add:  Failed to start ARP thread.  Now cleaning up Vlan attachment.  Id:  NIC#d, RESULT: 0x%X",
                     m_cNicsCreated,
                     hr
                     );

        HRESULT hrDetach = S_OK;
        
        // we failed to start the arp thread.  Clean up the Vlan connection.
        hrDetach = DetachNic( &(m_pAttachList[m_cNicsCreated]) );
        if ( FAILED(hrDetach) )
        {
            XomTrace(  NicMgr, 
                        L_ERROR, 
                        "CNicMgr::Add:  Failed to detach Nic id=%d, EA=%X%X%X%X%X%X, IP=%d.%d.%d.%d, hr = 0x%X", 
                        m_pAttachList[m_cNicsCreated]._dwId,
                        DWORD(m_pAttachList[m_cNicsCreated]._eaReal._ab[0]),
                        DWORD(m_pAttachList[m_cNicsCreated]._eaReal._ab[1]),
                        DWORD(m_pAttachList[m_cNicsCreated]._eaReal._ab[2]),
                        DWORD(m_pAttachList[m_cNicsCreated]._eaReal._ab[3]),
                        DWORD(m_pAttachList[m_cNicsCreated]._eaReal._ab[4]),
                        DWORD(m_pAttachList[m_cNicsCreated]._eaReal._ab[5]),
                        ((BYTE*)&(m_pAttachList[m_cNicsCreated]._dwIP))[0],
                        ((BYTE*)&(m_pAttachList[m_cNicsCreated]._dwIP))[1],
                        ((BYTE*)&(m_pAttachList[m_cNicsCreated]._dwIP))[2],
                        ((BYTE*)&(m_pAttachList[m_cNicsCreated]._dwIP))[3],
                        hrDetach
                     );            
        }

        goto Exit;
    }

    // inc the counter.
    m_cNicsCreated++;

Exit:
    WriterUnlock();
    return hr;
}

//-----------------------------------------------------------------------------
//  ModifyPollTime:  Adds another nic to the NicMgr.
//-----------------------------------------------------------------------------
HRESULT CNicMgr::ModifyPollTime( DWORD dwId, DWORD dwPollTimeInMilliSecs )
{
    HRESULT hr = S_OK;

    WriterLock();

    if ( dwId > m_cNicsCreated )
    {
        hr = E_INVALIDARG;
        goto Exit;
    }

    m_pAttachList[dwId]._dwPollTime = dwPollTimeInMilliSecs * 1000;
    
Exit:
    WriterUnlock();
    return hr;
}


//-----------------------------------------------------------------------------
//  ModifyRetryInterval:  Adds another nic to the NicMgr.
//-----------------------------------------------------------------------------
HRESULT CNicMgr::ModifyRetryInterval( DWORD dwId, DWORD dwRetryIntervalInMilliSecs )
{
    HRESULT hr = S_OK;

    WriterLock();

    if ( dwId > m_cNicsCreated )
    {
        hr = E_INVALIDARG;
        goto Exit;
    }

    m_pAttachList[dwId]._dwRetryInterval = dwRetryIntervalInMilliSecs * 1000;
    
Exit:
    WriterUnlock();
    return hr;
}

//-----------------------------------------------------------------------------
//  ModifyEventThrottle:  Adds another nic to the NicMgr.
//-----------------------------------------------------------------------------
HRESULT CNicMgr::ModifyEventThrottle( DWORD dwId, DWORD dwRetryEventPerRequest )
{
    HRESULT hr = S_OK;

    WriterLock();

    if ( dwId > m_cNicsCreated )
    {
        hr = E_INVALIDARG;
        goto Exit;
    }

    m_pAttachList[dwId]._dwRetryEventThrottle = dwRetryEventPerRequest;
    
Exit:
    WriterUnlock();
    return hr;
}

//-----------------------------------------------------------------------------
//  ManageARP:  Manages ARP connections
//-----------------------------------------------------------------------------
HRESULT CNicMgr::ManageARP( PacketNode* pPacket )
{
    CArpMsg ArpMsg;
    HRESULT hr = S_OK;
    DWORD dwId = 0;
    DWORD dwENetHdrSize = 0;
    PacketNode objPN = {0};

    XOMASSERT ( pPacket != NULL );
    if ( pPacket == NULL )
    {        
        XomTrace( NicMgr, L_ERROR, "CNicMgr::ManageARP:  Why is this packet NULL at this time... DO NOT DO THIS! FIX YOUR CODE!!!" );
        hr = E_INVALIDARG;
        goto Exit;
    }
    dwId = pPacket->m_dwNicId;

    // attain the header size.    
    dwENetHdrSize = PACKET_DATA_OFFSET( pPacket->m_Data );

    //If this is an ARP packet, send an ARP reply
    if( pPacket->m_cData < (sizeof(CArpMsg) + dwENetHdrSize) )
    {
        XomTrace( NicMgr, L_ERROR, "CNicMgr::ManageARP:  Incoming ARP request has invalid size.  SIZE = %d, Id = %d", pPacket->m_cData, dwId );
        hr = E_FAIL;
        goto Exit;
    }
 
    memcpy( &ArpMsg, pPacket->GetArpMsg(), sizeof(CArpMsg) );

    XomTrace( NicMgr, L_LOW, "CNicMgr::ManageARP:  Incoming ARP Message From:%d.%d.%d.%d, For:%d.%d.%d.%d on VLAN=%d (%d.%d.%d.%d).  SIZE = %d", 
                ((BYTE*)&(ArpMsg._ipaSender))[0],
                ((BYTE*)&(ArpMsg._ipaSender))[1],
                ((BYTE*)&(ArpMsg._ipaSender))[2],
                ((BYTE*)&(ArpMsg._ipaSender))[3],
                ((BYTE*)&(ArpMsg._ipaTarget))[0],
                ((BYTE*)&(ArpMsg._ipaTarget))[1],
                ((BYTE*)&(ArpMsg._ipaTarget))[2],
                ((BYTE*)&(ArpMsg._ipaTarget))[3],
                dwId, 
                ((BYTE*)&(m_pAttachList[dwId]._dwIP))[0],
                ((BYTE*)&(m_pAttachList[dwId]._dwIP))[1],
                ((BYTE*)&(m_pAttachList[dwId]._dwIP))[2],
                ((BYTE*)&(m_pAttachList[dwId]._dwIP))[3],
                pPacket->m_cData );
    
    // Service the arp request if it is bound for this machine
    if (ArpMsg._wOp == ARP_OP_REQUEST && (DWORD)(ArpMsg._ipaTarget) == m_pAttachList[dwId]._dwIP )
    {
        CEnetHdr* pEHdr   = (CEnetHdr*)(objPN.m_Data);
        
        pEHdr->_eaDst     = ArpMsg._eaSender;
        memcpy(pEHdr->_eaSrc._ab, &(m_pAttachList[dwId]._eaVirtual), sizeof(CEnetAddr));
        pEHdr->_wType     = ENET_TYPE_ARP;

        ArpMsg._wOp       = ARP_OP_REPLY;
        ArpMsg._eaTarget  = ArpMsg._eaSender;
        ArpMsg._ipaTarget = ArpMsg._ipaSender;
        ArpMsg._ipaSender = m_pAttachList[dwId]._dwIP; 
        memcpy(ArpMsg._eaSender._ab, &(m_pAttachList[dwId]._eaVirtual), sizeof(CEnetAddr));

        // Copy the redefined ethernet header and ARP header into the packet's buffer
        memcpy( (BYTE*)(objPN.GetArpMsg()), &ArpMsg,   sizeof(CArpMsg)     );
        objPN.m_cData = sizeof(CEnetHdr) + sizeof(CArpMsg);

        // Transmit the reply.
        hr = Transmit( dwId, (BYTE*)objPN.m_Data, objPN.m_cData );
        if( !FAILED(hr) )
        {
            XomTrace( NicMgr, L_INFO, "ManageARP:  Processed ARP request successful.  Id= %d", dwId );
        }
        else
        {
            XomTrace( NicMgr, L_WARNING, "ManageARP:  Processed ARP request failed. Id= %d", dwId );
        }
        
    }
    else if ( ArpMsg._wOp == ARP_OP_REPLY                               && 
              (DWORD)(ArpMsg._ipaTarget) == m_pAttachList[dwId]._dwIP  &&
              (DWORD)(ArpMsg._ipaSender) == m_pAttachList[dwId]._dwDefaultGatewayIP )
    {
        XomTrace( NicMgr, L_INFO, "ManageARP:  Received ARP Reply for us.  Id = %d", dwId );
        
        // we received an ARP reply from the default gateway.
        hr = ARPReceived( dwId, &(ArpMsg._eaSender) );
        if ( FAILED(hr) )
        {
            goto Exit;
        }
    }

Exit:
    return hr;
}


//-----------------------------------------------------------------------------
//  ManageARP:  Manages ARP connections
//-----------------------------------------------------------------------------
BOOL CNicMgr::IsPacketForMe( PacketNode* pPacket )
{
    BOOL bRes = TRUE;
    DWORD dwId = 0;

    XOMASSERT ( pPacket != NULL );
    if ( pPacket == NULL )
    {        
        XomTrace( NicMgr, L_ERROR, "CNicMgr::IsPacketForMe:  Why is this packet NULL at this time... DO NOT DO THIS! FIX YOUR CODE!!!" );
        bRes = FALSE;
        goto Exit;
    }
    dwId = pPacket->m_dwNicId;
    
    CEnetHdr *pEnetHdr = pPacket->GetEnetHdr();
    CIpHdr   *pIpHdr   = pPacket->GetIPHdr();
    CUdpHdr  *pUdpHdr  = pPacket->GetUDPHdr();

    XomTrace( NicMgr, L_NORMAL, "CNicMgr::IsPacketForMe:  id:%d,  destip=%d.%d.%d.%d, destport=%d, acceptOn:%d", 
                dwId, 
                ((BYTE*)&(pIpHdr->_ipaDst))[0],
                ((BYTE*)&(pIpHdr->_ipaDst))[1],
                ((BYTE*)&(pIpHdr->_ipaDst))[2],
                ((BYTE*)&(pIpHdr->_ipaDst))[3],                 
                (DWORD)(NTOHS(pUdpHdr->_ipportDst)), 
                m_pAttachList[dwId]._dwPort );

    // check the Ethernet hdr and Ip addr to ensure this is 
    if ( memcmp( &(pEnetHdr->_eaDst), &(m_pAttachList[dwId]._eaVirtual), sizeof( CEnetAddr ) ) != 0 )
    {
        bRes = FALSE;
        goto Exit;
    }

    // check the IP
    if ( pIpHdr->_ipaDst._dw != m_pAttachList[dwId]._dwIP || pIpHdr->_wFragOff != 0 )
    {
        bRes = FALSE;
        goto Exit;
    }

    // check the UDP port.
    if ( NTOHS(pUdpHdr->_ipportDst) != m_pAttachList[dwId]._dwPort )
    {
        bRes = FALSE;
        goto Exit;
    }
    
Exit:
    return bRes;
}

//-----------------------------------------------------------------------------
//  Transmit:  Does the RawNic transmit.
//-----------------------------------------------------------------------------
HRESULT CNicMgr::Transmit( DWORD dwNicId, BYTE *pPacket, DWORD cPacket )
{
    const int	MaxPacketSize = ENET_DATA_MAXSIZE + sizeof(CEnetHdr);

    HRESULT		hr = S_OK;
    DWORD		dwErr = NO_ERROR;
    NicMgrNode::XDS_OVERLAPPED* pXmitOverlapped = NULL;

    XOMASSERT( m_pAttachList != NULL );
    XOMASSERT( m_pAttachList[dwNicId]._hRawNic != NULL );

    // ensure the nic list exists.
    if ( m_pAttachList == NULL )
    {
        XomTrace( NicMgr, L_ERROR, "CNicMgr::Transmit:  Trying to transmit without any attached Nics.");
        hr = E_NOINTERFACE;
        goto Exit;
    }

    // ensure the handle exists.
    if ( m_pAttachList[dwNicId]._hRawNic == NULL )
    {
        XomTrace( NicMgr, L_ERROR, "CNicMgr::Transmit:  Trying to transmit without any attached RawNic handles.");
        hr = E_NOINTERFACE;
        goto Exit;
    }

    // Reasonable packet size?
    if(cPacket == 0 || cPacket > MaxPacketSize)
    {
        hr = E_UNEXPECTED;
        goto Exit;
    }

    // Get xmit overlapped
    pXmitOverlapped = XmitOverlappedAlloc(&m_pAttachList[dwNicId]);
    if (pXmitOverlapped == NULL)
    {
        XomTrace( NicMgr, L_ERROR, "CNicMgr::Transmit:  Failed to allocate new XDS_OVERLAPPED from lookaside list.");
        hr = E_OUTOFMEMORY;
        goto Exit;
    }

    // Build rawnic send buffer. Packets are prefixed with a WORD containing 
    // their size. Xds only sends one packet at a time so this is a tad bit easier. 

    DWORD cbAvailable = sizeof(pXmitOverlapped->_buffer);
    DWORD cbRequired = sizeof(WORD) + cPacket;
    if (cbRequired > cbAvailable)
    {
        XomTrace( NicMgr, L_ERROR, "CNicMgr::Transmit:  Buffer not large enough to send packet. Required %d bytes, available %d bytes.", cbRequired, cbAvailable);
        hr = E_OUTOFMEMORY;
        goto Exit;
    }

    *(WORD*)pXmitOverlapped->_buffer = (WORD)cPacket;
    memcpy(pXmitOverlapped->_buffer + sizeof(WORD), pPacket, cPacket);
    
    // get an instance of the nic mgr for this callback. The callback function is 
    // responsible for releasing it. This is just following the pattern of the Receive 
    // function.
    GetInstance();
    
    // send the packet(s). If NO_ERROR is returned, the call completed immediately. I've 
    // never seen this happen. If ERROR_IO_PENDING is returned, that's good - it means the 
    // request was queued and we have to wait for it to complete asynchronously.
    dwErr = RawAdapterSend( m_pAttachList[dwNicId]._hRawNic, cbRequired, pXmitOverlapped->_buffer, &pXmitOverlapped->_o);
    if (dwErr != NO_ERROR)
    {
        // Bad error?
        if (dwErr != ERROR_IO_PENDING)
        {
            hr = HRESULT_FROM_WIN32( dwErr );
            XomTrace( NicMgr, L_ERROR, "CNicMgr::Transmit:  Failed to transmit packet. Hr=0x%08X", hr);
            goto Exit;
        }
    }
    
    pXmitOverlapped = NULL;

Exit:
    if (pXmitOverlapped != NULL)
    {
        OverlappedFree(pXmitOverlapped);
    }

    return hr;
}

//-----------------------------------------------------------------------------
//  SignalARPLookup:  Signals the ARP thread to perform ARP lookup with
//      default gateway.
//-----------------------------------------------------------------------------
HRESULT CNicMgr::SignalARPLookup( DWORD dwNicId )
{
    HRESULT hr = S_OK;
    m_rwlAttachList.ReadLock();

    XOMASSERT( m_pAttachList != NULL );
    
    if ( m_pAttachList == NULL )
    {
        XomTrace( NicMgr, L_ERROR, "CNicMgr::SignalARPLookup:  Trying to signal arp without any attached Nics.  Id:  %d", dwNicId );
        hr = E_NOINTERFACE;
        goto Exit;
    }

    // this entry doesn't exist.
    if ( dwNicId >= m_cNicsCreated )
   {
        XomTrace( NicMgr, L_ERROR, "CNicMgr::SignalARPLookup:  Signalled Nic does not exist.  Id:  %d", dwNicId );
        hr = E_UNEXPECTED;
        goto Exit;
    }
    
    SetEvent( m_pAttachList[dwNicId]._hARPThreadWakeUp );
    
Exit:
    m_rwlAttachList.ReadUnlock();

    return hr;
}

//-----------------------------------------------------------------------------
//  GetDefaultGatewayEnetAddr:  gets the currently stored value for the default
//      gateway ethernet address
//-----------------------------------------------------------------------------
HRESULT CNicMgr::GetDefaultGatewayEnetAddr( DWORD dwNicId, OUT CEnetAddr *pDefaultGatewayEnetAddrBuffer )
{
    HRESULT hr = S_OK;

    m_rwlAttachList.ReadLock();

    if ( m_pAttachList == NULL )
    {
        XomTrace( NicMgr, L_ERROR, "CNicMgr::GetDefaultGatewayEnetAddr:  Trying to get the default gateway without any attached Nics.");
        hr = E_NOINTERFACE;
        goto Exit;
    }

    if ( pDefaultGatewayEnetAddrBuffer == NULL )
    {
        XomTrace( NicMgr, L_ERROR, "CNicMgr::GetDefaultGatewayEnetAddr:  Invalid memory passed to function.");
        hr = E_INVALIDARG;
        goto Exit;
    }
    XOMASSERT( dwNicId < m_cNicsCreated );

    // copy the default gateway we currently have.
    EnterCriticalSection( &( m_pAttachList[dwNicId]._csGatewayEnetAddr ) );
    memcpy( (LPVOID)pDefaultGatewayEnetAddrBuffer, &(m_pAttachList[ dwNicId ]._eaDefaultGatewayEnetAddr), sizeof( CEnetAddr ) );
    LeaveCriticalSection( &( m_pAttachList[dwNicId]._csGatewayEnetAddr ) );
    
Exit:
    m_rwlAttachList.ReadUnlock();

    return hr;
}


//-----------------------------------------------------------------------------
//  GenerateVirtualNicEthernetAddress:  just as the name suggests.  It puts the 
//          virtual address generated into the eaVirtual variable.
//-----------------------------------------------------------------------------
void CNicMgr::GenerateVirtualNicEthernetAddress( CEnetAddr eaReal, DWORD dwId, CEnetAddr *peaVirtual )
{
    XOMASSERT( peaVirtual != NULL );
    peaVirtual->SetZero();
    
    // we may share this nic with TCP/IP, so make a fake ea from the computer
    // name, the normal ea and the nic id.
    
    char * pszComp = getenv("COMPUTERNAME");
    A_SHA_CTX shaCtx;
    BYTE      abHash[A_SHA_DIGEST_LEN];

    A_SHAInit(&shaCtx);
    A_SHAUpdate(&shaCtx, (BYTE *)pszComp, strlen(pszComp));
    A_SHAUpdate(&shaCtx, (BYTE *)&eaReal, sizeof(eaReal));
    A_SHAUpdate(&shaCtx, (BYTE *)&dwId, sizeof(dwId));
    A_SHAFinal(&shaCtx, abHash);
    abHash[0] &= ~3; // zap multicast bit(1), locally administered(2)

    memcpy( peaVirtual->_ab, abHash, sizeof( peaVirtual->_ab ));

}

//-----------------------------------------------------------------------------
//  AttachNic:  Attaches a Nic to the RawNic driver.
//-----------------------------------------------------------------------------
HRESULT CNicMgr::AttachNic( NicMgrNode* pnmNode )
{
    HRESULT hr = S_OK;
    DWORD dwErr = NO_ERROR;

    // open the raw nic adapter
    dwErr = RawAdapterOpen( pnmNode->_eaReal._ab, 
                            pnmNode->_eaVirtual._ab,
                            RN_OPTION_OVERLAPPED | RN_OPTION_BROADCAST_ARP,
                            0,
                            0,
                            (HANDLE *)&pnmNode->_hRawNic);

    if (dwErr != NO_ERROR)
    {
        hr = HRESULT_FROM_WIN32( dwErr );
        XomTrace(NicMgr, L_ERROR, "CNicMgr::AttachNic:  RawAdapterOpen '%s' failed, err = %d",
                 pnmNode->_eaReal.Str(), dwErr);
        goto Exit;
    }

    // bind the completion callback
    if ( !BindIoCompletionCallback(pnmNode->_hRawNic, PacketIoComplete, 0) )
    {
        dwErr = GetLastError();
        hr = HRESULT_FROM_WIN32( dwErr );
        XomTrace(NicMgr, L_ERROR,  "CNicMgr::AttachNic: BindIoCompletionCallback '%s' failed, err = %d, id = %d",
                                    pnmNode->_eaVirtual.Str(), 
                                    dwErr,
                                    pnmNode->_dwId );
        goto Exit;
    }

    // initialize the receiver thread.
    hr = InitializeRecvThread( pnmNode->_dwId );
    if ( FAILED (hr) )
    {
        XomTrace(NicMgr, L_ERROR,  "CNicMgr::AttachNic: Initialize Receiver Thread '%s' failed, hr = %d, id= %d",
                                    pnmNode->_eaVirtual.Str(), 
                                    hr,
                                    pnmNode->_dwId );
        goto Exit;
    }

Exit:    
    return hr;
}

//-----------------------------------------------------------------------------
//  DetachNic:  Detaches the Nic driver of the given.
//-----------------------------------------------------------------------------
HRESULT CNicMgr::DetachNic( NicMgrNode* pnmNode )
{
    HRESULT hr = S_OK;

    // release the callback handle.
    CloseHandle( pnmNode->_hRawNic );
    pnmNode->_hRawNic = NULL;

    // terminate the receiver thread.
    TerminateRecvThread( pnmNode->_dwId );

    return hr;
}

//-----------------------------------------------------------------------------
//  RecvPacket:  Receive the packet on the NIC.
//-----------------------------------------------------------------------------
HRESULT CNicMgr::RecvPacket( NicMgrNode* pnmNode )
{
    HRESULT hr = S_OK;
    DWORD dwErr = NO_ERROR;    

    if ( pnmNode->_hRawNic == NULL )
    {
        // process is shutting down, just clean up.
        hr = S_FALSE;
    }

    // get an instance of the nic mgr for this callback.
    GetInstance();
    
    // setup the receive.    
    dwErr = RawAdapterRecv( pnmNode->_hRawNic, sizeof(pnmNode->_recvOverlapped._buffer), pnmNode->_recvOverlapped._buffer, &(pnmNode->_recvOverlapped._o), NULL);    
    if (dwErr != ERROR_IO_PENDING)
    {
        XomTrace( NicMgr, L_WARNING, "NicMgr:(CNicMgr::RecvPacket): RawAdapterRecv failed error %d.  Id= %d", dwErr, pnmNode->_dwId );
        XomNtEvent( XEVENT_XDS_CODE_3,  "NicMgr:(CNicMgr::RecvPacket):  RawAdapterRecv failed error %d.  Id= %d", dwErr, pnmNode->_dwId );

        // didn't work so let's release the instance.
        ReleaseInstance();

        hr = E_FAIL;
        goto Exit;
    }
    
Exit:
    return hr;
}


//------------------------------------------------------------------
// ARP thread implementation


//------------------------------------------------------------------
//  ArpThread:  Thread to send arp requests to the default gateway.
//------------------------------------------------------------------
DWORD WINAPI CNicMgr::ARPThread( LPVOID pId )
{
    // get the object... we need a reference per thread.
    CNicMgr *pThis = CNicMgr::GetInstance();

    // perform arp thread actions.
    pThis->ARPThreadInternal( (DWORD)pId );

    // we're done... release the reference
    pThis->ReleaseInstance();
    
    return 0;
}


//------------------------------------------------------------------
//  ARPThreadInternal: Constructs ARP message and sends it via.
//------------------------------------------------------------------
void CNicMgr::ARPThreadInternal( DWORD dwId )
{
    HRESULT hr = S_OK;
    DWORD dwWaitRes = 0;
    BYTE  byteArpMsgPacket[ sizeof( CEnetHdr ) + sizeof( CArpMsg ) ]; 
    BOOL  bSendArp = TRUE;
    DWORD dwNumOfRetries = 0;

    CArpMsg* pArpMsg = (CArpMsg*)( (BYTE*)&byteArpMsgPacket + sizeof(CEnetHdr) );
    CEnetHdr* pArpEnetAddr = (CEnetHdr*)( (BYTE*)&byteArpMsgPacket);
    
    m_rwlAttachList.ReadLock();

    if ( m_pAttachList == NULL )
    {
        m_rwlAttachList.ReadUnlock();
        return;
    }
    m_pAttachList[dwId]._bEndARPThread = FALSE;
    
    // Genereate a random ARP packet.  Fill it in... we will use this packet for every lookup.    
    pArpEnetAddr->_eaDst.SetBroadcast();
    memcpy(pArpEnetAddr->_eaSrc._ab, &(m_pAttachList[dwId]._eaVirtual), sizeof(CEnetAddr));
    pArpEnetAddr->_wType    = ENET_TYPE_ARP;

    pArpMsg->_wHrd      = ARP_HWTYPE_ENET;
    pArpMsg->_wPro      = ENET_TYPE_IP;
    pArpMsg->_bHln      = sizeof(CEnetAddr);
    pArpMsg->_bPln      = sizeof(CIpAddr);
    pArpMsg->_wOp       = ARP_OP_REQUEST;
    pArpMsg->_eaSender  = m_pAttachList[dwId]._eaVirtual;
    pArpMsg->_eaTarget.SetZero();
    pArpMsg->_ipaSender = m_pAttachList[dwId]._dwIP;
    pArpMsg->_ipaTarget = m_pAttachList[dwId]._dwDefaultGatewayIP;

    m_rwlAttachList.ReadUnlock();

    if ( !m_bUseArpThread )
    {
        XomTrace( NicMgr, L_WARNING,  "NicMgr:(CNicMgr::ARPThreadInternal)  No using arp thread."); 
        return;
    }
        
    // the inner functions of this thread.
    while ( !m_pAttachList[dwId]._bEndARPThread ) 
    {   
        if ( bSendArp )
        {
            // see if we're suppose to send an ARP.
            Transmit( dwId, (BYTE*)byteArpMsgPacket, ARRAY_ELEMENTS(byteArpMsgPacket) );
            XomTrace( NicMgr, L_LOW,  "NicMgr:(CNicMgr::ARPThreadInternal)  ARP request sent to %d.%d.%d.%d.  Id: %d", 
                                    ((BYTE*)&(m_pAttachList[dwId]._dwDefaultGatewayIP))[0],
                                    ((BYTE*)&(m_pAttachList[dwId]._dwDefaultGatewayIP))[1],
                                    ((BYTE*)&(m_pAttachList[dwId]._dwDefaultGatewayIP))[2],
                                    ((BYTE*)&(m_pAttachList[dwId]._dwDefaultGatewayIP))[3],
                                    dwId );

            // wait for a arp reply.
            dwWaitRes = WaitForSingleObject( m_pAttachList[dwId]._hARPThreadReponseWait, m_pAttachList[dwId]._dwRetryInterval );
            switch( dwWaitRes )
            {            
                case WAIT_OBJECT_0:
                    {
                        XomTrace( NicMgr, L_LOW,  "NicMgr:(CNicMgr::ARPThreadInternal)  ARP thread is awake with an ARP response.  Id: %d", dwId );

                        // we got a response... don't send anymore.
                        bSendArp = FALSE;
                        dwNumOfRetries = 0;
                    }
                    break;
                case WAIT_TIMEOUT:
                    {
                        XomTrace( NicMgr, L_LOW,  "NicMgr:(CNicMgr::ARPThreadInternal)  ARP thread is awake and about to send another ARP request.  Id: %d", dwId );
                        bSendArp = TRUE;
                        dwNumOfRetries++;

                        if ( ( dwNumOfRetries % m_pAttachList[dwId]._dwRetryEventThrottle) == 0 )
                        {
                            XomNtEvent( XEVENT_XDS_COMM_0, "NicMgr:(CNicMgr::ARPThreadInternal)  We've sent %d ARP requests without getting a response from %d.%d.%d.%d.  Please check if the default gateway is configured properly and is operational.  NicId: %d", 
                                    dwNumOfRetries,
                                    ((BYTE*)&(m_pAttachList[dwId]._dwDefaultGatewayIP))[0],
                                    ((BYTE*)&(m_pAttachList[dwId]._dwDefaultGatewayIP))[1],
                                    ((BYTE*)&(m_pAttachList[dwId]._dwDefaultGatewayIP))[2],
                                    ((BYTE*)&(m_pAttachList[dwId]._dwDefaultGatewayIP))[3],
                                    dwId
                                    );
                            
                            XomTrace( NicMgr, L_ERROR, "NicMgr:(CNicMgr::ARPThreadInternal)  We've sent %d ARP requests without getting a response from %d.%d.%d.%d.  Please check if the default gateway is configured properly and is operational.  NicId: %d",
                                    dwNumOfRetries,
                                    ((BYTE*)&(m_pAttachList[dwId]._dwDefaultGatewayIP))[0],
                                    ((BYTE*)&(m_pAttachList[dwId]._dwDefaultGatewayIP))[1],
                                    ((BYTE*)&(m_pAttachList[dwId]._dwDefaultGatewayIP))[2],
                                    ((BYTE*)&(m_pAttachList[dwId]._dwDefaultGatewayIP))[3],
                                    dwId
                                    );
                        }
                        else
                        {
                            XomTrace( NicMgr, L_WARNING, "NicMgr:(CNicMgr::ARPThreadInternal)  We've sent %d ARP requests without getting a response from %d.%d.%d.%d.  Please check if the default gateway is configured properly and is operational.  NicId: %d",
                                    dwNumOfRetries,
                                    ((BYTE*)&(m_pAttachList[dwId]._dwDefaultGatewayIP))[0],
                                    ((BYTE*)&(m_pAttachList[dwId]._dwDefaultGatewayIP))[1],
                                    ((BYTE*)&(m_pAttachList[dwId]._dwDefaultGatewayIP))[2],
                                    ((BYTE*)&(m_pAttachList[dwId]._dwDefaultGatewayIP))[3],
                                    dwId
                                    );
                        }

                    }
                    break;
                case WAIT_ABANDONED:
                    {
                        // ok this should never happen... why?
                        XomTrace( NicMgr, L_ERROR,"NicMgr:(CNicMgr::ARPThreadInternal)  The thread wait was abandoned, this usually means the event has been lost.  Closing ARP thread.  Id:  %d", dwId );
                        XomNtEvent( XEVENT_XDS_CODE_4, "NicMgr:(CNicMgr::ARPThreadInternal)  The thread wait was abandoned, this usually means the event has been lost.  Closing ARP thread.  Id:  %d", dwId );
                        m_pAttachList[dwId]._bEndARPThread = TRUE;
                    }
                    break;
                default:
                    {
                        XOMASSERT( !"Unexpected response from WaitForSingleObject");
                        XomTrace( NicMgr, L_WARNING,  "NicMgr:(CNicMgr::ARPThreadInternal) WaitForSingleObject has returned an unexpected value.  Please investigate this problem.  It may require an update to the NicMgr binaries.  Id:  %d", dwId );
                        XomNtEvent( XEVENT_XDS_CODE_5, "NicMgr:(CNicMgr::ARPThreadInternal) WaitForSingleObject has returned an unexpected value.  Please investigate this problem.  It may require an update to the NicMgr binaries.  Id:  %d",  dwId );
                    }
            }             

        }
        else
        {
            dwWaitRes = WaitForSingleObject( m_pAttachList[dwId]._hARPThreadWakeUp, m_pAttachList[dwId]._dwPollTime );
            switch( dwWaitRes )
            {            
                case WAIT_OBJECT_0:
                case WAIT_TIMEOUT:
                    {
                        XomTrace( NicMgr, L_LOW,  "NicMgr:(CNicMgr::ARPThreadInternal)  ARP thread is awake.  Id: %d", dwId );
                        bSendArp = TRUE;
                        dwNumOfRetries = 0;
                    }
                    break;
                case WAIT_ABANDONED:
                    {
                        // ok this should never happen... why?
                        XomTrace( NicMgr, L_ERROR,"NicMgr:(CNicMgr::ARPThreadInternal)  The thread wait was abandoned, this usually means the event has been lost.  Closing ARP thread.  Id:  %d", dwId );
                        XomNtEvent( XEVENT_XDS_CODE_6, "NicMgr:(CNicMgr::ARPThreadInternal)  The thread wait was abandoned, this usually means the event has been lost.  Closing ARP thread.  Id:  %d", dwId );
                        m_pAttachList[dwId]._bEndARPThread = TRUE;
                    }
                    break;
                default:
                    {
                        XOMASSERT( !"Unexpected response from WaitForSingleObject");
                        XomTrace( NicMgr, L_WARNING,  "NicMgr:(CNicMgr::ARPThreadInternal) WaitForSingleObject has returned an unexpected value.  Please investigate this problem.  It may require an update to the NicMgr binaries.  Id:  %d", dwId );
                        XomNtEvent( XEVENT_XDS_CODE_7, "NicMgr:(CNicMgr::ARPThreadInternal) WaitForSingleObject has returned an unexpected value.  Please investigate this problem.  It may require an update to the NicMgr binaries.  Id:  %d",  dwId );
                    }
            }             
        }
    }
}


//------------------------------------------------------------------
//  InitializeARPThread:  
//------------------------------------------------------------------
HRESULT CNicMgr::InitializeARPThread( DWORD dwId )
{
    HRESULT hr = S_OK;

    // set the flag for managing the life of the ARP thread.
    m_pAttachList[dwId]._bEndARPThread = FALSE;

    // create a critical section to protect the ethernet header 
    InitializeCriticalSection( &( m_pAttachList[dwId]._csGatewayEnetAddr ) );
    
    // create thread ready event.
    if ( ( m_pAttachList[dwId]._hARPThreadWakeUp = CreateEvent( NULL, FALSE, FALSE, NULL )) == NULL )
    {
        hr = MAKE_HRESULT( SEVERITY_ERROR, FACILITY_WIN32, GetLastError() );

        XomTrace( NicMgr, L_ERROR, "NicMgr:(CNicMgr::InitializeARPThread)  Failed to create the wake up event for the ARP thread(%d).  Check system resources. Result = 0x%X", dwId, hr );
        XomNtEvent( XEVENT_XDS_CODE_8, "NicMgr:(CNicMgr::InitializeARPThread)  Failed to create the wake up event for the ARP thread(%d).  Check system resources. Result = 0x%X", dwId, hr );

        DeleteCriticalSection( &( m_pAttachList[dwId]._csGatewayEnetAddr ) );

        goto Exit;
    }

    // create thread ready event.
    if ( ( m_pAttachList[dwId]._hARPThreadReponseWait = CreateEvent( NULL, FALSE, FALSE, NULL )) == NULL )
    {
        hr = MAKE_HRESULT( SEVERITY_ERROR, FACILITY_WIN32, GetLastError() );

        XomTrace( NicMgr, L_ERROR, "NicMgr:(CNicMgr::InitializeARPThread)  Failed to create the wake up event for the ARP thread(%d).  Check system resources. Result = 0x%X", dwId, hr );
        XomNtEvent( XEVENT_XDS_CODE_9, "NicMgr:(CNicMgr::InitializeARPThread)  Failed to create the wake up event for the ARP thread(%d).  Check system resources. Result = 0x%X", dwId, hr );

        DeleteCriticalSection( &( m_pAttachList[dwId]._csGatewayEnetAddr ) );

        goto Exit;
    }

    // create and start admin ticket thread.  LOG IT
    if ( (m_pAttachList[dwId]._hARPThread = CreateThread( NULL, NULL, ARPThread, (LPVOID)dwId, 0, &m_pAttachList[dwId]._dwARPThreadId ) ) == NULL )
    {
        hr = MAKE_HRESULT( SEVERITY_ERROR, FACILITY_WIN32, GetLastError() );

        XomTrace( NicMgr, L_ERROR, "NicMgr:(CNicMgr::InitializeARPThread)  Failed to create the ARP thread(%d).  Check system resources. Result = 0x%X", dwId, hr );
        XomNtEvent( XEVENT_XDS_CODE_10, "NicMgr:(CNicMgr::InitializeARPThread)  Failed to create the ARP thread(%d).  Check system resources. Result = 0x%X", dwId, hr );

        DeleteCriticalSection( &( m_pAttachList[dwId]._csGatewayEnetAddr ) );

        goto Exit;
    }
    
    XOMASSERT( m_pAttachList[dwId]._hARPThread );
    
Exit:
    return hr;
}

//------------------------------------------------------------------
//  TerminateARPThread:  Terminate the ARP thread.
//------------------------------------------------------------------
void CNicMgr::TerminateARPThread( DWORD dwId )
{
    if ( m_pAttachList != NULL )
    {
        // if the thread exists... wipe it...
        if ( m_pAttachList[dwId]._hARPThread != NULL )
        {
            // flag the thread to complete stage.     
            m_pAttachList[dwId]._bEndARPThread = TRUE;
        
            // signal the wakeup events.
            SetEvent( m_pAttachList[dwId]._hARPThreadWakeUp );
            SetEvent( m_pAttachList[dwId]._hARPThreadReponseWait );
    
            // wait for the thread to stop
            WaitForSingleObject( m_pAttachList[dwId]._hARPThread, 1000 );             // only wait for 1 second

            // close the handles
            CloseHandle( m_pAttachList[dwId]._hARPThreadWakeUp );
            CloseHandle( m_pAttachList[dwId]._hARPThreadReponseWait );
            CloseHandle( m_pAttachList[dwId]._hARPThread );
            m_pAttachList[dwId]._hARPThread = NULL;
            
            DeleteCriticalSection( &( m_pAttachList[dwId]._csGatewayEnetAddr ) );

            XomTrace(NicMgr, L_NORMAL, "NicMgr:(CNicMgr::TerminateARPThread)  ARP thread terminated for %d.\n", dwId );
        }
        
    }

}

//------------------------------------------------------------------
//  ARPReceived:  Informs ARP thread that the expected reply
//      was received.
//------------------------------------------------------------------
HRESULT CNicMgr::ARPReceived( DWORD dwId, CEnetAddr* peaDefaultGateway )
{
    HRESULT hr = S_OK;

    m_rwlAttachList.ReadLock();
    
    if ( m_pAttachList == NULL )
    {
        XomTrace( NicMgr, L_ERROR, "CNicMgr::ARPReceived:  ARP received but we dont' have any nic to receive on.");
        hr = E_NOINTERFACE;
        goto Exit;
    }

    XOMASSERT( peaDefaultGateway != NULL );
    XOMASSERT( dwId < m_cNicsCreated );

    // set the ethernet addr value.  Critical section for atomic operation.
    EnterCriticalSection( &( m_pAttachList[dwId]._csGatewayEnetAddr ) );
    memcpy( &(m_pAttachList[ dwId ]._eaDefaultGatewayEnetAddr), peaDefaultGateway, sizeof( CEnetAddr ) );    
    LeaveCriticalSection( &( m_pAttachList[dwId]._csGatewayEnetAddr ) );
    
    SetEvent( m_pAttachList[ dwId ]._hARPThreadReponseWait );

Exit:
    m_rwlAttachList.ReadUnlock();

    return hr;
}


//------------------------------------------------------------------
// Recv Timer thread implementation

//------------------------------------------------------------------
//  RecvThread:  Thread to send arp requests to the default gateway.
//------------------------------------------------------------------
DWORD WINAPI CNicMgr::RecvThread( LPVOID pId )
{
    // get the object... we need a reference per thread.
    CNicMgr *pThis = CNicMgr::GetInstance();

    // perform arp thread actions.
    pThis->RecvThreadInternal( (DWORD)pId );

    // we're done... release the reference
    pThis->ReleaseInstance();
    
    return 0;
}


//------------------------------------------------------------------
//  RecvThreadInternal: Wakes up when necessary to recall the raw 
//      nic receive.
//------------------------------------------------------------------
void CNicMgr::RecvThreadInternal( DWORD dwId )
{
    HRESULT hr = S_OK;
    DWORD dwWaitRes = 0;
    BOOL  bSendArp = TRUE;
    DWORD dwNumOfRetries = 0;

    // check the attach list.
    m_rwlAttachList.ReadLock();

    if ( m_pAttachList == NULL )
    {
        m_rwlAttachList.ReadUnlock();
        return;
    }
    
    m_pAttachList[dwId]._bEndRecvThread = FALSE;
    
    m_rwlAttachList.ReadUnlock();
    
    // the inner functions of this thread.
    while ( !m_pAttachList[dwId]._bEndRecvThread ) 
    {   
        // setup the receive.
        hr = RecvPacket( &(m_pAttachList[dwId]) );
        if ( FAILED(hr) )
        {
            dwWaitRes = m_pAttachList[dwId]._dwRetryWait;
        }
        else
        {
            dwWaitRes = INFINITE;
            dwNumOfRetries = 0;
        }
            
        // wait for a request to retry the receive.
        // NOTE:  We don't want this thread running unnecesarily... only when required.  
        //      As a result it will only wake when called.
        dwWaitRes = WaitForSingleObject( m_pAttachList[dwId]._hRecvRetry, dwWaitRes );
                
        switch( dwWaitRes )
        {            
            case WAIT_OBJECT_0:
                {
                    XomTrace( NicMgr, L_LOW,  "NicMgr:(CNicMgr::RecvThreadInternal)  The Receiver thread is awake and setting up the raw nic receive.  Id: %d", dwId );
                }
                break;
            case WAIT_TIMEOUT:
                {
                    dwNumOfRetries++;

                    XomTrace( NicMgr, L_ERROR, "NicMgr:(CNicMgr::RecvThreadInternal)  Receiver retry thread Id %d has attempted to bind to rzw nic receive %d number of times.  Please investigate why this is failing.", dwId );

                    // check 
                    if ( ( dwNumOfRetries % m_pAttachList[dwId]._dwRetryEventThrottle) == 0 )
                    {
                        XomNtEvent( XEVENT_XDS_CODE_11, "NicMgr:(CNicMgr::RecvThreadInternal)  Receiver retry thread Id %d has attempted to bind to rzw nic receive %d number of times.  Please investigate why this is failing.", dwId );
                    }
                }
                break;
            case WAIT_ABANDONED:
                {
                    // ok this should never happen... why?
                    XomTrace( NicMgr, L_ERROR, "NicMgr:(CNicMgr::RecvThreadInternal)  The thread wait was abandoned, this usually means the event has been lost.  Closing Recevier Retry thread.  This is catastophic since XDS can no longer recover on failed receives.  Please restart this service.  Id:  %d", dwId );
                    XomNtEvent( XEVENT_XDS_CODE_12, "NicMgr:(CNicMgr::RecvThreadInternal)  The thread wait was abandoned, this usually means the event has been lost.  Closing Recevier Retry thread.  This is catastophic since XDS can no longer recover on failed receives.  Please restart this service.  Id:  %d", dwId );
                    m_pAttachList[dwId]._bEndRecvThread = TRUE;
                }
                break;
            default:
                {
                    XOMASSERT( !"Unexpected response from WaitForSingleObject" );
                    XomTrace( NicMgr, L_WARNING,  "NicMgr:(CNicMgr::RecvThreadInternal) WaitForSingleObject has returned an unexpected value.  Please investigate this problem.  It may require an update to the NicMgr binaries.  Id:  %d", dwId );
                    XomNtEvent( XEVENT_XDS_CODE_13, "NicMgr:(CNicMgr::RecvThreadInternal) WaitForSingleObject has returned an unexpected value.  Please investigate this problem.  It may require an update to the NicMgr binaries.  Id:  %d",  dwId );
                }
        }                     

    }
}


//------------------------------------------------------------------
//  InitializeRecvThread:  
//------------------------------------------------------------------
HRESULT CNicMgr::InitializeRecvThread( DWORD dwId )
{
    HRESULT hr = S_OK;

    // set the flag for managing the life of the ARP thread.
    m_pAttachList[dwId]._bEndRecvThread = FALSE;
    
    // create thread ready event.
    if ( ( m_pAttachList[dwId]._hRecvRetry = CreateEvent( NULL, FALSE, FALSE, NULL )) == NULL )
    {
        hr = MAKE_HRESULT( SEVERITY_ERROR, FACILITY_WIN32, GetLastError() );

        XomTrace( NicMgr, L_ERROR, "NicMgr:(CNicMgr::InitializeRecvThread)  Failed to create the retry event for the retry thread(%d).  Check system resources. Result = 0x%X", dwId, hr );
        XomNtEvent( XEVENT_XDS_CODE_14, "NicMgr:(CNicMgr::InitializeRecvThread)  Failed to create the retry event for the retry thread(%d).  Check system resources. Result = 0x%X", dwId, hr );

        goto Exit;
    }

    // create and start admin ticket thread.  LOG IT
    if ( (m_pAttachList[dwId]._hRecvThread = CreateThread( NULL, NULL, RecvThread, (LPVOID)dwId, 0, &m_pAttachList[dwId]._dwRecvThreadId ) ) == NULL )
    {
        hr = MAKE_HRESULT( SEVERITY_ERROR, FACILITY_WIN32, GetLastError() );

        XomTrace( NicMgr, L_ERROR, "NicMgr:(CNicMgr::InitializeRecvThread)  Failed to create the Recv thread(%d).  Check system resources. Result = 0x%X", dwId, hr );
        XomNtEvent( XEVENT_XDS_CODE_15, "NicMgr:(CNicMgr::InitializeRecvThread)  Failed to create the Recv thread(%d).  Check system resources. Result = 0x%X", dwId, hr );

        goto Exit;
    }

    
    XOMASSERT( m_pAttachList[dwId]._hRecvThread );
    
Exit:
    return hr;
}

//------------------------------------------------------------------
//  TerminateRecvThread:  Terminate the Recv retry thread.
//------------------------------------------------------------------
void CNicMgr::TerminateRecvThread( DWORD dwId )
{
    if ( m_pAttachList != NULL )
    {
        // if the thread exists... wipe it...
        if ( m_pAttachList[dwId]._hRecvThread != NULL )
        {
            // flag the thread to complete stage.     
            m_pAttachList[dwId]._bEndRecvThread = TRUE;
        
            // signal the wakeup events.
            SetEvent( m_pAttachList[dwId]._hRecvRetry );
    
            // wait for the thread to stop
            WaitForSingleObject( m_pAttachList[dwId]._hRecvThread, 1000 );             // only wait for 1 second

            // close the handles
            CloseHandle( m_pAttachList[dwId]._hRecvRetry );
            CloseHandle( m_pAttachList[dwId]._hRecvThread );
            m_pAttachList[dwId]._hRecvThread = NULL;
            
            XomTrace(NicMgr, L_NORMAL, "NicMgr:(CNicMgr::TerminateRecvThread)  Recv retry thread terminated for %d.\n", dwId );
        }
        
    }

}


//-----------------------------------------------------------------------------
//  Callback
//-----------------------------------------------------------------------------
void CALLBACK PacketIoComplete(DWORD dwErr, DWORD cbRecv, LPOVERLAPPED lpo)
{
    NicMgrNode::XDS_OVERLAPPED *    pxo     = NULL;
    NicMgrNode *                    pnmNode = NULL;
    
    XOMASSERT( lpo != NULL );
    
    // ensure we have an overlap.
    if ( lpo == NULL )
    {
        XomTrace( NicMgr, L_ERROR, "PacketIoComplete:  The Overlapped structure is NULL.  XDS is unable to determine which Nic had this problem.  A system restart is necessary.  Error=0x%X", dwErr );
        XomNtEvent( XEVENT_XDS_CODE_16, "PacketIoComplete:  The Overlapped structure is NULL.  XDS is unable to determine which Nic had this problem.  A system restart is necessary.  Error=0x%X", dwErr );
        return;
    }

    // Retrieve XDS_OVERLAPPED record holding the overlapped structure. This will tell us 
    // whether it was a xmit or recv IO operation.
    pxo = CONTAINING_RECORD(lpo, NicMgrNode::XDS_OVERLAPPED, _o);    
    XOMASSERT( pxo != NULL );

    // The XDS_OVERLAPPED struct has a pointer back to its parent, so we can retrieve the 
    // NicMgrNode.
    pnmNode = pxo->_pNicMgrNode;
    XOMASSERT( pnmNode != NULL );

    // Determine type of IO operation and call appropriate worker function
    if (pxo->_ioType == NicMgrNode::IO_RECV)
    {
        PacketRecvComplete(dwErr, cbRecv, pnmNode);
    }
    else if (pxo->_ioType == NicMgrNode::IO_XMIT)
    {
        CNicMgr::GetInstance()->OverlappedFree(pxo);
        PacketXmitComplete(dwErr, cbRecv, pnmNode);
    }
    else
    {
        // super duper bad. should never happen.
        XomTrace(NicMgr, L_ERROR, "PacketIoComplete: Unknown IO type.  Error=0x%X", dwErr);
        XOMASSERT( FALSE );
    }

}

//------------------------------------------------------------------
//  PacketXmitComplete:  determine what to do with this packet.
//------------------------------------------------------------------
void PacketXmitComplete(DWORD dwErr, DWORD cbRecv, NicMgrNode *pnmNode)
{
    // not much to do

    // release the instance created in Transmit (don't want to shut down with pending 
    // IO)...
    CNicMgr::ReleaseInstance();
}


//------------------------------------------------------------------
//  PacketRecvComplete:  determine what to do with this packet.
//------------------------------------------------------------------
void PacketRecvComplete(DWORD dwErr, DWORD cbRecv, NicMgrNode *pnmNode)
{
    HRESULT hr = S_OK;
    CNicMgr *pNicMgr = CNicMgr::GetInstance();
    CXdsMain *pXds = CXdsMain::GetInstance();
    PacketNode *pPacket = NULL;
    LIST_ENTRY packetList;
    InitializeListHead(&packetList);

    XOMASSERT( pXds != NULL );
    XOMASSERT( pNicMgr != NULL );

    // release the instance created in RecvPacket... we already have a reference from this point.
    CNicMgr::ReleaseInstance();

    if ( pXds == NULL || pNicMgr == NULL )
    {
        if ( pXds != NULL )
        {
            CXdsMain::ReleaseInstance();
        }
        if ( pNicMgr != NULL )
        {
            CNicMgr::ReleaseInstance();
        }

        return;
    }

    pNicMgr->ReaderLock();
    
    // check the error value.    
    if ( dwErr != NO_ERROR )
    {
        XomTrace( NicMgr, L_ERROR, "PacketRecvComplete:  XDS encountered an error while waiting on this NIC.  Please investigate.  Error=0x%X, Id=%d", dwErr, pnmNode->_dwId );
        XomNtEvent( XEVENT_XDS_CODE_17, "PacketRecvComplete:  XDS encountered an error while waiting on this NIC.  Please investigate.  Error=0x%X, Id=%d", dwErr, pnmNode->_dwId );

        // wake the receiver thread and tell it to retry with this nic
        SetEvent( pnmNode->_hRecvRetry );
        goto Exit;
    }

    // Rawnic returns one or more packets in the buffer. Each packet is 
    // prefixed by a WORD that contains the size of the packet. Process the 
    // buffer and put each packet in a packet node.
    
    BYTE* pb       = pnmNode->_recvOverlapped._buffer;
    DWORD cb       = cbRecv;
    WORD  cbPacket = 0;

    while(cb > 0)
    {
        if(cb < sizeof(WORD))
        {
            XomNtEvent( XEVENT_XDS_CODE_18, "Rawnic returned invalid buffer. cb < sizeof(WORD)");
            break;
        }
        
        cbPacket = *(WORD*)pb;

        if(cbPacket == 0 ||
           cbPacket > sizeof(pPacket->m_Data) ||
           cb < sizeof(WORD) + cbPacket)
        {
            XomNtEvent( XEVENT_XDS_CODE_19, "Rawnic returned invalid buffer. Invalid packet size");
            break;
        }
        
        // allocate packet and copy data
        pPacket = pXds->GetPacketNode();
        if (pPacket == NULL)
        {
            XomNtEvent( XEVENT_XDS_CODE_20,  "Failed to allocate packet. Out of memory?");
            break;
        }
        memcpy(pPacket->m_Data, pb + sizeof(WORD), cbPacket);
        pPacket->m_cData = cbPacket;
        pPacket->m_dwNicId = pnmNode->_dwId;
        
        // put packet in the list
        InsertTailList(&packetList, &pPacket->m_Link);
        pPacket = NULL;

        // adjust
        pb += sizeof(WORD) + cbPacket;
        cb -= sizeof(WORD) + cbPacket;
    }

    if(IsListEmpty(&packetList))
    {
        XomNtEvent( XEVENT_XDS_CODE_21, "Rawnic returned invalid buffer. No packets");
    }
    
    // now that we have the packet(s)... let's allow the nic to receive some 
    // more.  Tell the receiver thread to continue.
    SetEvent( pnmNode->_hRecvRetry );
    
    // process packets
    while(!IsListEmpty(&packetList))
    {
        LIST_ENTRY* ple = RemoveHeadList(&packetList);
        pPacket = CONTAINING_RECORD(ple, PacketNode, m_Link);
        pNicMgr->ProcessPacket(pnmNode, pPacket);
        pXds->ReleasePacketNode( pPacket );
        pPacket = NULL;
    }

Exit:
    
    pNicMgr->ReaderUnlock();
    CXdsMain::ReleaseInstance();
    CNicMgr::ReleaseInstance();
    
    return;
}

void CNicMgr::ProcessPacket(NicMgrNode* pnmNode, PacketNode* pPacket)
{
    CXdsMain *pXds = CXdsMain::GetInstance();
    HRESULT hr;
    USHORT usType = 0;
    DWORD dwEtherHdrSize = sizeof(CEnetHdr);
    DWORD dwEtherHdrType = ETHERNET_HEADER_TYPE_NORMAL;
    CEnetHdr* pEnetHdr = NULL;
    DWORD cb = pPacket->m_cData;
    
    pEnetHdr = pPacket->GetEnetHdr();
    usType = pEnetHdr->_wType;

    // ensure the data received is at least
    if (cb < sizeof(CEnetHdr))
    {
        // make info traces... this isn't important enough for an error log.
        XomTrace( NicMgr, L_ERROR, "PacketRecvComplete:  Frame (%d bytes) is smaller than CEnetHdr (%d bytes).  Id=%d", cb, sizeof(CEnetHdr), pnmNode->_dwId );
        goto Exit;
    }

    // check if it's a Ieee header.
    if ( ISIEEEHDR( pPacket->m_Data ) )
    {
        CIeeeHdr * pIeeeHdr = pPacket->GetIeeeHdr();

        if ( cb < sizeof(CIeeeHdr) )
        {
            // make info traces... this isn't important enough for an error log.
            XomTrace(NicMgr, L_ERROR, "PacketRecvComplete:  Frame (%d bytes) is smaller than CIeeeHdr (%d bytes).  Id=%d", cb, sizeof(CIeeeHdr), pnmNode->_dwId );
            goto Exit;
        }

        if (!pIeeeHdr->IsEnetFrame())
        {
            char szHex[ (sizeof(CIeeeHdr) * 2) + 1 ] = {0};
            BinToHex( (char*)pIeeeHdr, sizeof(CIeeeHdr), szHex );
            XomTrace(NicMgr, L_ERROR, "PacketRecvComplete:  Frame has unrecognized ethernet header (%s).  Id=%d", szHex, pnmNode->_dwId );
            goto Exit;
        }

        // Update the frame type from the IEEE header
        usType = pIeeeHdr->_wTypeIeee;
        dwEtherHdrSize = sizeof(CIeeeHdr);
        dwEtherHdrType = ETHERNET_HEADER_TYPE_IEEE;

    }

    // look at the MAC addrs on the packet.
    XomTrace(NicMgr, L_NORMAL, "PacketRecvComplete:  Packet From:  %.2X-%.2X-%.2X-%.2X-%.2X-%.2X   To: %.2X-%.2X-%.2X-%.2X-%.2X-%.2X.  Type = %d  Id = %d Size = %d",
                                pEnetHdr->_eaSrc._ab[0],
                                pEnetHdr->_eaSrc._ab[1],
                                pEnetHdr->_eaSrc._ab[2],
                                pEnetHdr->_eaSrc._ab[3],
                                pEnetHdr->_eaSrc._ab[4],
                                pEnetHdr->_eaSrc._ab[5],
                                pEnetHdr->_eaDst._ab[0],
                                pEnetHdr->_eaDst._ab[1],
                                pEnetHdr->_eaDst._ab[2],
                                pEnetHdr->_eaDst._ab[3],
                                pEnetHdr->_eaDst._ab[4],
                                pEnetHdr->_eaDst._ab[5],
                                usType,
                                pnmNode->_dwId,
                                cb
            );


    // Determine the type of the packet that we received.
    switch( usType )
    {
    case ENET_TYPE_ARP:
        {
            CArpMsg *parpMsg = pPacket->GetArpMsg();

            // ensure this a valid arp packet
            if ( cb >= ( c_dwARPPacketSize + dwEtherHdrSize )
                &&  parpMsg->_wHrd == ARP_HWTYPE_ENET
                &&  parpMsg->_wPro == ENET_TYPE_IP
                &&  parpMsg->_bHln == sizeof(CEnetAddr)
                &&  parpMsg->_bPln == sizeof(CIpAddr)  )
            {
                XomTrace( NicMgr, L_LOW, "PacketRecvComplete:  Got an ARP.  Id = %d", pnmNode->_dwId );

                // manage the ARP request.
                ManageARP( pPacket );

                break;
            }

            // otherwise, handle like an other packet.
        }
    case ENET_TYPE_IP:
        {
            CIpHdr *pIPHdr = pPacket->GetIPHdr();

            // we only want UDP traffic... toss the rest away.
            if ( pIPHdr->_bProtocol == IPPROTO_UDP )
            {
                // alrighty... we like this guy... let's get him into our buffer and post to the completion port
                hr = pXds->QueuePacket( pPacket );
                if ( FAILED(hr) )
                {
                    XomNtEvent( XEVENT_XDS_CODE_22, "PacketRecvComplete:  Failed to save packet.  0x%X", hr );
                    XomTrace( NicMgr, L_ERROR, "PacketRecvComplete:  Failed to save packet.  0x%X", hr );
                    goto Exit;
                }
            }
            else if( pIPHdr->_bProtocol == IPPROTO_ICMP )
            {
                if(dwEtherHdrType != ETHERNET_HEADER_TYPE_NORMAL)
                {
                    XomNtEvent( XEVENT_XDS_HACK_0, "ProcessPacket: no support for ICMP with IEEE ethernet header");
                    goto Exit;
                }
                RecvIcmp(pnmNode, pPacket);
            }
        }
        break;
    default:
        {
            // TODO:  (lohab) Do I want to log this?
            XomTrace( NicMgr, L_ERROR, "PacketRecvComplete:  Received unknown Ethernet hearder type 0x%X.  Is this expected?  Please investivate.", pEnetHdr->_wType );
        }
    }

Exit:
    
    return;
}

// RecvIcmp
// Process and reply to ICMP echo (ping)
void CNicMgr::RecvIcmp(NicMgrNode* pnmNode, PacketNode* pPacket)
{
    CEnetHdr *   pEnetHdr       = (CEnetHdr*) pPacket->m_Data;
    CIpHdr *     pIpHdr         = (CIpHdr*)   (pEnetHdr + 1);
    CIcmpHdr *   pIcmpHdr       = (CIcmpHdr*) (pIpHdr + 1);
    UINT         cb             = pPacket->m_cData;
    UINT         cbIcmp;
    CEnetAddr    eaT;
    CIpAddr      ipaT;
    
    if (cb < sizeof(CEnetHdr) + sizeof(CIpHdr) + sizeof(CIcmpHdr))
    {
        XomNtEvent( XEVENT_XDS_HACK_1, "RecvIcmp: packet is too smal to be an Icmp packet");
        return;
    }

    cbIcmp = cb - sizeof(CEnetHdr) - sizeof(CIpHdr);

    if (tcpipxsum(0, pIcmpHdr, cbIcmp) != 0xFFFF)
    {
        XomNtEvent( XEVENT_XDS_HACK_2, "RecvIcmp: packet checksum failed");
        return;
    }

    if (pIcmpHdr->_bType != ICMPTYPE_ECHO_REQUEST)
    {
        XomNtEvent( XEVENT_XDS_HACK_3, "RecvIcmp: No support for ICMP <%u/%u>", pIcmpHdr->_bType, pIcmpHdr->_bCode);
        return;
    }

    // Reverse the ethernet addresses
    eaT                  = pEnetHdr->_eaSrc;
    pEnetHdr->_eaSrc     = pEnetHdr->_eaDst;
    pEnetHdr->_eaDst     = eaT;

    // Reverse the IP addresses and recompute the checksum
    ipaT                 = pIpHdr->_ipaSrc;
    pIpHdr->_ipaSrc      = pIpHdr->_ipaDst;
    pIpHdr->_ipaDst      = ipaT;
    pIpHdr->_wChecksum   = 0;
    pIpHdr->_wChecksum   = (WORD)~tcpipxsum(0, pIpHdr, sizeof(CIpHdr));

    // Change the type to ICMPTYPE_ECHO_REPLY and recompute the checksum
    pIcmpHdr->_bType     = ICMPTYPE_ECHO_REPLY;
    pIcmpHdr->_wChecksum = 0;
    pIcmpHdr->_wChecksum = (WORD)~tcpipxsum(0, pIcmpHdr, cbIcmp);

    // Transmit the reply on the same transport as it was received
    Transmit(pnmNode->_dwId, pPacket->m_Data, pPacket->m_cData);

    return;
}    

// ---------------------------------------------------------------------------------------
// CNicMgr::XmitOverlappedAlloc
//
// Allocate a new XDS_OVERLAPPED structure from the lookaside list. This allows 
// simultaneous pending xmits.
// 
// Returns: new XDS_OVERLAPPED ready for immediate use, or NULL if unable to allocate 
// memory.
// ---------------------------------------------------------------------------------------
NicMgrNode::XDS_OVERLAPPED* CNicMgr::XmitOverlappedAlloc(NicMgrNode *pnmNode)
{
    NicMgrNode::XDS_OVERLAPPED *pOverlapped;

    // This check will limit the number of outstanding overlappeds we will allocate.  
    // Without it, we are only limited by available memory.
    if (m_cOverlappedsAllocated >= NICMGR_XMIT_MAX_PARALLELIO)
    {
        return NULL;
    }

    pOverlapped = (NicMgrNode::XDS_OVERLAPPED*)m_overlappedLookAside.Alloc();
    if (pOverlapped)
    {
        pOverlapped->Reset();
        pOverlapped->_ioType = NicMgrNode::IO_XMIT;
        pOverlapped->_pNicMgrNode = pnmNode;
        InterlockedIncrement((LONG*)&m_cOverlappedsAllocated);
    }
    return pOverlapped;
}

// ---------------------------------------------------------------------------------------
// CNicMgr::OverlappedFree
//
// Return item to lookaside list. May end up freeing the memory if too many packets 
// stored.
// ---------------------------------------------------------------------------------------
void CNicMgr::OverlappedFree(NicMgrNode::XDS_OVERLAPPED *pOverlapped)
{
    XOMASSERT(pOverlapped);
    m_overlappedLookAside.Free(pOverlapped);
    InterlockedDecrement((LONG*)&m_cOverlappedsAllocated);
}

//-----------------------------------------------------------------------------
//  Local Function implementation
//-----------------------------------------------------------------------------

char * CEnetAddr::Str() const
{
    STATIC_BUFFER(CEnetAddrStr, 32, 18);
    _snprintf(pch, cch, "%02X-%02X-%02X-%02X-%02X-%02X", _ab[0], _ab[1], _ab[2], _ab[3], _ab[4], _ab[5]);
    return(pch);
}

