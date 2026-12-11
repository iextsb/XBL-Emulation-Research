//------------------------------------------------------------------
//  XMACSPreAuth.h:  The Pre auth definitions file.
//
//
//  Copyright (c) Microsoft Corporation.  All rights reserved
//------------------------------------------------------------------

#ifndef __XMACSPREAUTH_H__
#define __XMACSPREAUTH_H__

//------------------------------------------------------------------
//  Includes
//------------------------------------------------------------------
#include <xmgmt.h>

//------------------------------------------------------------------
//  Definitions
//------------------------------------------------------------------
DEFINE_KDC_GUID(IID_IPAXMACSRequest, 
    0x23489c88, 0xa14e, 0x4a25, 0xb5, 0x3b, 0x30, 0x2, 0xb2, 0x80, 0x29, 0xb4);// {23489C88-A14E-4a25-B53B-3002B28029B4}

//------------------------------------------------------------------
//  Constants
//------------------------------------------------------------------

//const BYTE DEVKIT_ONLINE_RAND_KEY[] = { 0x7B, 0x59, 0x2E, 0x4F, 0x81, 0x78,0xB4, 0xC7, 0x57, 0x88, 0x53, 0x1B,0x2E, 0x74, 0x76, 0x87 };
const   BYTE  DEVKIT_ONLINE_RAND_KEY[]          = { 0xB2, 0x74, 0xD2, 0x92, 0xFE,
                                                    0x16, 0xA0, 0x17, 0x58, 0x70,
                                                    0xDB, 0x61, 0x7B, 0x02, 0xD0,
                                                    0xAD };

const   char  c_szXboxDomainName[]              = "xbox.com\0";
const   WCHAR c_wszXboxDomainName[]             = L"xbox.com\0";

const   char  c_szXenonConsoleIdPrefix[]        = "XE.";
const   int   c_LengthFormattedXenonConsoleId   = 15;

C_ASSERT(c_LengthFormattedXenonConsoleId < XONLINE_GAMERTAG_SIZE);

//------------------------------------------------------------------
// Util
//------------------------------------------------------------------

#define BYTESWAP16(x) \
    ((((x)&0x00FF)<<8)| \
     (((x)&0xFF00)>>8))

#define BYTESWAP32(x) \
    ((((x)&0x000000FF)<<24)| \
     (((x)&0x0000FF00)<<8) | \
     (((x)&0x00FF0000)>>8) | \
     (((x)&0xFF000000)>>24)) 

#define BYTESWAP64(x) \
    ((((x)&0x00000000000000FF)<<56) | \
     (((x)&0x000000000000FF00)<<40) | \
     (((x)&0x0000000000FF0000)<<24) | \
     (((x)&0x00000000FF000000)<<8)  | \
     (((x)&0x000000FF00000000)>>8)  | \
     (((x)&0x0000FF0000000000)>>24) | \
     (((x)&0x00FF000000000000)>>40) | \
     (((x)&0xFF00000000000000)>>56))

//------------------------------------------------------------------
//  Event Definitions (Constants)
//------------------------------------------------------------------
const HRESULT S_XMACS_START                     = MAKE_HRESULT( SEVERITY_SUCCESS, FACILITY_NULL, 50600);
const HRESULT E_XMACS_STOP                      = MAKE_HRESULT( SEVERITY_ERROR,   FACILITY_NULL, 50601);
const HRESULT S_XMACS_PASSPORT_CONNECT          = MAKE_HRESULT( SEVERITY_SUCCESS, FACILITY_NULL, 50602);
const HRESULT E_XMACS_NO_PASSPORT               = MAKE_HRESULT( SEVERITY_ERROR,   FACILITY_NULL, 50603);
const HRESULT S_XMACS_GENEDB_CONNECT            = MAKE_HRESULT( SEVERITY_SUCCESS, FACILITY_NULL, 50604);
const HRESULT E_XMACS_NO_GENEDB                 = MAKE_HRESULT( SEVERITY_ERROR,   FACILITY_NULL, 50605);
const HRESULT S_XMACS_XMACSFD_CONNECT           = MAKE_HRESULT( SEVERITY_SUCCESS, FACILITY_NULL, 50606);
const HRESULT E_XMACS_NO_UODB                   = MAKE_HRESULT( SEVERITY_ERROR,   FACILITY_NULL, 50607);
const HRESULT E_XMACS_FAILED_DECRYPTION         = MAKE_HRESULT( SEVERITY_ERROR,   FACILITY_NULL, 50608);
const HRESULT E_XMACS_NO_NCIPHER                = MAKE_HRESULT( SEVERITY_ERROR,   FACILITY_NULL, 50609);

const HRESULT W_XMACS_UNKNOWN_PRINCIPAL         = MAKE_HRESULT( SEVERITY_ERROR,   FACILITY_NULL, 50610);

const HRESULT W_XMACS_MACHINE_NOT_IN_DB         = MAKE_HRESULT( SEVERITY_ERROR,   FACILITY_NULL, 50611);
const HRESULT W_XMACS_MACHINE_IS_BLOCKED        = MAKE_HRESULT( SEVERITY_ERROR,   FACILITY_NULL, 50612);
const HRESULT W_XMACS_INVALID_INPUT             = MAKE_HRESULT( SEVERITY_ERROR,   FACILITY_NULL, 50613);
const HRESULT W_XMACS_DOS_MAXIMUM               = MAKE_HRESULT( SEVERITY_ERROR,   FACILITY_NULL, 50614);
const HRESULT W_MACHINE_NO_LONGER_IN_SERVICE    = MAKE_HRESULT( SEVERITY_ERROR,   FACILITY_NULL, 50615);
const HRESULT E_XMACS_TO_MANY_REQUEST           = MAKE_HRESULT( SEVERITY_ERROR,   FACILITY_NULL, 50616);
const HRESULT E_XMACS_PUID_THREAD_UNEXPECTED_TERMINATION = MAKE_HRESULT( SEVERITY_ERROR,   FACILITY_NULL, 50617);
const HRESULT S_XMACS_PUID_THREAD_WAKEUP        = MAKE_HRESULT( SEVERITY_SUCCESS,   FACILITY_NULL, 50618);


//------------------------------------------------------------------
//  Definitions
//------------------------------------------------------------------

// place holders for 64 bits of request status QWORD
#define REQSTAT_XBOX1_DECOMMISSION              (1ULL << 40)   // 0x00000100 00000000
#define REQSTAT_TEMPORARILY_BANNED              (1ULL << 39)   // 0x00000080 00000000
#define REQSTAT_VERIFIED_PRE_AUTH_LIST          (1ULL << 38)   // 0x00000040 00000000
#define REQSTAT_VALID_XENON_MAC_PRE_AUTH_OLD    (1ULL << 37)   // 0x00000020 00000000
#define REQSTAT_VALID_XENON_MAC_PRE_AUTH        (1ULL << 36)   // 0x00000010 00000000
#define REQSTAT_VALID_CERTIFICATE_SIGNATURE     (1ULL << 35)   // 0x00000008 00000000
#define REQSTAT_VALID_CERTIFICATE_CONSOLE_TYPE  (1ULL << 34)   // 0x00000004 00000000
#define REQSTAT_VALID_CERTIFICATE_CONSOLE_ID    (1ULL << 33)   // 0x00000002 00000000
#define REQSTAT_VALID_CONSOLE_ID                (1ULL << 32)   // 0x00000001 00000000
#define REQSTAT_INVALIDSTATE                    (1ULL << 31)   // 0x00000000 80000000
#define REQSTAT_DEPENDENCY_CONNECTION_FAILURE   (1ULL << 30)   // 0x00000000 40000000
#define REQSTAT_DEVKIT                          (1ULL << 29)   // 0x00000000 20000000
#define REQSTAT_SUCCESSFUL_MAC                  (1ULL << 28)   // 0x00000000 10000000
#define REQSTAT_NEW_PUID                        (1ULL << 27)   // 0x00000000 08000000
#define REQSTAT_MACHINE_BANNED                  (1ULL << 26)   // 0x00000000 04000000
#define REQSTAT_RESETTING_MACHINE_ACCOUNT       (1ULL << 25)   // 0x00000000 02000000
#define REQSTAT_CREATING_MACHINE_ACCOUNT        (1ULL << 24)   // 0x00000000 01000000
#define REQSTAT_CONSTRUCT_SPECIAL_NAME          (1ULL << 23)   // 0x00000000 00800000
#define REQSTAT_SET_SEQUENCE_NUMBER             (1ULL << 22)   // 0x00000000 00400000
#define REQSTAT_COPY_PA_FROM_CACHE              (1ULL << 21)   // 0x00000000 00200000
#define REQSTAT_SUCCESSFULLY_CONSTRUCT_PRINC    (1ULL << 20)   // 0x00000000 00100000
#define REQSTAT_EXEC_NCIPHERLESS_PATH           (1ULL << 19)   // 0x00000000 00080000
#define REQSTAT_NCIPHER_DECRYPTED               (1ULL << 17)   // 0x00000000 00020000
#define REQSTAT_INACTIVE_MACHINE                (1ULL << 16)   // 0x00000000 00010000
#define REQSTAT_CACHE_ITEM_BUSY                 (1ULL << 13)   // 0x00000000 00002000
#define REQSTAT_COPY_PRINC_FROM_CACHE           (1ULL << 12)   // 0x00000000 00001000
#define REQSTAT_CACHE_ACCESS_DENIED             (1ULL << 11)   // 0x00000000 00000800
#define REQSTAT_FOUND_IN_CACHE                  (1ULL << 10)   // 0x00000000 00000400
#define REQSTAT_PASSED_PPA                      (1ULL << 9)    // 0x00000000 00000200
#define REQSTAT_PPA_BAD_TIME_RESPOND            (1ULL << 8)    // 0x00000000 00000100
#define REQSTAT_PPA_BAD_TIME_DONT_RESPOND       (1ULL << 7)    // 0x00000000 00000080
#define REQSTAT_SPPA_MISMATCH                   (1ULL << 6)    // 0x00000000 00000040
#define REQSTAT_BLACK_BOX_ENTRY_NOT_FOUND       (1ULL << 5)    // 0x00000000 00000020
#define REQSTAT_RETRIEVE_PPA_FROM_REQUEST       (1ULL << 4)    // 0x00000000 00000010
#define REQSTAT_VALID_SERIALNUM                 (1ULL << 3)    // 0x00000000 00000008
#define REQSTAT_VALID_REALM                     (1ULL << 2)    // 0x00000000 00000004
#define REQSTAT_PREAUTH_SKEW                    (1ULL << 1)    // 0x00000000 00000002

// Consoles supported by XMACS
enum XmacsConsoleType
{
    XmacsConsoleOther = 0,
    XmacsConsoleXbox  = 1,
    XmacsConsoleXenon = 2,
};

//------------------------------------------------------------------
//  CLASS DEFINITIONS
//------------------------------------------------------------------

class CPAXboxAccountCreationHandler : public IPAHandler
{

public:
    // constructor/destructor. 
    CPAXboxAccountCreationHandler(CXMACSProvider *pXMACS);
    ~CPAXboxAccountCreationHandler();
    
    // IPAXMACSRequest imppementations.
    virtual NTSTATUS __stdcall SetDOSNode( IN PVOID pVoid );    
    virtual NTSTATUS __stdcall GetDOSNode( OUT PVOID *ppVoid );

    virtual NTSTATUS __stdcall SetSequenceNumber( IN  int nSeqNo );    
    virtual NTSTATUS __stdcall GetSequenceNumber( OUT int *pnSeqNo );

    virtual NTSTATUS __stdcall SetRequestStatus( IN  ULONGLONG qwReqStatus );    
    virtual NTSTATUS __stdcall GetRequestStatus( OUT ULONGLONG *pqwReqStatus );

    void SetConsoleType(XmacsConsoleType consoleType)
    {
        m_consoleType = consoleType;
    }

    XmacsConsoleType GetConsoleType() const
    {
        return m_consoleType;
    }

    // SetConsoleCert
    // Set the console certificate of the console that's making the request.
    void SetConsoleCert(const XE_CONSOLE_CERTIFICATE* pCert)
    {
        memcpy(&m_consoleCert, pCert, sizeof(m_consoleCert));
    }

    // SetConsoleCertHash
    // Set the console certificate hash of the console that's making the request.
    void SetConsoleCertHash(const BYTE abCertHash[])
    {
        UINT i = 0;

        memcpy(&m_abConsoleCertHash, abCertHash, A_SHA_DIGEST_LEN);

        // Generate the string representation at the same time
        for (i = 0; i < A_SHA_DIGEST_LEN; i++) 
        {
            _snwprintf( 
                &m_wszConsoleCertHash[2*i], 
                (A_SHA_DIGEST_LEN + 1 - i), 
                L"%02X", 
                m_abConsoleCertHash[i] 
                );
        }
        m_wszConsoleCertHash[2*i] = L'\0';

    }

    // SetConsoleSerialNumber
    void SetConsoleSerialNumber(const BYTE abSerialNum[])
    {
        memcpy(&m_szConsoleSerialNumber, abSerialNum, XONLINE_MAX_CONSOLE_SERIAL_NUMBER_LENGTH );
        m_szConsoleSerialNumber[XONLINE_MAX_CONSOLE_SERIAL_NUMBER_LENGTH] = '\0';
        m_bHasConsoleSerialNumber = TRUE;
    }

    //
    //  get PA datatype value
    //
    ULONG GetPAType(void)
    {
        return KRB5_PADATA_XBOX_ACCOUNT_CREATION;
    }

    virtual void __stdcall Release(void);
    
    virtual KERBERR __stdcall ReturnToClient(
        IN  IKerbRequest        *pIKerbRequest,
        OUT PKERB_PA_DATA_LIST  *ppOutPadata);

    virtual HRESULT __stdcall QueryInterface(
        IN  REFIID intf,
        OUT PVOID *ppv);

protected:
    
    virtual KERBERR AddEncryptedPreAuth(
        IN  DWORD               dwPreAuthType,
        IN  BYTE               *pBlob,
        IN  INT                 nBlobSize,
        IN  PIKerbPrincipal     pPrinc,
        IN  IKerbRequest       *pIKerbRequest,
        OUT PKERB_PA_DATA_LIST *OutputPreAuthData);

    KERBERR ReturnToClientXenon(
        IN  IKerbRequest        *pIKerbRequest,
        OUT PKERB_PA_DATA_LIST  *ppOutPadata);
    
private:

    // methods
    
    // lookup machine account information in the UODB
    HRESULT UODBMachineXenonNameLookup( 
        IN  WCHAR     *wszNickName, 
        IN  BYTE      *abConsoleCertHash,
        IN  DWORD      cbConsoleCertHash,
        OUT ULONGLONG *pqwMachinePUID,
        OUT DATE      *pdtBlockedStartDate,
        OUT DATE      *pdtBlockedEndDate,
        OUT NTSTATUS  *pdwBlockedStatus,
        OUT BOOL      *pbIsLegacy
        );

    // add and update data in the UODB
    HRESULT UODBMachineXenonUpdateName( 
        IN  WCHAR           * wszNickName, 
        IN  BYTE            * abConsoleCertHash,
        IN  DWORD             cbConsoleCertHash,
        IN  BOOL              bIsReset,
        IN  BOOL              bIsLegacy,
        IN  ULONGLONG         qwMachinePUID,
        IN  UINT              nKeyVersion, 
        IN  XOCryptoKeyStruct encKey, 
        IN  XOCryptoIVStruct  iV
        );
    HRESULT UODBMachineXenonUpdatePuid(
        IN  WCHAR                  * wszSerialNumber,
        IN  BOOL                     bIsReset,
        IN  QWORD                    qwMachinePuid,
        IN  XE_CONSOLE_CERTIFICATE * pCert,
        IN  DATE                     dtBlockedStartDate,
        IN  DATE                     dtBlockedEndDate,
        IN  NTSTATUS                 ntBlockedStatus
        );

    // attributes
    CXMACSProvider*  m_pXMACS;
    PVOID            m_pDosNode;
    int              m_nSeqNo;
    ULONGLONG        m_qwReqStatus;
    XmacsConsoleType m_consoleType;

    // Certificate of the console making the request. For the original Xbox, which 
    // doesn't have a certificate, this field will remain all zeroes. 
    XE_CONSOLE_CERTIFICATE m_consoleCert;

    // SHA-1 hash of m_consoleCert, calculated during PreAuth validation
    // of the cert.
    BYTE             m_abConsoleCertHash[A_SHA_DIGEST_LEN];

    // SHA-1 hash of m_consoleCert in printable format
    WCHAR            m_wszConsoleCertHash[(A_SHA_DIGEST_LEN*2)+1];

    // console serial number
    BOOL             m_bHasConsoleSerialNumber;
    CHAR             m_szConsoleSerialNumber[XONLINE_MAX_CONSOLE_SERIAL_NUMBER_LENGTH+1];
};

class CPAXboxAccountCreationHandlerFactory : public IPAHandlerFactory
{
public:

    CPAXboxAccountCreationHandlerFactory( CXMACSProvider *pXMACS );

    virtual ~CPAXboxAccountCreationHandlerFactory();        

    NTSTATUS __stdcall CreateInstance(
        IN  IKerbRequest    *pIKerbRequest,  //it might be helpful to pass IKerbRequest along
        OUT IPAHandler    **ppIPAHandler
        );

private:
    CXMACSProvider *m_pXMACS;
};

typedef CPAXboxAccountCreationHandler IPAXMACSRequest;

DEFINE_KDC_GUID(IID_IPaXenonMacRequest, // fd82b299-31b5-450e-b82c-a5bc7ae10f70
    0xfd82b299, 0x31b5, 0x450e, 0xb8, 0x2c, 0xa5, 0xbc, 0x7a, 0xe1, 0x0f, 0x70); 

class CPaXenonMacRequest : public IPAHandler
{
public:
    
    CPaXenonMacRequest(CXMACSProvider *pXmacs)
    {
    }
    
    ~CPaXenonMacRequest()
    {
    }
    
    ULONG GetPAType(void)
    {
        return KRB5_PADATA_XENON_MAC_REQUEST;
    }

    virtual CPaXenonMacRequest* GetPtr()
    {
        return this;
    }
    
    virtual void __stdcall Release(void)
    {
        delete this;
    }
    
//     virtual KERBERR __stdcall Check(
//         IN  IKerbRequest                *pIKerbRequest,
//         IN  PKERB_PA_DATA_LIST          pPreAuthData,
//         OUT PKERB_ENCRYPTION_KEY        pEncryptionKey,
//         OUT PKERB_PA_DATA_LIST          *ppOutPadata,
//         OUT BOOLEAN*                    pbSufficient,
//         OUT PKERB_EXT_ERROR             pExtendedError)
//     {
//
//     }
//
//     virtual KERBERR __stdcall ReturnToClient(
//         IN  IKerbRequest        *pIKerbRequest,
//         OUT PKERB_PA_DATA_LIST  *ppOutPadata)
//     {
//     }
//
//     // we support the IPaXenonMacRequest interface
//     virtual HRESULT __stdcall QueryInterface(
//         IN  REFIID intf,
//         OUT PVOID *ppv)
//     {
//     }

protected:

    CXMACSProvider  *m_pXMACS;
};

// Factory of CPaXenonMacRequest 
class CPaXenonMacRequestFactory : public IPAHandlerFactory
{
public:
    
    CPaXenonMacRequestFactory(CXMACSProvider *pXMACS)
        : m_pXMACS(pXMACS)
    {
    }
    
    virtual ~CPaXenonMacRequestFactory()
    {
    }

    NTSTATUS __stdcall CreateInstance(
        IN  IKerbRequest    *pIKerbRequest,
        OUT IPAHandler    **ppIPAHandler)
    {
        if ( m_pXMACS == NULL || ppIPAHandler == NULL || pIKerbRequest == NULL )
        {
            XOMASSERT(false);
            return STATUS_NO_MEMORY;
        }

        *ppIPAHandler = new CPaXenonMacRequest(m_pXMACS);
        if(NULL == *ppIPAHandler)
            return STATUS_NO_MEMORY;

        return STATUS_SUCCESS;
    }

private:

    CXMACSProvider *m_pXMACS;
};


#endif // __XMACSPREAUTH_H__
