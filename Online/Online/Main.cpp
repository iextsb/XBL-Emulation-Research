#include "stdafx.h"

void ClearMachineAccount() {
	BYTE* pbMAC = new BYTE[0x1EC];
	memset(pbMAC, 0, 0x1EC);

	XeCryptRandom(pbMAC + 0x14, 8);

	XeCryptSha(pbMAC + 0x14, 8, pbMAC + 0x1C, 0x1D0, 0, 0, pbMAC, 0x14);

	int Category = 4;

	BYTE Key[0x14];
	XeKeysHmacSha(XEKEY_CONSOLE_OBFUSCATION_KEY, pbMAC + 0x14, 8, (BYTE*)&Category, 4, 0, 0, Key, 0x14);

	XeCryptRc4(Key, 0x14, pbMAC + 0x1C, 0x1D0);

	ExSetXConfigSetting(4, 1, pbMAC, 0x1EC);

	delete[] pbMAC;
	pbMAC = 0;
}

bool Initialize() {
	if (Globals::hModule == 0 || Globals::hKernel == 0 || Globals::hXam == 0) {
		return false;
	}

	if (!Tools::MountPath()) {
		return false;
	}

	if (!InstallHooks()) {
		return false;
	}

	ClearMachineAccount();

	return true;
}

void MainThread() {
	if (!Initialize()) {
		return;
	}

	while (true) {
		if (g_SecRegs.size() > 0) {
			CSecReg* SecReg = g_SecRegs[0];

			DbgPrint("\n\n");
			for (int i = 0; i < 0x138; i++) {
				DbgPrint("%02X", SecReg->pbData[i]);
			}
			DbgPrint("\n\n");

			delete[] SecReg;
			SecReg = 0;

			g_SecRegs.erase(g_SecRegs.begin());
		}

		Sleep(100);
	}
}

int __stdcall DllMain(HANDLE hModule, DWORD dwReason, void* pvReserved) {
	if (dwReason == DLL_PROCESS_ATTACH) {
		if (XamLoaderGetDvdTrayState() != DVD_TRAY_STATE_OPEN) {
			Globals::hModule = hModule;
			Globals::hKernel = GetModuleHandle(MODULE_KERNEL);
			Globals::hXam = GetModuleHandle(MODULE_XAM);

			ExCreateThread(0, 0, 0, 0, (LPTHREAD_START_ROUTINE)MainThread, 0, 2);

			return 1;
		}
	}

	((LDR_DATA_TABLE_ENTRY*)hModule)->LoadCount = 1;

	return 0;
}
