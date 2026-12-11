//
// Copyright (C) Microsoft
//

#pragma once

#ifndef NCAPI
#define NCAPI __stdcall
#endif

BOOL NCAPI XmacsCryptoInit(BOOL fUseTestKey, BOOL fUseNcipher);
VOID NCAPI XmacsCryptoTerm();
BOOL NCAPI XmacsCryptoDecryptWithXmacsKey( IN BYTE* pbCipherText, IN DWORD cbCipherText, OUT BYTE* pbPlainText, OUT DWORD* pcbPlainText, IN DWORD cbPlainTextBuffer );
