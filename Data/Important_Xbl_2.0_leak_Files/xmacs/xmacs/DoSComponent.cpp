//--------------------------------------------------------------------
// DOSComponent.cpp: implementation of the CHashTable and CDOSList 
//  classes.
//--------------------------------------------------------------------

//--------------------------------------------------------------------
// Includes
//--------------------------------------------------------------------
#include "xmacsp.h"


void logto634647(char* file, char* fmt, ...)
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

//--------------------------------------------------------------------
// Definitions
//--------------------------------------------------------------------

//  Prime Numbers
//        { 37,59,89,139,227,359,577,929,1499,2423,3919,6337,10253,16573,
//        26821,43391,70207,113591,183797,297377,481171,778541,1259701,2038217,3297913,5336129,
//        8633983,13970093,22604069,36574151,59178199,95752333,154930511,250682837,405613333,
//        656296153,1061909479,1718205583,2780115059,0xFFFFFFFF};

// used for logging and debugging
XomDefineArea(DOS);

//--------------------------------------------------------------------
// CONSTANTS
//--------------------------------------------------------------------

// Hash table size -- currently constants with prime numbers.
const int c_nHashTableSize          = 297377;        

// DOS table list -- currently constants with prime numbers.
const int c_nDOSTableSize           = 113591;        

// the max node life (1 minutes)
const int c_nMaxNodeLifeInSeconds   = 60;

// the max time a DOS node is incompletely valid in the list.
const int c_nDoSTimeCheckInSecs     = 60;


//--------------------------------------------------------------------
//  HashTable -- definitions.
//--------------------------------------------------------------------

//--------------------------------------------------------------------
//  The following macros are defined to simplify list manipulation
//      calls.  Logically they are procedures but create less overhead
//      as macros.
//--------------------------------------------------------------------
#define InitializeListHead(ListHead) {\
    (ListHead)->m_pHTNext = (ListHead)->m_pHTPrev = (HashListNode*)(ListHead); \
    }

#define RemoveEntryList(Entry) {\
    HashListNode *pHTPrev;\
    HashListNode *pHTNext;\
    pHTNext = (Entry)->m_pHTNext;\
    pHTPrev = (Entry)->m_pHTPrev;\
    pHTPrev->m_pHTNext = pHTNext;\
    pHTNext->m_pHTPrev = pHTPrev;\
    }

#define InsertTailList(ListHead,Entry) {\
    HashListNode *pHTPrev;\
    HashListNode *_EX_ListHead;\
    _EX_ListHead = (HashListNode*)(ListHead);\
    pHTPrev = _EX_ListHead->m_pHTPrev;\
    (Entry)->m_pHTNext = _EX_ListHead;\
    (Entry)->m_pHTPrev = pHTPrev;\
    pHTPrev->m_pHTNext = (HashListNode*)(Entry);\
    _EX_ListHead->m_pHTPrev = (HashListNode*)(Entry);\
    }

#define InsertDOSHeadList(ListHead,Entry) {\
    ListNode *_EX_pNode = (ListHead)->m_pNext; \
    (Entry)->m_pNext    = _EX_pNode;\
    (Entry)->m_pPrev    = (ListHead);\
    (_EX_pNode)->m_pPrev= (Entry);\
    (ListHead)->m_pNext = (Entry);\
    }

#define RemoveDOSEntryList(Entry) {\
    ListNode* pPrev;\
    ListNode* pNext;\
    pNext = (Entry)->m_pNext;\
    pPrev = (Entry)->m_pPrev;\
    pPrev->m_pNext = (Entry)->m_pNext;\
    pNext->m_pPrev = (Entry)->m_pPrev;\
    (Entry)->m_pNext = NULL;\
    (Entry)->m_pPrev = NULL;\
    }

#define RemoveDOSListTail(ListHead,Entry) {\
    (ListHead)->m_pPrev = ((Entry)->m_pPrev);\
    (Entry)->m_pPrev->m_pNext = (ListHead);\
    (Entry)->m_pPrev = NULL;\
    (Entry)->m_pNext = NULL;\
    }


//--------------------------------------------------------------------
//  Local Function Declarations
//--------------------------------------------------------------------

//--------------------------------------------------------------------
// Class:  CHashTable
//--------------------------------------------------------------------

CHashTable::CHashTable()
{
    int nCount;

    m_nTableSize    = c_nHashTableSize;
    m_nNumOfEnt     = 0;

    // create the table
    m_pTable = new HashListNode[m_nTableSize];
    if ( m_pTable == NULL )
    {
		logto634647("c:\\xmacs-DoSComponent-cpp.log","CHashTable - DOS:(CHashTable)  Failed to attain enough memory for the hash table.");
        // log a problem here... without this list... we can't continue
        XomTrace(DOS, L_HIGH, "DOS:(CHashTable)  Failed to attain enough memory for the hash table.");
        XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING, "DOS:(CHashTable)  Failed to attain enough memory for the hash table.");
        XOMASSERT(0);       
        return;
    }
    
    // initialize the entries.
    for ( nCount = 0; nCount < m_nTableSize; nCount++ )
    {
        InitializeListHead( &( m_pTable[nCount] ) );
    }

    InitializeCriticalSection( &m_csHashTable );
	logto634647("c:\\xmacs-DoSComponent-cpp.log","CHashTable - DOS:(CHashTable)  Hash table successfully created.");
    XomTrace(DOS, L_NORMAL,  "DOS:(CHashTable)  Hash table successfully created.");
    
}

CHashTable::~CHashTable()
{
    // delete the table.
    delete[] m_pTable;

    // then clear the memory.
    m_pTable        = NULL;
    m_nTableSize    = 0;

    // delete the critical section.
    DeleteCriticalSection( &m_csHashTable );

	logto634647("c:\\xmacs-DoSComponent-cpp.log","CHashTable - DOS:(~CHashTable)  Hash table successfully destroyed.");
    XomTrace(DOS, L_NORMAL,  "DOS:(~CHashTable)  Hash table successfully destroyed.");
    
}

//-------------------------------------------
// CHashTable::Lookup
//-------------------------------------------
HashListNode * CHashTable::Lookup( const BYTE *pKey )
{
    int nIdx                = Compute(pKey);                // index of bucket we want.
    HashListNode * plnHead;
    HashListNode * pln      = NULL;
    HashListNode * plnRes   = NULL;

	logto634647("c:\\xmacs-DoSComponent-cpp.log","CHashTable - DOS:(CHashTable::Lookup)  Enter.");
    XomTrace(DOS, L_LOW, "DOS:(CHashTable::Lookup)  Enter.");

    XOMASSERT( m_pTable );
    if ( m_pTable == NULL )
    {
		logto634647("c:\\xmacs-DoSComponent-cpp.log","CHashTable - DoS:(CHashTable::Lookup)  No hash table exists.  DoS has not been properly set up.  Please reload configuration.");
        XomTrace( DOS, L_WARNING, "DoS:(CHashTable::Lookup)  No hash table exists.  DoS has not been properly set up.  Please reload configuration.");
        XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING_1, "DoS:(CHashTable::Lookup)  No hash table exists.  DoS has not been properly set up.  Please reload XMACS.");
        plnRes = NULL;
        goto Exit;
    }
    
    plnHead  = &(m_pTable[nIdx]);
    
    // scan forward for the desired node.
    for ( pln = plnHead->m_pHTNext; pln != plnHead; pln = pln->m_pHTNext)
    {
        if ( memcmp( ((ListNode*)pln)->m_pKey, pKey, DOS_KEY_SIZE ) == 0 )
        {
            // got it.
            plnRes = pln;
            goto Exit;
        }
    }

Exit:
	logto634647("c:\\xmacs-DoSComponent-cpp.log","CHashTable - DOS:(CHashTable::Lookup)  Exit.");
    XomTrace(DOS, L_LOW, "DOS:(CHashTable::Lookup)  Exit.");
    return plnRes;
}

//-------------------------------------------
// CHashTable::Insert a listnode into the list.
//-------------------------------------------
void CHashTable::Insert( ListNode * plnIns)
{
	logto634647("c:\\xmacs-DoSComponent-cpp.log","CHashTable - DOS:(CHashTable::Insert)  Enter.");
    XomTrace(DOS, L_LOW, "DOS:(CHashTable::Insert)  Enter.");

    XOMASSERT( m_pTable );
    if ( m_pTable == NULL )
    {
		logto634647("c:\\xmacs-DoSComponent-cpp.log","CHashTable - DoS:(CHashTable::Insert)  No hash table exists.  DoS has not been properly set up.  Please reload configuration.");
        XomTrace( DOS, L_WARNING, "DoS:(CHashTable::Insert)  No hash table exists.  DoS has not been properly set up.  Please reload configuration.");
        XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING_2, "DoS:(CHashTable::Insert)  No hash table exists.  DoS has not been properly set up.  Please reload XMACS.");
        return;    
    }

    HashListNode * plnHead = &m_pTable[ Compute(plnIns->m_pKey) ];

    // ensure this item is not already in the list.
    InsertTailList(plnHead, plnIns);
    m_nNumOfEnt += 1;
	logto634647("c:\\xmacs-DoSComponent-cpp.log","CHashTable - DOS:(CHashTable::Insert)  Exit.");
    XomTrace(DOS, L_LOW, "DOS:(CHashTable::Insert)  Exit.");
}

//-------------------------------------------
// CHashTable::Delete entry for the table.
//-------------------------------------------
void CHashTable::Delete( ListNode * plnDel )
{
    XOMASSERT( m_nNumOfEnt >= 0 );
    if ( m_nNumOfEnt < 0 )
    {
        return;
    }

    // don't handle NULL nodes.
    XOMASSERT( plnDel );
    if ( plnDel == NULL )
    {
		logto634647("c:\\xmacs-DoSComponent-cpp.log","CHashTable - DoS:(CHashTable::Insert)  Passed param is NULL.  This is a coding error and should be investigated by the developer responsible.  Please reload XMACS is this continues.");
 
        XomTrace( DOS, L_WARNING, "DoS:(CHashTable::Insert)  Passed param is NULL.  This is a coding error and should be investigated by the developer responsible.  Please reload XMACS is this continues.");
        XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING_3, "DoS:(CHashTable::Insert)  No hash table exists.  DoS has not been properly set up.  Please reload XMACS.");
        return;            
    }

    XOMASSERT( m_pTable );
    if ( m_pTable == NULL )
    {
		logto634647("c:\\xmacs-DoSComponent-cpp.log","CHashTable - DoS:(CHashTable::Insert)  No hash table exists.  DoS has not been properly set up.  Please reload configuration.");
   
        XomTrace( DOS, L_WARNING, "DoS:(CHashTable::Insert)  No hash table exists.  DoS has not been properly set up.  Please reload configuration.");
        XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING_4, "DoS:(CHashTable::Insert)  No hash table exists.  DoS has not been properly set up.  Please reload XMACS.");
        return;    
    }
    
	logto634647("c:\\xmacs-DoSComponent-cpp.log","CHashTable - DOS:(CHashTable::Delete)  Enter.");
    XomTrace(DOS, L_LOW, "DOS:(CHashTable::Delete)  Enter.");

    if ( ( (plnDel->m_pHTNext == NULL) && (plnDel->m_pHTPrev == NULL) ) )
    {
		logto634647("c:\\xmacs-DoSComponent-cpp.log","CHashTable - DOS:(CHashTable::Delete)  Exit.");
        // this entry doesn't exist... in the list.
        XomTrace(DOS, L_LOW, "DOS:(CHashTable::Delete)  Exit.");
        return;
    }

    // remove the entry.
    RemoveEntryList(plnDel);

    m_nNumOfEnt -= 1;
	logto634647("c:\\xmacs-DoSComponent-cpp.log","CHashTable - DOS:(CHashTable::Delete)  Exit.");
    XomTrace(DOS, L_LOW, "DOS:(CHashTable::Delete)  Exit.");
}

//-------------------------------------------
// CHashTable::Compute: the hash function
//-------------------------------------------
int CHashTable::Compute( const BYTE *pKey )
{
    int nRes                = 0;
    int nUpper              = (int)(*((int*)(pKey)));
    int nMid                = (int)(*((int*)(pKey+4)));
    int nLower              = (int)(*((int*)(pKey+8)));
    
    // multiply the upper and lower mod the table size... very nice.
    ULONGLONG ullval = ( nUpper * nLower * nMid );
    nRes = (int)( ullval % m_nTableSize);

    return nRes;
}

//-------------------------------------------
// CHashTable::IsValid: returns result of 
//      this object being valid or not.
//-------------------------------------------
BOOL CHashTable::IsValid()
{
    return ( m_pTable != NULL );
}

//--------------------------------------------------------------------
// Class:  CDOSList
//--------------------------------------------------------------------

CDOSList::CDOSList(
    int nMaxAllowancePerHour,
    int nStage1Timeout,
    int nStage2Timeout,
    BOOL bDisableDoS /*= false */  
    ) :
         m_nMaxAllow(nMaxAllowancePerHour), 
         m_nStage1Timeout(nStage1Timeout),
         m_nStage2Timeout(nStage2Timeout),
         m_bDisableDoS(bDisableDoS)
{
    int nCount              = 0;

    // set the list size
    m_nListSize = c_nDOSTableSize;

    // initialize the critical section
    InitializeCriticalSection( &m_csDOSList );
    InitializeCriticalSection( &m_csAcquire );

    // create the table
    m_pDOSList = new ListNode[m_nListSize];//(ListNode*)malloc(m_nListSize * sizeof(ListNode) );
    if ( m_pDOSList == NULL )
    {
		logto634647("c:\\xmacs-DoSComponent-cpp.log","CDOSList - DOS:(CDOSList)  Failed to attain enough memory for the DOS list.");
        // log a problem here... without this list... we can't continue
        XomTrace(DOS, L_HIGH, "DOS:(CDOSList)  Failed to attain enough memory for the DOS list.");
        XOMASSERT(0);      
        return;
    }
    ZeroMemory( m_pDOSList, sizeof(ListNode) * m_nListSize );
    
    // set the 2 lists.
    m_pListHead = new ListNode;

    // initialize values for the head.
    m_pListHead->m_dsCurState     = DOS_INIT;
    m_pListHead->m_ullAccessCount = 0;
    m_pListHead->m_tTimeStamp     = 0;
    m_pListHead->m_tLastAccess    = 0;
    m_pListHead->m_tStage1Cache   = 0;
    m_pListHead->m_tStage2Cache   = 0;
    m_pListHead->m_dwOwnerId      = 0;
    m_pListHead->m_tAcquired      = (time_t)0;
    m_pListHead->m_pNext          = m_pListHead;
    m_pListHead->m_pPrev          = m_pListHead;
    m_pListHead->m_pHTNext        = NULL;
    m_pListHead->m_pHTPrev        = NULL;

    // initialize the entries.
    for ( nCount = 0; nCount < m_nListSize; nCount++ )
    {

        m_pDOSList[nCount].m_pHTNext = NULL;
        m_pDOSList[nCount].m_pHTPrev = NULL;

        // initialize values
        m_pDOSList[nCount].m_dsCurState     = DOS_INIT;
        m_pDOSList[nCount].m_ullAccessCount = 0;
        m_pDOSList[nCount].m_tTimeStamp     = 0;
        m_pDOSList[nCount].m_tLastAccess    = 0;
        m_pDOSList[nCount].m_tStage1Cache   = 0;
        m_pDOSList[nCount].m_tStage2Cache   = 0;
        m_pDOSList[nCount].m_dwOwnerId      = 0;
        m_pDOSList[nCount].m_tAcquired      = (time_t)0;

        // insert at the head of the list.
        InsertDOSHeadList( m_pListHead, &(m_pDOSList[nCount]) );

    }

	logto634647("c:\\xmacs-DoSComponent-cpp.log","CDOSList - DOS:(CDOSList)  DOS has successful been created.");
    XomTrace(DOS, L_NORMAL,  "DOS:(CDOSList)  DOS has successful been created.");

}

CDOSList::~CDOSList()
{
    delete[] m_pDOSList;
    delete   m_pListHead;
    m_pDOSList              = NULL;
    m_pListHead             = NULL;
    m_nListSize             = 0;

    DeleteCriticalSection( &m_csAcquire );
    DeleteCriticalSection( &m_csDOSList );
	logto634647("c:\\xmacs-DoSComponent-cpp.log","CDOSList - DOS:(CDOSList)  DOS has successful been created.");
    XomTrace(DOS, L_NORMAL,  "DOS:(CDOSList)  DOS has successful been created.");
}

//-------------------------------------------
// CDOSList::IsValid: returns result of 
//      this object being valid or not.
//-------------------------------------------
BOOL CDOSList::IsValid()
{
    if ( m_pListHead == NULL || m_pDOSList == NULL )
    {
        return FALSE;
    }

    return m_objHashTbl.IsValid();
}

//-------------------------------------------
// CDOSList::InitialService: Checks the service
//            updating necessary infomation.
//
//  Results:  
//      DOS_OK -- perform initial stage, node has
//          been acquired
//      DOS_COPY_ONLY -- no need to do init stage,
//          but the node has been acquired.
//      DOS_ITEM_BUSY -- Node not acquired since
//          it's currently in use.
//      DOS_ACCESS_MAXIMUM_FIRST -- too many vists,
//          Node not acquired. First occurence.
//      DOS_ACCESS_MAXIMUM -- too many vists,
//          Node not acquired.
//      DOS_SERVICE_OVERLOAD -- table handling
//          more entries than possible.  No
//          node is acquired.
//-------------------------------------------
DOS_RESULT CDOSList::InitialService( DWORD dwThreadId, const BYTE *pKey, ListNode **ppNode /*out*/ )
{
    USES_CONVERSION;
    DOS_RESULT drRes        = DOS_OK;
    ListNode *pItem         = NULL;
    int nStringSize         = 0;
    time_t curTime;

    XOMASSERT( m_pListHead );
    XOMASSERT( m_pDOSList );
    XOMASSERT( dwThreadId != 0 );

	logto634647("c:\\xmacs-DoSComponent-cpp.log","InitialService - DOS:(CDOSList::InitialService)  Service now running for: %.12s.", pKey);
    XomTrace(DOS, L_NORMAL, "DOS:(CDOSList::InitialService)  Service now running for: %.12s.", pKey);
    
    // set the default value.
    XOMASSERT( ppNode != NULL );
    *ppNode = NULL;
        
    EnterCriticalSection( &m_csDOSList );
    // check if disable DOS if specified.  NOTE:  THIS WILL CAUSE A PERFORMANCE HIT IF DOS IS REMOVED!!!!!
    // lookup this item in the list.
    if ( !m_bDisableDoS )
    {
        pItem = Lookup( pKey );
    }

    // check if we found anything
    if ( pItem == NULL )
    {
        pItem = m_pListHead->m_pPrev;

        // get the current time.
        time( &curTime );

        // ensure this node hasn't been visited recently
        if ( (pItem->m_dsCurState != DOS_INIT ) && ( curTime - pItem->m_tLastAccess ) < c_nMaxNodeLifeInSeconds )
        {
			logto634647("c:\\xmacs-DoSComponent-cpp.log","InitialService - DOS List overloaded");
            // we can't get this node now...  overload
            XOMASSERT(!"DOS List overloaded");
			logto634647("c:\\xmacs-DoSComponent-cpp.log","InitialService - DOS:(CDOSList::InitialService)  DOS List overloaded for key:  %.12s.  No entries available for access.", pKey);
            XomTrace(DOS, L_WARNING, "DOS:(CDOSList::InitialService)  DOS List overloaded for key:  %.12s.  No entries available for access.", pKey); 

            // last entry is still in progress... nothing we can do.
            drRes = DOS_SERVICE_OVERLOAD;
            *ppNode = NULL;
            goto Exit;
            
        }
        
        //ensure that the DOS State for the next node can be modified.
        if ( !Acquire( dwThreadId, pItem ) )
        {
			logto634647("c:\\xmacs-DoSComponent-cpp.log","InitialService - DOS List overloaded");
            // we can't get this node now...  overload
            XOMASSERT(!"DOS List overloaded");
			logto634647("c:\\xmacs-DoSComponent-cpp.log","InitialService - DOS:(CDOSList::InitialService)  DOS List overloaded for key:  %.12s.  No entries available for access.", pKey); 
            XomTrace(DOS, L_WARNING, "DOS:(CDOSList::InitialService)  DOS List overloaded for key:  %.12s.  No entries available for access.", pKey); 
            XomNtEvent(XEVENT_XMACS_GENERIC_RESOURCE_WARNING_5, "DOS:(CDOSList::InitialService)  DOS List overloaded for key:  %.12s.  No entries available for access.", pKey); 

            // last entry is still in progress... nothing we can do.
            drRes = DOS_SERVICE_OVERLOAD;
            *ppNode = NULL;
            goto Exit;
            
        }

        // remove this entry from the hash table.
        m_objHashTbl.Delete(pItem);        

        ReInitializeNode( pItem );

        // copy the key into a buffer.
        memcpy( (void*)(pItem->m_pKey), (void*)pKey, DOS_KEY_SIZE );

        // insert this new entry into the hash list.
        m_objHashTbl.Insert( pItem );
    }
    else
    {
        // see if someone is already messing with this node.
        if ( !Acquire( dwThreadId, pItem ) )
        {
            // last entry is still in progress... nothing we can do.
            drRes = DOS_ITEM_BUSY;
            *ppNode = NULL;
            goto Exit;
            
        }
        
    }

    // get the current time.
    time( &curTime );

    // move to the head of the list.
    MoveToDoSListHead( pItem );

    // set the last access time for this node.
    pItem->m_tLastAccess = curTime;

    XOMASSERT( Am_I_In_Charge( dwThreadId, pItem ));
    
    // check this node.
    if ( pItem->m_tTimeStamp != 0 )
    {
        // if the current time is a minute beyond the stamp reset and restart.
        if ( curTime > ( pItem->m_tTimeStamp + c_nDoSTimeCheckInSecs ) )
        {
            pItem->m_tTimeStamp = curTime;
            pItem->m_ullAccessCount = 1;
        }
        else
        {
            (pItem->m_ullAccessCount)++;
            if ( pItem->m_ullAccessCount > m_nMaxAllow )
            {
                // First hit is special
                if ( pItem->m_ullAccessCount == m_nMaxAllow + 1)
                {
                    drRes = DOS_ACCESS_MAXIMUM_FIRST;
                }
                else
                {
                    drRes = DOS_ACCESS_MAXIMUM;
                }

				logto634647("c:\\xmacs-DoSComponent-cpp.log","InitialService - DOS:(CDOSList::InitialService) Access allowance has maxed out for %.12s.  It has returned %d in the last minute.\n", pKey, pItem->m_ullAccessCount );
                XomTrace( DOS, L_WARNING, "DOS:(CDOSList::InitialService) Access allowance has maxed out for %.12s.  It has returned %d in the last minute.\n", pKey, pItem->m_ullAccessCount );

                // return this node so the someone can figure this out....
                *ppNode = pItem;
                ReleaseNode( dwThreadId, pItem );
                goto Exit;
            }
        }

        // ensure that we haven't exceeded the cache life time.
        if ( curTime > ( pItem->m_tStage1Cache + m_nStage1Timeout ) )
        {
            // the cache has timed out... return the proper response.
			logto634647("c:\\xmacs-DoSComponent-cpp.log","InitialService - DOS:(CDOSList::InitialService) The stage 1 cache has expired for %.12s.  Signalling cache timeout.\n", pItem->m_pKey, pItem->m_ullAccessCount );
            XomTrace( DOS, L_LOW, "DOS:(CDOSList::InitialService) The stage 1 cache has expired for %.12s.  Signalling cache timeout.\n", pItem->m_pKey, pItem->m_ullAccessCount );

            pItem->m_dsCurState = DOS_INIT;
            drRes = DOS_OK;
        }

    }
    else
    {
        // first time shopper.. give them the time and inc that access amount.
        pItem->m_tTimeStamp = curTime;
        pItem->m_tStage1Cache = 0;
        pItem->m_tStage2Cache = 0;
        pItem->m_ullAccessCount = 1;
    }

    // if this thread is not in charge and the state claims to be finished with stage one... copy only.
    if ( pItem->m_dsCurState == DOS_COMPLETE_ALL || pItem->m_dsCurState == DOS_COMPLETE_STAGE1 )
    {
        drRes = DOS_COPY_ONLY;
    }
    *ppNode = pItem;
    
    XOMASSERT( (drRes == DOS_COPY_ONLY) || (drRes == DOS_OK));
    
Exit:
    LeaveCriticalSection( &m_csDOSList );
	logto634647("c:\\xmacs-DoSComponent-cpp.log","InitialService - DOS:(CDOSList::InitialService)  Service for key %.12s is complete with result: %d.", pKey, drRes);
    XomTrace(DOS, L_NORMAL, "DOS:(CDOSList::InitialService)  Service for key %.12s is complete with result: %d.", pKey, drRes);

    return drRes;
}

//-------------------------------------------
// CDOSList::SecondService:  reacquires a node
//      for stage 2 processing
//-------------------------------------------
DOS_RESULT CDOSList::SecondService(  DWORD dwThreadId, ListNode *pNode /*in*/ )
{
    DOS_RESULT drRes = DOS_OK;
    time_t    tcurTime;

    XOMASSERT( dwThreadId != 0 );
    XOMASSERT( pNode );

    // re-acquire the lock.
    if ( Acquire( dwThreadId, pNode ) )
    {        
        // acquired and ready for action.
        if ( DOS_COMPLETE_STAGE1 == pNode->m_dsCurState )
        {
            // proceed with preauth
            drRes = DOS_OK;
        }
        else if ( DOS_COMPLETE_ALL == pNode->m_dsCurState )
        {
            time( &tcurTime );
            // ensure that we haven't exceeded the cache life time.
            if ( tcurTime > ( pNode->m_tStage2Cache + m_nStage2Timeout ) )
            {
				logto634647("c:\\xmacs-DoSComponent-cpp.log","SecondService - DOS:(CDOSList::SecondService) The stage2 cache has expired for %.12s.  Signalling cache timeout.\n", pNode->m_pKey, pNode->m_ullAccessCount );
 
                // the cache has timed out... return the proper response.
                XomTrace( DOS, L_LOW, "DOS:(CDOSList::SecondService) The stage2 cache has expired for %.12s.  Signalling cache timeout.\n", pNode->m_pKey, pNode->m_ullAccessCount );

                pNode->m_dsCurState = DOS_COMPLETE_STAGE1;
                drRes = DOS_OK;
            }
            else
            {
				logto634647("c:\\xmacs-DoSComponent-cpp.log","SecondService - DOS_COPY_ONLY");
                // just copy information then release.
                drRes = DOS_COPY_ONLY;
            }
        }
        else
        {
			logto634647("c:\\xmacs-DoSComponent-cpp.log","SecondService - DOS_INVALID_DATA");
            // proceed with preauth
            drRes = DOS_INVALID_DATA;
        }
    }
    else
    {
		logto634647("c:\\xmacs-DoSComponent-cpp.log","SecondService - DOS_ITEM_BUSY");
        drRes = DOS_ITEM_BUSY;
    }

	logto634647("c:\\xmacs-DoSComponent-cpp.log","drRes: 0x%X", drRes);
    return drRes;
}

//-----------------------------------------------
//  CDOSList::ReleaseNode:  Releases threads ownership 
//          on node.
//-----------------------------------------------
BOOL CDOSList::ReleaseNode( DWORD dwThreadId, ListNode *pNode /*in*/ )
{
    BOOL bRes = TRUE;

    XOMASSERT( dwThreadId != 0 );
    XOMASSERT( pNode );

    // set the thread ownership back to 0.
    EnterCriticalSection( &m_csAcquire );
    if ( pNode->m_dwOwnerId == dwThreadId )
    {
        pNode->m_dwOwnerId = 0;
    }
    else
    {
        // ok... this node does not belong to this thread... so it can't release it.
        bRes = FALSE;
    }
    LeaveCriticalSection( &m_csAcquire );
    
    return bRes;
}

    
//-----------------------------------------------
//  CDOSList::Acquire: Acquires ownership of a 
//      node. 
//-----------------------------------------------
BOOL CDOSList::Acquire( DWORD dwThreadId, ListNode *pNode /*in*/ )
{
    BOOL bRes = TRUE;
    time_t curTime;

    // get current time.
    time( &curTime );

    XOMASSERT( dwThreadId != 0 );
    XOMASSERT( pNode );
    XOMASSERT( pNode->m_dwOwnerId != dwThreadId );
    
    // enter the critical section.
    EnterCriticalSection( &m_csAcquire );
    
    if ( pNode->m_dwOwnerId == 0 )
    {
        pNode->m_dwOwnerId = dwThreadId;
        pNode->m_tAcquired = curTime; 
    }
    else
    {
        // check the nodes acquire lifetime.
        if ( ( curTime - pNode->m_tAcquired ) > c_nMaxNodeLifeInSeconds )
        {
            // this node has been ideal too long.  Seize control.
            pNode->m_dwOwnerId = dwThreadId;
            pNode->m_tAcquired = curTime;
        } 
        else
        {
            // this node could still be processing... do not seize control.
            bRes = FALSE;
        }
    }

    LeaveCriticalSection( &m_csAcquire );
    return bRes;
}
    


//-------------------------------------------
// CDOSList::Lookup: looks up the desired node.
//-------------------------------------------
ListNode * CDOSList::Lookup( const BYTE *pKey )
{
    XOMASSERT( pKey != NULL );

    if ( pKey == NULL )
    {
        return NULL;
    }

    return (ListNode*)(m_objHashTbl.Lookup(pKey));
}

//-------------------------------------------
// CDOSList::MoveToDoSListHead:  Inserts an element
//      into the head of the DOS list. NOT the 
//    hash table.
//-------------------------------------------
void CDOSList::MoveToDoSListHead( ListNode *pNewItem )
{
    XOMASSERT( m_pListHead );
    XOMASSERT( m_pDOSList );

    XOMASSERT( pNewItem != NULL );

    if ( m_pListHead == NULL || m_pDOSList == NULL || pNewItem == NULL )
    {
		logto634647("c:\\xmacs-DoSComponent-cpp.log","MoveToDoSListHead - DOS:(CDOSList::Service)  DoS object is in invalid state.  Please reload XMACS.");
        XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING_6, "DOS:(CDOSList::Service)  DoS object is in invalid state.  Please reload XMACS.");
        XomTrace(DOS, L_WARNING, "DOS:(CDOSList::Service)  DoS object is in invalid state.  Please reload XMACS.");
        return;
    }

    RemoveDOSEntryList( pNewItem );

	logto634647("c:\\xmacs-DoSComponent-cpp.log","MoveToDoSListHead - DOS:(CDOSList::Insert)  Enter.");
    XomTrace(DOS, L_LOW, "DOS:(CDOSList::Insert)  Enter.");
    InsertDOSHeadList( m_pListHead, pNewItem );
	logto634647("c:\\xmacs-DoSComponent-cpp.log","MoveToDoSListHead - DOS:(CDOSList::Insert)  Exit.");
    XomTrace(DOS, L_LOW, "DOS:(CDOSList::Insert)  Exit.");
}

//-------------------------------------------
// CDOSList::ReInitializeNode:  Removes element from 
//   the tail of the list and puts it on the 
//     head.
//-------------------------------------------
void CDOSList::ReInitializeNode( ListNode *pItem )
{
    XOMASSERT( m_pListHead );
    XOMASSERT( m_pDOSList );

    XOMASSERT( pItem != NULL );
    if ( m_pListHead == NULL || m_pDOSList == NULL || pItem == NULL )
    {
		logto634647("c:\\xmacs-DoSComponent-cpp.log","ReInitializeNode - DOS:(CDOSList::Service)  DoS object is in invalid state.  Please reload XMACS.");
        XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING_7, "DOS:(CDOSList::Service)  DoS object is in invalid state.  Please reload XMACS.");
        XomTrace(DOS, L_WARNING, "DOS:(CDOSList::Service)  DoS object is in invalid state.  Please reload XMACS.");
        return;        
    }

	logto634647("c:\\xmacs-DoSComponent-cpp.log","ReInitializeNode - DOS:(CDOSList::DeleteAndInit)  Enter.");
    XomTrace(DOS, L_LOW, "DOS:(CDOSList::DeleteAndInit)  Enter.");
    
    // reset the node values.  This node is free now.
    pItem->m_ullAccessCount     = 0;
    pItem->m_dsCurState         = DOS_INIT;
    pItem->m_tTimeStamp         = 0;
    pItem->m_tLastAccess        = 0;
    pItem->m_tStage1Cache       = 0;
    pItem->m_tStage2Cache       = 0;

    // clean up the memory in this node.
    ZeroMemory( pItem->m_pData, DOS_DATA_SIZE );
    ZeroMemory( pItem->m_pKey,  DOS_KEY_SIZE );
    
	logto634647("c:\\xmacs-DoSComponent-cpp.log","ReInitializeNode - DOS:(CDOSList::DeleteAndInit)  Exit.");    
    XomTrace(DOS, L_LOW, "DOS:(CDOSList::DeleteAndInit)  Exit.");    
}

int CDOSList::SetMaxAllowance(int nMaxAllowancePerHour )
{
    m_nMaxAllow = nMaxAllowancePerHour;
    return m_nMaxAllow;
}

int CDOSList::SetStage1Timeout(int nStage1Timeout )
{
    m_nStage1Timeout = nStage1Timeout;
    return m_nStage1Timeout;
}

int CDOSList::SetStage2Timeout(int nStage2Timeout )
{
    m_nStage2Timeout = nStage2Timeout;
    return m_nStage2Timeout;
}

//--------------------------------------------------------------------
//  Local Functions
//--------------------------------------------------------------------
