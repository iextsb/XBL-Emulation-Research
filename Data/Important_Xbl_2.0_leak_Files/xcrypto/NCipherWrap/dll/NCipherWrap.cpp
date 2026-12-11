/*
 * NCipherWrap.cpp
 *
 * Implementation of the NCipherWrap dll functions.
 *
*/

#include "stdafx.h"

#include "NCipherWrap.h"
#include "xmgmt.h"
#include "xeventids.h"
#include <commonconfig.h>
#import "CommonConfig.tlb" raw_interfaces_only, no_smart_pointers

#define ON_NCERROR_GOTO(e, funcName) \
    do \
    { \
        error = (e); \
        if (error != NCERROR_NOERROR) \
        { \
            XomNtEvent(XEVENT_XCRYPTO_NCIPHER_ERROR, "%s failed with error %u", (funcName), error); \
            goto Error; \
        } \
    } while (FALSE) \


#define ON_ERROR_GOTO(_hr)                                                                                                                      \
    do {                                                                                                                                        \
        hr = (_hr);                                                                                                                             \
        if (FAILED(hr)) {                                                                                                                       \
            XomNtEvent(XEVENT_XCRYPTO_GENERIC_ERROR, "Settings failed in NCipherWrapper.cpp. Failure: 0x%08X File: %s Function: %s Line: %d\n", hr, __FILE__, __FUNCTION__, __LINE__); \
            goto Error;                                                                                                                         \
        }                                                                                                                                       \
    } while (FALSE)                                                                                                                             \


#define ON_NO_MEM_GOTO(_p) ON_ERROR_GOTO((_p) ? S_OK : E_OUTOFMEMORY)

//
// Wrapper class for getting settings.
// This isn't as genericly useful as I'd like it to be, so I'm leaving it here instead of 
// putting somewhere central. If I ever come up with a better helper class for this I'll 
// move it.
//
using namespace XblConfig;
class SettingWrapper
{
public:
    SettingWrapper()
        : _hr(E_FAIL)
    {
        HRESULT hr = S_OK;
        ON_ERROR_GOTO(_spiConfig.CoCreateInstance(__uuidof(ConfigInterop)));

Error:
        _hr = hr;
    }

    DWORD GetDWORDSetting(wchar_t const * const wzSettingName, DWORD default)
    {
        HRESULT hr = S_OK;
        DWORD ret = default;
        CComBSTR bstrName;
        CComBSTR bstrValue;

        ON_ERROR_GOTO(_hr);

        ON_NO_MEM_GOTO(bstrName = wzSettingName);
        ON_ERROR_GOTO(_spiConfig->GetSetting(bstrName, &bstrValue));
        ret = wcstoul(bstrValue, NULL, 0);

Error:
        return ret;
    }

private:
    CComPtr<IConfig> _spiConfig;
    HRESULT _hr;
};

static SettingWrapper s_settingWrapper;
static wchar_t const * const s_xcrypto_DoRealPakTest = L"xcrypto_DoRealPakTest";

//
// Wrapper for NCipher initialization. Declare one of these and it will
// keep the ncipher device "initted" until it goes out of scope.
//
class NCipherInitHandler
{
public:
    NCipherInitHandler()
        : error(NCERROR_UNEXPECTED)
    {
        if (s_settingWrapper.GetDWORDSetting(s_xcrypto_DoRealPakTest, 0))
        {
            ON_NCERROR_GOTO(NcInit(), "NcInit");
        }

Error:
        ;
    }

    NCERROR InitError()
    {
        return error;
    }

    ~NCipherInitHandler()
    {
        if (error != NCERROR_NOERROR)
        {
            NcTerm();
        }
    }

private:
    NCERROR error;
};

static NCipherInitHandler s_initHandler;


NCERROR NCW_EncryptBlobWithKey(
    char const * const szKeyApp,
    char const * const szKeyName,
    NCKEY_TYPE const keyType,
    NCENCRYPT_TYPE const encryptType,
    BYTE const * const pbPlainText,
    DWORD const cbPlainText,
    BYTE * const pbCipherText,
    DWORD * const pcbCipherText,
    DWORD const cbCipherTextBuffer)
{
    NCERROR error = NCERROR_NOERROR;
    HNCKEY hKey = 0;

    // Do nothing if we aren't going to do a real pak test. I'm checking this here as well  
    // as in the managed code so we test the "end-to-end" flow even if we don't use 
    // nCipher.
    if (!s_settingWrapper.GetDWORDSetting(s_xcrypto_DoRealPakTest, 0))
    {
        memset(pbCipherText, 0, cbCipherTextBuffer);
        *pcbCipherText = cbCipherTextBuffer;
        goto Error;
    }

    ON_NCERROR_GOTO(s_initHandler.InitError(), "s_initHandler.InitError");

    ON_NCERROR_GOTO(NcOpenKey(const_cast<char*>(szKeyApp), const_cast<char*>(szKeyName), keyType, &hKey), "NcOpenKey");
    ON_NCERROR_GOTO(NcEncrypt(hKey, encryptType, const_cast<BYTE*>(pbPlainText), cbPlainText, pbCipherText, pcbCipherText, cbCipherTextBuffer), "NcEncrypt");

Error:
    if (hKey != 0)
    {
        (void)NcCloseKey(hKey);
    }

    return error;
}

