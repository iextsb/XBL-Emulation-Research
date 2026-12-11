//-----------------------------------------------------------------------------
//  Microsoft (R) Xbox Diagnostics Server (XDS) (tm).
//  Copyright (C) 2002. All rights reserved.
//
//  FILE: XdsAction.cpp
//
//  Implementation of the action class for completion port access.
//-----------------------------------------------------------------------------

//-----------------------------------------------------------------------------
//  Include
//-----------------------------------------------------------------------------
#include "StdAfx.h"
#include "XdsAction.h"
#include "XdsMain.h"

//-----------------------------------------------------------------------------
//  DEBUG Areas
//-----------------------------------------------------------------------------
XomImportArea(Xds);

//-----------------------------------------------------------------------------
//  CXdsAction Implementation
//-----------------------------------------------------------------------------
void CXdsAction::OnIoCompletion(
                    DWORD dwError,
                    DWORD cbTransferred,
                    ULONG_PTR ulpKey,
                    CCompletionContext *pCtx )
{
    CXdsAction *pAction = NULL;
    HRESULT hr = S_OK;

    // get the action handler.
    pAction  = ( CXdsAction* )pCtx;

    // we're done but someone is still sending us messages... ignore them.
    if ( m_pXds->IsComplete() )
    {
        goto Exit;
    }

    // TODO:  (lohab)  Add more logging here.

    switch (pAction->m_nAction)
    {
        case PACKET:
            {
                m_pXds->ProcessPacket( (PacketNode*)pAction->m_pData );
            }
            break;
        case NONE:
            {
                // ok... what the?
                XomTrace( Xds, L_WARNING, "CXdsAction::OnIoCompletion:  We've received a action to do NOTHING.  Please correct this.");
            }
            break;
        default:
            {
                // why are we here... this isn't valid.
                XOMASSERT( FALSE );
            }
            break;
    };

    m_pXds->ReleaseAction( pAction );

Exit:
    return;
}


