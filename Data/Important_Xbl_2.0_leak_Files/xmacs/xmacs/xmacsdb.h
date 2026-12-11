// --------------------------------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved
//
// XmacsDb.h
//
// Database stuff for xmacs
// --------------------------------------------------------------------------------------

#pragma once

class CXMACSProvider;

struct PC_ID
{
    BYTE id[XONLINE_PC_ID_LENGTH];
    
    void WriteToString(CStr* pstr) const
    {
        for(int i=0; i < ARRAY_SIZE(id); i++)
        {
            pstr->Format("%02X", id[i]);
        }
    }

    typedef TToString<PC_ID, 32> ToString;
};

struct TOKEN_HASH
{
    BYTE hash[20];

    void WriteToString(CStr* pstr) const
    {
        for(int i=0; i < ARRAY_SIZE(hash); i++)
        {
            pstr->Format("%02X", hash[i]);
        }
    }

    typedef TToString<TOKEN_HASH, 40> ToString;
};

class CXmacsDb
{
public:

    CXmacsDb(CXMACSProvider* pxmacs) :
        _pxmacs(pxmacs)
    {
    }

    // These should probably match what is in p_xmacs_pc_account_lookup
    enum PcAccountLookupStatus
    {
        PcAccountLookupSucceeded            = 0,
        PcAccountLookupVoucherInvalid       = 1,
        PcAccountLookupVoucherBanned        = 2,
        PcAccountLookupNotFound             = 3,
        PcAccountLookupVoucherUsageExceeded = 4,
        PcAccountLookupVoucherInUse         = 5,
        PcAccountLookupFailed               = 6,
    };

    // see uodb..t_console_types, used in t_title_versions, t_machine_title_activations, 
    // t_user_title_activations
    static const UINT   CONSOLETYPE_XBOX1                 = 0;
    static const UINT   CONSOLETYPE_XBOX360               = 2;
    static const UINT   CONSOLETYPE_PC                    = 4;

    static const UINT   LIMITED_PC_VOUCHER_USECOUNT       = 100;
    static const UINT   LIMITED_PC_VOUCHER_CONSOLETYPE    = 4;
    static const UINT   LIMITED_PC_VOUCHER_STATUS         = 0;
    static const UINT64 LIMITED_PC_VOUCHER_OFFERID        = 0x585207D10FF00002;

    HRESULT PcAccountLookup(
        const TOKEN_HASH&          tokenHash,
        const PC_ID&               pcId,
        const UINT64               userId,
        OUT PcAccountLookupStatus* pStatus,
        OUT UINT64*                pMachineId,
        OUT UINT32*                pTitleId,
        OUT BOOL*                  pTokenAlreadyUsed,
        OUT BOOL*                  pTitleRequiresActivation);

    HRESULT PcAccountCreate(
        const TOKEN_HASH&  tokenHash,
        const PC_ID&       pcId,
        UINT64             machineId,
        UINT64             passportPuid);


    HRESULT UODBMachineLookup(
        ULONGLONG qwMachinePUID, 
        FILETIME *pftBlockDate, 
        FILETIME *pftResetDate,
        BOOL     *pbIsFound);

    HRESULT UODBResetPasswordMachinePC(
        LPCSTR             szConsoleId,
        ULONGLONG          qwMachinePUID,
        UINT               nKeyVersion, 
        XOCryptoKeyStruct  encKey, 
        XOCryptoIVStruct   iV, 
        XOCryptoPPAStruct  bPPA, 
        XOCryptoSPPAStruct bSPPA
        );

    HRESULT UODBMachinePCUpdatePuid(
        LPCSTR     szConsoleId,
        QWORD      qwMachinePuid,
        const UINT dwConsoleTypeFlags
        );

    HRESULT UODBAddPUIDVoucher(
        const TOKEN_HASH&  tokenHash);

    HRESULT GetXboxUserByPassport(
        UINT64  passportUserId,
        OUT UINT64* pxboxUserId);

    HRESULT UseVoucher(
        const TOKEN_HASH& tokenHash,
        const UINT64      userId);

    HRESULT ActivateTitleForMachine(
        const UINT64 machineId,
        const UINT32 titleId,
        const UINT32 consoleTypeId);

    HRESULT ActivateTitleForUser(
        const UINT64 userId,
        const UINT32 titleId,
        const UINT32 consoleTypeId);


protected:
    CXMACSProvider*        _pxmacs;
};
