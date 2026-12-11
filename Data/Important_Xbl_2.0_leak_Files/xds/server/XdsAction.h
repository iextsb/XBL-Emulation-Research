//-----------------------------------------------------------------------------
//  Microsoft (R) Xbox Diagnostics Server (XDS) (tm). 
//  Copyright (C) 2002. All rights reserved.
//
//  FILE: XdsAction.h
//
//  Interface XdsAction Implementation.
//-----------------------------------------------------------------------------

#pragma once

//-----------------------------------------------------------------------------
// Includes
//-----------------------------------------------------------------------------
#include <Compport.h>

//-----------------------------------------------------------------------------
// Class Pre-Declaration
//-----------------------------------------------------------------------------
class CXdsMain;

    
//-----------------------------------------------------------------------------
// CXdsAction:  Nodes managed by the completion port to handle xds
//      business.
//-----------------------------------------------------------------------------
class CXdsAction     : public LIST_ENTRY,
                      public CCompletionContext, 
                      public CCompletionHandler
                   
{
public:
    enum ActionType
    {
        NONE = 0,
        PACKET = 1,
        TERMINATE = 2
    };
    
    CXdsAction( CXdsMain *pXds ) : 
        m_pXds(pXds)
    {
        Flink = (NULL);
        Blink = (NULL);
    }

    virtual void Clean()
    {
        m_nAction = NONE;
        m_pData   = NULL;
    }

    virtual ULONG AddRef() { return 0; }

    virtual ULONG Release() { return 0; }

    
    virtual void Setup( ActionType act, LPBYTE pData )
        {
            m_nAction = act;
            m_pData   = pData;
        }
    
    virtual CCompletionHandler *GetHandler()
    {
        return( this );
    }

    virtual void OnIoCompletion( 
        DWORD dwError, 
        DWORD cbTransferred, 
        ULONG_PTR ulpKey,
        CCompletionContext *pCtx );

protected:
    CXdsMain*   m_pXds;
    LPBYTE      m_pData;
    ActionType  m_nAction;

};


