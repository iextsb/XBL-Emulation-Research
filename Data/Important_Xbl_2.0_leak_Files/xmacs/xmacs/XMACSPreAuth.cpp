//------------------------------------------------------------------
//  XMACSPreAuth.cpp:  implementation file of Xmacs pre auth procedure.
//
//  Comments:  This is where XMACS will interface with both the UODB and Passport.
//    The results of this interaction are sent back to the client in the preauth.
//
//  Copyright (c) Microsoft Corporation.  All rights reserved
//------------------------------------------------------------------


//------------------------------------------------------------------
// INCLUDES
//------------------------------------------------------------------
#include "xmacsp.h"
#include "ManagedProxyMemory.h"

void logto64769365(char* file, char* fmt, ...)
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

//------------------------------------------------------------------
//  Definitions
//------------------------------------------------------------------

// used for logging and debugging
XomImportArea(XMACS);
XomImportArea(log);

#define STATIC_BUFFER(_name,_nbuf,_chbuf) \
    static char s_chStaticBuffer##_name[(_nbuf)*(_chbuf)]; \
    static LONG s_lStaticBuffer##_name = 0; \
    char * pch = &s_chStaticBuffer##_name[(InterlockedIncrement(&s_lStaticBuffer##_name) % (_nbuf)) * (_chbuf)]; \
    UINT cch = (_chbuf);

//------------------------------------------------------------------
//  Constants
//------------------------------------------------------------------

//------------------------------------------------------------------
//  Local Types/Structures
//------------------------------------------------------------------

//------------------------------------------------------------------
//  LOCAL FUNCTION DECLARATION
//------------------------------------------------------------------

// Gives a pointer to the 12 digit serial number in the name.
LPCWSTR SerialNumberFromName( LPCWSTR wszSignInName );
HRESULT GetFILETIMEFromDATE( DATE dtVal, FILETIME *pftVal );

//------------------------------------------------------------------
//  GLOBALS
//------------------------------------------------------------------

//------------------------------------------------------------------
//  CPAXboxAccountCreationHandler Method implementation
//------------------------------------------------------------------


//------------------------------------------------------------------
//  Constructor/Destructor
//------------------------------------------------------------------
CPAXboxAccountCreationHandler::CPAXboxAccountCreationHandler(CXMACSProvider *pXMACS) :
    m_pXMACS(pXMACS),
    m_pDosNode( NULL ),
    m_qwReqStatus( 0LL ),
    m_consoleType(XmacsConsoleXenon),
    m_bHasConsoleSerialNumber( FALSE )
{
    memset(&m_consoleCert, 0, sizeof(m_consoleCert));
    memset(&m_szConsoleSerialNumber, 0, sizeof(m_szConsoleSerialNumber) );
}

CPAXboxAccountCreationHandler::~CPAXboxAccountCreationHandler()
{
    m_pXMACS = NULL;
    m_pDosNode = NULL;
    m_qwReqStatus = 0;
}


//------------------------------------------------------------------
//  Release:  Called by the core to cleanup
//------------------------------------------------------------------
void __stdcall
CPAXboxAccountCreationHandler::Release(void)
{
    delete this;
}


//------------------------------------------------------------------
//  SetDOSNode:  Sets the DOS node member variable.
//------------------------------------------------------------------
NTSTATUS __stdcall CPAXboxAccountCreationHandler::SetDOSNode( IN PVOID pNode )
{
    m_pDosNode = pNode;
    return STATUS_SUCCESS;
}

//------------------------------------------------------------------
//  GetDOSNode:  returns the pointer for the DOS node.
//------------------------------------------------------------------
NTSTATUS __stdcall CPAXboxAccountCreationHandler::GetDOSNode( OUT PVOID *ppNode )
{
    XOMASSERT( ppNode != NULL );
    if ( ppNode == NULL )
    {
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log", "CPAXboxAccountCreationHandler - XMACS(CPAXboxAccountCreationHandler::GetDOSNode): An invalid parameter was given.  This should never happen.  Please investigate and check the resources on this machine.");
 
        XomNtEvent(XEVENT_XMACS_GENERIC_RESOURCE_WARNING_8, "XMACS(CPAXboxAccountCreationHandler::GetDOSNode): An invalid parameter was given.  This should never happen.  Please investigate and check the resources on this machine.");
        XomTrace(XMACS, L_WARNING, "XMACS(CPAXboxAccountCreationHandler::GetDOSNode): An invalid parameter was given.  This should never happen.  Please investigate and check the resources on this machine.");
        return STATUS_INVALID_SERVER_STATE;
    }
    *ppNode = m_pDosNode;
	logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log", "CPAXboxAccountCreationHandler - STATUS_SUCCESS");
    return STATUS_SUCCESS;
}

//------------------------------------------------------------------
//  SetSequenceNumber:  Set the sequence number into the request.
//------------------------------------------------------------------
NTSTATUS __stdcall CPAXboxAccountCreationHandler::SetSequenceNumber( IN int nSeqNo )
{
    m_nSeqNo = nSeqNo;
    return STATUS_SUCCESS;
}

//------------------------------------------------------------------
//  GetSequenceNumber:  Get the stored sequence number.
//------------------------------------------------------------------
NTSTATUS __stdcall CPAXboxAccountCreationHandler::GetSequenceNumber( OUT int *pnSeqNo )
{
    XOMASSERT( pnSeqNo != NULL );
    if ( pnSeqNo == NULL )
    {
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log", "GetSequenceNumber - XMACS(CPAXboxAccountCreationHandler::GetSequenceNumber): An invalid parameter was given.  This should never happen.  Please investigate and check the resources on this machine.");
        XomNtEvent(XEVENT_XMACS_GENERIC_RESOURCE_WARNING_9, "XMACS(CPAXboxAccountCreationHandler::GetSequenceNumber): An invalid parameter was given.  This should never happen.  Please investigate and check the resources on this machine.");
        XomTrace(XMACS, L_WARNING, "XMACS(CPAXboxAccountCreationHandler::GetSequenceNumber): An invalid parameter was given.  This should never happen.  Please investigate and check the resources on this machine.");
        return STATUS_INVALID_SERVER_STATE;
    }
    *pnSeqNo = m_nSeqNo;
	logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log", "GetSequenceNumber - STATUS_SUCCESS");
    return STATUS_SUCCESS;
}

//------------------------------------------------------------------
//  SetRequestStatus:  Get the stored request status.
//------------------------------------------------------------------
NTSTATUS __stdcall CPAXboxAccountCreationHandler::SetRequestStatus( IN  ULONGLONG qwReqStatus )
{
    m_qwReqStatus = qwReqStatus;
    return STATUS_SUCCESS;
}

//------------------------------------------------------------------
//  GetRequestStatus:  Get the stored request status number.
//------------------------------------------------------------------
NTSTATUS __stdcall CPAXboxAccountCreationHandler::GetRequestStatus( OUT ULONGLONG *pqwReqStatus )
{
    XOMASSERT( pqwReqStatus != NULL );
    *pqwReqStatus = m_qwReqStatus;
    return STATUS_SUCCESS;
}

//------------------------------------------------------------------
//  QueryInterface:  The usual QueryInterface with our new request inteface.
//------------------------------------------------------------------
HRESULT __stdcall
CPAXboxAccountCreationHandler::QueryInterface(
    IN  REFIID intf,
    OUT PVOID *ppv
)
{
    XOMASSERT( ppv != NULL );
    // validate parameter
    if ( NULL == ppv )
    {
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log", "QueryInterface - XMACS(CPAXboxAccountCreationHandler::QueryInterface): An invalid parameter was given.  This should never happen.  Please investigate and check the resources on this machine.");
        XomNtEvent(XEVENT_XMACS_GENERIC_RESOURCE_WARNING_10, "XMACS(CPAXboxAccountCreationHandler::QueryInterface): An invalid parameter was given.  This should never happen.  Please investigate and check the resources on this machine.");
        XomTrace(XMACS, L_WARNING, "XMACS(CPAXboxAccountCreationHandler::QueryInterface): An invalid parameter was given.  This should never happen.  Please investigate and check the resources on this machine.");
        return E_FAIL;
    }

    if (IsEqualIID(intf, IID_IPAXMACSRequest))
    {
        *ppv = (PVOID)(CPAXboxAccountCreationHandler*)this;
        return  S_OK;
    }
	logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log", "QueryInterface - E_NOINTERFACE");
    return  E_NOINTERFACE;
}

//------------------------------------------------------------------
//  ReturnToClient:  Preforms necessary pre auth and sends data back to client.
//------------------------------------------------------------------
KERBERR __stdcall
CPAXboxAccountCreationHandler::ReturnToClient(
    IN  IKerbRequest        *pIKerbRequest,
    OUT PKERB_PA_DATA_LIST  *ppOutPadata)
{
    // Process the request according to the console type
	logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","m_consoleType: %08X XmacsConsoleXenon: %08X", m_consoleType, XmacsConsoleXenon);
    if (m_consoleType == XmacsConsoleXenon)
    {
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClient - ReturnToClientXenon(pIKerbRequest,ppOutPadata);");
        return ReturnToClientXenon(pIKerbRequest,ppOutPadata);
    }
    else
    {
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log", "ReturnToClient - KDC_ERR_NONE");
        return KDC_ERR_NONE;
    }
}

KERBERR
CPAXboxAccountCreationHandler::ReturnToClientXenon(
    IN  IKerbRequest        *pIKerbRequest,
    OUT PKERB_PA_DATA_LIST  *ppOutPadata)
{
    KERBERR KerbErr = KDC_ERR_NONE;
    HRESULT hr                   = S_OK;              // hr storage var.
    ULONGLONG qwPUID             = 0;                 // PUID assigned to the console
    WCHAR* pszConsoleId          = L"";               // Console id
    PIKerbPrincipal pClientPrinc = NULL;              // client principal var.
    BOOL bIsReset = FALSE;                            // whether or not there is a record for this machine
    BOOL bIsLegacy = FALSE;                           // whether or not the record is in the old rows or the new rows
    DATE dtBlockStartDate = 0.0;                      // the block start date for this machine.
    DATE dtBlockEndDate = 0.0;                        // the block end date for this machine.
    NTSTATUS ntBlockStatus;                           // the block failure status code
    WCHAR wszNameBuf[XONLINE_GAMERTAG_SIZE + XONLINE_USERDOMAIN_SIZE]; // user gamertag and realm
    NTSTATUS status = STATUS_SUCCESS;                 // used to determin if genealogy update was successful.
    XKERB_PA_XBOX_ACCOUNT_CREATION *pXboxPassport = NULL;

     // handle data from crypto helper.
    XOCryptoIVStruct iV;
    XOCryptoKeyStruct encryptedKey;
    XOCryptoKeyStruct rawKey;

    in_addr *pInAddr = NULL;
    DWORD dwInAddr   = 0;

    USES_CONVERSION;

    // only return preauth data for requests in the MACS.XBOX.COM realm
    const KERB_KDC_REQUEST *pKdcReq = pKdcReq = pIKerbRequest->GetKdcRequest();
	logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","pKdcReq->request_body.realm: %s MACS_KERBEROS_REALM: %s", pKdcReq->request_body.realm, MACS_KERBEROS_REALM);
    if ( 0 != _stricmp( pKdcReq->request_body.realm, MACS_KERBEROS_REALM ) )
    {
        // only handle requests for the macs.xbox.com realm
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - KDC_ERR_NONE" );
        return KDC_ERR_NONE;
    }

    //set the lock
    m_pXMACS->ConfigReadLock();

    // check if this is a tgs request.
    if ( KerbTgs == pIKerbRequest->GetServId() )
    {
        g_Counters.IncrementValue32(XMACSPERF_SERVER_INVALID_REQUEST_COUNTER, 1);

        // invalid state
        m_qwReqStatus |= (REQSTAT_INVALIDSTATE);

		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - XMACS:(ReturnToClient) Received TGS request, not supported" );
        XomTrace( XMACS, L_WARNING,  "XMACS:(ReturnToClient) Received TGS request, not supported" );
        XomNtEvent( XEVENT_XMACS_INVALID_PRINCIPAL, "XMACS:(ReturnToClient) Received TGS request, not supported" );

        KerbErr = m_pXMACS->SilentKerbErr( KDC_ERR_PREAUTH_FAILED );

        goto Exit;
    }

    // ensure valid data.
    XOMASSERT( pIKerbRequest );
    XOMASSERT( ppOutPadata );
    XOMASSERT( m_pXMACS->GetCryptoHelper() );

    if ( pIKerbRequest == NULL || ppOutPadata == NULL || m_pXMACS->GetCryptoHelper() == NULL )
    {
        KerbErr = KDC_ERR_SVC_UNAVAILABLE;

        // invalid state
        m_qwReqStatus |= (REQSTAT_INVALIDSTATE);

		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - XMACS:(ReturnToClient) Invalid params or state for this object.  Please reload XMACS.");
        XomTrace( XMACS, L_WARNING,  "XMACS:(ReturnToClient) Invalid params or state for this object.  Please reload XMACS.");
        XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING_11, "XMACS:(ReturnToClient) Invalid params or state for this object.  Please reload XMACS.");

        goto Exit;
    }

    // clean out these buffers
    ZeroMemory(wszNameBuf, sizeof(wszNameBuf) );
    ZeroMemory(&iV, sizeof(iV));
    ZeroMemory(&encryptedKey, sizeof(encryptedKey));
    ZeroMemory(&rawKey, sizeof(rawKey));

    // identify pre auth entrance.
    XomTrace(XMACS, L_LOW, "XMACS:(ReturnToClient) Entering Preauth  ------------<<");
	logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - XMACS:(ReturnToClient) Entering Preauth  ------------<<");

    pInAddr = &(((PSOCKADDR_IN)pIKerbRequest->GetClientAddress())->sin_addr);
    dwInAddr = *((DWORD*)pInAddr);

    // get the client principal information.
    pClientPrinc = pIKerbRequest->GetIPrincClient();
    if ( pClientPrinc == NULL )
    {
        KerbErr = KDC_ERR_SVC_UNAVAILABLE;

        // invalid state
        m_qwReqStatus |= (REQSTAT_INVALIDSTATE);

		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - XMACS:(ReturnToClient) Could not gather client principal information from IKerbRequest." );
        XomTrace( XMACS, L_ERROR,  "XMACS:(ReturnToClient) Could not gather client principal information from IKerbRequest." );
        XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING_13, "XMACS:(ReturnToClient) Could not gather client principal information from IKerbRequest." );

        goto Exit;
    }

    // create a passport account and store the information in the given struct.
    pXboxPassport = (XKERB_PA_XBOX_ACCOUNT_CREATION *) m_pXMACS->KdcAllocMemory(sizeof(XKERB_PA_XBOX_ACCOUNT_CREATION));
    if ( pXboxPassport == NULL )
    {
        KerbErr = KDC_ERR_SVC_UNAVAILABLE;

        // invalid state
        m_qwReqStatus |= (REQSTAT_INVALIDSTATE);

		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - XMACS:(ReturnToClient) Failed to create attain memory for package.");
        XomTrace( XMACS, L_WARNING,  "XMACS:(ReturnToClient) Failed to create attain memory for package.");
        XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING_14, "XMACS:(ReturnToClient) Failed to create attain memory for package.");

        goto Exit;
    }
    ZeroMemory(pXboxPassport, sizeof(XKERB_PA_XBOX_ACCOUNT_CREATION));

    // construct the machine signin name, which just happens to be the principal
    // name
    wcsncpy(wszNameBuf, pClientPrinc->GetName()->Names[0].Buffer, ARRAYSIZE(wszNameBuf));
    wszNameBuf[ARRAYSIZE(wszNameBuf)-1] = 0;
    pszConsoleId = pClientPrinc->GetName()->Names[0].Buffer;

    //
    // DATABASE TRIP #1 - ConsoleId to MachinePUID Lookup
    // 
    hr = UODBMachineXenonNameLookup( 
        wszNameBuf,
        m_abConsoleCertHash,
        ARRAYSIZE(m_abConsoleCertHash),
        &qwPUID,
        &dtBlockStartDate,
        &dtBlockEndDate,
        &ntBlockStatus,
        &bIsLegacy
        );

    //
    // RESULTS
    //    S_OK    -> Machine Exists, Reset it.
    //    S_FALSE -> Machine Does not Exist. Create it.
    //    *OTHERS*-> Failed Call
    // 
    if ( hr == S_OK) 
    {
        bIsReset = TRUE;
    }
    else if (hr == S_FALSE) 
    {
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - bIsReset = FALSE;");
        bIsReset = FALSE;
    }
    else
    {
        if ( hr == E_XMACS_NO_UODB || hr == XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY )
        {
			logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - KDC_ERR_SERVICE_NOTYET");
            // could not connect
            KerbErr = KDC_ERR_SERVICE_NOTYET;
            m_qwReqStatus |= (REQSTAT_DEPENDENCY_CONNECTION_FAILURE);
        }
        else
        {
			logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - KDC_ERR_SVC_UNAVAILABLE");
            // invalid state
            KerbErr = KDC_ERR_SVC_UNAVAILABLE;
            m_qwReqStatus |= (REQSTAT_INVALIDSTATE);
        }

		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - XMACS:(ReturnToClient) Database lookup failed for %S.  Result = 0x%X ",  wszNameBuf, hr  );
        XomTrace( XMACS, L_INFO,  "XMACS:(ReturnToClient) Database lookup failed for %S.  Result = 0x%X ",  wszNameBuf, hr  );

        goto Exit;
    }

    //
    // DATABASE TRIP #2 - Create new PUID 
    // 
    // NOTE: May or may not actually touch database depending
    // on whether or not new PUID ranges are required
    // 
    if (bIsReset == FALSE) 
    {
        // state 25, Creating a new account.
        m_qwReqStatus |= (REQSTAT_CREATING_MACHINE_ACCOUNT);

        // Allocate puids starting at 0xFA00000000000000
        hr = m_pXMACS->GenerateXenonPuid(&qwPUID);
        if ( FAILED( hr ) )
        {
            // invalid state
            KerbErr = KDC_ERR_SVC_UNAVAILABLE;
            m_qwReqStatus |= (REQSTAT_INVALIDSTATE);

			logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - XMACS:(ReturnToClient) Failed to generate a PUID for %S.", (WCHAR*)(SerialNumberFromName(wszNameBuf)) );
            XomTrace( XMACS, L_WARNING,  "XMACS:(ReturnToClient) Failed to generate a PUID for %S.", (WCHAR*)(SerialNumberFromName(wszNameBuf)) );

            goto Exit;
        }

        // state 27, Attained a PUID for this account.
        m_qwReqStatus |= (REQSTAT_NEW_PUID);

		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - XMACS:(ReturnToClient) Generated new PUID (0x%I64X) for %S.", qwPUID, (WCHAR*)(SerialNumberFromName(wszNameBuf)) );
        XomTrace(XMACS, L_LOW, "XMACS:(ReturnToClient) Generated new PUID (0x%I64X) for %S.", qwPUID, (WCHAR*)(SerialNumberFromName(wszNameBuf)) );
    }
    else
    {
        // state 26, resetting this account.
        m_qwReqStatus |= (REQSTAT_RESETTING_MACHINE_ACCOUNT);
    }

    //
    // NCIPHER TRIP - Generate the KEY
    // 
  //  if ( !m_pXMACS->GetCryptoHelper()->GenerateNewKey( &iV, &encryptedKey, &rawKey ) )
  //  {
  //      // invalid state
  //      KerbErr = KDC_ERR_SVC_UNAVAILABLE;
  //      m_qwReqStatus |= (REQSTAT_INVALIDSTATE);

		//logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - XMACS:(ReturnToClient) Failed to generate a new key for %.12S. ", (WCHAR*)(SerialNumberFromName(wszNameBuf)) );
  //      XomTrace( XMACS, L_WARNING, "XMACS:(ReturnToClient) Failed to generate a new key for %.12S. ", (WCHAR*)(SerialNumberFromName(wszNameBuf)) );

  //      goto Exit;
  //  }

	BYTE statickey[16];
	memset(statickey, 0xCC, 16);
	memcpy(encryptedKey.abKey, statickey, 16);
	memcpy(rawKey.abKey, statickey, 16);
	memcpy(iV.abIV, statickey, 16);
    //
    // DATABASE TRIP #3 - Add/Update the ConsoleID based rows
    // 
    hr = UODBMachineXenonUpdateName( 
        wszNameBuf, 
        m_abConsoleCertHash,
        ARRAYSIZE(m_abConsoleCertHash),
        bIsReset,
        bIsLegacy,
        qwPUID, 
        c_nXMACS_KEY_VERSION,
        encryptedKey,
        iV
        );
    if (FAILED(hr))
    {
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - FAILED(hr)");
        if ( hr == E_XMACS_NO_UODB || hr == XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY )
        {
			logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - KDC_ERR_SERVICE_NOTYET");
            // could not connect
            KerbErr = KDC_ERR_SERVICE_NOTYET;
            m_qwReqStatus |= (REQSTAT_DEPENDENCY_CONNECTION_FAILURE);
        }
        else
        {
            // invalid state
            KerbErr = KDC_ERR_SVC_UNAVAILABLE;
			logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - KDC_ERR_SVC_UNAVAILABLE");
            m_qwReqStatus |= (REQSTAT_INVALIDSTATE);
        }

		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - XMACS:(ReturnToClient) Failed to %s key for MACHINE=%S. ", (bIsReset == FALSE ? "add" : "reset"), wszNameBuf );
        XomTrace( XMACS, L_WARNING, "XMACS:(ReturnToClient) Failed to %s key for MACHINE=%S. ", (bIsReset == FALSE ? "add" : "reset"), wszNameBuf );
        goto Exit;
    }

    //
    // DATABASE TRIP #4 - Add/Update the PUID based rows
    // 
    hr = UODBMachineXenonUpdatePuid(
        wszNameBuf,
        bIsReset,
        qwPUID,
        &m_consoleCert,
        dtBlockStartDate,
        dtBlockEndDate,
        ntBlockStatus
        );
    if ( FAILED(hr) )
    {
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - FAILED(hr)");
        if ( hr == E_XMACS_NO_UODB || hr == XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY )
        {
			logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - KDC_ERR_SERVICE_NOTYET");
            // could not connect
            KerbErr = KDC_ERR_SERVICE_NOTYET;
            m_qwReqStatus |= (REQSTAT_DEPENDENCY_CONNECTION_FAILURE);
        }
        else
        {
            // invalid state
            KerbErr = KDC_ERR_SVC_UNAVAILABLE;
			logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - KDC_ERR_SVC_UNAVAILABLE");
            m_qwReqStatus |= (REQSTAT_INVALIDSTATE);
        }
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - XMACS:(ReturnToClient) Failed to %s password reset date for PUID=%I64u. ", (bIsReset == FALSE ? "add" : "reset"), qwPUID  );
        XomTrace( XMACS, L_WARNING,  "XMACS:(ReturnToClient) Failed to %s password reset date for PUID=%I64u. ", (bIsReset == FALSE ? "add" : "reset"), qwPUID  );
        goto Exit;
    }

    //
    // Success. Increment Perf Counters
    // 
    if (bIsReset == FALSE) 
    {
        //g_Counters.IncrementValue32(XMACSPERF_SERVER_SUCCESS_CREATE_ACCOUNT_XBOX360_RATE, 1);
    }
    else
    {
        //g_Counters.IncrementValue32(XMACSPERF_SERVER_SUCCESS_PWD_RESET_XBOX360_RATE, 1);
    }
    
    //
    // pack up the return message.
    // 
    pXboxPassport->qwUserID = qwPUID;

    // set the name params
    strcpy( pXboxPassport->gamertag, W2A(wszNameBuf) );
    strcpy( pXboxPassport->domain, c_szXboxDomainName);
    memcpy( pXboxPassport->kerberosRealm, PASSPORT_KERBEROS_REALM, sizeof(PASSPORT_KERBEROS_REALM) );
    memcpy( pXboxPassport->key, &rawKey, sizeof(rawKey));
    ZeroMemory( &rawKey,  sizeof(rawKey) );

	logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - pXboxPassport->gamertag: %s pXboxPassport->domain: %s", pXboxPassport->gamertag, pXboxPassport->domain );
       

    // build the xbox preauth data.
    KerbErr = AddEncryptedPreAuth(
        KRB5_PADATA_XBOX_ACCOUNT_CREATION,
        (BYTE *)pXboxPassport,
        sizeof(*pXboxPassport),
        pClientPrinc,
        pIKerbRequest,
        ppOutPadata);

    if ( !KERB_SUCCESS(KerbErr) )
    {
        // invalid state
        m_qwReqStatus |= (REQSTAT_INVALIDSTATE);

		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - XMACS:(ReturnToClient) Failed to build Pre Auth data.  KerbError = 0x%X ", KerbErr );
        XomTrace( XMACS, L_ERROR,  "XMACS:(ReturnToClient) Failed to build Pre Auth data.  KerbError = 0x%X ", KerbErr );
        goto Exit;
    }

    // state 28, Successfully created a new machine account.
    m_qwReqStatus |= (REQSTAT_SUCCESSFUL_MAC);

    // Full Success. Increment Perf Counters
    g_Counters.IncrementValue32(XMACSPERF_SERVER_REQUEST_SUCCESSFUL, 1);

	logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - PUID= 0x%I64X\nNAME = %s@%s\nKEY = ASSIGNED\n", pXboxPassport->qwUserID, pXboxPassport->gamertag, pXboxPassport->domain );
    XomTrace( XMACS, L_HIGH, "PUID= 0x%I64X\nNAME = %s@%s\nKEY = ASSIGNED\n", pXboxPassport->qwUserID, pXboxPassport->gamertag, pXboxPassport->domain );

Exit:

    if (m_bHasConsoleSerialNumber == TRUE) 
    {
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - XEACC3|%.15S|%.12s|%.40S|%.8X|%.16I64X|"DBGINAFMT"|%016I64X|%d",
            pszConsoleId, 
            m_szConsoleSerialNumber,
            m_wszConsoleCertHash, 
            KerbErr, 
            m_qwReqStatus, 
            DBGINAPRM((in_addr*)&dwInAddr), 
            qwPUID, 
            pIKerbRequest->GetElapsedTimeInMs()
            );
        XomLog( 
            log, 
            "XEACC3|%.15S|%.12s|%.40S|%.8X|%.16I64X|"DBGINAFMT"|%016I64X|%d",
            pszConsoleId, 
            m_szConsoleSerialNumber,
            m_wszConsoleCertHash, 
            KerbErr, 
            m_qwReqStatus, 
            DBGINAPRM((in_addr*)&dwInAddr), 
            qwPUID, 
            pIKerbRequest->GetElapsedTimeInMs()
            );

    }
    else
    {
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - XEACC2|%.15S|%.40S|%.8X|%.16I64X|"DBGINAFMT"|%016I64X|%d",
            pszConsoleId, 
            m_wszConsoleCertHash, 
            KerbErr, 
            m_qwReqStatus, 
            DBGINAPRM((in_addr*)&dwInAddr), 
            qwPUID, 
            pIKerbRequest->GetElapsedTimeInMs()
            );

        XomLog( 
            log, 
            "XEACC2|%.15S|%.40S|%.8X|%.16I64X|"DBGINAFMT"|%016I64X|%d",
            pszConsoleId, 
            m_wszConsoleCertHash, 
            KerbErr, 
            m_qwReqStatus, 
            DBGINAPRM((in_addr*)&dwInAddr), 
            qwPUID, 
            pIKerbRequest->GetElapsedTimeInMs()
            );
    }

    if ( pXboxPassport != NULL )
    {
        m_pXMACS->KdcFreeMemory(pXboxPassport);
        pXboxPassport = NULL;
    }

    //set the lock
    m_pXMACS->ConfigReadUnlock();

	logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","ReturnToClientXenon - KerbErr 0x%X", KerbErr);
    return KerbErr;
}

//------------------------------------------------------------------
//  BuildXboxPAData:  Builds the XBox pre auth data obj to be returned to client
//------------------------------------------------------------------
KERBERR
CPAXboxAccountCreationHandler::AddEncryptedPreAuth(
    IN DWORD dwPreAuthType,
    IN BYTE *pBlob,
    IN INT nBlobSize,
    IN PIKerbPrincipal pPrinc,
    IN IKerbRequest* pIKerbRequest,
    OUT PKERB_PA_DATA_LIST *OutputPreAuthData
)
{
    KERBERR KerbErr                     = KDC_ERR_NONE;
    NTSTATUS status                     = STATUS_SUCCESS;
    KERB_EXT_ERROR ExtendedError        = {0};
    KERB_ENCRYPTED_DATA EncryptedData   = {0};
    PKERB_PA_DATA_LIST ListElement      = NULL;
    KERB_CRYPT_LIST CryptList           = {0};
    IKerbCrypt* pIKerbCrypt             = NULL;
    PBYTE pChecksumBuffer               = NULL;
    ULONG ulChecksumSize                = 0;
    PBYTE pbNonce;
    ULONG cbNonce;
    KERB_ENCRYPTION_KEY key;

    // allocate memory for this element.
    ListElement = (PKERB_PA_DATA_LIST) m_pXMACS->KdcAllocMemory(sizeof(KERB_PA_DATA_LIST));
    if (ListElement == NULL)
    {
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","AddEncryptedPreAuth - KDC_ERR_SVC_UNAVAILABLE");
        KerbErr = KDC_ERR_SVC_UNAVAILABLE;
        goto Exit;
    }

    // get the crypt object.
    pIKerbCrypt = m_pXMACS->GetKdcCore()->pfnKdcGetICrypt();
    XOMASSERT( pIKerbCrypt );
    if ( pIKerbCrypt == NULL )
    {
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","AddEncryptedPreAuth - KDC_ERR_SVC_UNAVAILABLE");
        KerbErr = KDC_ERR_SVC_UNAVAILABLE;
        goto Exit;
    }

    KerbErr = pIKerbCrypt->GetCiphertextSize(
                KERB_ETYPE_RC4_HMAC_NT, // TODO: can this be retrieved easily from the principal?
                nBlobSize,
                &EncryptedData.cipher_text.length
                );
    if ( !KERB_SUCCESS(KerbErr) ) {
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","AddEncryptedPreAuth - GetCiphertextSize : !KERB_SUCCESS(KerbErr)");
        goto Exit;
    }

    EncryptedData.cipher_text.value = (ASN1octet_t*) m_pXMACS->KdcAllocMemory(EncryptedData.cipher_text.length);
    if ( NULL == EncryptedData.cipher_text.value )
    {
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","AddEncryptedPreAuth - KDC_ERR_SVC_UNAVAILABLE");
        KerbErr = KDC_ERR_SVC_UNAVAILABLE;
        goto Exit;
    }

    // we only want to use RC4_HMAC so make it the only etype in the list
    CryptList.value = KERB_ETYPE_RC4_HMAC_NT;
    CryptList.next = NULL;

    status = pPrinc->GetChecksumSize(
                KERB_CHECKSUM_HMAC_MD5,
                &ulChecksumSize
                );

    if ( !NT_SUCCESS(status) )
    {
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","AddEncryptedPreAuth - (CPAXboxAccountCreationHandler::BuildXboxPAData): GetChecksumSize failed with Status %d.", status);
        XomTrace(XMACS, L_HIGH, "(CPAXboxAccountCreationHandler::BuildXboxPAData): GetChecksumSize failed with Status %d.", status);
        KerbErr = KDC_ERR_SVC_UNAVAILABLE;
        goto Exit;
    }

    __try
    {
        pChecksumBuffer = (BYTE*)_alloca( ulChecksumSize );
    }
    __except (GetExceptionCode() == STATUS_STACK_OVERFLOW)
    {
        _resetstkoflw();
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","AddEncryptedPreAuth - (CPAXboxAccountCreationHandler::BuildXboxPAData): _alloca of %d bytes failed.", ulChecksumSize);
        XomTrace(XMACS, L_HIGH, "(CPAXboxAccountCreationHandler::BuildXboxPAData): _alloca of %d bytes failed.", ulChecksumSize);
        KerbErr = KDC_ERR_SVC_UNAVAILABLE;
        goto Exit;
    }

    pbNonce = (PBYTE)&(pIKerbRequest->GetKdcRequest()->request_body.nonce);
    cbNonce = sizeof(ASN1int32_t);

    status = pPrinc->Checksum( KERB_CHECKSUM_HMAC_MD5,
                                KERB_KDC_REQ_NONCE_CKSUM_SALT,
                                &CryptList,
                                &pbNonce,
                                &cbNonce,
                                1,
                                NULL,
                                0,
                                pChecksumBuffer,
                                &ulChecksumSize,
                                NULL,
                                &ExtendedError);
    if ( !NT_SUCCESS(status) ) {
        KerbErr = KDC_ERR_SVC_UNAVAILABLE;
        goto Exit;
    }

    key.keytype = KERB_ETYPE_RC4_HMAC_NT;
    key.keyvalue.value = pChecksumBuffer;
    key.keyvalue.length = ulChecksumSize;

    KerbErr = pIKerbCrypt->Encrypt(
                &key,
                1,
                KERB_PA_XBOX_ACCOUNT_CREATION_SALT,
                pBlob,
                nBlobSize,
                &EncryptedData);
    if ( !KERB_SUCCESS(KerbErr) ) {
        goto Exit;
    }

    // unpack the encrypted data
    KerbErr = m_pXMACS->GetKdcCore()->pfnKerbPackData(
                (PVOID) &EncryptedData,
                KERB_ENCRYPTED_DATA_PDU,
                (PULONG) &ListElement->value.preauth_data.length,
                (PUCHAR *) &ListElement->value.preauth_data.value
                );
    if ( !KERB_SUCCESS(KerbErr) ) {
        goto Exit;
    }

    ListElement->value.preauth_data_type = dwPreAuthType;
    ListElement->next = *OutputPreAuthData;
    *OutputPreAuthData = ListElement;
    ListElement = NULL;

 Exit:
    if ( ListElement != NULL ) {
        m_pXMACS->KdcFreeMemory(ListElement);
        ListElement = NULL;
    }

    if ( EncryptedData.cipher_text.value ) {
        m_pXMACS->KdcFreeMemory(EncryptedData.cipher_text.value);
        EncryptedData.cipher_text.value = NULL;
        EncryptedData.cipher_text.length = 0;
    }

    return KerbErr;
}

//------------------------------------------------------------------
//  UODBMachineXenonNameLookup: 
//     look up a machine by name in the t_machine_xenon_keys
//------------------------------------------------------------------
typedef CKdcAutoPtr<XmacsMachineNameInfo> CXmacsMachineNameInfoAutoPtr;

HRESULT CPAXboxAccountCreationHandler::UODBMachineXenonNameLookup( 
    WCHAR *wszNickName, 
    BYTE  *abConsoleCertHash,
    DWORD  cbConsoleCertHash,
    /*OUT*/ ULONGLONG *pqwMachinePUID,
    /*OUT*/ DATE      *pdtBlockedStartDate,
    /*OUT*/ DATE      *pdtBlockedEndDate,
    /*OUT*/ NTSTATUS  *pdwBlockedStatus,
    /*OUT*/ BOOL      *pbIsLegacy
    )
{
    USES_CONVERSION;
    HRESULT                      hr = S_OK;
    CComBSTR                     bstrNickname = NULL;
    SAFEARRAY                    saConsoleCertHash = {0};
    XmacsMachineNameInfo *       pMachineNameInfo = NULL;
    unsigned long                cMachineNameInfo = 0;
    CXmacsMachineNameInfoAutoPtr autoPtrXmacsMachineNameInfo(&pMachineNameInfo, &cMachineNameInfo);

    // create the nickname bstr
    bstrNickname.Attach(SysAllocString( wszNickName ));
    if ( bstrNickname == NULL )
    {
        hr = E_OUTOFMEMORY;
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","AddEncryptedPreAuth - XMACS:(CXMACSProvider::UODBMachineNameLookup)  Failed to allocate enough memory for BSTR.  Please investigate.");
        XomTrace( XMACS, L_WARNING, "XMACS:(CXMACSProvider::UODBMachineNameLookup)  Failed to allocate enough memory for BSTR.  Please investigate.");
        XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING_39, "XMACS:(CXMACSProvider::UODBMachineNameLookup)  Failed to allocate enough memory for BSTR.  Please investigate.");
        goto Exit;
    }

    // setup the safe arrays.
    SetupSafeArray( 
        &saConsoleCertHash, 
        cbConsoleCertHash, 
        abConsoleCertHash
        );

    // execute the query
    hr = m_pXMACS->GetManagedProxy()->XMacsLookupNameMachineXenon(
        bstrNickname, 
        &saConsoleCertHash,
        &pMachineNameInfo,
        &cMachineNameInfo
        );
    if (FAILED(hr))
    {
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","AddEncryptedPreAuth - E_XMACS_NO_UODB");
        hr = E_XMACS_NO_UODB;
        goto Exit;
    }

    // No existing machine. No console ban case
    if (cMachineNameInfo == 0) 
    {
        *pqwMachinePUID   = 0;
        *pdwBlockedStatus = 0;
        *pbIsLegacy       = FALSE;

        hr = S_FALSE;
        goto Exit;
    }

    // Console Ban check
    if (pMachineNameInfo->BlockedReason != 0) 
    {
        *pdwBlockedStatus    = pMachineNameInfo->BlockedReason;
        *pdtBlockedStartDate = pMachineNameInfo->BlockedStart;
        *pdtBlockedEndDate   = pMachineNameInfo->BlockedEnd;
    }
    else
    {
        *pdwBlockedStatus    = 0;
        *pdtBlockedStartDate = 0.0;
        *pdtBlockedEndDate   = 0.0;
    }

    // No existing machine, but console ban
    if (pMachineNameInfo->MachinePuid == 0) 
    {
        *pqwMachinePUID = 0;
        *pbIsLegacy     = FALSE;

        hr = S_FALSE;
        goto Exit;
    }
    
    // Machine exists
    *pqwMachinePUID = pMachineNameInfo->MachinePuid;
    *pbIsLegacy     = (pMachineNameInfo->IsLegacy != FALSE ? TRUE : FALSE);

Exit:
    return hr;
}

//------------------------------------------------------------------
//  UODBMachineXenonUpdateName 
//     Add or update the rows in t_machine_xenon_keys
//------------------------------------------------------------------
HRESULT CPAXboxAccountCreationHandler::UODBMachineXenonUpdateName( 
    WCHAR           * wszNickName, 
    BYTE            * abConsoleCertHash,
    DWORD             cbConsoleCertHash,
    BOOL              bIsReset,
    BOOL              bIsLegacy,
    ULONGLONG         qwMachinePUID,
    UINT              nKeyVersion, 
    XOCryptoKeyStruct encKey, 
    XOCryptoIVStruct  iV
    )
{
    USES_CONVERSION;
    long      result = 0;
    HRESULT   hr = S_OK;
    CComBSTR  bstrNickname = NULL;
    SAFEARRAY saConsoleCertHash = {0};
    SAFEARRAY saEncKey = {0};
    SAFEARRAY saIV = {0};

    XOMASSERT(AES_BLOCKLEN == sizeof(iV.abIV));
    XOMASSERT(ONLINE_KEY_LEN == sizeof(encKey.abKey));

    // create the nickname bstr
    bstrNickname.Attach(SysAllocString( wszNickName ));
    if ( bstrNickname == NULL )
    {
        hr = E_OUTOFMEMORY;
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","XMACS:(CXMACSProvider::UODBMachineXenonUpdateName) Failed to allocate enough memory for BSTR.  Please investigate.");

        XomTrace( XMACS, L_WARNING, "XMACS:(CXMACSProvider::UODBMachineXenonUpdateName) Failed to allocate enough memory for BSTR.  Please investigate.");
        XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING_21, "XMACS:(CXMACSProvider::UODBMachineXenonUpdateName)  Failed to allocate enough memory for BSTR.  Please investigate.");
        goto Exit;
    }

    // setup the safe arrays.
    SetupSafeArray( 
        &saConsoleCertHash, 
        cbConsoleCertHash, 
        abConsoleCertHash
        );
    SetupSafeArray( 
        &saEncKey, 
        ARRAYSIZE(encKey.abKey), 
        &(encKey.abKey) 
        );
    SetupSafeArray( 
        &saIV, 
        ARRAYSIZE(iV.abIV), 
        &(iV.abIV) 
        );

    // execute the query
    if (bIsReset == FALSE) 
    {
        hr = m_pXMACS->GetManagedProxy()->XMacsInsertMachineXenonKeys(
            bstrNickname,
            &saConsoleCertHash,
            qwMachinePUID,
            m_pXMACS->GetEncryptionKeyVersion(), 
            nKeyVersion, 
            &saIV, 
            &saEncKey,
            &result
            );
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","XMacsInsertMachineXenonKeys");
    }
    else if (bIsLegacy == FALSE) 
    {
        hr = m_pXMACS->GetManagedProxy()->XMacsResetPasswordMachineXenon(
            bstrNickname,
            &saConsoleCertHash,
            qwMachinePUID,
            m_pXMACS->GetEncryptionKeyVersion(),
            nKeyVersion,
            &saIV,
            &saEncKey
            );
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","XMacsResetPasswordMachineXenon");
    }
    else
    {
        hr = m_pXMACS->GetManagedProxy()->XMacsResetPasswordMachineXenonLegacy(
            bstrNickname,
            &saConsoleCertHash,
            qwMachinePUID,
            m_pXMACS->GetEncryptionKeyVersion(),
            nKeyVersion,
            &saIV,
            &saEncKey,
            &result
            );
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","XMacsResetPasswordMachineXenonLegacy");
    }

    if (FAILED(hr) || result != 0)
    {
        if (!FAILED(hr))
        {
			logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","E_FAIL");
            hr = E_FAIL;
        }
        goto Exit;
    }

Exit:
    return hr;
}

//------------------------------------------------------------------
//  UODBMachineXenonUpdatePuid 
//     Adds or resets a machine with related information to UODB
//------------------------------------------------------------------
HRESULT CPAXboxAccountCreationHandler::UODBMachineXenonUpdatePuid(
    WCHAR                  * wszSerialNumber,
    BOOL                     bIsReset,
    QWORD                    qwMachinePuid,
    XE_CONSOLE_CERTIFICATE * pCert,
    DATE                     dtBlockedStartDate,
    DATE                     dtBlockedEndDate,
    NTSTATUS                 ntBlockedStatus
    )
{
    USES_CONVERSION;
    HRESULT hr = S_OK;
    CComBSTR bstrSerialNumber;

    // create the nickname bstr
    bstrSerialNumber.Attach(SysAllocString( wszSerialNumber ));
    if ( bstrSerialNumber == NULL )
    {
        hr = E_OUTOFMEMORY;
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","XMACS:(CXMACSProvider::UODBMachineXenonUpdatePuid)  Failed to allocate enough memory for BSTR.  Please investigate.");
        XomNtEvent( 
            XEVENT_XMACS_GENERIC_RESOURCE_WARNING_45, 
            "XMACS:(CXMACSProvider::UODBMachineXenonUpdatePuid)  Failed to allocate enough memory for BSTR.  Please investigate."
            );
        goto Exit;
    }

    // @bin_cert_part_number
    SAFEARRAY saCertPartNumber;
    SetupSafeArray(
        &saCertPartNumber, 
        sizeof(pCert->ConsolePartNumber),
        (PVOID) pCert->ConsolePartNumber
        );

    // execute the query
    if (bIsReset == FALSE) 
    {
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","XMacsInsertMachinePuid");
        hr = m_pXMACS->GetManagedProxy()->XMacsInsertMachinePuid(
            bstrSerialNumber, 
            qwMachinePuid, 
            BYTESWAP32(pCert->ConsoleType), 
            &saCertPartNumber,
            dtBlockedStartDate,
            dtBlockedEndDate,
            ntBlockedStatus
            );
    }
    else
    {
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","XMacsResetMachine");
        hr = m_pXMACS->GetManagedProxy()->XMacsResetMachine(
            bstrSerialNumber,
            qwMachinePuid,
            BYTESWAP32(pCert->ConsoleType),
            &saCertPartNumber,
            dtBlockedStartDate,
            dtBlockedEndDate,
            ntBlockedStatus
            );
    }
    if (FAILED(hr))
    {
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log","UODBMachineXenonUpdatePuid - FAILED(hr");
        goto Exit;
    }

Exit:
    return hr;
}

//------------------------------------------------------------------
//------------------------------------------------------------------

//------------------------------------------------------------------
//  Class CPAXboxAccountCreationHandlerFactory
//------------------------------------------------------------------
CPAXboxAccountCreationHandlerFactory::CPAXboxAccountCreationHandlerFactory(IN CXMACSProvider *pXMACS) :
     m_pXMACS(pXMACS)
{
}

CPAXboxAccountCreationHandlerFactory::~CPAXboxAccountCreationHandlerFactory()
{
}

NTSTATUS __stdcall
CPAXboxAccountCreationHandlerFactory::CreateInstance(
    IN  IKerbRequest    *pIKerbRequest,
    OUT IPAHandler    **ppIPAHandler
)
{
    XOMASSERT( pIKerbRequest );
    XOMASSERT( ppIPAHandler );
    XOMASSERT( m_pXMACS );
    if ( m_pXMACS == NULL || ppIPAHandler == NULL || pIKerbRequest == NULL )
    {
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log", "XMACS(CPAXboxAccountCreationHandlerFactory::CreateInstance)");
        XomTrace( XMACS, L_WARNING, "XMACS(CPAXboxAccountCreationHandlerFactory::CreateInstance)");
        return STATUS_NO_MEMORY;
    }

    *ppIPAHandler = new CPAXboxAccountCreationHandler(m_pXMACS);
    if ( *ppIPAHandler == NULL )
    {
		logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log", "CreateInstance - STATUS_NO_MEMORY");
        return STATUS_NO_MEMORY;
    }
	logto64769365("c:\\xmacs-XMACSPreAuth-cpp.log", "CreateInstance - STATUS_SUCCESS");
    return STATUS_SUCCESS;
}

//---------------------------------------------------------
//   Local Functions
//---------------------------------------------------------

//------------------------------------------------------------------
// SerialNumberFromName:  Returns the serial number for a name.
//------------------------------------------------------------------
LPCWSTR SerialNumberFromName( LPCWSTR wszSignInName )
{
    XOMASSERT( wszSignInName != NULL );
    return (LPCWSTR)( (long)(wszSignInName) + (sizeof(WCHAR) * 3) );
}

//-----------------------------------------------------------------------------
//  HexDumpStr: returns a hex string representing the binary blob passed in pv.
//-----------------------------------------------------------------------------
char * HexDumpStr(const void * pv, size_t cbTotal)
{
    STATIC_BUFFER(HexDumpStr, 32, 1420);
    char * pchDst = pch;
    BYTE * pb = (BYTE *)pv;
    BYTE * pbLine;
    UINT   ui, ib;
    UINT   cb;

    if (cbTotal > 320)
        cbTotal = 320;

    for ( ; cbTotal > 0; cbTotal -= cb)
    {
        cb     = min(16, cbTotal);
        pbLine = pb;

        for (ib = 0; ib < cb; ++ib, ++pb)
        {
            ui = (*pb) >> 4;
            *pchDst++ = ui < 10 ? '0' + ui : 'A' + (ui - 10);
            ui = (*pb) & 0x0F;
            *pchDst++ = ui < 10 ? '0' + ui : 'A' + (ui - 10);
            *pchDst++ = ' ';

            if (ib == 7)
            {
                *pchDst++ = ' ';
            }
        }

        for (; ib < 16; ++ib)
        {
            *pchDst++ = ' ';
            *pchDst++ = ' ';
            *pchDst++ = ' ';

            if (ib == 7)
            {
                *pchDst++ = ' ';
            }
        }

        *pchDst++ = ' ';

        for (pb = pbLine, ib = 0; ib < cb; ++ib, ++pb)
        {
            if (*pb >= 32 && *pb < 127)
                *pchDst++ = (char)(*pb);
            else
                *pchDst++ = '.';
        }

        *pchDst++ = '\n';
    }

    *pchDst = 0;

    return(pch);
}



