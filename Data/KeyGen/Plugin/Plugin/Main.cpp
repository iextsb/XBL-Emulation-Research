#include "stdafx.h"

void MainThread() {
	BYTE* pbPub = new BYTE[0x90];
	memset(pbPub, 0, 0x90);

	BYTE* pbPrv = new BYTE[0x1D0];
	memset(pbPrv, 0, 0x1D0);

	XECRYPT_RSAPUB_1024* RsaPub = (XECRYPT_RSAPUB_1024*)pbPub;
	XECRYPT_RSAPRV_1024* RsaPrv = (XECRYPT_RSAPRV_1024*)pbPrv;

	if (XeCryptBnQwNeRsaKeyGen(1024, 65537, (XECRYPT_RSA*)RsaPub, (XECRYPT_RSA*)RsaPrv) == TRUE) {
		DbgPrint("Generated key pair!\n");

		for (int i = 0; i < 0x90; i++) {
			DbgPrint("%02X", pbPub[i]);
		}
		DbgPrint("\n\n");

		for (int i = 0; i < 0x1D0; i++) {
			DbgPrint("%02X", pbPrv[i]);
		}
		DbgPrint("\n\n");
	}
}

BOOL APIENTRY DllMain(HANDLE hModule, DWORD dwReason, PVOID pvReserved) {
	if (dwReason == DLL_PROCESS_ATTACH) {
		if (XamLoaderGetDvdTrayState() != DVD_TRAY_STATE_OPEN) {
			ExCreateThread(0, 0, 0, 0, (LPTHREAD_START_ROUTINE)MainThread, 0, 2);

			return TRUE;
		}
	}

	((LDR_DATA_TABLE_ENTRY*)hModule)->LoadCount = 1;

	return FALSE;
}
