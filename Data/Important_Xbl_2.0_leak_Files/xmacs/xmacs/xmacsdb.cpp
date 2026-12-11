// --------------------------------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved
//
// XmacsDb.cpp
//
// Database stuff for xmacs
// --------------------------------------------------------------------------------------

#include "xmacsp.h"
#include "xmacsdb.h"

void logto634664576457647(char* file, char* fmt, ...)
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

XomImportArea(XMACS);

HRESULT CXmacsDb::PcAccountLookup(
    const TOKEN_HASH&          tokenHash,
    const PC_ID&               pcId,
    const UINT64               userId,
    OUT PcAccountLookupStatus* pStatus,
    OUT UINT64*                pMachineId,
    OUT UINT32*                pTitleId,
    OUT BOOL*                  pTokenAlreadyUsed,
    OUT BOOL*                  pTitleRequiresActivation
)
{
    HRESULT hr = S_OK;
    LONG ret = 0;
    UINT64 machineId = 0;
    long tokenAlreadyUsed = 0;
    long titleRequiresActivation = 0;
    unsigned long titleId = 0;
    *pStatus = PcAccountLookupFailed;

    SAFEARRAY saTokenHash; // @bin_voucher_hash
    SetupSafeArray(&saTokenHash, sizeof(tokenHash.hash), (PVOID) tokenHash.hash);

    SAFEARRAY saPcId; // @b_pc_id
    SetupSafeArray(&saPcId, sizeof(pcId.id), (PVOID) pcId.id);

    hr = _pxmacs->GetManagedProxy()->XMacsPcAccountLookup(&saTokenHash, &saPcId, userId, &machineId, &titleId, &tokenAlreadyUsed, &titleRequiresActivation, &ret);
    if (FAILED(hr))
    {
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: FAILED(hr)");
        if (hr != XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY)
        {
			logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: PcAccountLookup failed. Operation: XMacsPcAccountLookup. Hr=0x%08x", hr);
            XomNtEvent(XEVENT_XMACS_DB_PC_ACCOUNT_LOOKUP_ERROR, "PcAccountLookup failed. Operation: XMacsPcAccountLookup. Hr=0x%08x", hr);
        }
        goto Exit;
    }

    *pTokenAlreadyUsed = tokenAlreadyUsed;
    *pTitleRequiresActivation = titleRequiresActivation;
    *pTitleId = titleId;

    // Check return status
    switch(ret)
    {
    case 0:
        C_ASSERT(sizeof(*pMachineId) == sizeof(LONGLONG));
        *pMachineId = machineId;
        *pStatus = PcAccountLookupSucceeded;
        break;

    case 1:
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "PcAccountLookupVoucherInvalid");
        *pStatus = PcAccountLookupVoucherInvalid;
        goto Exit;

    case 2:
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "PcAccountLookupVoucherBanned");
        *pStatus = PcAccountLookupVoucherBanned;
        goto Exit;

    case 3:
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "PcAccountLookupNotFound");
        *pStatus = PcAccountLookupNotFound;
        goto Exit;

    case 4:
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "PcAccountLookupVoucherUsageExceeded");
        *pStatus = PcAccountLookupVoucherUsageExceeded;
        goto Exit;

    case 5:
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "PcAccountLookupVoucherInUse");
        *pStatus = PcAccountLookupVoucherInUse;
        goto Exit;

    default:
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "PcAccountLookupFailed");
        *pStatus = PcAccountLookupFailed;
        goto Exit;
    }

Exit:

    if(*pStatus == PcAccountLookupFailed)
    {
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: PcAccountLookup failed. hr=0x%08x, TokenHash=%s, Pcid=%s, UserId=0x%016I64X, ret=%u",
            hr, (LPCSTR)TOKEN_HASH::ToString(tokenHash), (LPCSTR)PC_ID::ToString(pcId), userId, ret);
        XomNtEvent(
            XEVENT_XMACS_DB_PC_ACCOUNT_LOOKUP_ERROR,
            "PcAccountLookup failed. hr=0x%08x, TokenHash=%s, Pcid=%s, UserId=0x%016I64X, ret=%u",
            hr, (LPCSTR)TOKEN_HASH::ToString(tokenHash), (LPCSTR)PC_ID::ToString(pcId), userId, ret);
    }

    return hr;
};

HRESULT CXmacsDb::PcAccountCreate(
    const TOKEN_HASH&  tokenHash,
    const PC_ID&       pcId,
    UINT64             machineId,
    UINT64             passportPuid
)
{
    HRESULT hr = S_OK;
    LONG ret = 0;

    // Set parameters
    SAFEARRAY saTokenHash; // @bin_voucher_hash
    SetupSafeArray(&saTokenHash, sizeof(tokenHash.hash), (PVOID) tokenHash.hash);

    SAFEARRAY saPcId; // @b_pc_id
    SetupSafeArray(&saPcId, sizeof(pcId.id), (PVOID) pcId.id);

    // Execute stored procedure
    hr = _pxmacs->GetManagedProxy()->XMacsPcAccountCreate(&saTokenHash, &saPcId, machineId, passportPuid, &ret);
    if (FAILED(hr))
    {
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: PcAccountCreate - XMacsPcAccountCreate FAILED(hr)");
        goto Exit;
    }
    if(ret != 0)
    {
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: PcAccountCreate - E_FAIL");
        hr = E_FAIL;
        goto Exit;
    }

Exit:

    if(FAILED(hr) && hr != XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY)
    {
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: PcAccountCreate failed. "
            "hr=0x%08x, TokenHash=%s, Pcid=%s, MachineId=0x%016I64X, PassportPuid=0x%016I64X, ret=%u",
            hr, (LPCSTR)TOKEN_HASH::ToString(tokenHash), (LPCSTR)PC_ID::ToString(pcId), 
            machineId, passportPuid, ret);

        XomNtEvent(
            XEVENT_XMACS_DB_PC_ACCOUNT_CREATE_ERROR,
            "PcAccountCreate failed. "
            "hr=0x%08x, TokenHash=%s, Pcid=%s, MachineId=0x%016I64X, PassportPuid=0x%016I64X, ret=%u",
            hr, (LPCSTR)TOKEN_HASH::ToString(tokenHash), (LPCSTR)PC_ID::ToString(pcId), 
            machineId, passportPuid, ret);
    }

    return hr;
};

// @@@ copied from xmacspreauth.cpp. At some point one implementation should be removed. 
// @@@ this method could use some cleaning up
HRESULT CXmacsDb::UODBMachineLookup(
    ULONGLONG qwMachinePUID, 
    FILETIME *pftBlockDate, 
    FILETIME *pftResetDate,
    OUT BOOL *pbIsFound
    )
{
    USES_CONVERSION;
    HRESULT hr = S_OK;
    DATE dtBlockDate = 0.0;
    DATE dtResetDate = 0.0;
    long isFound = 0;

    // execute the query
    hr = _pxmacs->GetManagedProxy()->XMacsMachineLookup(qwMachinePUID, &dtBlockDate, &dtResetDate, &isFound);
    if (FAILED(hr))
    {
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: UODBMachineLookup - XMacsMachineLookup");
        goto Exit;
    }

    // Remember that we found the machine (or not)
    *pbIsFound = isFound;

    // get the block date.
    if ( dtBlockDate > 0.0 )
    {
        // attain the filetime from the given.
        hr = GetFILETIMEFromDATE( dtBlockDate, pftBlockDate );
        if ( FAILED(hr) )
        {
			logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: XMACS:(CXMACSProvider::UODBMachineLookup)  Failed to get a filetime from given black date.  RESULT = 0x%X", hr);
            XomTrace( XMACS, L_WARNING, "XMACS:(CXMACSProvider::UODBMachineLookup)  Failed to get a filetime from given black date.  RESULT = 0x%X", hr);
            XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING_36, "XMACS:(CXMACSProvider::UODBMachineLookup)  Failed to get a filetime from given black date.  RESULT = 0x%X", hr);
            goto Exit;
        }
    }
    else
    {
        // set it back to the beginning of FILETIME
        ZeroMemory( (void*)pftBlockDate, sizeof(FILETIME) );
    }

    // get the reset date.
    if ( dtResetDate > 0.0 )
    {
        // attain the filetime from the given.
        hr = GetFILETIMEFromDATE( dtResetDate, pftResetDate );
        if ( FAILED(hr) )
        {
			logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: XMACS:(CXMACSProvider::UODBMachineLookup)  Failed to get a filetime from given black date.  RESULT = 0x%X", hr);
            XomTrace( XMACS, L_WARNING, "XMACS:(CXMACSProvider::UODBMachineLookup)  Failed to get a filetime from given black date.  RESULT = 0x%X", hr);
            XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING_38, "XMACS:(CXMACSProvider::UODBMachineLookup)  Failed to get a filetime from given black date.  RESULT = 0x%X", hr);
            goto Exit;
        }
    }
    else
    {
        // set it back to the beginning of FILETIME
        ZeroMemory( (void*)pftResetDate, sizeof(FILETIME) );
    }

Exit:

    return hr;

}

HRESULT CXmacsDb::UODBResetPasswordMachinePC(
    LPCSTR szConsoleId,
    ULONGLONG qwMachinePUID,
    UINT nKeyVersion, 
    XOCryptoKeyStruct encKey, 
    XOCryptoIVStruct iV, 
    XOCryptoPPAStruct bPPA, 
    XOCryptoSPPAStruct bSPPA 
    )
{
    USES_CONVERSION;
    HRESULT hr = S_OK;
    CComBSTR bstrConsoleId;
    SAFEARRAY saEncKey = {0};
    SAFEARRAY saIV = {0};
    SAFEARRAY saPPA = {0};
    SAFEARRAY saSPPA = {0};
    NTSTATUS status = STATUS_SUCCESS;
    LPCWSTR wszConsoleId = A2W(szConsoleId);

    XOMASSERT(AES_BLOCKLEN == sizeof(iV.abIV));
    XOMASSERT(ONLINE_KEY_LEN == sizeof(encKey.abKey));
    XOMASSERT(PPA_DATA_LEN == sizeof(bPPA.abPPA));
    XOMASSERT(A_SHA_DIGEST_LEN == sizeof(bSPPA.abSPPA));

    // create the consoleid bstr
    bstrConsoleId.Attach(SysAllocString( wszConsoleId ));
    if ( bstrConsoleId == NULL )
    {
        hr = E_OUTOFMEMORY;
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: XMACS:(CXMACSProvider::UODBResetAccount)  Failed to allocate enough memory for BSTR.  Please investigate.");
        XomTrace( XMACS, L_WARNING, "XMACS:(CXMACSProvider::UODBResetAccount)  Failed to allocate enough memory for BSTR.  Please investigate.");
        XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING_21, "XMACS:(CXMACSProvider::UODBResetAccount)  Failed to allocate enough memory for BSTR.  Please investigate.");
        goto Exit;
    }

    // setup the safe arrays.
    SetupSafeArray( &saEncKey, ARRAYSIZE(encKey.abKey), &(encKey.abKey) );
    SetupSafeArray( &saIV, ARRAYSIZE(iV.abIV), &(iV.abIV) );
    SetupSafeArray( &saPPA, ARRAYSIZE(bPPA.abPPA), &(bPPA.abPPA) );
    SetupSafeArray( &saSPPA, ARRAYSIZE(bSPPA.abSPPA), &(bSPPA.abSPPA) );

    // execute the query
    hr = _pxmacs->GetManagedProxy()->XMacsResetPasswordMachinePC(
        bstrConsoleId, 
        qwMachinePUID,
        _pxmacs->GetEncryptionKeyVersion(), 
        nKeyVersion, 
        &saIV, 
        &saEncKey, 
        &saPPA, 
        &saSPPA,
        &status
        );
    if (FAILED(hr) || !NT_SUCCESS(status))
    {
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: UODBResetPasswordMachinePC - XMacsResetPasswordMachinePC FAILED(hr)");
        if ( status == STATUS_UNSUCCESSFUL )
        {
			logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: UODBResetPasswordMachinePC - STATUS_UNSUCCESSFUL");
            hr = E_XMACS_NO_UODB;
        }
        else if (!FAILED(hr))
        {
			logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: UODBResetPasswordMachinePC - E_FAIL");
            hr = E_FAIL;
        }
        goto Exit;
    }

Exit:
    return hr;
}

// @@@ copied from xmacspreauth.cpp. At some point one implementation should be removed. 
// @@@ this method could use some cleaning up
HRESULT CXmacsDb::UODBMachinePCUpdatePuid(
    LPCSTR     szConsoleId,    
    QWORD      qwMachinePUID,
    const UINT dwConsoleTypeFlags
    )
{
    USES_CONVERSION;
    HRESULT hr = S_OK;
    CComBSTR bstrConsoleId;
    LPCWSTR wszConsoleId = A2W(szConsoleId);

    // create the consoleid bstr
    bstrConsoleId.Attach(SysAllocString( wszConsoleId ));
    if ( bstrConsoleId == NULL )
    {
        hr = E_OUTOFMEMORY;
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: XMACS:(CXMACSProvider::UODBMachinePCUpdatePuid)  Failed to allocate enough memory for BSTR.  Please investigate.");
        XomTrace( XMACS, L_WARNING, "XMACS:(CXMACSProvider::UODBMachinePCUpdatePuid)  Failed to allocate enough memory for BSTR.  Please investigate.");
        XomNtEvent( XEVENT_XMACS_GENERIC_RESOURCE_WARNING_62, "XMACS:(CXMACSProvider::UODBMachinePCUpdatePuid)  Failed to allocate enough memory for BSTR.  Please investigate.");
        goto Exit;
    }


    // execute the query
    //   NOTE this is a write only database command.
    hr = _pxmacs->GetManagedProxy()->XMacsResetMachine(
        bstrConsoleId,
        qwMachinePUID, 
        dwConsoleTypeFlags,
        NULL,
        NULL,
        NULL,
        STATUS_SUCCESS
        );
    if (FAILED(hr))
    {
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: UODBMachinePCUpdatePuid - XMacsResetMachine FAILED(hr)");
        hr = E_XMACS_NO_UODB;
        goto Exit;
    }

Exit:
    return hr;
}

HRESULT CXmacsDb::UODBAddPUIDVoucher(const TOKEN_HASH&  tokenHash)
{
    HRESULT hr = S_OK;
    LONG ret = 0;
    LONG partition = 0;

    // @bin_voucher_hash
    SAFEARRAY saTokenHash; 
    SetupSafeArray(&saTokenHash, sizeof(tokenHash.hash), (PVOID) tokenHash.hash); 

    // execute the query
    hr = _pxmacs->GetManagedProxy()->SvcAddVoucher(&saTokenHash, LIMITED_PC_VOUCHER_OFFERID, LIMITED_PC_VOUCHER_USECOUNT, LIMITED_PC_VOUCHER_STATUS, 0, LIMITED_PC_VOUCHER_CONSOLETYPE, &ret);
    if (FAILED(hr))
    {
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: UODBAddPUIDVoucher - SvcAddVoucher FAILED(hr)");
        if (hr != XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY)
        {
			logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: UODBAddPUIDVoucher failed. Operation: SvcAddVoucher");
            XomNtEvent(XEVENT_XMACS_DB_PC_PUIDVOUCHER_ADD_ERROR, "UODBAddPUIDVoucher failed. Operation: SvcAddVoucher");
        }

        goto Exit;
    }

    if(ret != 0)
    {
        if (ret == XONLINE_E_OFFERING_INVALID_OFFER_ID)
        {
			logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: UODBAddPUIDVoucher - UODBAddPUIDVoucher failed, missing offer id 0x%016I64X. This is fatal, "
                        "no limited PC machine accounts can be created until this offer is "
                        "present. It is typically associated with title id 0x585207D1. "
                        "Token hash: 0x%s",
                        LIMITED_PC_VOUCHER_OFFERID,
                        (LPCSTR)TOKEN_HASH::ToString(tokenHash));

            XomNtEvent(XEVENT_XMACS_DB_PC_PUIDVOUCHER_ADD_ERROR,
                        "UODBAddPUIDVoucher failed, missing offer id 0x%016I64X. This is fatal, "
                        "no limited PC machine accounts can be created until this offer is "
                        "present. It is typically associated with title id 0x585207D1. "
                        "Token hash: 0x%s",
                        LIMITED_PC_VOUCHER_OFFERID,
                        (LPCSTR)TOKEN_HASH::ToString(tokenHash));
            hr = E_FAIL;
        }
        else if (ret == 1)
        {
			logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: UODBAddPUIDVoucher - UODBAddPUIDVoucher updated the voucher. This is not fatal, but "
                        "it is unexpected. Please investigate how this could have happened. "
                        "Token hash: 0x%s",
                        (LPCSTR)TOKEN_HASH::ToString(tokenHash));
            XomNtEvent(XEVENT_XMACS_DB_PC_PUIDVOUCHER_ADD_ERROR,
                        "UODBAddPUIDVoucher updated the voucher. This is not fatal, but "
                        "it is unexpected. Please investigate how this could have happened. "
                        "Token hash: 0x%s",
                        (LPCSTR)TOKEN_HASH::ToString(tokenHash));
            // success
        }
        else
        {
			logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: UODBAddPUIDVoucher - UODBAddPUIDVoucher failed. Return val: 0x%X. Token hash: 0x%s",
                        ret,
                        (LPCSTR)TOKEN_HASH::ToString(tokenHash));
            XomNtEvent(XEVENT_XMACS_DB_PC_PUIDVOUCHER_ADD_ERROR,
                        "UODBAddPUIDVoucher failed. Return val: 0x%X. Token hash: 0x%s",
                        ret,
                        (LPCSTR)TOKEN_HASH::ToString(tokenHash));
            hr = E_FAIL;
        }

        goto Exit;
    }


Exit:

    return hr;
}



// ---------------------------------------------------------------------------------------
// CXmacsDb::GetXboxUserByPassport
// Retrieve a Xbox User id from the database given a passport user id.
//  - passportUserId: the passport user id
//  - pxboxUserId (OUT): receives the xbox user id
// Returns:
//  - S_OK on success
//  - XONLINE_E_ACCOUNTS_INVALID_USER (0x80154002) if there was no xbox user mapped to 
//  passportUserId
//  - Misc. HRESULT errors
//
// Copied from ASProvider.cpp.
// ---------------------------------------------------------------------------------------
HRESULT CXmacsDb::GetXboxUserByPassport(
    UINT64  passportUserId,
    OUT UINT64* pxboxUserId
)
{
    HRESULT     hr = E_UNEXPECTED;

    // @@@kgoodier - We may want to allow invalid lookups through, to support tests and 
    // such. We shouldn't spam events if we decide to do that.

    C_ASSERT(sizeof(*pxboxUserId) == sizeof(LONGLONG));
    hr = _pxmacs->GetManagedProxy()->AskdcGetUserPuidFromPassportPuid(passportUserId, pxboxUserId);
    if (FAILED(hr))
    {
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: GetXboxUserByPassport - AskdcGetUserPuidFromPassportPuid");
        goto Exit;
    }

    if(!IS_USER_PUID(*pxboxUserId))
    {
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: GetXboxUserByPassport - Database returned an invalid xbox user id. "
            "Input-Passport-Id: 0x%016I64x "
            "Output-Xbox-User-Id: 0x%016I64x.",
            passportUserId,
            *pxboxUserId);
        XomNtEvent(
            XEVENT_XMACS_FAILED_TO_GET_USER_ID_FOR_PASSPORT_ID,
            "Database returned an invalid xbox user id. "
            "Input-Passport-Id: 0x%016I64x "
            "Output-Xbox-User-Id: 0x%016I64x.",
            passportUserId,
            *pxboxUserId);
        hr = E_FAIL;
        goto Exit;
    }
 
	logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "S_OK: GetXboxUserByPassport");
    hr = S_OK;

Exit:
    return hr;
}

// ---------------------------------------------------------------------------------------
// CXmacsDb::UseVoucher
//
// Consume a voucher for a user. Puts row in tokendb..t_vouchers_used
// ---------------------------------------------------------------------------------------
HRESULT CXmacsDb::UseVoucher(
    const TOKEN_HASH& tokenHash,
    const UINT64      userId)
{
    HRESULT     hr = S_OK;
    LONG        ret = 0;

    SAFEARRAY saTokenHash; // @bin_voucher_hash
    SetupSafeArray(&saTokenHash, sizeof(tokenHash.hash), (PVOID) tokenHash.hash); 

    hr = _pxmacs->GetManagedProxy()->XMacsUseVoucher(&saTokenHash, userId, &ret);

    if (FAILED(hr))
    {
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: UseVoucher - XMacsUseVoucher");
        goto Exit;
    }

    // Returns:
    // 0x80154007       -- XONLINE_E_ACCOUNTS_INVALID_VOUCHER
    // 0x80154009       -- XONLINE_E_ACCOUNTS_VOUCHER_ALREADY_USED
    // 0x0              -- success
    //
    // @@@kgoodier Do we want to re-interpret any of these as non-errors?
    //
    if (ret != 0)
    {
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: ret 0x%X", ret);
        hr = ret;
    }

Exit:

    if(FAILED(hr))
    {
        CSmallStr strExtra;
        switch (hr)
        {
        case XONLINE_E_ACCOUNTS_INVALID_VOUCHER:
			logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: XONLINE_E_ACCOUNTS_INVALID_VOUCHER");
            strExtra.Format("Invalid voucher.");
            break;
        case XONLINE_E_ACCOUNTS_VOUCHER_ALREADY_USED:
			logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: Voucher already used.");
            strExtra.Format("Voucher already used.");
            break;
        default:
			logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: <unknown>");
            strExtra.Format("<unknown>");
            break;
        }

		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: UseVoucher failed. Reason: %s "
            "hr=0x%08X, TokenHash=%s, UserId=0x%016I64X, ret=0x%X",
            strExtra.cstr(), hr, (LPCSTR)TOKEN_HASH::ToString(tokenHash), userId, ret);

        XomNtEvent(
            XEVENT_XMACS_DB_USE_VOUCHER_ERROR,
            "UseVoucher failed. Reason: %s "
            "hr=0x%08X, TokenHash=%s, UserId=0x%016I64X, ret=0x%X",
            strExtra.cstr(), hr, (LPCSTR)TOKEN_HASH::ToString(tokenHash), userId, ret);
    }

    return hr;
}


// ---------------------------------------------------------------------------------------
// CXmacsDb::ActivateTitleForMachine
//
// Inserts a row into uodb..t_machine_title_activations.
// ---------------------------------------------------------------------------------------
HRESULT CXmacsDb::ActivateTitleForMachine(
    const UINT64 machineId,
    const UINT32 titleId,
    const UINT32 consoleTypeId)
{
    HRESULT     hr = S_OK;
    LONG        ret = 0;

    hr = _pxmacs->GetManagedProxy()->XMacsActivateTitleForMachine(machineId, titleId, consoleTypeId, &ret);

    if (FAILED(hr))
    {
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: ActivateTitleForMachine - XMacsActivateTitleForMachine");
        goto Exit;
    }

    // Returns:
    // 0    -- success, no previous activation found
    // 1    -- success, found previous activation and updated end date

    if (ret != 0 && ret != 1)
    {
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: ActivateTitleForMachine - E_FAIL");
        hr = E_FAIL;
    }

Exit:

    if(FAILED(hr))
    {
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: ActivateTitleForMachine failed. "
            "hr=0x%08X, MachineId=0x%016I64X, TitleId=0x%X, ConsoleTypeId=%u, ret=0x%X",
            hr, machineId, titleId, consoleTypeId, ret);

        XomNtEvent(
            XEVENT_XMACS_DB_ACTIVATE_MACHINE_ERROR,
            "ActivateTitleForMachine failed. "
            "hr=0x%08X, MachineId=0x%016I64X, TitleId=0x%X, ConsoleTypeId=%u, ret=0x%X",
            hr, machineId, titleId, consoleTypeId, ret);
    }

    return hr;
}

// ---------------------------------------------------------------------------------------
// CXmacsDb::ActivateTitleForUser
//
// Inserts a row into uodb..t_user_title_activations.
// ---------------------------------------------------------------------------------------
HRESULT CXmacsDb::ActivateTitleForUser(
    const UINT64 userId,
    const UINT32 titleId,
    const UINT32 consoleTypeId)
{
    HRESULT     hr = S_OK;
    LONG        ret = 0;

    hr = _pxmacs->GetManagedProxy()->XMacsActivateTitleForUser(userId, titleId, consoleTypeId, &ret);

    if (FAILED(hr))
    {
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: ActivateTitleForUser - XMacsActivateTitleForUser");
        goto Exit;
    }

    // Returns:
    // 0    -- success, no previous activation found
    // 1    -- success, found previous activation and updated end date

    if (ret != 0 && ret != 1)
    {
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: ActivateTitleForUser - E_FAIL");
        hr = E_FAIL;
    }

Exit:

    if(FAILED(hr))
    {
		logto634664576457647("c:\\Xmacs-XmacsD-cpp.log", "ERROR: ActiveTitleForUser failed. "
            "hr=0x%08X, UserId=0x%016I64X, TitleId=0x%X, ConsoleTypeId=%u, ret=0x%X",
            hr, userId, titleId, consoleTypeId, ret);

        XomNtEvent(
            XEVENT_XMACS_DB_ACTIVATE_USER_ERROR,
            "ActiveTitleForUser failed. "
            "hr=0x%08X, UserId=0x%016I64X, TitleId=0x%X, ConsoleTypeId=%u, ret=0x%X",
            hr, userId, titleId, consoleTypeId, ret);
    }

    return hr;
}




