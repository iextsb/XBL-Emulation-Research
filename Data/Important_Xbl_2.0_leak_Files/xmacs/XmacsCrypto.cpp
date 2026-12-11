//
// Copyright (C) Microsoft
//

#include <precomp.h>
#include <cryptohelper.h>
#include "XeNcipher.h"
#include "XmacsCrypto.h"

// Config
static BOOL     g_fXmacsCryptoInitialized           = FALSE;
static BOOL     g_fXmacsCryptoUseTestKey            = FALSE;
static BOOL     g_fXmacsCryptoUseNcipher            = TRUE;

// Key details
static WCHAR    g_szXmacsCryptoCapiContainerTestXmacsKey[100] = TEST_KEY_CONTAINER_XMACS_ENCRYPT;
static CHAR     g_szXmacsCryptoNcipherApp[100] = "xbox";
static CHAR     g_szXmacsCryptoNcipherNameTestXmacsKey[100] = "masterxmacskeytest";
static CHAR     g_szXmacsCryptoNcipherNameXmacsKey[100] = "masterxmacskey";

// Keys
CXoCryptoCspPk* g_pXmacsCryptoCspTestKey     = NULL;
HNCKEY          g_hXmacsCryptoNcipherTestKey = NULL;
HNCKEY          g_hXmacsCryptoNcipherRealKey = NULL;

BOOL
NCAPI
XmacsCryptoInit(
    BOOL fUseTestKey,
    BOOL fUseNcipher
)
{
    NCERROR ncerr;
    CXoCryptoCspPk::OpenContainerStatus ocstatus;
    BOOL ret = FALSE;

    if(g_fXmacsCryptoInitialized)
        return TRUE;

    g_fXmacsCryptoUseTestKey = fUseTestKey;
    g_fXmacsCryptoUseNcipher = fUseNcipher;

    if(!g_fXmacsCryptoUseTestKey
        && !g_fXmacsCryptoUseNcipher)
    {
        XomNtEvent(XEVENT_COMMON_CONFIG_244, "XmacsCryptoInit: Xmacs is configured to not use test key but it's also configured to not use the nCipher");
        goto cleanup;
    }

    if(g_fXmacsCryptoUseTestKey)
        XomNtEvent(XEVENT_COMMON_CONFIG_245, "XmacsCryptoInit: SECURITY RISK! Xmacs is configured to use test key");

    if(!g_fXmacsCryptoUseNcipher)
        XomNtEvent(XEVENT_COMMON_CONFIG_246, "XmacsCryptoInit: SECURITY RISK! Xmacs is configured to NOT use the nCipher");

    if(g_fXmacsCryptoUseNcipher)
    {
        XomNtEvent(XEVENT_COMMON_INFO_37, "Initializing nCipher");
        ncerr = NcInit();
        if(ncerr != NCERROR_NOERROR)
        {
            XomNtEvent(XEVENT_COMMON_CONFIG_247, "NcInit failed. err = %u", ncerr);
            goto cleanup;
        }

#if XMACS_CRYPTO_USE_NCIPHER_TEST_KEY
        // nCipher, test key
        if(g_fXmacsCryptoUseTestKey)
        {
            XomNtEvent(XEVENT_COMMON_INFO_38, "Initializing nCipher's xmacs test key");
            ncerr = NcOpenKey(g_szXmacsCryptoNcipherApp,
                              g_szXmacsCryptoNcipherNameTestXmacsKey,
                              NCKEY_TYPE_PRIVATE,
                              &g_hXmacsCryptoNcipherTestKey);

            if(ncerr != NCERROR_NOERROR)
            {
                XomNtEvent(XEVENT_COMMON_CONFIG_248, "NcOpenKey failed. err = %u", err);
                goto cleanup;
            }
        }
#endif

        // nCipher, real key
        XomNtEvent(XEVENT_COMMON_INFO_39, "Initializing nCipher's xmacs key");
        ncerr = NcOpenKey(g_szXmacsCryptoNcipherApp,
                          g_szXmacsCryptoNcipherNameXmacsKey,
                          NCKEY_TYPE_PRIVATE,
                          &g_hXmacsCryptoNcipherRealKey);

        if(ncerr != NCERROR_NOERROR)
        {
            XomNtEvent(XEVENT_COMMON_CONFIG_249, "NcOpenKey failed. err = %u", ncerr);
            goto cleanup;
        }
    }
#if XMACS_CRYPTO_USE_NCIPHER_TEST_KEY
    else
#endif
    {
        if(g_fXmacsCryptoUseTestKey)
        {
            XomNtEvent(XEVENT_COMMON_INFO_40, "Initializing CAPI's xmacs test key");

            g_pXmacsCryptoCspTestKey = new CXoCryptoCspPk();
            if(!g_pXmacsCryptoCspTestKey)
            {
                XomNtEvent(XEVENT_COMMON_CODE_22, "Failed to allocate g_pXmacsCryptoCspTestKey");
                goto cleanup;
            }

            ocstatus = g_pXmacsCryptoCspTestKey->OpenContainer(
                    g_szXmacsCryptoCapiContainerTestXmacsKey,
                    MS_ENHANCED_PROV,
                    true);

            if(ocstatus != CXoCryptoCspPk::OpenContainerSuccess)
            {
                XomNtEvent(XEVENT_COMMON_CONFIG_250, "g_pXmacsCryptoCspTestKey->OpenContainer failed. ocstatus = %u", ocstatus);
                goto cleanup;
            }
        }
    }
    
    g_fXmacsCryptoInitialized = TRUE;
    ret = TRUE;

cleanup:

    if(!ret)
    {
        XmacsCryptoTerm();
    }

    return ret;
}
    
VOID
NCAPI
XmacsCryptoTerm()
{
    if(g_pXmacsCryptoCspTestKey)
    {
        delete g_pXmacsCryptoCspTestKey;
        g_pXmacsCryptoCspTestKey = NULL;
    }

    if(g_hXmacsCryptoNcipherTestKey)
    {
        NcCloseKey(g_hXmacsCryptoNcipherTestKey);
        g_hXmacsCryptoNcipherTestKey = NULL; 
    }
    
    if(g_hXmacsCryptoNcipherRealKey)
    {
        NcCloseKey(g_hXmacsCryptoNcipherRealKey);
        g_hXmacsCryptoNcipherRealKey = NULL;
    }
    
    NcTerm();
}

BOOL
NCAPI
XmacsCryptoDecryptWithXmacsKey(
    IN BYTE* pbCipherText,
    IN DWORD cbCipherText,
    OUT BYTE* pbPlainText,
    OUT DWORD* pcbPlainText,
    IN DWORD cbPlainTextBuffer
)
{
    NCERROR ncerr1 = 0, ncerr2 = 0;
    bool fCsp = false;

    if(!g_fXmacsCryptoInitialized)
    {
        XomNtEvent(XEVENT_COMMON_CODE_23, "XmacsCryptoDecryptWithXmacsKey: XmacsCrypto was not initialized");
        return FALSE;
    }

    if(g_hXmacsCryptoNcipherRealKey)
    {
        ncerr1 = NcDecrypt(g_hXmacsCryptoNcipherRealKey,
                           pbCipherText,
                           cbCipherText,
                           pbPlainText,
                           pcbPlainText,
                           cbPlainTextBuffer);

        if(ncerr1 == NCERROR_NOERROR)
        {
            return TRUE;
        }
    }
        
#if XMACS_CRYPTO_USE_NCIPHER_TEST_KEY
    if(g_hXmacsCryptoNcipherTestKey)
    {
        ncerr2 = NcDecrypt(g_hXmacsCryptoNcipherTestKey,
                           pbCipherText,
                           cbCipherText,
                           pbPlainText,
                           pcbPlainText,
                           cbPlainTextBuffer);
        if(ncerr2 == NCERROR_NOERROR)
        {
            return TRUE;
        }
    }
#endif
    
    if(g_pXmacsCryptoCspTestKey)
    {
        if(cbPlainTextBuffer < cbCipherText)
        {
            XomNtEvent(XEVENT_COMMON_CODE_24, "XmacsCryptoDecryptWithXmacsKey: plain-text buffer is too small");
            return FALSE;
        }
        memcpy(pbPlainText, pbCipherText, cbCipherText);
        *pcbPlainText = cbPlainTextBuffer;
        fCsp = g_pXmacsCryptoCspTestKey->Decrypt(pbPlainText,
                                                 pcbPlainText);

        if(fCsp)
        {
            return TRUE;
        }
    }
    
    return FALSE;
}
