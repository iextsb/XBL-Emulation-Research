// --------------------------------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved
//
// PcAccountCreation.cpp
//
// Xmacs PC account creation
// --------------------------------------------------------------------------------------

#include "xmacsp.h"
#include "baseprovider.h"
#include "baselog.h"
#include "PcAccountCreation.h"

#include <array>

XomImportArea(log);
XomImportArea(XMACS);

// We have 5 different implementations of HMAC-SHA1 in our source tree. Most of them are 
// just copy-and-paste copies. One of them is in cryptohelper.lib, however, adding it to 
// cryptohelper.h breaks all the other projects that have their own implementation but 
// also include cryptohelper.h. I've gotta do something about this. Anyways, this refers 
// to the implementation in cryptohelper.lib

void
XcHMAC(
    IN PBYTE pbKeyMaterial,
    IN ULONG cbKeyMaterial,
    IN PBYTE pbData,
    IN ULONG cbData,
    IN PBYTE pbData2,
    IN ULONG cbData2,
    OUT PBYTE HmacData // length must be A_SHA_DIGEST_LEN
    );


// ----------------
// -- PC Structs --
// ----------------

// Parse the pre-auth from a byte array.
// - pbuffer: pointer to buffer
// - cbbuffer: size of the buffer
// Returns:
//  Method returns TRUE if operation succeeded, FALSE if otherwise.
// Remarks:
//  Some of the structure members are just pointers into the external buffer. Don't 
//  release the buffer until you're done referencing this structure as well.
BOOL PA_PC_ACCOUNT_CREATION_REQ::Parse(BYTE* pbuffer, UINT32 cbbuffer)
{
    BOOL ok = TRUE;

    CMemoryStream ms;
    ms.Attach(pbuffer, cbbuffer, cbbuffer);

    ok = ok && ms.GetPointerAndAdvance((void**)&pnonce, NONCE_LENGTH);
    ok = ok && ms.ReadValue(&ticketLen) && IS_BETWEEN(ticketLen, 1, TICKET_MAX_LENGTH);
    ok = ok && ms.GetPointerAndAdvance((void**)&pticket, ticketLen);
    ok = ok && ms.ReadValue(&encDataLen) && IS_BETWEEN(encDataLen, 1, ENC_DATA_MAX_LENGTH);
    ok = ok && ms.GetPointerAndAdvance((void**)&pencData, encDataLen);

    return ok;
}

// Parse the pre-auth from a byte array.
// - pbuffer: pointer to buffer
// - cbbuffer: size of the buffer
// Returns:
//  Method returns TRUE if operation succeeded, FALSE if otherwise.
// Remarks:
//  This structure is self-contained and doesn't depend on external buffers after 
//  parsed.
BOOL PA_PC_ACCOUNT_CREATION_ENCRYPTED_DATA::Parse(BYTE* pbuffer, UINT32 cbbuffer)
{
    BOOL ok = TRUE;

    CMemoryStream ms;
    ms.Attach(pbuffer, cbbuffer, cbbuffer);

    ok = ok && ms.ReadBytes(pcId, sizeof(pcId));
    ok = ok && ms.ReadValue(&sponsorTokenLen) && IS_BETWEEN(sponsorTokenLen, 1, XONLINE_PC_SPONSOR_TOKEN_MAX_LENGTH);
    ok = ok && ms.ReadBytes(sponsorToken, sponsorTokenLen);

    if(ok)
    {
        // null-terminate sponsor token
        sponsorToken[sponsorTokenLen] = 0;
    }

    return ok;
}

// Parse the pre-auth from a byte array.
// - pbuffer: pointer to buffer
// - cbbuffer: size of the buffer
// Returns:
//  Method returns TRUE if operation succeeded, FALSE if otherwise.
// Remarks:
//  Some of the structure members are just pointers into the external buffer. Don't 
//  release the buffer until you're done referencing this structure as well.
BOOL PA_PC_ACCOUNT_CREATION_REQ2::Parse(BYTE* pbuffer, UINT32 cbbuffer)
{
    BOOL ok = TRUE;

    CMemoryStream ms;
    ms.Attach(pbuffer, cbbuffer, cbbuffer);

    ok = ok && ms.GetPointerAndAdvance((void**)&abEncSessionKey, ENC_SESSION_KEY_SIZE);
    ok = ok && ms.ReadValue(&encDataLen) && IS_BETWEEN(encDataLen, 1, ENC_DATA_MAX_LENGTH);
    ok = ok && ms.GetPointerAndAdvance((void**)&pencData, encDataLen);

    return ok;
}

// Parse the pre-auth from a byte array.
// - pbuffer: pointer to buffer
// - cbbuffer: size of the buffer
// Returns:
//  Method returns TRUE if operation succeeded, FALSE if otherwise.
// Remarks:
//  This structure is self-contained and doesn't depend on external buffers after parsed.
BOOL PA_PC_ACCOUNT_CREATION_ENCRYPTED_DATA2::Parse(BYTE* pbuffer, UINT32 cbbuffer)
{
    BOOL ok = TRUE;

    CMemoryStream ms;
    ms.Attach(pbuffer, cbbuffer, cbbuffer);

    ok = ok && ms.ReadBytes(&qwAuthtime, sizeof(qwAuthtime));
    ok = ok && ms.ReadBytes(&pcId, sizeof(pcId));
    ok = ok && ms.ReadValue(&ticketLen) && IS_BETWEEN(ticketLen, 1, TICKET_MAX_LENGTH);
    ok = ok && ms.ReadValue(&sponsorTokenLen) && IS_BETWEEN(sponsorTokenLen, 1, XONLINE_PC_SPONSOR_TOKEN_MAX_LENGTH);
    ok = ok && ms.ReadBytes(ticket, ticketLen);
    ok = ok && ms.ReadBytes(sponsorToken, sponsorTokenLen);

    if(ok)
    {
        // null-terminate sponsor token
        sponsorToken[sponsorTokenLen] = 0;
    }

    return ok;
}


// --------------------------------
// -- CPaPcAccountCreationHandler --
// --------------------------------

// Constructor
// - pxmacs: pointer to CXMACSProvider passed in by the factory
// - pkerbRequest: pointer to Kerberos request passed in by the factory
CPaPcAccountCreationHandler::CPaPcAccountCreationHandler(CXMACSProvider* pxmacs, IKerbRequest* pkerbRequest) :
    _xmacsDb(pxmacs)
{
    _pxmacs         = pxmacs;
    _pkerbRequest   = pkerbRequest;
    _status         = 0;
    memset(_principalKey, 0, sizeof(_principalKey));
    memset(&_kerbPrincipalKey, 0, sizeof(_kerbPrincipalKey));
    _passportPuid   = 0;
    memset(&_pcId, 0, sizeof(_pcId));
    _sponsorToken[0] = 0;
    memset(&_sponsorTokenHash, 0, sizeof(_sponsorTokenHash));
    _fSponsorTokenAlreadyUsed = 0;
    _fTitleRequiresActivation = 0;
    _userXuid       = 0;
    _titleId        = 0;
    _machineId      = 0;

    memset(_machineKey, 0, sizeof(_machineKey));
}

// Release
// overriding IPAHandler
// Called by the KDC when it's time to release the handler
void CPaPcAccountCreationHandler::Release(void)
{
    delete this;
}

// CPaPcAccountCreationHandler::ReturnToClient
// overriding IPAHandler
// Creates the machine account and returns the account information to the client.
// - pikerbRequest: the request
// - ppOutPaData(out): the list of pre-auths that the KDC should add to the response.
// Returns:
//  KDC_ERR_NONE if succeeded.
KERBERR CPaPcAccountCreationHandler::ReturnToClient(
    IN  IKerbRequest*       pikerbRequest,
    OUT PKERB_PA_DATA_LIST* ppOutPaData
    )
{
    KERBERR kerberr = KDC_ERR_NO_RESPONSE;
    PKERB_PA_DATA_LIST plistElement = NULL;

    if(!(_status & STATUS_FOUND_PRE_AUTH))
    {
        // not a PC account creation request
        return KDC_ERR_NONE;
    }

    if(!(_status & STATUS_CONSTRUCTED_CLIENT_PRINC))
    {
        XOMASSERT(!"ReturnToClient shouldn't have been called");
        kerberr = KDC_ERR_SVC_UNAVAILABLE;
        goto Exit;
    }

    kerberr = CreateAccount();
    if(!KERB_SUCCESS(kerberr))
    {
        goto Exit;
    }

    //
    // Fill out reply 
    //

    PA_PC_ACCOUNT_CREATION_REP reply;
    reply.machineId = _machineId;
    C_ASSERT(sizeof(reply.machineKey) == sizeof(_machineKey));
    memcpy(reply.machineKey, _machineKey, sizeof(reply.machineKey));

    //
    // Encrypt, pack and add it to the pre-auth list
    //

    plistElement = (PKERB_PA_DATA_LIST) _pxmacs->KdcAllocMemory(sizeof(KERB_PA_DATA_LIST));

    if(!plistElement)
    {
        XomNtEvent(
            XEVENT_XMACS_CODE_MEMORY_ALLOCATION_ERROR, 
            "Failed to allocate memory for pListElement");

        kerberr = KDC_ERR_SVC_UNAVAILABLE;
        goto Exit;
    }

    memset(plistElement, 0, sizeof(*plistElement));

    plistElement->value.preauth_data_type   = KRB5_PADATA_PC_ACCOUNT_CREATION;

    C_ASSERT(sizeof(plistElement->value.preauth_data.value) == sizeof(PVOID));
    C_ASSERT(sizeof(plistElement->value.preauth_data.length) == sizeof(UINT32));

    kerberr = EncryptReply(
        (BYTE*) &reply, 
        sizeof(reply), 
        (PVOID*)&plistElement->value.preauth_data.value,
        (UINT32*)&plistElement->value.preauth_data.length);

    if(!KERB_SUCCESS(kerberr))
    {
        goto Exit;
    }

    // add it to the beginning of the list

    plistElement->next = *ppOutPaData;
    *ppOutPaData = plistElement;
    plistElement = NULL;

    kerberr = KDC_ERR_NONE;

Exit:

    if(plistElement)
    {
        if(plistElement->value.preauth_data.value)
        {
            _pxmacs->KdcFreeMemory(plistElement->value.preauth_data.value);
        }

        _pxmacs->KdcFreeMemory(plistElement);
    }

    return kerberr;
}

// SetStatus
// Set request status flag.
//  - status: one of the STATUS_* constants
// Remarks:
// The status member tracks request progress. It's logged in both NT events and 
// request log entries and provide can provide details on request failures
void CPaPcAccountCreationHandler::SetStatus(STATUS status)
{
    _status |= status;
}

// CPaPcAccountCreationHandler::Audit
// Called by CXMACSProvider to give us a chance to log information about the request.
//  - auditId: kerberos audit type - depends on the request type and whether it succeeded 
//  or not
//  - pKerbRequest: kerberos request
//  - pClientAddress: the IP address of the client
//  - kerberr: kerberos error. It will be KDC_ERR_NONE if no error occurred.
//  - pPreauthType: in case of a pre-auth failure, this will point to the corresponding 
//  pre-auth type id. Otherwise it will be NULL.
NTSTATUS CPaPcAccountCreationHandler::Audit(
    KDC_AUDIT_EVENT auditId,
    IKerbRequest*   pKerbRequest,
    SOCKADDR*       pClientAddress,
    KERBERR         kerberr,
    PULONG          pPreauthType
    )
{
    // This method will be called for Xbox and Xenon requests as well but we only want to 
    // log stuff if this was a PC account creation. We can determine if the request is a 
    // PC account creation request if the PC account creation preauth was detected. We 
    // can use the _status field for that.

    if(!(_status & STATUS_FOUND_PRE_AUTH))
    {
        // Not a PC machine account creation request
        return STATUS_SUCCESS;
    }

    // Derive whether this is a success or a failure from the audit event type

    BOOL ok;

    switch(auditId)
    {
    case AsTicket:
    case TgsSuccess:
    case TgsTicketRequest:
        ok = TRUE;
        break;

    default:
        ok = FALSE;
    }

    // Determine the logline identifier

    const char *loglinePrefix = "PCACC?";
    switch (GetProcessedPAType())
    {
        case KRB5_PADATA_PC_ACCOUNT_CREATION:
        {
            loglinePrefix = "PCACC";
            break;
        }
        case KRB5_PADATA_PC_ACCOUNT_CREATION2:
        {
            loglinePrefix = "PCACC2";
            break;
        }
    }

    // Log

    XomLog(
        log, "%s|%s|0x%I64X|0x%I64X|%s|%s|%s|%d|0x%X|%d|0x%I64X|%u|%s|0x%x|0x%x|0x%x|%d",
        loglinePrefix,
        ok ? "1" : "0",
        _passportPuid,
        _userXuid,
        (LPCSTR)PC_ID::ToString(_pcId),
        _sponsorToken,
        (LPCSTR)TOKEN_HASH::ToString(_sponsorTokenHash),
        _fSponsorTokenAlreadyUsed,
        _titleId,
        _fTitleRequiresActivation,
        _machineId,
        _consoleTypeFlags,
        CStrUtil().FormatIpN(((sockaddr_in*)pClientAddress)->sin_addr.s_addr),
        kerberr,
        pPreauthType ? *pPreauthType : 0,
        _status,
        pKerbRequest->GetElapsedTimeInMs());

    // NT event log

    if(!ok)
    {
        if(kerberr != KRB_AP_ERR_SKEW &&            // Clock skew errors are common and expected
           !(_status & STATUS_DONT_LOG_NT_EVENT))   // We indicated that we should not log an event
        {
            XomNtEvent(
                XEVENT_XMACS_PC_ACCOUNT_CREATION_FAILED,
                "PC account creation failed. A previous event should contain the reason."
                " ClientAddress: %s Kerberr: 0x%x Status: 0x%x",
                CStrUtil().FormatIpN(((sockaddr_in*)pClientAddress)->sin_addr.s_addr),
                kerberr,
                _status);
        }
        g_Counters.IncrementValue32(XMACSPERF_SERVER_INVALID_REQUEST_COUNTER, 1);
    }

    return STATUS_SUCCESS;
}

// CPaPcAccountCreationHandler::EncryptReply
// Encrypt response blob using KERB_ETYPE_RC4_HMAC_NT and encoded it using ASN.1 DER (the 
// pdu is KERB_ENCRYPTED_DATA_PDU).
// - preply: pointer to reply buffer
// - replyLength: size of the reply in bytes
// - ppencData: pointer to a pointer to receive the allocated buffer. This buffer must be 
// released later using IKdcCore::KdcFreeMemory (or the _pxmacs->KdcFreeMemory)
// - pencDataLength: sizeo of the data returned in ppencData
// Remarks:
//  Don't forget to release the buffer returned in ppencData!
KERBERR CPaPcAccountCreationHandler::EncryptReply(
    BYTE*       preply,
    UINT32      replyLength,
    OUT PVOID*  ppencData,
    OUT UINT32* pencDataLength
    )
{
    KERB_ENCRYPTED_DATA encdata;
    IKerbCrypt* pcrypt;
    CLargeBuffer cipherText;
    KERBERR kerberr = KDC_ERR_NO_RESPONSE;

    pcrypt = _pxmacs->GetKdcCore()->pfnKdcGetICrypt();
    XOMASSERT(pcrypt);

    memset(&encdata, 0, sizeof(encdata));
    encdata.encryption_type = KERB_ETYPE_RC4_HMAC_NT;

    // Use crypt object to determine the size of the final cipher text blob

    kerberr = pcrypt->GetCiphertextSize(
        KERB_ETYPE_RC4_HMAC_NT,
        replyLength,
        &encdata.cipher_text.length);

    if(!KERB_SUCCESS(kerberr))
    {
        XomNtEvent(
            XEVENT_XMACS_CODE_FAILED_TO_GET_CIPHERTEXT_SIZE,
            "Failed to get ciphertext size for PC account creation reply. "
            "kerberr=0x%x", kerberr);

        kerberr = _pxmacs->SilentKerbErr(KDC_ERR_NO_RESPONSE);
        goto Exit;
    }

    // Make sure our buffer is large enough. It will expand if necessary.

    if(!cipherText.SetCapacity(encdata.cipher_text.length))
    {
        XomNtEvent(
            XEVENT_XMACS_CODE_MEMORY_ALLOCATION_ERROR, 
            "Failed to allocate memory for ciphertext");

        kerberr = KDC_ERR_SVC_UNAVAILABLE;
        goto Exit;
    }

    encdata.cipher_text.value = (ASN1octet_t*) cipherText.GetPtr();

    // Use crypt object to encryt data

    kerberr = pcrypt->Encrypt(
        &_kerbPrincipalKey,
        0 /* ulKeyVersion */,
        KERB_PA_PC_ACCOUNT_CREATION_REP_SALT,
        preply,
        replyLength,
        &encdata);

    if(!KERB_SUCCESS(kerberr))
    {
        XomNtEvent(
            XEVENT_XMACS_CODE_FAILED_TO_ENCRYPT_REPLY,
            "Failed to encrypt PC account creation reply. kerberr=0x%x", kerberr);

        goto Exit;
    }

    // Encode using ASN.1 DER

    C_ASSERT(sizeof(*pencDataLength) == sizeof(ULONG));
    kerberr = _pxmacs->GetKdcCore()->pfnKerbPackData(
        &encdata,
        KERB_ENCRYPTED_DATA_PDU,
        (PULONG) pencDataLength,
        (PUCHAR*) ppencData);

    if(!KERB_SUCCESS(kerberr))
    {
        XomNtEvent(
            XEVENT_XMACS_CODE_FAILED_TO_PACK_REPLY,
            "Failed to pack PC account creation reply. kerberr=0x%x", kerberr);

        goto Exit;
    }

    kerberr = KDC_ERR_NONE;

Exit:

    return kerberr;
}

// CPaPcAccountCreationHandler::GamertagFromMachineId
// Format a PC "gamertag" given a machine-id.
//  - machineId: machine-id of the PC
//  - pGamertag (OUT): receives PC gamertag
// Returns:
//  TRUE if succeeded, FALSE if failed (usually because pGamertag's capacity is not large 
//  enough)
// Remarks:
//  Xbox consoles use their serial number as their gamertag, Xenon consoles use their 
//  console-id. PCs have neither but it needs something to send to the ASKDC as the 
//  client name. The decision was to use the machine-id to format a unique gamertag using 
//  the following format:
//    PC.<12-digit-machine-id-in-hex>
//  E.g.
//  If the machine-id is 0xFB00112233445566, then the gamertag would be "PC.112233445566"
//  This fits perfectly on the 15 characters maximum gamertag size. It's safe to ignore 
//  the most significant WORD of the machine-id because it's always the same for PC 
//  machine ids (0xFB00)
BOOL CPaPcAccountCreationHandler::GamertagFromMachineId(
    UINT64 machineId,
    OUT CStr* pGamertag
)
{
    pGamertag->Format("PC.%012I64X", (machineId & ~PUID_BASE_MASK));
    return !pGamertag->HasFailedOrTruncated();
}

// CPaPcAccountCreationHandler::CreateAccount
// Create a machine account for the token,pcId pair if one doesn't exist already. If the 
// account already exists, the current account is reset (a new key is generated).
// Returns:
//  KDC_ERR_NONE if succeeded
//  KDC_ERR_SVC_UNAVAILABLE on weird errors
KERBERR CPaPcAccountCreationHandler::CreateAccount()
{
    KERBERR kerberr = KDC_ERR_SVC_UNAVAILABLE;
    XOCryptoIVStruct iV;
    XOCryptoKeyStruct encryptedKey;
    XOCryptoKeyStruct rawKey;
    XOCryptoSPPAStruct bSPPA;
    XOCryptoPPAStruct  bPPA;
    HRESULT hr;

    CXmacsDb::PcAccountLookupStatus lookupStatus;
    CComBSTR bstrMagicToken;
    TLocalWStr<XONLINE_PC_SPONSOR_TOKEN_MAX_LENGTH> tokenw;

    _consoleTypeFlags = PC_MACHINE_TYPE_NORMAL;

    // Is the sponsorToken a "Magic 5x5"? Please note, despite the plurality of the name, 
    // that this is not a delimited token list. It is a single token that must match 
    // exactly. Sorry for the confusion, things have changed.
    _pxmacs->GetLimitedTokens(&bstrMagicToken);

    if (bstrMagicToken.m_str != NULL)
    {
        // Convert token to unicode
        tokenw.Format(L"%S", _sponsorToken);
        if (!tokenw.IsEmpty())
        {
            tokenw.ToUpper();
            if (wcscmp(bstrMagicToken, tokenw.cstr()) == 0)
            {
                _consoleTypeFlags = PC_MACHINE_TYPE_LIMITED;
                GenerateUserPUIDHash();
                _status |= STATUS_PC_SENT_SPECIAL_TOKEN;
            }
        }
    }

    // Need to know the xuid when looking up the account, to enforce 1 5x5 per account. We 
    // like xuid more than passport puid b/c we don't have to worry about passport 
    // switching.
    hr = _xmacsDb.GetXboxUserByPassport(_passportPuid, &_userXuid);

    // @@@kgoodier REVIEW user not found is ok, for now
    if (hr != XONLINE_E_ACCOUNTS_INVALID_USER && FAILED(hr))
    {
        if (hr == XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY)
        {
            kerberr = KDC_ERR_SERVICE_NOTYET;
        }
        else
        {
            kerberr = KDC_ERR_SVC_UNAVAILABLE;
        }
        goto Exit;
    }

    // Go look everything up
    hr = _xmacsDb.PcAccountLookup(_sponsorTokenHash, _pcId, _userXuid, &lookupStatus, &_machineId, &_titleId, &_fSponsorTokenAlreadyUsed, &_fTitleRequiresActivation);
    if (FAILED(hr))
    {
        if (hr == XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY)
        {
            kerberr = KDC_ERR_SERVICE_NOTYET;
        }
        else
        {
            kerberr = KDC_ERR_SVC_UNAVAILABLE;
        }
        goto Exit;
    }

    if(lookupStatus == CXmacsDb::PcAccountLookupSucceeded)
    {
        // Account already exist. Reset account.
        _status |= STATUS_PC_ACCOUNT_EXISTS;
        if (_titleId == 0)
        {
            // if the hash wasn't tied to a title it was created using the Panorama System TitleId
            _titleId = XONLINE_PC_DASH_TITLE_ID;
        }
        return ResetAccount();
    }
    else if(lookupStatus == CXmacsDb::PcAccountLookupVoucherInvalid)
    {
        if ((_consoleTypeFlags & PC_MACHINE_TYPE_LIMITED) == 0)
        {
            _status |= STATUS_DONT_LOG_NT_EVENT;
            return KDC_ERR_XBOX_TOKEN_INVALID;
        }
        else
        {
            //put the voucher in uodb
            hr = _xmacsDb.UODBAddPUIDVoucher(_sponsorTokenHash);
            if (SUCCEEDED(hr))
            {
                lookupStatus = CXmacsDb::PcAccountLookupNotFound;
                _status |= STATUS_PC_PUID_VOUCHER_ADDED;
            }
            else if (hr == XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY)
            {
                kerberr = KDC_ERR_SERVICE_NOTYET;
            }
            else
            {
                _status |= STATUS_DONT_LOG_NT_EVENT;
                return KDC_ERR_XBOX_TOKEN_INVALID;
            }
        }
    }
    else if(lookupStatus == CXmacsDb::PcAccountLookupVoucherBanned)
    {
        _status |= STATUS_DONT_LOG_NT_EVENT;
        return KDC_ERR_XBOX_TOKEN_BANNED;
    }
    else if(lookupStatus == CXmacsDb::PcAccountLookupVoucherUsageExceeded)
    {
        _status |= STATUS_DONT_LOG_NT_EVENT;
        return KDC_ERR_XBOX_TOKEN_USAGE_EXCEEDED;
    }
    else if(lookupStatus == CXmacsDb::PcAccountLookupVoucherInUse)
    {
        _status |= STATUS_DONT_LOG_NT_EVENT;
        return KDC_ERR_XBOX_TOKEN_IN_USE;
    }
    else if(lookupStatus != CXmacsDb::PcAccountLookupNotFound)
    {
        return KDC_ERR_SVC_UNAVAILABLE;
    }

    // Generate a new PC machine id

    hr = _pxmacs->GeneratePcPuid(&_machineId);
    if(FAILED(hr))
    {
        kerberr = KDC_ERR_SVC_UNAVAILABLE;
        goto Exit;
    }

    // convert machine-id to a gamertag

    GamertagFromMachineId(_machineId, &_gamertag);

    _status |= STATUS_GENERATED_NEW_MACHINE_ID;

    // Generate new key stuff

    if(!_pxmacs->GetCryptoHelper()->GenerateNewKey(&iV, &encryptedKey, &rawKey))
    {
        kerberr = KDC_ERR_SVC_UNAVAILABLE;
        goto Exit;
    }

    // And the anti-DoS stuff

    if (!GenPPAforDB(_gamertag.cstr(), &rawKey, &bSPPA, &bPPA ))
    {
        kerberr = KDC_ERR_SVC_UNAVAILABLE;
        goto Exit;
    }

    _status |= STATUS_GENERATED_NEW_KEY;

    // Write machine account information to t_pc_accounts (partitioned by token)

    hr = _xmacsDb.PcAccountCreate(
        _sponsorTokenHash,
        _pcId,
        _machineId,
        _passportPuid);
    if(FAILED(hr))
    {
        if (hr == XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY)
        {
            kerberr = KDC_ERR_SERVICE_NOTYET;
        }
        else
        {
            kerberr = KDC_ERR_SVC_UNAVAILABLE;
        }
        goto Exit;
    }

    _status |= STATUS_DB_WRITE_TO_PC_ACCOUNTS;

    // Write machine name and keys to t_user_names and t_user_keys (partitioned by 
    // gamertag)

    hr = _xmacsDb.UODBResetPasswordMachinePC(
        _gamertag.cstr(),
        _machineId,
        c_nXMACS_KEY_VERSION,
        encryptedKey,
        iV,
        bPPA,
        bSPPA);
    if(FAILED(hr))
    {
        if (hr == XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY)
        {
            kerberr = KDC_ERR_SERVICE_NOTYET;
        }
        else
        {
            kerberr = KDC_ERR_SVC_UNAVAILABLE;
        }
        goto Exit;
    }

    _status |= STATUS_DB_WRITE_TO_USER_NAMES;

    // Write machine id to t_machines (partitioned by machine-id)

    hr = _xmacsDb.UODBMachinePCUpdatePuid(
        _gamertag.cstr(),
        _machineId,
        _consoleTypeFlags
        );
    if(FAILED(hr))
    {
        if (hr == XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY)
        {
            kerberr = KDC_ERR_SERVICE_NOTYET;
        }
        else
        {
            kerberr = KDC_ERR_SVC_UNAVAILABLE;
        }
        goto Exit;
    }

    _status |= STATUS_DB_WRITE_TO_MACHINES;
    if (_titleId == 0)
    {
        // leave the titleId alone if the voucher is associated with the PUID
        if ((_status & STATUS_PC_PUID_VOUCHER_ADDED) == 0)
        {
            // if the hash wasn't tied to a title it was created using the Panorama System TitleId
            _titleId = XONLINE_PC_DASH_TITLE_ID;
        }
    }

    // Title Activation. May not do anything, but we should call it anyway.
    kerberr = ActivateTitle();
    if (!KERB_SUCCESS(kerberr))
    {
        goto Exit;
    }

    // Remember the key we just generated. It's the machine account key which we'll return 
    // to the client.

    C_ASSERT(sizeof(_machineKey) == sizeof(rawKey.abKey));
    memcpy(_machineKey, rawKey.abKey, sizeof(_machineKey));

    kerberr = KDC_ERR_NONE;

    // Update perf counters

    switch (GetProcessedPAType())
    {
        case KRB5_PADATA_PC_ACCOUNT_CREATION:
        {
            g_Counters.IncrementValue32(XMACSPERF_SERVER_SUCCESS_CREATE_ACCOUNT_PC_RATE, 1);
            break;
        }
        case KRB5_PADATA_PC_ACCOUNT_CREATION2:
        {
            g_Counters.IncrementValue32(XMACSPERF_SERVER_SUCCESS_CREATE_ACCOUNT_PC2_RATE, 1);
            break;
        }
    }

    if (_consoleTypeFlags != PC_MACHINE_TYPE_NORMAL)
    {
        g_Counters.IncrementValue32(XMACSPERF_SERVER_SUCCESS_CREATE_ACCOUNT_LIMITED_RATE,1);
    }

Exit:

    return kerberr;
}

// CPaPcAccountCreationHandler::ResetAccount
// Reset the PC machine account (generate a new machine key)
// Returns:
//  KDC_ERR_NONE if succeeded
//  KDC_ERR_SVC_UNAVAILABLE on weird errors
KERBERR CPaPcAccountCreationHandler::ResetAccount()
{
    BOOL bIsFound;
    HRESULT hr;
    KERBERR kerberr = KDC_ERR_SVC_UNAVAILABLE;
    XOCryptoIVStruct iV;
    XOCryptoKeyStruct encryptedKey;
    XOCryptoKeyStruct rawKey;
    XOCryptoSPPAStruct bSPPA;
    XOCryptoPPAStruct  bPPA;
    FILETIME ftResetDate;
    FILETIME ftBlockDate;

    // Look up the row in t_machines. Read the block date and the reset date.
    
    hr = _xmacsDb.UODBMachineLookup(_machineId, &ftBlockDate, &ftResetDate, &bIsFound);

    if(FAILED(hr))
    {
        if (hr == XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY)
        {
            kerberr = KDC_ERR_SERVICE_NOTYET;
        }
        else
        {
            kerberr = KDC_ERR_SVC_UNAVAILABLE;
        }
        goto Exit;
    }

    _status |= STATUS_DB_MACHINE_LOOKUP;

    //
    // PS Bug # 18273
    // 
    // Add a check to see if the machine exists before deciding that it is banned. This
    // is because the default values for the block date are 0.0, which always convert
    // to a value that is less than now. So for the case where the machine doesn't
    // exist properly, we want to bypass the ban check
    // 
    if (bIsFound == TRUE) 
    {
        // Check if machine is blocked (banned) by comparing the blocked date to the current 
        // time. If blocked date is in the past, the machine is banned.

        SYSTEMTIME now;
        ::GetSystemTime(&now);

        FILETIME ftnow;
        ::SystemTimeToFileTime(&now, &ftnow);

        if(*((ULONGLONG*)&ftBlockDate) < *((ULONGLONG*)&ftnow))
        {
            // Machine is currently blocked. Don't return a response.
            // This is relatively common. Don't log an event.
            _status |= STATUS_DONT_LOG_NT_EVENT;
            kerberr = _pxmacs->SilentKerbErr(KDC_ERR_NO_RESPONSE);
            goto Exit;
        }
    }

    _status |= STATUS_MACHINE_IS_NOT_BLOCKED;

    // convert machine-id to a gamertag

    GamertagFromMachineId(_machineId, &_gamertag);

    // Generate new key stuff

    if(!_pxmacs->GetCryptoHelper()->GenerateNewKey(&iV, &encryptedKey, &rawKey))
    {
        kerberr = KDC_ERR_SVC_UNAVAILABLE;
        goto Exit;
    }

    // And the anti-DoS stuff

    if (!GenPPAforDB(_gamertag.cstr(), &rawKey, &bSPPA, &bPPA ))
    {
        kerberr = KDC_ERR_SVC_UNAVAILABLE;
        goto Exit;
    }

    _status |= STATUS_GENERATED_NEW_KEY;

    // Reset account key

    hr = _xmacsDb.UODBResetPasswordMachinePC(
        _gamertag.cstr(), 
        _machineId,
        c_nXMACS_KEY_VERSION,
        encryptedKey,
        iV,
        bPPA,
        bSPPA);

    if(FAILED(hr))
    {
        if (hr == XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY)
        {
            kerberr = KDC_ERR_SERVICE_NOTYET;
        }
        else
        {
            kerberr = KDC_ERR_SVC_UNAVAILABLE;
        }
        goto Exit;
    }

    _status |= STATUS_DB_RESET_KEY;

    // Update account reset date in t_machines (and if machine creation failed earlier, 
    // heal by inserting the row in t_machines)

    hr = _xmacsDb.UODBMachinePCUpdatePuid(
        _gamertag.cstr(), 
        _machineId,
        _consoleTypeFlags
        );

    if(FAILED(hr))
    {
        if (hr == XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY)
        {
            kerberr = KDC_ERR_SERVICE_NOTYET;
        }
        else
        {
            kerberr = KDC_ERR_SVC_UNAVAILABLE;
        }
        goto Exit;
    }

    _status |= STATUS_DB_UPDATED_RESET_DATE;

    // Title Activation. May not do anything, but we should call it anyway.
    kerberr = ActivateTitle();
    if (!KERB_SUCCESS(kerberr))
    {
        goto Exit;
    }

    // Remember the key we just generated. It's the machine account key which we'll 
    // return to the client.

    C_ASSERT(sizeof(_machineKey) == sizeof(rawKey.abKey));
    memcpy(_machineKey, rawKey.abKey, sizeof(_machineKey));

    kerberr = KDC_ERR_NONE;

    // Update perf counters

    switch (GetProcessedPAType())
    {
        case KRB5_PADATA_PC_ACCOUNT_CREATION:
        {
            g_Counters.IncrementValue32(XMACSPERF_SERVER_SUCCESS_PWD_RESET_PC_RATE, 1);
            break;
        }
        case KRB5_PADATA_PC_ACCOUNT_CREATION2:
        {
            g_Counters.IncrementValue32(XMACSPERF_SERVER_SUCCESS_PWD_RESET_PC2_RATE, 1);
            break;
        }
    }

    if (_consoleTypeFlags != PC_MACHINE_TYPE_NORMAL)
    {
        g_Counters.IncrementValue32(XMACSPERF_SERVER_SUCCESS_PWD_RESET_LIMITED_RATE, 1);
    }

Exit:

    return kerberr;
}

// CPaPcAccountCreationHandler::GenerateSponsorTokenHash
// Generate the hash of the sponsor token stored in _sponsorToken
void CPaPcAccountCreationHandler::GenerateSponsorTokenHash()
{
    // Convert token to upper-case unicode
    TLocalWStr<XONLINE_PC_SPONSOR_TOKEN_MAX_LENGTH> tokenw;
    tokenw.Format(L"%S", _sponsorToken).ToUpper();

    // Calculate hash - include the NULL terminator
    C_ASSERT(sizeof(_sponsorTokenHash.hash) == A_SHA_DIGEST_LEN);
    A_SHA_CTX shactx;
    A_SHAInit(&shactx);
    A_SHAUpdate(&shactx, (unsigned char*) tokenw.cstr(), 
                (tokenw.GetLength()+1) * sizeof(WCHAR));
    A_SHAFinal(&shactx, _sponsorTokenHash.hash);
}

// CPaPcAccountCreationHandler::GenerateUserPUIDHash
// Generate the hash of the user puid and store in _sponsorTokenHash
void CPaPcAccountCreationHandler::GenerateUserPUIDHash()
{
    // Calculate hash
    C_ASSERT(sizeof(_sponsorTokenHash.hash) == A_SHA_DIGEST_LEN);
    A_SHA_CTX shactx;
    A_SHAInit(&shactx);
    //add the puid twice for more entropy
    A_SHAUpdate(&shactx, (unsigned char*)&_passportPuid, sizeof(_passportPuid));
    A_SHAUpdate(&shactx, (unsigned char*)&_passportPuid, sizeof(_passportPuid));
    A_SHAFinal(&shactx, _sponsorTokenHash.hash);
}

// CPaPcAccountCreationHandler::ActivateTitle
// Records usage of token in tokendb by user. Writes to machine and user title activation 
// tables in uodb.
KERBERR CPaPcAccountCreationHandler::ActivateTitle()
{
    KERBERR kerberr = KDC_ERR_SVC_UNAVAILABLE;
    HRESULT hr;

    // Need to handle the special test-only tokens. They must never be consumed (in 
    // tokendb..t_vouchers_used), since that table is what enforces the 1 user per 5x5.  
    // That is definitely not true for test vouchers.

    if (stricmp(TEST_PC_ACCOUNT_CREATION_VOUCHER, _sponsorToken) == 0)
    {
        // Activate the wild-card title-id 0 only. Do not record usage of this token by 
        // the user, as we share the test tokens among many people.
        return RecordTitleIdActivation(0);
    }

    // We don't want to activate titles that don't require activation -- this is the 
    // mechanism by which we detect the XONLINE_E_LOGON_OTHER_TITLE_ACTIVATED error code.  
    // This means you used an SSA token for a non-SSA title, and we block that in the 
    // XKDC. 

    if (_fTitleRequiresActivation)
    {

        // Write token (voucher) redemption for user to tokendb (partitioned by token)

        if (!_fSponsorTokenAlreadyUsed && _userXuid != 0)
        {
            hr = _xmacsDb.UseVoucher(
                _sponsorTokenHash,
                _userXuid);

            if (FAILED(hr))
            {
                if (hr == XONLINE_E_ACCOUNTS_VOUCHER_ALREADY_USED) // 0x80154009, XONLINE_E_ACCOUNTS_VOUCHER_ALREADY_USED
                {
                    _status |= STATUS_DONT_LOG_NT_EVENT;
                    kerberr = KDC_ERR_XBOX_TOKEN_IN_USE;
                }
                else if (hr == XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY)
                {
                    kerberr = KDC_ERR_SERVICE_NOTYET;
                }
                else
                {
                    kerberr = KDC_ERR_SVC_UNAVAILABLE;
                }
                goto Exit;
            }

            _status |= STATUS_DB_VOUCHERS_USED;
        }
    }

    // Write title and machine to uodb t_machine_title_activations (partitioned by 
    // machine-id). Test vouchers activate title-id 0, which is a wildcard.

    if (_titleId != 0)
    {
        kerberr = RecordTitleIdActivation(_titleId);

        if (!KERB_SUCCESS(kerberr))
        {
            goto Exit;
        }
    }

    kerberr = KDC_ERR_NONE;

Exit:

    return kerberr;
}

// CPaPcAccountCreationHandler::RecordTitleIdActivation
// Writes entry to machine and user title activation tables in uodb.
KERBERR CPaPcAccountCreationHandler::RecordTitleIdActivation(UINT32 titleIdToActivate)
{
    KERBERR kerberr = KDC_ERR_SVC_UNAVAILABLE;
    HRESULT hr;

    // Write title and machine to uodb t_machine_title_activations (partitioned by 
    // machine-id). Test vouchers activate title-id 0, which is a wildcard.

    hr = _xmacsDb.ActivateTitleForMachine(
        _machineId,
        titleIdToActivate,
        CXmacsDb::CONSOLETYPE_PC);

    if (FAILED(hr))
    {
        if (hr == XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY)
        {
            kerberr = KDC_ERR_SERVICE_NOTYET;
        }
        else
        {
            kerberr = KDC_ERR_SVC_UNAVAILABLE;
        }
        goto Exit;
    }

    _status |= STATUS_DB_MACHINE_ACTIVATION;

    // Write title and user to uodb t_user_title_activations (partitioned by user-id).

    if (_userXuid != 0)
    {
        hr = _xmacsDb.ActivateTitleForUser(
            _userXuid,
            titleIdToActivate,
            CXmacsDb::CONSOLETYPE_PC);

        if (FAILED(hr))
        {
            if (hr == XONLINE_E_KDCINTERNAL_RESOURCE_TOO_BUSY)
            {
                kerberr = KDC_ERR_SERVICE_NOTYET;
            }
            else
            {
                kerberr = KDC_ERR_SVC_UNAVAILABLE;
            }
            goto Exit;
        }

        _status |= STATUS_DB_USER_ACTIVATION;
    }

    kerberr = KDC_ERR_NONE;

Exit:

    return kerberr;
}

// QueryInterface
// overriding IPAHandler
// Returns an interface given the interface id.
//  - intf : interface id (GUID)
//  - ppv : pointer to interface corresponding to interface id
// Returns:
//  This method returns S_OK if succeeded or E_NOINTERFACE if the object doesn't 
//  support the interface that was requested.
HRESULT __stdcall CPaPcAccountCreationHandler::QueryInterface(REFIID intf, PVOID *ppv)
{
    if (IsEqualIID(intf, GetGuid()))
    {
        *ppv = (PVOID)(CPaPcAccountCreationHandler*)this;
        return  S_OK;
    }

    return E_NOINTERFACE;
}

// I get the feeling that IPAHandler was not designed to have a single instance handle multiple different preauths.
// Following what was done recently for Xenon and returning V1 always, even though it will be wrong part of the time.
ULONG CPaPcAccountCreationHandler::GetPAType()
{
    return KRB5_PADATA_PC_ACCOUNT_CREATION;
}

// Returns the pc preauth type that was handled by Process or KRB5_PADATA_PC_ACCOUNT_CREATION if unknown.
ULONG CPaPcAccountCreationHandler::GetProcessedPAType()
{
    UINT32 paTypeUsed = KRB5_PADATA_PC_ACCOUNT_CREATION;
    if (_status & STATUS_PREAUTH_V2)
    {
        paTypeUsed = KRB5_PADATA_PC_ACCOUNT_CREATION2;
    }
    return paTypeUsed;
}

// CPaPcAccountCreationHandler::DecryptPreAuth
// Decrypt and parse encrypted portion of pre-auth data
//  - pencData: pointer to encrypted data
//  - encDataLen: size in bytes of the encrypted data
//  - pdata (out): pointer to structure to receive the decrypted and parsed pre-auth data
// Returns:
//  Method returns FALSE if operation fails
template <typename PaType>
BOOL CPaPcAccountCreationHandler::DecryptPreAuth(
    BYTE*   pencData,
    UINT32  encDataLen,
    OUT PaType* pdata)
{
    IKerbCrypt* pikerbCrypt;
    KERBERR kerberr;
    KERB_ENCRYPTED_DATA* pUnpacked = NULL;
    IKdcCore* pKdcCore;
    BOOL ok = FALSE;

    pKdcCore = _pxmacs->GetKdcCore();

    // Unpack data
    kerberr = pKdcCore->pfnKerbUnpackData(
        pencData,
        encDataLen,
        KERB_ENCRYPTED_DATA_PDU,
        (void**) &pUnpacked);

    if(!KERB_SUCCESS(kerberr))
    {
        XomNtEvent(
            XEVENT_XMACS_HACK_MALFORMED_PRE_AUTH_2,
            "Failed to unpack PC account creation pre-auth encrypted portion.");

        goto Exit;
    }

    _status |= STATUS_UNPACKED_PRE_AUTH;

    // Decrypt
    pikerbCrypt = pKdcCore->pfnKdcGetICrypt();
    XOMASSERT(pikerbCrypt);

    std::tr1::array<BYTE, PaType::ENC_DATA_MAX_LENGTH> scratch;
    ULONG scratchLen = scratch.size();

    kerberr = pikerbCrypt->Decrypt(
        pUnpacked,
        &_kerbPrincipalKey,
        KERB_PA_PC_ACCOUNT_CREATION_SALT,
        scratch.data(),
        &scratchLen);

    if(!KERB_SUCCESS(kerberr))
    {
        XomNtEvent(
            XEVENT_XMACS_HACK_MALFORMED_PRE_AUTH_3,
            "Failed to decrypt PC account creation pre-auth encrypted portion.");

        goto Exit;
    }

    _status |= STATUS_DECRYPTED_PRE_AUTH;

    // Parse
    if(!pdata->Parse(scratch.data(), scratchLen))
    {
        XomNtEvent(
            XEVENT_XMACS_HACK_MALFORMED_PRE_AUTH_4,
            "Failed to parse PC account creation pre-auth encrypted portion.");

        goto Exit;
    }

    _status |= STATUS_PARSED_ENC_PRE_AUTH;

    ok = TRUE;

Exit:

    if(pUnpacked)
    {
        pKdcCore->pfnKerbFreeData(KERB_ENCRYPTED_DATA_PDU, pUnpacked);
    }

    return ok;
}

// CPaPcAccountCreationHandler::Process
// Process the pre-auth in the request. Should be called by GetPrincipal when 
// retrieving the client's principal. The main reason why it should be called there 
// is because this pre-auth will provide the principal's key. It also provides the 
// means to authenticate the client.
// - pikerbRequest: the request
// Returns:
//  KDC_ERR_NONE if succeeded.
KERBERR CPaPcAccountCreationHandler::Process(IKerbRequest* pikerbRequest)
{
    KERBERR             kerberr = KDC_ERR_NO_RESPONSE;
    ASN1octetstring_t*  padata1 = NULL;
    ASN1octetstring_t*  padata2 = NULL;
    in_addr*            pInAddr = &(((PSOCKADDR_IN)pikerbRequest->GetClientAddress())->sin_addr); 
    PA_PC_ACCOUNT_CREATION_REQ  req1 = {0};
    PA_PC_ACCOUNT_CREATION_REQ2 req2 = {0};

    // Find the pre-auth in the request
    padata1 = GetPaData(pikerbRequest, KRB5_PADATA_PC_ACCOUNT_CREATION);
    padata2 = GetPaData(pikerbRequest, KRB5_PADATA_PC_ACCOUNT_CREATION2);

    // Verify that all required pre-auth types, and only them, were specified in the request.
    if (padata1)
    {
        _status |= STATUS_FOUND_PRE_AUTH;

        static const std::tr1::array<UINT32, 2> allowedPreAuths = {
            KRB5_PADATA_PC_ACCOUNT_CREATION, // this is us
            KRB5_PADATA_ENC_TIMESTAMP        // standard kerberos encryped timestamp
            };

        if(!VerifyPaList(pikerbRequest, allowedPreAuths.data(), allowedPreAuths.size(), NULL, 0))
        {
            XomNtEvent(
                XEVENT_XMACS_HACK_INVALID_PRE_AUTH_TYPE,
                "Either the request does not contain all required pre-auths, "
                "the request specified an invalid pre-auth type or "
                "a pre-auth type was specified more than once.\n"
                "Client type: PC1\n"
                "Client IP: "DBGINAFMT"\n",
                DBGINAPRM(pInAddr));
            kerberr = KDC_ERR_NO_RESPONSE;
            goto Exit;
        }
    }
    else if (padata2)
    {
        _status |= STATUS_FOUND_PRE_AUTH;
        _status |= STATUS_PREAUTH_V2;

        static const std::tr1::array<UINT32, 2> allowedPreAuths = {
            KRB5_PADATA_PC_ACCOUNT_CREATION2, // this is us
            KRB5_PADATA_ENC_TIMESTAMP        // standard kerberos encryped timestamp
            };

        if(!VerifyPaList(pikerbRequest, allowedPreAuths.data(), allowedPreAuths.size(), NULL, 0))
        {
            XomNtEvent(
                XEVENT_XMACS_HACK_INVALID_PRE_AUTH_TYPE,
                "Either the request does not contain all required pre-auths, "
                "the request specified an invalid pre-auth type or "
                "a pre-auth type was specified more than once.\n"
                "Client type: PC2\n"
                "Client IP: "DBGINAFMT"\n",
                DBGINAPRM(pInAddr));
            kerberr = KDC_ERR_NO_RESPONSE;
            goto Exit;
        }
    }
    else
    {
        XOMASSERT(!"CPaPcAccountCreationHandler::Process should not have been called");
        kerberr = KDC_ERR_SVC_UNAVAILABLE;
        goto Exit;
    }

    _status |= STATUS_VERIFIED_PRE_AUTH_LIST;

    // Each preauth is handled separately
    if (padata1)
    {
        // Parse pre-auth
        if(!req1.Parse(padata1->value, padata1->length))
        {
            XomNtEvent(
                XEVENT_XMACS_HACK_MALFORMED_PRE_AUTH,
                "Failed to parse PC1 account creation pre-auth.\n"
                "Client IP: "DBGINAFMT"\n",
                DBGINAPRM(pInAddr));
            kerberr = KDC_ERR_NO_RESPONSE;
            goto Exit;
        }

        _status |= STATUS_PARSED_PRE_AUTH;

        kerberr = ProcessV1(pikerbRequest, &req1);
    }
    else if (padata2)
    {
        // Parse pre-auth
        if (!req2.Parse(padata2->value, padata2->length))
        {
            XomNtEvent(
                XEVENT_XMACS_HACK_MALFORMED_PRE_AUTH,
                "Failed to parse PC2 account creation pre-auth.\n"
                "Client IP: "DBGINAFMT"\n",
                DBGINAPRM(pInAddr));
            kerberr = KDC_ERR_NO_RESPONSE;
            goto Exit;
        }

        _status |= STATUS_PARSED_PRE_AUTH;

        kerberr = ProcessV2(pikerbRequest, &req2);

    }

    if (kerberr != KDC_ERR_NONE)
    {
        goto Exit;
    }

    GenerateSponsorTokenHash();

    kerberr = KDC_ERR_NONE;

Exit:
    if (KERB_SUCCESS( kerberr ) == FALSE) 
    {
        _pxmacs->SilentKerbErr( kerberr );
    }
    return kerberr;
}

// Process the pre-auth in the request.  Contains the implementation details of Process for a V1 request
KERBERR CPaPcAccountCreationHandler::ProcessV1(IKerbRequest* pikerbRequest, PA_PC_ACCOUNT_CREATION_REQ *pPcRequest)
{
    HRESULT             hr     = S_OK;
    KERBERR             kerberr = KDC_ERR_NO_RESPONSE;
    CTinyBuffer         ticketKey;
    in_addr*            pInAddr = &(((PSOCKADDR_IN)pikerbRequest->GetClientAddress())->sin_addr);
    PA_PC_ACCOUNT_CREATION_ENCRYPTED_DATA data = {0};

    // Crack passport ticket
    hr = _pxmacs->GetPassportPuidFromTicket(
        pikerbRequest,
        pPcRequest->pticket,
        pPcRequest->ticketLen,
        TRUE,
        &_passportPuid,
        &ticketKey
        );
    if (FAILED(hr))
    {
        // The error code that the KDC will give us if the RPS is expired
        // is TRUST_E_TIME_STAMP. If we got that one back, then send
        // back an error that will indicate the root cause of the problem
        // to the client
        if (hr == XONLINE_E_LOGON_USER_RPS_EXPIRED) 
        {
            kerberr = KDC_ERR_REVOKED_CERTIFICATE;
        }
        else
        {
            kerberr = KDC_ERR_NO_RESPONSE;
        }

        goto Exit;
    }

    _status |= STATUS_CRACKED_TICKET;

    // DoS detection
    CKdcDos* pKdcDos = _pxmacs->GetKdcDos();
    KDCDOS_STATUS dosStatus = pKdcDos->Check(_passportPuid);

    if(dosStatus == KDCDOS_LIMIT_EXCEEDED)
    {
        XomNtEvent(
            XEVENT_XMACS_HACK_DOS_ATTACK,
            "A client has exceeded the %u requests in %u seconds interval and has been "
            "temporarily banned for %u seconds. No more events will be logged for this "
            "client until the temporary ban expires.\n"
            "Client type: PC1\n"
            "Client IP: "DBGINAFMT"\n"
            "Passport puid: 0x%016I64X",
            pKdcDos->GetMaxRequests(),
            pKdcDos->GetInterval(),
            pKdcDos->GetBlockingTime(),
            DBGINAPRM(pInAddr),
            _passportPuid);

        _status |= STATUS_TEMPORARILY_BANNED;
        kerberr = KDC_ERR_NO_RESPONSE;
        goto Exit;
    }
    else if(dosStatus == KDCDOS_TEMP_BANNED)
    {
        // Client was previously banned and an event was already logged at that time. To 
        // prevent the client from flooding the Nt event log, we're not going to log an event.
        _status |= STATUS_TEMPORARILY_BANNED | STATUS_DONT_LOG_NT_EVENT;
        kerberr = KDC_ERR_NO_RESPONSE;
        goto Exit;
    }

    XOMASSERT(dosStatus == KDCDOS_OK);

    // Derive the principal key
    BYTE scratch[A_SHA_DIGEST_LEN];

    XcHMAC((BYTE*)ticketKey.GetPtr() , ticketKey.GetSize(),
        pPcRequest->pnonce                , PA_PC_ACCOUNT_CREATION_REQ::NONCE_LENGTH,
        NULL /* pbData2 */        , 0 /* cbData2 */,
        scratch);

    C_ASSERT(sizeof(_principalKey) < sizeof(scratch));
    memcpy(_principalKey, scratch, sizeof(_principalKey));

    _kerbPrincipalKey.keytype         = KERB_ETYPE_RC4_HMAC_NT;
    _kerbPrincipalKey.keyvalue.length = sizeof(_principalKey);
    _kerbPrincipalKey.keyvalue.value  = _principalKey;

    // Use the key to decrypt the encrypted portion of the pre-auth data
    if(!DecryptPreAuth(pPcRequest->pencData, pPcRequest->encDataLen, &data))
    {
        kerberr = KDC_ERR_NO_RESPONSE;
        goto Exit;
    }

    C_ASSERT(sizeof(data.pcId) == sizeof(_pcId.id));
    memcpy(_pcId.id, data.pcId, sizeof(_pcId.id));

    C_ASSERT(sizeof(data.sponsorToken) == sizeof(_sponsorToken));
    strcpy(_sponsorToken, data.sponsorToken);

    kerberr = KDC_ERR_NONE;

Exit:
    return kerberr;
}

// Process the pre-auth in the request.  Contains the implementation details of Process for a V2 request
KERBERR CPaPcAccountCreationHandler::ProcessV2(IKerbRequest* pikerbRequest, PA_PC_ACCOUNT_CREATION_REQ2 *pPcRequest)
{
    HRESULT             hr     = S_OK;
    KERBERR             kerberr = KDC_ERR_NO_RESPONSE;
    in_addr*            pInAddr = &(((PSOCKADDR_IN)pikerbRequest->GetClientAddress())->sin_addr);
    DWORD               cb = 0;
    BYTE                abDecryptedSessionKey[256] = {0};
    PA_PC_ACCOUNT_CREATION_ENCRYPTED_DATA2 data = {0};
    LARGE_INTEGER       currentTime = {0};
    LARGE_INTEGER       authTime = {0};
    LARGE_INTEGER       skewTime = {0};

    // Decrypt the the key that the client provided using the private xmacs assymetric key
    cb = sizeof(abDecryptedSessionKey);
    if(!XmacsCryptoDecryptWithXmacsKey(pPcRequest->abEncSessionKey,
                                    PA_PC_ACCOUNT_CREATION_REQ2::ENC_SESSION_KEY_SIZE,
                                    abDecryptedSessionKey,
                                    &cb,
                                    sizeof(abDecryptedSessionKey)))
    {
        kerberr = KDC_ERR_NO_RESPONSE;
        XomNtEvent(XEVENT_KDC_HACK_43, "Failed to decrypt PC2 session key.");
        goto Exit;
    }

    if(cb != XONLINE_KEY_LENGTH)
    {
        kerberr = KDC_ERR_NO_RESPONSE;
        XomNtEvent(XEVENT_KDC_HACK_44, "Size of PC2 session key is wrong: %u", cb);
        goto Exit;
    }

    memcpy(_principalKey, abDecryptedSessionKey, cb);
    _kerbPrincipalKey.keytype         = KERB_ETYPE_RC4_HMAC_NT;
    _kerbPrincipalKey.keyvalue.length = sizeof(_principalKey);
    _kerbPrincipalKey.keyvalue.value  = _principalKey;

    // Decrypt the preauth data using the session key
    if (!DecryptPreAuth(pPcRequest->pencData, pPcRequest->encDataLen, &data))
    {
        kerberr = KDC_ERR_NO_RESPONSE;
        goto Exit;
    }

    // Verify AuthTime in the decrypted data
    GetSystemTimeAsFileTime((PFILETIME)&currentTime);
    skewTime = _pxmacs->GetKdcPolicy()->TimeSkew;
    authTime = *(LARGE_INTEGER*)&data.qwAuthtime;

    if ((currentTime.QuadPart + skewTime.QuadPart < authTime.QuadPart) || (currentTime.QuadPart - skewTime.QuadPart > authTime.QuadPart))
    {
        kerberr = KRB_AP_ERR_SKEW;
        _status |= STATUS_PREAUTH_SKEW;
        goto Exit;
    }

    // Crack passport ticket
    hr = _pxmacs->GetPassportPuidFromTicket(
        pikerbRequest,
        data.ticket,
        data.ticketLen,
        TRUE,
        &_passportPuid,
        NULL
        );
    if (FAILED(hr))
    {
        // The error code that the KDC will give us if the RPS is expired
        // is TRUST_E_TIME_STAMP. If we got that one back, then send
        // back an error that will indicate the root cause of the problem
        // to the client
        if (hr == XONLINE_E_LOGON_USER_RPS_EXPIRED) 
        {
            kerberr = KDC_ERR_REVOKED_CERTIFICATE;
        }
        else
        {
            kerberr = KDC_ERR_NO_RESPONSE;
        }

        goto Exit;
    }

    _status |= STATUS_CRACKED_TICKET;

    // Dos detection
    CKdcDos* pKdcDos = _pxmacs->GetKdcDos();
    KDCDOS_STATUS dosStatus = pKdcDos->Check(_passportPuid);

    if(dosStatus == KDCDOS_LIMIT_EXCEEDED)
    {
        XomNtEvent(
            XEVENT_XMACS_HACK_DOS_ATTACK,
            "A client has exceeded the %u requests in %u seconds interval and has been "
            "temporarily banned for %u seconds. No more events will be logged for this "
            "client until the temporary ban expires.\n"
            "Client type: PC2\n"
            "Client IP: "DBGINAFMT"\n"
            "Passport puid: 0x%016I64X",
            pKdcDos->GetMaxRequests(),
            pKdcDos->GetInterval(),
            pKdcDos->GetBlockingTime(),
            DBGINAPRM(pInAddr),
            _passportPuid);

        _status |= STATUS_TEMPORARILY_BANNED;
        kerberr = KDC_ERR_NO_RESPONSE;
        goto Exit;
    }
    else if(dosStatus == KDCDOS_TEMP_BANNED)
    {
        // Client was previously banned and an event was already logged at that time. To prevent the client from flooding the Nt event log, we're not going to log an event.
        _status |= STATUS_TEMPORARILY_BANNED | STATUS_DONT_LOG_NT_EVENT;
        kerberr = KDC_ERR_NO_RESPONSE;
        goto Exit;
    }

    XOMASSERT(dosStatus == KDCDOS_OK);

    // Store relevent data
    //static_assert(sizeof(_pcId) == sizeof(data.pcId)) //TODO: uncomment once we have a newer compiler
    memcpy(&_pcId, &data.pcId, sizeof(data.pcId));

    if (data.sponsorTokenLen > sizeof(_sponsorToken))
    {
        kerberr = KDC_ERR_NO_RESPONSE;
        goto Exit;
    }

    memset(_sponsorToken, 0, sizeof(_sponsorToken));
    strcpy(_sponsorToken, data.sponsorToken);

    kerberr = KDC_ERR_NONE;

Exit:
    return kerberr;
}
