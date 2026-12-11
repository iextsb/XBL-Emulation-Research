//-----------------------------------------------------------------------------
//  Microsoft (R) Xbox Diagnostics Server (XDS) (tm). 
//  Copyright (C) 2002. All rights reserved.
//
//  FILE: XdsCache.cpp
//
//  Implementation for the Xds memory cache.
//-----------------------------------------------------------------------------

//--------------------------------------------------------------------
// Includes
//--------------------------------------------------------------------
#include "StdAfx.h"

#include "XdsMain.h"
#include "NetStructs.h"

#include "XdsCache.h"


//--------------------------------------------------------------------
// Definitions
//--------------------------------------------------------------------

// used for logging and debugging
XomDefineArea(DOS);

//--------------------------------------------------------------------
// CONSTANTS
//--------------------------------------------------------------------
const UINT c_iHashTableOverheadPct = 100;   // percent overhead to add to hash tables
const DWORD c_dwInfractionInterval = 60;    // infractions per # of seconds

//--------------------------------------------------------------------
//  HashTable -- definitions.
//--------------------------------------------------------------------

DECLARE_HASH_TABLE(XdsCache);

DWORD XdsCacheHashCompute( CXdsCacheNode *pCacheNode )
{
    ASSERT( pCacheNode );
    return ( 26821 ^ pCacheNode->_dwIP ^ 250682837  );
}

BOOL XdsCacheHashCompare( CXdsCacheNode *pCNode1, CXdsCacheNode *pCNode2)
{
    ASSERT( pCNode1 );
    ASSERT( pCNode2 );
    return ( pCNode1->_dwIP == pCNode2->_dwIP );
}


//--------------------------------------------------------------------
//  Local Function Declarations
//--------------------------------------------------------------------
DWORD GetCurrentTimeInSeconds();

//--------------------------------------------------------------------
// Class:  CHashTable
//--------------------------------------------------------------------

//--------------------------------------------------------------------
// Class:  CHashTable
//--------------------------------------------------------------------
BOOL CHashTable::Init(UINT cEnt, PFNHCOMPUTE pfnCompute, PFNHCOMPARE pfnCompare)
{
    // Base the number of buckets we allocate on the maximum number of entries, scaled
    // up by a constant factor and then rounded up to the next highest prime number.
    // The idea is to keep hash collisions to a minimum at the cost of additional memory.

    UINT cBucket = cEnt * (100 + c_iHashTableOverheadPct) / 100;

    static DWORD s_adwPrimes[] = { 37,59,89,139,227,359,577,929,1499,2423,3919,6337,10253,16573,
        26821,43391,70207,113591,183797,297377,481171,778541,1259701,2038217,3297913,5336129,
        8633983,13970093,22604069,36574151,59178199,95752333,154930511,250682837,405613333,
        656296153,1061909479,1718205583,2780115059,0xFFFFFFFF};

    DWORD * pdwPrime = s_adwPrimes;
    for (; cBucket > *pdwPrime; pdwPrime++) ;
    cBucket = *pdwPrime;

    _ple = new LIST_ENTRY[cBucket];

    if (_ple == NULL)
    {
        return(FALSE);
    }

    ZeroMemory(_ple, cBucket * sizeof(LIST_ENTRY));
    
    _cBucket    = cBucket;
    _cEnt       = 0;
    _pfnCompute = pfnCompute;
    _pfnCompare = pfnCompare;

    for (LIST_ENTRY * ple = _ple; cBucket > 0; --cBucket, ++ple)
    {
        InitializeListHead(ple);
    }

    return(TRUE);
}

//--------------------------------------------------------------------
// CHashTable::Term
//--------------------------------------------------------------------
void CHashTable::Term()
{
    delete _ple;
    _ple = NULL;
}

//--------------------------------------------------------------------
// CHashTable::Lookup
//--------------------------------------------------------------------
LIST_ENTRY * CHashTable::Lookup(LIST_ENTRY * pleLok)
{
    LIST_ENTRY * pleHead = &_ple[_pfnCompute(pleLok) % _cBucket];
    
    for (LIST_ENTRY * ple = pleHead->Flink; ple != pleHead; ple = ple->Flink)
    {
        if (_pfnCompare(pleLok, ple))
        {
            return(ple);
        }
    }

    return(NULL);
}

//--------------------------------------------------------------------
// CHashTable::Insert
//--------------------------------------------------------------------
void CHashTable::Insert(LIST_ENTRY * pleIns)
{
    ASSERT( NULL == pleIns->Flink );
    LIST_ENTRY * pleHead = &_ple[_pfnCompute(pleIns) % _cBucket];
    InsertTailList(pleHead, pleIns);
    _cEnt += 1;
}

//--------------------------------------------------------------------
// CHashTable::Delete
//--------------------------------------------------------------------
void CHashTable::Delete(LIST_ENTRY * pleDel)
{
    ASSERT( pleDel->Flink );
    ASSERT( pleDel == Lookup(pleDel) );
    RemoveEntryList(pleDel);
    pleDel->Flink = NULL;

    ASSERT(_cEnt > 0);
    _cEnt -= 1;
}


//--------------------------------------------------------------------
// Class:  CXdsCache
//--------------------------------------------------------------------

CXdsCache::CXdsCache( )
{
    m_pMCHash       = NULL; 
    m_pMCList       = NULL; 
    m_cCacheSize    = 0;    
    ZeroMemory( &m_leMCLru, sizeof( m_leMCLru ) ); 
    m_cEntryLifeTime = 0;
}

CXdsCache::~CXdsCache()
{
    // if the hash still exists... call terminate.
    if ( m_pMCHash ) 
    {
        Term();
    }
}

//--------------------------------------------------------------------
// Init: Initialize the cache 
//--------------------------------------------------------------------
HRESULT CXdsCache::Init( DWORD dwEntryLifeInSeconds, DWORD cCacheSize, DWORD cHashSize, DWORD dwAcceptableInfactionLimit )
{
    HRESULT hr = S_OK;
    
    // save the entry life time.
    m_cEntryLifeTime = dwEntryLifeInSeconds;

    // save the cache size
    m_cCacheSize = cCacheSize;

    // save the hash size
    m_cHashSize = cHashSize;

    // save the infraction limit.
    m_cInfractionLimit = dwAcceptableInfactionLimit;

    InitializeListHead( &m_leMCLru );

    m_rwMCListLock.WriteLock();
    
    // allocate and zero-fill the cache nodes
    m_pMCList = new CXdsCacheNode[cCacheSize];
    if ( NULL == m_pMCList )
    {
        XomNtEvent(XEVENT_XDS_CODE_25, "CXdsCache::Init(): failed to allocate %d bytes for Cache Nodes entries.", cCacheSize*sizeof(CXdsCacheNode));
        hr = E_FAIL;
        goto Exit;
    }
    ZeroMemory(m_pMCList, cCacheSize * sizeof(CXdsCacheNode));

    // initialize the list.
    for ( DWORD dwX = 0; dwX < cCacheSize; dwX ++ )
    {
        m_pMCList[dwX]._dwFirstAccess  = 0;
        m_pMCList[dwX]._dwIP = 0;
        m_pMCList[dwX]._hash.Blink = m_pMCList[dwX]._hash.Flink = NULL;
        InsertHeadList( &m_leMCLru, &(m_pMCList[dwX]._lru) );
    }

    // create the hash table.
    m_pMCHash = new CXdsCacheHash;
    if ( NULL == m_pMCHash || !m_pMCHash->Init(cHashSize) )
    {
        XomNtEvent(XEVENT_XDS_CODE_26, "CXdsCache::Init(): failed to allocate hash table.");
        hr = E_FAIL;
        goto Exit;
    }

    XomTrace(DOS, L_NORMAL, "CXdsCache::Init(): configured cache hash table with %d entries in %d hash buckets.", cHashSize, m_pMCHash->GetBucketCount());

Exit:

    m_rwMCListLock.WriteUnlock();

    return hr;

}

//--------------------------------------------------------------------
// ReInit: re-initialize the cache -- blow away evrythign and start 
//      over.  Use the old setting though...
//--------------------------------------------------------------------
HRESULT CXdsCache::ReInit()
{
    return ReInit( m_cEntryLifeTime, m_cCacheSize, m_cHashSize , m_cInfractionLimit );
}

//--------------------------------------------------------------------
// ReInit: re-initialize the cache -- blow away evrythign and start 
//      over.
//--------------------------------------------------------------------
HRESULT CXdsCache::ReInit( DWORD dwEntryLifeInSeconds, DWORD cCacheSize, DWORD cHashSize, DWORD dwAcceptableInfactionLimit )
{
    HRESULT hr = S_OK;
    
    // save the entry life time.
    m_cEntryLifeTime = dwEntryLifeInSeconds;

    // save the cache size
    m_cCacheSize = cCacheSize;

    // save the hash size
    m_cHashSize = cHashSize;

    // save the infraction limit.
    m_cInfractionLimit = dwAcceptableInfactionLimit;
    
    InitializeListHead( &m_leMCLru );

    m_rwMCListLock.WriteLock();

    delete m_pMCHash; 
    delete m_pMCList;

    m_pMCHash = NULL;
    m_pMCList = NULL;
    
    // allocate and zero-fill the cache nodes
    m_pMCList = new CXdsCacheNode[cCacheSize];
    if ( NULL == m_pMCList )
    {
        XomNtEvent(XEVENT_XDS_CODE_27, "CXdsCache::Init(): failed to allocate %d bytes for Cache Nodes entries.", cCacheSize*sizeof(CXdsCacheNode));
        hr = E_FAIL;
        goto Exit;
    }
    ZeroMemory(m_pMCList, cCacheSize * sizeof(CXdsCacheNode));

    // initialize the list.
    for ( DWORD dwX = 0; dwX < cCacheSize; dwX ++ )
    {
        m_pMCList[dwX]._dwFirstAccess  = 0;
        m_pMCList[dwX]._dwIP = 0;
        m_pMCList[dwX]._hash.Blink = m_pMCList[dwX]._hash.Flink = NULL;
        InsertHeadList( &m_leMCLru, &(m_pMCList[dwX]._lru) );
    }

    // create the hash table.
    m_pMCHash = new CXdsCacheHash;
    if ( NULL == m_pMCHash || !m_pMCHash->Init(cHashSize) )
    {
        XomNtEvent(XEVENT_XDS_CODE_28, "CXdsCache::Init(): failed to allocate hash table.");
        hr = E_FAIL;
        goto Exit;
    }

    XomTrace(DOS, L_NORMAL, "CXdsCache::Init(): configured cache hash table with %d entries in %d hash buckets.", cHashSize, m_pMCHash->GetBucketCount());

Exit:

    m_rwMCListLock.WriteUnlock();

    return hr;

}


//--------------------------------------------------------------------
// Term:  terminate the cache
//--------------------------------------------------------------------
void CXdsCache::Term()
{
    m_rwMCListLock.WriteLock();
    delete m_pMCHash; 
    delete m_pMCList;

    m_pMCHash = NULL;
    m_pMCList = NULL;

    m_rwMCListLock.WriteUnlock();

    m_cCacheSize = 0;    
    ZeroMemory( &m_leMCLru, sizeof( m_leMCLru ) ); 
    m_cEntryLifeTime = 0;
    
}
    
//--------------------------------------------------------------------
// Add:  Add this key to the cache list.
//--------------------------------------------------------------------
HRESULT CXdsCache::Add( DWORD dwIP )
{
    HRESULT hr = S_OK;
    CXdsCacheNode *pNewNode = NULL;
    CXdsCacheNode mcDummy = {0};
    
    m_rwMCListLock.WriteLock();

    // ensure we have objects.
    if ( m_pMCList == NULL )
    {
        // no lists... so just let it do the regular path.
        hr = S_OK;
        goto Exit;
    }

    // see if this entry already exists... if it does... just update it.
    mcDummy._dwIP = dwIP;
    pNewNode = m_pMCHash->Lookup( &mcDummy );
    if ( pNewNode == NULL )
    {
        // get the last entry in the list.
        LIST_ENTRY* ple = RemoveTailList( &m_leMCLru );
        pNewNode = CONTAINING_RECORD( ple, CXdsCacheNode, _lru );
        ASSERT( pNewNode != NULL );
    
        if ( pNewNode->_hash.Blink != NULL )
        {
            m_pMCHash->Delete( pNewNode );
        }        

        // set the key
        pNewNode->_dwIP = dwIP;
        pNewNode->_dwInfractions = pNewNode->_dwFirstAccess = GetCurrentTimeInSeconds();
        pNewNode->_dwFirstAccess = 0;

        // insert in the hash table.
        m_pMCHash->Insert( pNewNode );
    }

    // setup the new node.
    pNewNode->_dwInfractions++;
    if ( pNewNode->_dwInfractions > m_cInfractionLimit &&
        pNewNode->_dwFirstAccess < GetCurrentTimeInSeconds() + c_dwInfractionInterval ) 
    {
        pNewNode->_dwFirstAccess = GetCurrentTimeInSeconds();
        pNewNode->_dwInfractions = 0;
    }

    // insert in the front of the lru list.
    InsertHeadList( &m_leMCLru, &(pNewNode->_lru) );

Exit:
    
    // put the node at the front of the list.
    m_rwMCListLock.WriteUnlock();

    pNewNode = NULL;

    return hr;
    
}
    
//--------------------------------------------------------------------
// Find:  Lookup the key in the cache list.
//--------------------------------------------------------------------
BOOL CXdsCache::Find( DWORD dwIP )
{
    CXdsCacheNode *pNewNode = NULL;
    CXdsCacheNode mcItem = {0};
    BOOL bRes = TRUE;
    DWORD dwTimeDiff = 0;
    DWORD dwCurrentTimeInSecs = 0;
    
    m_rwMCListLock.ReadLock();

    // ensure we have objects.
    if ( m_pMCList == NULL )
    {
        // no lists... so just let it do the regular path.
        bRes = FALSE;
        goto Exit;
    }
    
    // look for the entry
    mcItem._dwIP = dwIP;
    pNewNode = m_pMCHash->Lookup( &mcItem );
    if ( pNewNode == NULL )
    {
        // doesn't exist... return false.
        bRes = FALSE;
        goto Exit;
    }

    // check the time... 
    dwCurrentTimeInSecs = GetCurrentTimeInSeconds();
    dwTimeDiff = dwCurrentTimeInSecs - pNewNode->_dwFirstAccess;

    // see if the difference is greater than the interval.
    if ( m_cEntryLifeTime < dwTimeDiff || ( pNewNode->_dwInfractions != 0 ) )
    {
        bRes = FALSE;
        goto Exit;
    }

Exit:    
    m_rwMCListLock.ReadUnlock();

    return bRes;
}

//--------------------------------------------------------------------
// Remove:  remove the entry from teh cache list.
//--------------------------------------------------------------------
BOOL CXdsCache::Remove( DWORD dwIP )
{
    CXdsCacheNode *pNewNode = NULL;
    CXdsCacheNode mcItem = {0};
    BOOL bRes = TRUE;
    DWORD dwTimeDiff = 0;
    DWORD dwCurrentTimeInSecs = 0;
    
    m_rwMCListLock.WriteLock();

    // ensure we have objects.
    if ( m_pMCList == NULL )
    {
        // no lists... so just let it do the regular path.
        bRes = FALSE;
        goto Exit;
    }
    
    // look for the entry
    mcItem._dwIP = dwIP;
    pNewNode = m_pMCHash->Lookup( &mcItem );
    if ( pNewNode == NULL )
    {
        // doesn't exist... return false.
        bRes = FALSE;
        goto Exit;
    }

    // check the time... 
    pNewNode->_dwFirstAccess = 0;
    pNewNode->_dwInfractions = 1;

Exit:    
    m_rwMCListLock.WriteUnlock();

    return bRes;
}
    
//--------------------------------------------------------------------
//  Local Functions
//--------------------------------------------------------------------

DWORD GetCurrentTimeInSeconds()
{
    time_t curtime = {0};
    curtime = time( &curtime );
    return (DWORD)curtime;
}
