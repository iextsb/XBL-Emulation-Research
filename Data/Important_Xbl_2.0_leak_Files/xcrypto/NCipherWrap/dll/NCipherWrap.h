/*
 * NCipherWrap.h
 *
 * Declares exported functions for the NCipherWrap dll.
 *
*/

#include "XeNcipher.h"

NCERROR NCW_EncryptBlobWithKey(
    char const * szKeyApp,
    char const * szKeyName,
    NCKEY_TYPE keyType,
    BYTE const * pbPlainText,
    DWORD cbPlainText,
    BYTE * pbCipherText,
    DWORD * pcbCipherText,
    DWORD cbCipherTextBuffer);

