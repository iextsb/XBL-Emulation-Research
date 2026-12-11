// --------------------------------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved
//
// PcAccountCreation.h
//
// Xmacs PC account creation
// --------------------------------------------------------------------------------------

#pragma once

#include "xmacsdb.h"

// --------------------------------------------------------------------------------------
// PA_PC_ACCOUNT_CREATION_REQ
// Account creation pre-auth
// --------------------------------------------------------------------------------------
struct PA_PC_ACCOUNT_CREATION_REQ
{
    enum CONSTANTS
    {
        NONCE_LENGTH        = 8,
        TICKET_MAX_LENGTH   = 700,
        ENC_DATA_MAX_LENGTH = 76
    };

    BYTE*   pnonce;
    UINT16  ticketLen;
    BYTE*   pticket;
    UINT16  encDataLen;
    BYTE*   pencData;

    // Parse the pre-auth from a byte array.
    // - pbuffer: pointer to buffer
    // - cbbuffer: size of the buffer
    // Returns:
    //  Method returns TRUE if operation succeeded, FALSE if otherwise.
    // Remarks:
    //  Some of the structure members are just pointers into the external buffer. Don't
    //  release the buffer until you're done referencing this structure as well.
    BOOL Parse(BYTE* pbuffer, UINT32 cbbuffer);
};

// --------------------------------------------------------------------------------------
// PA_PC_ACCOUNT_CREATION_ENCRYPTED_DATA
// struct to parse and store the encrypted portion of PA_PC_ACCOUNT_CREATION_REQ after 
// decryption
// --------------------------------------------------------------------------------------
struct PA_PC_ACCOUNT_CREATION_ENCRYPTED_DATA
{
    enum CONSTANTS
    {
        ENC_DATA_MAX_LENGTH = PA_PC_ACCOUNT_CREATION_REQ::ENC_DATA_MAX_LENGTH
    };

    BYTE    pcId[XONLINE_PC_ID_LENGTH];
    UINT16  sponsorTokenLen;
    CHAR    sponsorToken[XONLINE_PC_SPONSOR_TOKEN_MAX_LENGTH+1];

    // Parse the pre-auth from a byte array.
    // - pbuffer: pointer to buffer
    // - cbbuffer: size of the buffer
    // Returns:
    //  Method returns TRUE if operation succeeded, FALSE if otherwise.
    // Remarks:
    //  This structure is self-contained and doesn't depend on external buffers after parsed.
    BOOL Parse(BYTE* pbuffer, UINT32 cbbuffer);
};

// --------------------------------------------------------------------------------------
// PA_PC_ACCOUNT_CREATION_REQ2
// Account creation pre-auth
// --------------------------------------------------------------------------------------
struct PA_PC_ACCOUNT_CREATION_REQ2
{
    enum CONSTANTS
    {
        ENC_DATA_MAX_LENGTH = 600,
        ENC_SESSION_KEY_SIZE = 256
    };

    BYTE*  abEncSessionKey;        // 256 bytes, RsaEncrypt(XmacsKey, SessionKey);
    UINT16 encDataLen;
    BYTE*  pencData;

    // Parse the pre-auth from a byte array.
    // - pbuffer: pointer to buffer
    // - cbbuffer: size of the buffer
    // Returns:
    //  Method returns TRUE if operation succeeded, FALSE if otherwise.
    // Remarks:
    //  Some of the structure members are just pointers into the external buffer. Don't
    //  release the buffer until you're done referencing this structure as well.
    BOOL Parse(BYTE* pbuffer, UINT32 cbbuffer);
};

// ----------------------------------------------------------------------------------------------
// PA_PC_ACCOUNT_CREATION_ENCRYPTED_DATA2
// struct to parse and store the encrypted portion of PA_PC_ACCOUNT_CREATION_REQ after decryption
// ----------------------------------------------------------------------------------------------
struct PA_PC_ACCOUNT_CREATION_ENCRYPTED_DATA2
{
    enum CONSTANTS
    {
        ENC_DATA_MAX_LENGTH = PA_PC_ACCOUNT_CREATION_REQ2::ENC_DATA_MAX_LENGTH,
        TICKET_MAX_LENGTH = 500
    };

    UINT64 qwAuthtime;
    UINT64 pcId;
    UINT16 ticketLen;
    UINT16 sponsorTokenLen;
    BYTE   ticket[TICKET_MAX_LENGTH];
    CHAR   sponsorToken[XONLINE_PC_SPONSOR_TOKEN_MAX_LENGTH+1];

    // Parse the pre-auth from a byte array.
    // - pbuffer: pointer to buffer
    // - cbbuffer: size of the buffer
    // Returns:
    //  Method returns TRUE if operation succeeded, FALSE if otherwise.
    // Remarks:
    //  This structure is self-contained and doesn't depend on external buffers after parsed.
    BOOL Parse(BYTE* pbuffer, UINT32 cbbuffer);
};

// --------------------------------------------------------------------------------------
// PA_PC_ACCOUNT_CREATION_REP
// the response to both of the PC account creation pre-auths
// --------------------------------------------------------------------------------------
struct PA_PC_ACCOUNT_CREATION_REP
{
    UINT64      machineId;
    BYTE        machineKey[XONLINE_KEY_LENGTH];
};

// --------------------------------------------------------------------------------------
// CPaPcAccountCreationHandler
// Pre-auth handler for pre-auth type KRB5_PADATA_PC_ACCOUNT_CREATION and KRB5_PADATA_PC_ACCOUNT_CREATION2.
// This pre-auth handles PC account creation. The client sends it in an AS request to 
// Xmacs and receives the account information in the response.
// --------------------------------------------------------------------------------------

class CPaPcAccountCreationHandler : public IPAHandler
{
public:
    #define TEST_PC_ACCOUNT_CREATION_VOUCHER "PPPPP-PPPPP-PPPPP-PPPPP-PPPPP"

    enum STATUS
    {
        STATUS_GET_PRINC_CLIENT         = 1 << 0,  //0x00000001
        STATUS_VALID_CLIENT_PRINC_NAME  = 1 << 1,  //0x00000002
        STATUS_FOUND_PRE_AUTH           = 1 << 2,  //0x00000004
        STATUS_VERIFIED_PRE_AUTH_LIST   = 1 << 3,  //0x00000008
        STATUS_PARSED_PRE_AUTH          = 1 << 4,  //0x00000010
        STATUS_CRACKED_TICKET           = 1 << 5,  //0x00000020
        STATUS_UNPACKED_PRE_AUTH        = 1 << 6,  //0x00000040
        STATUS_DECRYPTED_PRE_AUTH       = 1 << 7,  //0x00000080
        STATUS_PARSED_ENC_PRE_AUTH      = 1 << 8,  //0x00000100
        STATUS_CONSTRUCTED_CLIENT_PRINC = 1 << 9,  //0x00000200
        STATUS_GET_PRINC_SERVER         = 1 << 10, //0x00000400
        STATUS_CONSTRUCTED_SERVER_PRINC = 1 << 11, //0x00000800
        STATUS_PC_NEW_ACCOUNT           = 1 << 12, //0x00001000
        STATUS_PC_ACCOUNT_EXISTS        = 1 << 13, //0x00002000
        STATUS_GENERATED_NEW_MACHINE_ID = 1 << 14, //0x00004000
        STATUS_GENERATED_NEW_KEY        = 1 << 15, //0x00008000
        STATUS_DB_WRITE_TO_PC_ACCOUNTS  = 1 << 16, //0x00010000
        STATUS_DB_WRITE_TO_USER_NAMES   = 1 << 17, //0x00020000
        STATUS_DB_WRITE_TO_MACHINES     = 1 << 18, //0x00040000
        STATUS_DB_MACHINE_LOOKUP        = 1 << 19, //0x00080000
        STATUS_MACHINE_IS_NOT_BLOCKED   = 1 << 20, //0x00100000
        STATUS_DB_RESET_KEY             = 1 << 21, //0x00200000
        STATUS_DB_UPDATED_RESET_DATE    = 1 << 22, //0x00400000
        STATUS_TEMPORARILY_BANNED       = 1 << 23, //0x00800000
        STATUS_PC_SENT_SPECIAL_TOKEN    = 1 << 24, //0x01000000
        STATUS_PC_PUID_VOUCHER_ADDED    = 1 << 25, //0x02000000
        STATUS_DB_VOUCHERS_USED         = 1 << 26, //0x04000000
        STATUS_DB_MACHINE_ACTIVATION    = 1 << 27, //0x08000000
        STATUS_DB_USER_ACTIVATION       = 1 << 28, //0x10000000
        STATUS_PREAUTH_SKEW             = 1 << 29, //0x20000000
        STATUS_PREAUTH_V2               = 1 << 30, //0x40000000
        STATUS_DONT_LOG_NT_EVENT        = 1 << 31  //0x80000000
    };

    // Constructor.
    // - pxmacs: pointer to CXMACSProvider passed in by the factory
    // - pkerbRequest: pointer to Kerberos request passed in by the factory
    CPaPcAccountCreationHandler(CXMACSProvider* pxmacs, IKerbRequest* pkerbRequest);

    // Release
    // overriding IPAHandler
    // Called by the KDC when it's time to release the handler
    virtual void __stdcall Release(void);

    // ReturnToClient
    // overriding IPAHandler
    // Creates the machine account and returns the account information to the client.
    // - pikerbRequest: the request
    // - ppOutPaData(out): the list of pre-auths that the KDC should add to the response.
    // Returns:
    //  KDC_ERR_NONE if succeeded.
    virtual KERBERR __stdcall ReturnToClient(
        IN  IKerbRequest*       pikerbRequest,
        OUT PKERB_PA_DATA_LIST* ppOutPaData);

    // CopyPrincipalKey
    // Copy the principal key, which should have been derived from processing the 
    // pre-auth, to the caller's buffer.
    // - pkeybin (OUT) : pointer to buffer to receive the key material
    // - keylen : size of the buffer pointed by pkeybin
    // Remarks:
    //  This should only be called after successfully calling Process().
    inline void CopyPrincipalKey(OUT BYTE* pkeybin, UINT32 keylen)
    {
        XOMASSERT(pkeybin);
        XOMASSERT(_status & STATUS_CRACKED_TICKET);
        XOMASSERT(keylen == sizeof(_principalKey));

        memcpy(pkeybin, _principalKey, keylen);
    }

    // SetStatus
    // Set request status flag.
    //  - status: one of the STATUS_* constants
    // Remarks:
    // The status member tracks request progress. It's logged in both NT events and 
    // request log entries and provide can provide details on request failures
    void SetStatus(STATUS status);

    // CPaPcAccountCreationHandler::Audit
    // Called by CXMACSProvider to give us a chance to log information about the request.
    //  - auditId: kerberos audit type - depends on the request type and whether it 
    //  succeeded or not
    //  - pKerbRequest: kerberos request
    //  - pClientAddress: the IP address of the client
    //  - kerberr: kerberos error. It will be KDC_ERR_NONE if no error occurred.
    //  - pPreauthType: in case of a pre-auth failure, this will point to the 
    //  corresponding pre-auth type id. Otherwise it will be NULL.
    NTSTATUS Audit(
        KDC_AUDIT_EVENT auditId,
        IKerbRequest*   pKerbRequest,
        SOCKADDR*       pClientAddress,
        KERBERR         kerberr,
        PULONG          pPreauthType);

    // Factory for this PA handler
    typedef TPaHandlerFactory<CPaPcAccountCreationHandler, CXMACSProvider> Factory;

    // GetGuid
    // Returns GUID that uniquely identifies this handler
    inline static const GUID& GetGuid()
    {
        /* 10f75984-828b-4b7c-b6c5-ff4115fc960f */
        const static GUID iid = { 
            0x10f75984,
            0x828b,
            0x4b7c,
            {0xb6, 0xc5, 0xff, 0x41, 0x15, 0xfc, 0x96, 0x0f}
        };

        return iid;
    }

    // QueryInterface
    // overriding IPAHandler
    // Returns an interface given the interface id.
    //  - intf : interface id (GUID)
    //  - ppv : pointer to interface corresponding to interface id
    // Returns:
    //  This method returns S_OK if succeeded or E_NOINTERFACE if the object doesn't 
    //  support the interface that was requested.
    virtual HRESULT __stdcall QueryInterface(REFIID intf, PVOID *ppv);

    // GetPAType
    // overriding IPAHandler
    // Returns the wrong thing part of the time.  Don't use.
    virtual ULONG GetPAType();

    // Returns the pc preauth type that was handled by Process or KRB5_PADATA_PC_ACCOUNT_CREATION if unknown.
    ULONG GetProcessedPAType();

    // Process
    // Process the pre-auth in the request. Should be called by GetPrincipal when 
    // retrieving the client's principal. The main reason why it should be called there 
    // is because this pre-auth will provide the principal's key. It also provides the 
    // means to authenticate the client.  This also handles the preauth whitelist.
    // - pikerbRequest: the request
    // Returns:
    //  KDC_ERR_NONE if succeeded.
    virtual KERBERR Process(IKerbRequest* pikerbRequest);

protected:

    // CPaPcAccountCreationHandler::DecryptPreAuth
    // Decrypt and parse encrypted portion of pre-auth data.
    //  - pencData: pointer to encrypted data
    //  - encDataLen: size in bytes of the encrypted data
    //  - pdata (out): pointer to structure to receive the decrypted and parsed pre-auth.
    //        Should be PA_PC_ACCOUNT_CREATION_ENCRYPTED_DATA or PA_PC_ACCOUNT_CREATION_ENCRYPTED_DATA2.
    //  data
    // Returns:
    //  Method returns FALSE if operation fails
    template <typename PaType>
    BOOL DecryptPreAuth(
        BYTE*   pencData,
        UINT32  encDataLen,
        OUT PaType* pdata);

    // Process the pre-auth in the request.  Contains the implementation details of Process for a V1 request
    KERBERR ProcessV1(IKerbRequest* pikerbRequest, PA_PC_ACCOUNT_CREATION_REQ *pPcRequest);

    // Process the pre-auth in the request.  Contains the implementation details of Process for a V2 request
    KERBERR ProcessV2(IKerbRequest* pikerbRequest, PA_PC_ACCOUNT_CREATION_REQ2 *pPcRequest);

    // CPaPcAccountCreationHandler::EncryptReply
    // Encrypt response blob using KERB_ETYPE_RC4_HMAC_NT and encoded it using ASN.1 DER 
    // (the pdu is KERB_ENCRYPTED_DATA_PDU).
    // - preply: pointer to reply buffer
    // - replyLength: size of the reply in bytes
    // - ppencData: pointer to a pointer to receive the allocated buffer. This buffer 
    // must be released later using IKdcCore::KdcFreeData using the 
    // KERB_ENCRYPTED_DATA_PDU.
    // - pencDataLength: size of the data returned in ppencData
    // Remarks:
    //  Don't forget to release the buffer returned in ppencData using 
    //  IKdcCore::KdcFreeData(KERB_ENCRYPTED_DATA_PDU).
    KERBERR EncryptReply(
        BYTE*       preply,
        UINT32      replyLength,
        OUT PVOID*  ppencData,
        OUT UINT32* pencDataLength);

    // CPaPcAccountCreationHandler::GamertagFromMachineId
    // Format a PC "gamertag" given a machine-id.
    //  - machineId: machine-id of the PC
    //  - pGamertag (OUT): receives PC gamertag
    // Returns:
    //  TRUE if succeeded, FALSE if failed (usually because pGamertag's capacity is not 
    //  large enough)
    // Remarks:
    //  Xbox consoles use their serial number as their gamertag, Xenon consoles use their 
    //  console-id. PCs have neither but it needs something to send to the ASKDC as the 
    //  client name. The decision was to use the machine-id to format a unique gamertag 
    //  using the following format:
    //    PC.<12-digit-machine-id-in-hex>
    //  E.g.
    //  If the machine-id is 0xFB00112233445566, then the gamertag would be 
    //  "PC.112233445566"
    //  This fits perfectly on the 15 characters maximum gamertag size. It's safe to 
    //  ignore the most significant WORD of the machine-id because it's always the same 
    //  for PC machine ids (0xFB00)
    BOOL GamertagFromMachineId(
        UINT64 machineId,
        CStr* pGamertag);

    // CPaPcAccountCreationHandler::CreateAccount
    // Create a machine account for the token,pcId pair if one doesn't exist already. If 
    // the account already exists, the current account is reset (a new key is generated).
    // Returns:
    //  KDC_ERR_NONE if succeeded
    //  KDC_ERR_SVC_UNAVAILABLE on weird errors
    KERBERR CreateAccount();

    // CPaPcAccountCreationHandler::ResetAccount
    // Reset the PC machine account (generate a new machine key)
    // Returns:
    //  KDC_ERR_NONE if succeeded
    //  KDC_ERR_SVC_UNAVAILABLE on weird errors
    KERBERR ResetAccount();

    // CPaPcAccountCreationHandler::GenerateSponsorTokenHash
    // Generate the hash of the sponsor token stored in _sponsorToken
    void GenerateSponsorTokenHash();

    // CPaPcAccountCreationHandler::GenerateUserPUIDHash
    // Generate the hash of the user PUID and store in _sponsorTokenHash
    void GenerateUserPUIDHash();

    // CPaPcAccountCreationHandler::ActivateTitle
    // Records usage of voucher and activates title for machine & user
    // Inputs:
    //  _userXuid
    //  _machineId
    //  _titleId
    //  _sponsorTokenHash
    // Returns:
    //  KDC_ERR_NONE if succeeded
    //  KDC_ERR_SVC_UNAVAILABLE on weird errors
    KERBERR ActivateTitle();

    // CPaPcAccountCreationHandler::RecordTitleIdActivation
    // Helper function to activate the title in uodb. Does not use _titleId. Do not call 
    // directly.
    KERBERR RecordTitleIdActivation(UINT32 titleIdToActivate);

    //
    CXMACSProvider*     _pxmacs;                        // xmacs provider
    IKerbRequest*       _pkerbRequest;                  // current request
    DWORD               _status;                        // request status (see STATUS constants defined above)
    CXmacsDb            _xmacsDb;                       // handles database operations

    // request information
    BYTE                _principalKey[XKDC_KEYSIZE];    // client key derived from pre-auth
    KERB_ENCRYPTION_KEY _kerbPrincipalKey;              // same key, packaged in KERB_ENCRYPTION_KEY
    UINT64              _passportPuid;                  // passport-id, extracted from passport ticket
    PC_ID               _pcId;                          // pc-id from the pre-auth
    CHAR                _sponsorToken[XONLINE_PC_SPONSOR_TOKEN_MAX_LENGTH+1]; // token from the pre-auth
    TOKEN_HASH          _sponsorTokenHash;              // hash of _sponsorToken

    // looked up in our systems
    BOOL                _fSponsorTokenAlreadyUsed;      // Has this token beed used already?
    BOOL                _fTitleRequiresActivation;      // Does the title this token maps to require activation?
    UINT64              _userXuid;                      // Mapping of passportPuid
    UINT32              _titleId;                       // Mapping of voucher to offer to title. 0 if no mapping or > 1 mapping 

    // machine account
    CTinyStr            _gamertag;                      // PC gamertag (see GamertagFromMachineId for more details)
    UINT64              _machineId;                     // PC machine-Id
    BYTE                _machineKey[XONLINE_KEY_LENGTH];// PC machine key
    UINT                _consoleTypeFlags;              // PC Machine Type (0 == normal or PC_MACHINE_TYPE_LIMITED)
};

