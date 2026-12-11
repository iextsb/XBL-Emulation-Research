//------------------------------------------------------------------
//  XMACSProvider.h :  The interface file for the xmacs provider.
//
//  Copyright (c) Microsoft Corporation.  All rights reserved
//------------------------------------------------------------------

#ifndef __XMACSPROVIDER_H__
#define __XMACSPROVIDER_H__

#pragma once

//------------------------------------------------------------------
//  Includes
//------------------------------------------------------------------

#include <wincrypt.h>

#include "BasePrincipal.h"
#include "BaseAudit.h"
#include "DosComponent.h"

const int XMACS_EXCEPTION_LIST_MAX_SIZE = 256;

const UINT  c_nXMACS_KEY_VERSION            = 1;

//------------------------------------------------------------------
//  Types/Structures
//------------------------------------------------------------------

typedef struct _XMACS_DOS_DATA
{
    XKDC_KEY                        m_KDCKey;
    int                             m_nSequenceNumber;
    XKERB_PA_XBOX_ACCOUNT_CREATION  m_PAData;
} XMACS_DOS_DATA;

typedef struct _XMACS_DOS_KEY
{
    char                            szSerialNumber[XBOX_SERIAL_NUMBER_LEN];
    BYTE                            rawPPA1[XONLINE_PPA_HASH_SIZE];
} XMACS_DOS_KEY;

//------------------------------------------------------------------
//  Definitions
//------------------------------------------------------------------

//------------------------------------------------------------------
//  Global functions
//------------------------------------------------------------------

//------------------------------------------------------------------
//  Class Definitions
//------------------------------------------------------------------
class XOCryptoDoSBlackBox;
class CXMACSProvider;

class CPuidGenerator
{
public:

    CPuidGenerator(CXMACSProvider* pxmacs, ULONGLONG qwPuidBase) :
        _pxmacs(pxmacs),
        _qwPuidBase(qwPuidBase),
        _qwNextPuid(0),
        _dwRemainingPuids(0)
    {
        ::InitializeCriticalSection(&_cs);
    }

    ~CPuidGenerator()
    {
        ::DeleteCriticalSection(&_cs);
    }

    HRESULT GeneratePuid(OUT ULONGLONG* pqwPuid);

protected:

    CXMACSProvider*     _pxmacs;
    ULONGLONG           _qwPuidBase;
    ULONGLONG           _qwNextPuid;
    DWORD               _dwRemainingPuids;
    CRITICAL_SECTION    _cs;
};

class CXMACSProvider : 
    public CXBaseProvider, 
    public IMemAlloc 
{
public:
    CXMACSProvider(IKdcCore *pIKdcCore);
    virtual ~CXMACSProvider();

    // Finish up work synchronously because the provider is getting unloaded.
    virtual void __stdcall Unload();


    // Retrieves a principal from the store.  The implementation in this
    // class simply calls RetrievePrincipal, which will be implemented
    // by a derived class.  The derived class may override BuildPrincipal 
    // as well.
    virtual KERBERR __stdcall GetPrincipal(
                            IN  GET_PRINC_FLAGS             getprincflags,
                            IN  PKERB_INTERNAL_NAME         pkinName,
                            IN  LPCWSTR                     pcwszRealm,
                            IN  IKerbRequest                *pIKerbRequest,
                            OUT PIKerbPrincipal             *ppIPrincipal,
                            OUT PKERB_EXT_ERROR             pExtendedError,
                            OUT OPTIONAL PUNICODE_STRING    *ppustrReferredRealm);

    //
    //    Non IKdbProvider methods not exposed to core but required
    //    by the provider
    //
    virtual CDOSList *GetDOS()
    {
        return m_pDos;
    }

    // determines if given is a devkit
    BOOL IsDevKit( const char* szSerialNum );
    BOOL IsDevKitW( const WCHAR* wszSerialNum );
    
    // Puid generation
    inline HRESULT GenerateXboxPuid(OUT ULONGLONG* pqwPuid)
    {
        return m_XboxPuids.GeneratePuid(pqwPuid); 
    }

    inline HRESULT GenerateXenonPuid(OUT ULONGLONG* pqwPuid)
    {
        return m_XenonPuids.GeneratePuid(pqwPuid);
    }

    inline HRESULT GeneratePcPuid(OUT ULONGLONG* pqwPuid)
    {
        return m_PcPuids.GeneratePuid(pqwPuid);
    }

    //--------------------------------------
    // methods for determining depednancy status.
    //--------------------------------------

    XOCryptoKeyEncryptionHelper *GetCryptoHelper()
    {
        return m_pCryptKeyHlper;
    }

    virtual NTSTATUS    Initialize();
    virtual NTSTATUS    Uninitialize();
    virtual NTSTATUS    Reinitialize();

    // handler for reloading a specific setting
    virtual VALIDATE_SETTING_RESULT CALLBACK ValidateSetting(CComBSTR &SettingChange);
    virtual void CALLBACK ApplySetting(CComBSTR &SettingChange, CComBSTR &bsValueNew);

    // initialize nCipher crypto handlers.
    virtual NTSTATUS    InitializeCrypto();
    virtual NTSTATUS    AttainNCipherCryptoKeys();
    static DWORD WINAPI NCipherInitThread( LPVOID pThis );
    
    virtual BOOL        IsXMACS()
    {
      return TRUE;
    }

    void GetLimitedTokens(BSTR* pbstrTokens) { m_bstrLimitedTokens.CopyTo(pbstrTokens);}

    virtual const KDC_POLICY_VALUES* __stdcall GetKdcPolicy();    
    
    // return the encryption key version
    DWORD               GetEncryptionKeyVersion() { return m_dwEncryptionKeyVersion; }

    // return global DoS detection object
    CKdcDos* GetKdcDos() { return &m_Dos2; }

protected:

    friend CPuidGenerator;

    // Overriding CBaseAudit (which overrides IAudit)
    virtual NTSTATUS __stdcall Audit(
        IN KDC_AUDIT_EVENT      AuditId,
        IN PIKerbRequest        pIKerbRequest,
        IN PSOCKADDR            ClientAddress,
        IN PKERBERR             pExtError,
        IN PULONG               pKdcOptions,
        IN PKERB_CRYPT_LIST     EncryptionType,
        IN PULONG               pulPreauthType
    );

    // Alloc
    // Overriding IMemAlloc
    // Allocate memory. This method must be implemented by sub-classes
    virtual void* Alloc(size_t size)
    {
        return KdcAllocMemory(size);
    }
    
    // Free
    // Overriding IMemAlloc
    // Release memory. This method must be implemented by sub-classes
    virtual void  Free(void* memblock)
    {
        return KdcFreeMemory(memblock);
    }

    virtual NTSTATUS    InitializeExtensionHandlers();
    
    virtual NTSTATUS    InitializePrincipalStore();

    virtual NTSTATUS    RetrievePrincipal(
                            IN  GET_PRINC_FLAGS         flags,
                            IN  PKERB_INTERNAL_NAME     pkinName,
                            IN  LPCWSTR                 pcwszRealm,
                            IN  IKerbRequest            *pIKerbRequest,
                            OUT XKDC_PRINCIPAL          *pKdbPrinc,
                            OUT KERBERR                 *pExtendedError
                        );
    // load config settings
    virtual NTSTATUS    LoadConfig();

    NTSTATUS
    RetrievePcPrincipal(
        IN  GET_PRINC_FLAGS flags,
        IN  PKERB_INTERNAL_NAME  pkinName,
        IN  LPCWSTR pcwszRealm,
        IN  IKerbRequest *pIKerbRequest,
        OUT PXKDC_PRINCIPAL pKdcPrinc,
        OUT KERBERR* pExtendedError
    );

    NTSTATUS
    RetrievePcPrincipal2(
        IN  GET_PRINC_FLAGS flags,
        IN  PKERB_INTERNAL_NAME  pkinName,
        IN  LPCWSTR pcwszRealm,
        IN  IKerbRequest *pIKerbRequest,
        OUT PXKDC_PRINCIPAL pKdcPrinc,
        OUT KERBERR* pExtendedError
    );

    NTSTATUS
    RetrieveXboxPrincipal(
        IN  PKERB_INTERNAL_NAME  pkinName,
        IN  LPCWSTR pcwszRealm,
        IN  IKerbRequest *pIKerbRequest,
        OUT PXKDC_PRINCIPAL pKdcPrinc,
        OUT KERBERR* pExtendedError
    );
    
    NTSTATUS
    RetrieveXenonPrincipal(
        IN  PKERB_INTERNAL_NAME  pkinName,
        IN  LPCWSTR pcwszRealm,
        IN  IKerbRequest *pIKerbRequest,
        OUT PXKDC_PRINCIPAL pKdcPrinc,
        OUT KERBERR* pExtendedError
    );

    // get a new range of PUIDS
    HRESULT GetNewPuidRange(
        int nReqSize, 
        ULONGLONG qwBase, 
        OUT DWORD* pdwRemainingPuids, 
        OUT ULONGLONG* pqwNextPuid);

    // attain service keys from the UODB
    HRESULT             Attain_Service_Keys( UINT nKEKVersion, XOCryptoKeyEncryptionHelper** ppKEKHelper);

    virtual XOCryptoDoSBlackBox *GetDoSBlackBox()
    {
        return m_pDoSBB;
    }
    
    // XMACS Cache lookup.  Currently only defined for XMACS this routine takes a key
    //  and a valid buffer the specified size.  In turn it will look up the key in the 
    //  DoS table and paste as much of the response possible to the response buffer.
    virtual HRESULT DoSCacheLookup( LPCSTR szName, BYTE *pResponse, DWORD dwRespSize );

    // sets up XMACS to reload a new KEK once the reload command is issued in xmgmtc
    virtual HRESULT KEKVersionSetting( UINT nKEKversion, BYTE *pResponse, DWORD dwRespSize );

    // Implement health checks
    virtual HRESULT HealthCheck(IN DWORD dwRequestId,IN CXomControlResponseInterface *pResponseInterface);

    enum ProcessXenonMacPreAuthStatus
    {
        ProcessXenonMacPreAuthStatusSucceeded                  = 0,
        ProcessXenonMacPreAuthStatusFailedDecryptWithMasterKey = 1,
        ProcessXenonMacPreAuthStatusFailedDecryptWithXmacsKey  = 2,
        ProcessXenonMacPreAuthStatusFailed                     = 3
    };    

    bool ProcessXenonMacRequestPreAuth(
        IN IKerbRequest             *pIKerbRequest,
        IN const BYTE*              pbPreAuth,
        IN DWORD                    cbPreAuth,
        IN const BYTE*              pbCid,
        IN QWORD                    qwConsoleId,
        OUT UINT64*                 pAuthtime,
        OUT BYTE*                   pbSessionKey,
        IN BYTE                     cbSessionKey,
        IN ULONGLONG                *pqwReqStatus
        );

    bool ProcessXenonMacRequest2PreAuth(
        IN IKerbRequest             *pIKerbRequest,
        IN const BYTE*              pbPreAuth,
        IN DWORD                    cbPreAuth,
        IN const BYTE*              pbCid,
        IN QWORD                    qwConsoleId,
        OUT UINT64*                 pAuthtime,
        OUT BYTE*                   pbSessionKey,
        IN BYTE                     cbSessionKey,
        IN ULONGLONG                *pqwReqStatus
        );

    bool VerifyConsoleType(
        IKerbRequest *pIKerbRequest,
        UINT64 consoleId,
        DWORD consoleType);
    
    bool VerifyConsoleId(
        IN  const CHAR*     pszCid,
        OUT BYTE*           pbBinCid,
        IN DWORD            cbBinCid,
        OUT ULONGLONG*      pqwConsoleId
        );
    
    bool GetNameFromKerbInternalName(
        IN PKERB_INTERNAL_NAME pkinName,
        OUT LPCWSTR* ppszName
        );

    BOOL InitializeKey(
        CComBSTR keySetting, 
        CXoCryptoCspPk* pKey
        );

    // Exception List manipulation
    BOOL                CheckExceptionList(IN ULONGLONG qwConsoleId);
    BOOL                InitializeExceptionList();
    HRESULT             LoadExceptionList(CComBSTR bstrList);
    void                TerminateExceptionList();


private:
    // parameter settings.
        
    DWORD                       m_dwDisableDoS;
    DWORD                       m_dwPPAMaxEntries;
    DWORD                       m_dwClientRetryInterval;
    DWORD                       m_dwConnectTimeout;
    DWORD                       m_dwPercentageWarning;

    // the key encryption key version
    DWORD                       m_dwKeyVersion;             // key version for key encryption key
    BOOL                        m_fNeedToSetupCryptoHelper; // flag for calling the key setup proc.

    // PUID thread variables.
    CRITICAL_SECTION            m_csPUIDLock;               // PUID thread critical section

    // crypto black box object
    XOCryptoDoSBlackBox         *m_pDoSBB;

    // PUID storage variables.
    ULONGLONG                   m_qwNextPUID;               // the next available PUID from the block
    DWORD                       m_dwRemainingPUIDs;         // the nuber of PUID remaining in the block

    // Puids
    CPuidGenerator              m_XboxPuids;
    CPuidGenerator              m_XenonPuids;
    CPuidGenerator              m_PcPuids;

    // nCipher Init Thread
    BOOL                        m_bIsNCipherInit;           // flags whether nCipher connection has been initialized.
    DWORD                       m_dwNCipherInitTimeout;     // time to wait for the nCipher device.
    
    // handles of cryptography settings.
    HCRYPTPROV                  m_hProv;                    // handle to the random generator crypto provider
    HCRYPTPROV                  m_hPrvKey;                  // handle to the nCipher key
    BOOL                        m_bUseNCipher;              // flag nCipher usage.
    CDOSList                    *m_pDos;                    // pointer to the denial of service obj.    
    XOCryptoKeyEncryptionHelper *m_pCryptKeyHlper;          // crypto helper object
    DWORD                       m_dwNewKEKVersion;          // the new setting accepted if xmgmtc is called.
    char                        m_szLastPPATime[30];        // timestamp from last row of PPA data read
    CXoCryptoCspPk              m_masterSigningPublicKey;   // Master signing public key for signature verification
    CXoCryptoCspPk              m_masterSigningPublicKeyTest; // Master signing public key for signature verification *test key*
    ULONGLONG                   m_rgqwExceptionList[XMACS_EXCEPTION_LIST_MAX_SIZE]; // List of Xenon consoles exempt from environment check
    CRITICAL_SECTION            m_csExceptionList;          // protects the exception list
    DWORD                       m_cExceptionListEntries;    // Number of entries in the exception list
    DWORD                       m_dwConsoleTypeMask;        // Mask that controls which types of consoles are allowed to create a machine account 
    BOOL                        m_fAllowOldConsoleCert;     // TRUE if the old xenon console certificate format is supported (security risk)
    DWORD                       m_dwEncryptionKeyVersion;   // The current key encryption version
    CKdcDos                     m_Dos2;                     // Yet another DoS detection object. 
    CComBSTR                    m_bstrLimitedTokens;        // Tokens to determine if this is a limited machine account (List of | delimited tokens)
};

#endif //__XMACSPROVIDER_H__
