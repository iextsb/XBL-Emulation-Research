#ifndef _SN_POOL_H_
#define _SN_POOL_H_

#include <windows.h>
#include <stddef.h>
#include <XAlloc.h>

// Nice macros to use snpool to override new and delete of an object

#define SN_DECLARE_POOL(parent,maxinstances) \
    public: \
    static CSNPool s___Pool; \
    \
    PVOID operator new( size_t cSize ) \
    { return (PVOID) s___Pool.Alloc(); } \
    \
    void operator delete( PVOID pObj ) \
    { s___Pool.Free(pObj); }


#define SN_DEFINE_POOL(parent) \
    CSNPool parent::s___Pool(sizeof(parent)); 


/******************************************************************************

  CSNPool

  Fixed size memory block cache. Specify the buffer size to the constructor.
  Allocate new memory blocks with Alloc and release them using Free.  Limited 
  number of nodes.
  
******************************************************************************/

class CSNPool
{
public:
    
    CSNPool()
    {
        m_cbBufferSize = 0;
        m_cbNumOfNodes = 0;

        m_pMemBuffer = NULL;
        m_DummyNode.pNext = NULL;
                
        m_ptrHead.p.pPtr = &m_DummyNode;
        m_ptrHead.p.dwCount = 0;
    }

    ~CSNPool()
    {
        XFree( m_pMemBuffer );
    }

    HRESULT Init( DWORD cbBufferSize, DWORD cbNumOfNodes )
    {
        HRESULT hr = S_OK;
        node_t *pArrView = NULL;

        // ensure no prior init.        
        ASSERT( m_pMemBuffer == NULL );

        // set attributes
        m_cbBufferSize = cbBufferSize;
        m_cbNumOfNodes = cbNumOfNodes;

        // allocate the block of memory
        m_pMemBuffer = (void *)XAlloc( (sizeof(node_t) + cbBufferSize)* cbNumOfNodes );
        if ( m_pMemBuffer == NULL )
        {
            return E_OUTOFMEMORY;
        }
        ZeroMemory( m_pMemBuffer, (sizeof(node_t) + cbBufferSize)* cbNumOfNodes );

        // put all the memory into the stack.
        for ( DWORD dwX = 0; dwX < cbNumOfNodes; dwX++ )
        {
            Free( (void*)( ( (BYTE*)m_pMemBuffer + ( (sizeof(node_t) + cbBufferSize) * dwX ) ) + offsetof(node_t, rgBuffer)));            
        }
        
        return hr;
    }
    
    void* Alloc()
    {
        void* pBuf = NULL;
        node_t* pNode = NULL;

        ASSERT( m_pMemBuffer != NULL );

        if ( m_pMemBuffer == NULL ) 
        {
            return pBuf;
        }

        // try to pop a buffer from the pool
        
        pNode = pop();

        if(pNode != NULL)
        {            
            // pop or malloc succeeded, return the buffer
            
            pBuf = (void*) pNode->rgBuffer;
        }

        return pBuf;
    }

    void Free(void* pBuffer)
    {
        
        // param check
        
        if(pBuffer != NULL)
        {
            
            // adjust pointer to node_t

            node_t* pNode = (node_t*) (((BYTE*)pBuffer) - offsetof(node_t, rgBuffer));
    
            // put the buffer in the pool.
            
            push(pNode);
        }
    }

protected:

    struct node_t;
    union pointer_t;

    void push(node_t* pNode)
    {
        for(;;)
        {
            
            // Collect the current Head pointer for the consistency check.
            
            pointer_t ptrHead = m_ptrHead;

            // The new node points to the current head.
            
            pNode->pNext = ptrHead.p.pPtr;

            // Insert node by swapping the Head pointer by the new node pointer, but only if
            // the head pointer is still the same pointer as it was at the beginning of the 
            // operation. To avoid the problems that come with memory reutilization, we're 
            // going to use a counter attached to the pointer and we'll increment it every 
            // time we change it.
            
            if(ptrHead.i64 == InterlockedCompareExchange64(&m_ptrHead.i64, MakePointer(pNode, m_ptrHead.p.dwCount + 1), ptrHead.i64))
            {
                
                // Node successfully inserted
                
                break;
            }
        }
    }

    node_t* pop()
    {
        node_t* pR = NULL;

        for(;;)
        {
            
            // Collect the current Head pointer for the consistency check.
            
            pointer_t ptrHead = m_ptrHead;

            // Check if Head is not pointing to the DummyNode (which indicates the end
            // of the stack)
            
            if(ptrHead.p.pPtr != &m_DummyNode)
            {
                
                // Try to remove the current Head and replace it by the next link
                // using the same consistency checking as 'push'.
                
                if(ptrHead.i64 == (InterlockedCompareExchange64(&m_ptrHead.i64, 
                    MakePointer(ptrHead.p.pPtr->pNext, ptrHead.p.dwCount + 1), ptrHead.i64)))
                {
                    
                    // Success. The pointer to the dettached node lies in ptrHead.
                    
                    pR = ptrHead.p.pPtr;
                    break;
                }
            }
            else
            {
                
                // stack is empty

                break;
            }
        }

        return pR;
    }

    __int64 MakePointer(
        node_t* pNode,
        DWORD dwCount
    )
    {
        pointer_t ptrNewPointer;
        ptrNewPointer.p.pPtr = pNode;
        ptrNewPointer.p.dwCount = dwCount;
        return ptrNewPointer.i64;
    }

    // Special pointer structure with a counter
    
    union pointer_t
    {
        __int64 i64;

        struct {
            node_t* pPtr;
            DWORD dwCount;
        } p;
    };

    // node structure
    
    struct node_t
    {
        node_t* pNext;
        unsigned char rgBuffer[1];
    };

    // Pointer to the stack    
    pointer_t m_ptrHead;

    // Dummy Node. It will indicate the end of the stack
    node_t m_DummyNode;

    // size of node.    
    DWORD m_cbBufferSize;

    // master memory block
    void *m_pMemBuffer;

    // number of nodes in pool.
    DWORD m_cbNumOfNodes;
    
};


#endif
