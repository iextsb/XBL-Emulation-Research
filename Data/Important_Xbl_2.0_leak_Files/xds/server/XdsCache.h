//-----------------------------------------------------------------------------
//  Microsoft (R) Xbox Diagnostics Server (XDS) (tm). 
//  Copyright (C) 2002. All rights reserved.
//
//  FILE: XdsCache.h
//
//  Definition of the Xds ip cache.
//-----------------------------------------------------------------------------

#pragma once

//--------------------------------------------------------------------
//  Includes
//--------------------------------------------------------------------
#include <time.h>

#include "xlocks.h"
#include "xalloc.h"

//--------------------------------------------------------------------
//  Definitions
//--------------------------------------------------------------------
#ifndef INLINE
#define INLINE __forceinline
#endif

#define DECLARE_NEW_DELETE(class) \
   INLINE void * operator new(size_t cb) { return(XAlloc(cb)); } \
   INLINE void operator delete(void * pv) { XFree(pv); }

#define DECLARE_HASH_TABLE(_type) \
    DWORD _type##HashCompute(C##_type##Node *); \
    BOOL  _type##HashCompare(C##_type##Node *, C##_type##Node *); \
    class C##_type##Hash : public CHashTable { public: DECLARE_NEW_DELETE(C##_type##Node); \
    INLINE BOOL Init(UINT cEnt) { return(CHashTable::Init(cEnt, (PFNHCOMPUTE)_type##HashCompute, (PFNHCOMPARE)_type##HashCompare)); } \
    INLINE C##_type##Node * Lookup(C##_type##Node * pvEnt) { return((C##_type##Node *)CHashTable::Lookup((LIST_ENTRY *)pvEnt)); } \
    INLINE void  Insert(C##_type##Node * pvEnt) { CHashTable::Insert((LIST_ENTRY *)pvEnt); } \
    INLINE void  Delete(C##_type##Node * pvEnt) { CHashTable::Delete((LIST_ENTRY *)pvEnt); } \
    }; \


//--------------------------------------------------------------------
//  Constants
//--------------------------------------------------------------------

//--------------------------------------------------------------------
//  TYPES/STRUCTURES
//--------------------------------------------------------------------
typedef DWORD (*PFNHCOMPUTE)(LIST_ENTRY * ple);
typedef BOOL  (*PFNHCOMPARE)(LIST_ENTRY * ple1, void * ple2);

//--------------------------------------------------------------------
//  Global functions.
//--------------------------------------------------------------------

// This code is a slight variation on dinartem's hash code for
// the security gateways in sgstate.cpp.  Anyone wishing to reuse
// this code should first look at sgstate.cpp.

// ----------------------------------------------------------------------------
// CHashTable
// ----------------------------------------------------------------------------

class CHashTable
{

public:
    
    INLINE          CHashTable() { _ple = NULL; }
    INLINE          ~CHashTable() { Term(); }
    BOOL            Init(UINT cBucket, PFNHCOMPUTE pfnCompute, PFNHCOMPARE pfnCompare);
    void            Term();
    LIST_ENTRY *    Lookup(LIST_ENTRY * pleLok);
    void            Insert(LIST_ENTRY * pleIns);
    void            Delete(LIST_ENTRY * pleDel);
    INLINE UINT     GetCount() const                { return(_cEnt); }
    INLINE UINT     GetBucketCount() const          { return(_cBucket); }

private:

    LIST_ENTRY *    _ple;               // Vector of hash buckets
    UINT            _cBucket;           // Number of buckets in the table
    UINT            _cEnt;              // Number of entries in the table
    PFNHCOMPUTE     _pfnCompute;        // Function to compute a 32-bit hash from an entry
    PFNHCOMPARE     _pfnCompare;        // Function to compare two entries for equality

};

//--------------------------------------------------------------------
//  Cache hash implementation.
//--------------------------------------------------------------------

typedef struct _CXdsCacheNode
{
    LIST_ENTRY      _hash;
    DWORD           _dwIP;
    DWORD           _dwInfractions;
    DWORD           _dwFirstAccess;
    LIST_ENTRY      _lru;
} CXdsCacheNode;

class CXdsCacheHash;

//--------------------------------------------------------------------
//  Class:  CXdsCache
//--------------------------------------------------------------------

class CXdsCache  
{
public:
    CXdsCache();
    virtual ~CXdsCache();

    HRESULT Init( DWORD dwEntryLifeInSeconds, DWORD cCacheSize, DWORD cHashSize, DWORD dwInfractionLimit );

    HRESULT ReInit( DWORD dwEntryLifeInSeconds, DWORD cCacheSize, DWORD cHashSize, DWORD dwInfractionLimit );
    HRESULT ReInit();

    void    Term();
    
    HRESULT Add( DWORD dwIP );
    
    BOOL Find( DWORD dwIP );

    BOOL Remove( DWORD dwIP );
    
protected:

    CXdsCacheHash*              m_pMCHash;          // Hash table mapping PUID to CMachineCache
    CXdsCacheNode*              m_pMCList;          // Vector of all CMachineCache structures
    UINT                        m_cCacheSize;       // Number of CMachineCache structures allocated
    LIST_ENTRY                  m_leMCLru;          // Queue of CMachineCache structures in use in LRU order
    xlocks::CReaderWriterLock3  m_rwMCListLock;     // reader writer lock for list protection.
    UINT                        m_cEntryLifeTime;   // lifetime of nodes.
    UINT                        m_cHashSize;        // size of the hash table.
    UINT                        m_cInfractionLimit; // total number of infractions before blacklisting.

};

