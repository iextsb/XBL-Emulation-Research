//--------------------------------------------------------------------
// DOSComponent.h: interface for the CHashTable and CDOSList class.
//--------------------------------------------------------------------

//--------------------------------------------------------------------
//  Includes
//--------------------------------------------------------------------
#include <time.h>
#include "cryptkeysref.h"

//--------------------------------------------------------------------
//  Definitions
//--------------------------------------------------------------------

#if !defined(AFX_DOSCOMPONENT_H__D5F38145_64C1_4E36_96BA_E28905DC886F__INCLUDED_)
#define AFX_DOSCOMPONENT_H__D5F38145_64C1_4E36_96BA_E28905DC886F__INCLUDED_

#if _MSC_VER > 1000
#pragma once
#endif // _MSC_VER > 1000


//--------------------------------------------------------------------
//  Constants
//--------------------------------------------------------------------

// DOS_DATA_SIZE is dependent on the Nodes that will be given to it... these should be adjusted to meet our needs.
#define DOS_DATA_SIZE                                       116
#define DOS_KEY_SIZE                                        XBOX_SERIAL_NUMBER_LEN + XONLINE_PPA_HASH_SIZE

// 20 XMACS hit per hour allowed
const   int c_nACCESS_ALLOWANCE_PER_TIME_PERIOD             = 20;

//--------------------------------------------------------------------
//  TYPES/STRUCTURES
//--------------------------------------------------------------------
typedef enum _DOS_STATE
{
    DOS_INIT = 0,
    DOS_COMPLETE_STAGE1,
    DOS_COMPLETE_ALL
} DOS_STATE;

typedef enum _DOS_RESULT
{
    DOS_FAILURE = 0,
    DOS_OK,
    DOS_ITEM_BUSY,
    DOS_COPY_ONLY,
    DOS_CACHE_TIMEOUT,
    DOS_ACCESS_MAXIMUM,
    DOS_SERVICE_OVERLOAD,
    DOS_INVALID_DATA,
    DOS_ACCESS_MAXIMUM_FIRST,
} DOS_RESULT;

typedef struct _HashListNode
{
    // hash table pointers
    _HashListNode      *m_pHTPrev;
    _HashListNode      *m_pHTNext;
    
} HashListNode;

typedef struct _ListNode
{
    // hash table pointers
    HashListNode       *m_pHTPrev;
    HashListNode       *m_pHTNext;

    // used list node pointer.
    _ListNode          *m_pNext;
    _ListNode          *m_pPrev;

    // values used to track this node.
    BYTE                m_pKey[DOS_KEY_SIZE];

    ULONGLONG           m_ullAccessCount;                 // the number of times this node has been accessed.
    time_t              m_tTimeStamp;                   // the time of the first attempt
    time_t              m_tLastAccess;                  // the time of the last access
    time_t              m_tStage1Cache;                 // the time of the last stage1 cached request.
    time_t              m_tStage2Cache;                 // the time of the last stage2 cached request.
    DOS_STATE           m_dsCurState;                   // the current DOS state.

    DWORD               m_dwOwnerId;                    // the thread id of the owner of this node.  Default 0;
    time_t              m_tAcquired;                    // the time the owner acquired this node.
 
    BYTE                m_pData[DOS_DATA_SIZE];         // addition data to send.
} ListNode;


//--------------------------------------------------------------------
//  Global functions.
//--------------------------------------------------------------------

//--------------------------------------------------------------------
//  Class:  CHashTable
//--------------------------------------------------------------------
class CHashTable  
{
public:
    CHashTable();
    virtual ~CHashTable();

    //-----------------------------------------------
    // -- Methods
    HashListNode       *Lookup( const BYTE *pKey );
    void                Insert( ListNode *plnIns );
    void                Delete( ListNode *plnDel );

    // computes the hash function for this table.
    int                 Compute( const BYTE *pKey );

    BOOL                IsValid();

protected:
    //-----------------------------------------------
    // -- Attributes
    HashListNode*       m_pTable;                       // pointer to the table.
    int                 m_nTableSize;                   // size of the table
    int                 m_nNumOfEnt;                    // number of entries

private:
    CRITICAL_SECTION    m_csHashTable;                  // the cs around the hash table.

};

//--------------------------------------------------------------------
//  Class:  DOSList
//--------------------------------------------------------------------
class CDOSList  
{
public:
    CDOSList( int nMaxAllowancePerHour, int nStage1Timeout, int nStage2Timeout, BOOL bDisableDoS = FALSE );
    virtual ~CDOSList();

    //-----------------------------------------------
    //  InitialService:  Looks up a node.  Gets it 
    //       ready for service.
    //-----------------------------------------------
    DOS_RESULT          InitialService( DWORD dwThreadId, const BYTE *pKey, ListNode **ppNode /*out*/ );
    
    //-----------------------------------------------
    //  SecondService: Re-acquires the node for
    //      stage 2 processing.
    //-----------------------------------------------
    DOS_RESULT          SecondService(  DWORD dwThreadId, ListNode *pNode /*in*/ );

    //-----------------------------------------------
    //  ReleaseNode:  Releases threads ownership 
    //          on node.
    //-----------------------------------------------
    BOOL                ReleaseNode( DWORD dwThreadId, ListNode *pNode /*in*/ );
    
    //-----------------------------------------------
    //  Am_I_In_Charge: Used to check if id is still 
    //          in charge of this node.
    //-----------------------------------------------
    inline BOOL         Am_I_In_Charge( DWORD dwThreadId, ListNode *pNode /*in*/ )
    { return ( dwThreadId == pNode->m_dwOwnerId );    }

    //-----------------------------------------------
    //  Lookup:  Lookups up key's entry in table.
    //    The returned value is the key if it exists
    //    otherwise it is NULL.
    //-----------------------------------------------
    ListNode*           Lookup( const BYTE *pKey );

    //-----------------------------------------------
    //  IsValid:  Checks if this object is valid.
    //-----------------------------------------------
    BOOL                IsValid( );

    //
    // Accessor functions
    //
    int                 SetMaxAllowance(int nMaxAllowancePerHour );
    int                 GetMaxAllowance() { return m_nMaxAllow; }
    
    int                 SetStage1Timeout(int nStage1Timeout);
    int                 GetStage1Timeout() { return m_nStage1Timeout; }

    int                 SetStage2Timeout(int nStage2Timeout);
    int                 GetSTage2Timeout() { return m_nStage2Timeout; }

protected:

    //-----------------------------------------------
    // -- Methods
    void                MoveToDoSListHead( ListNode *pNewItem );
    void                ReInitializeNode( ListNode *pItem );

    BOOL                Acquire( DWORD dwThreadId, ListNode *pItem );

    //-----------------------------------------------
    // -- Attributes
    // the DOS list.
    ListNode*           m_pDOSList;                     // the list of entries.
    int                 m_nNumOfEnt;                    // number of entries
    int                 m_nListSize;                    // the size of the list.
    int                 m_nMaxAllow;                    // the maximum allowance per hour.
    int                 m_nStage1Timeout;               // the time out for stage 1 cache info (In seconds)
    int                 m_nStage2Timeout;               // the time out for stage 2 cache info (In seconds)
    BOOL                m_bDisableDoS;                  // signals that DoS should be disabled.

    // the use list.
    ListNode*       m_pListHead;                    // head of the DOS list.

    CHashTable          m_objHashTbl;                   // hash table pointer.

private:
    CRITICAL_SECTION    m_csDOSList;
    CRITICAL_SECTION    m_csAcquire;                    // critical section for the acquire lock.
};

#endif // !defined(AFX_DOSCOMPONENT_H__D5F38145_64C1_4E36_96BA_E28905DC886F__INCLUDED_)
