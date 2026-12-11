#include "stdafx.h"

BYTE Random4[4] = { 0x55, 0x1C, 0x2B, 0x77 };
BYTE Random8[8] = { 0xF1, 0x58, 0xC9, 0x2E, 0x95, 0x42, 0x2C, 0x66 };
BYTE Random16[0x10] = { 0x1D, 0x51, 0x34, 0x08, 0x9A, 0x03, 0xEA, 0xE8, 0x2B, 0x8A, 0x15, 0x98, 0xC9, 0x41, 0xA8, 0x7B };
BYTE Random20[0x14] = { 0x65, 0xAE, 0x04, 0x0B, 0xF3, 0x24, 0x53, 0x79, 0x3D, 0x4E, 0x66, 0x1A, 0x95, 0x2F, 0xEC, 0x38, 0xD1, 0x61, 0xE1, 0x55 };
BYTE Random96[0x60] = {
	0x1A, 0xA5, 0x87, 0xEC, 0x79, 0x0B, 0x5E, 0x2F, 0x36, 0x3D, 0xD1, 0x67,
	0x67, 0xBF, 0x9E, 0xE2, 0x4B, 0x2B, 0x2E, 0xA0, 0x53, 0xAF, 0x5E, 0x21,
	0xE3, 0x72, 0x69, 0x0C, 0x40, 0x83, 0x08, 0x94, 0x33, 0x8C, 0xE6, 0xC7,
	0x47, 0x6B, 0xFA, 0x32, 0xB8, 0x5F, 0x78, 0x90, 0x79, 0x7C, 0x58, 0x5D,
	0xDC, 0x81, 0xB3, 0x90, 0xCE, 0x5A, 0x6B, 0xD3, 0xAC, 0xCF, 0xDF, 0xF4,
	0x24, 0x3D, 0x9F, 0x73, 0xA3, 0x53, 0x6E, 0x59, 0x4E, 0x35, 0xFA, 0xCC,
	0x7E, 0x77, 0x0C, 0x01, 0x36, 0xD0, 0x39, 0x80, 0x25, 0x8C, 0x38, 0xE1,
	0x0A, 0x02, 0x71, 0x74, 0xA4, 0xA2, 0x6F, 0x77, 0x7B, 0x65, 0x3E, 0xD2
};

std::vector<XNDNS*> g_pXNDns;

void XeCryptRandomHook(BYTE* pb, DWORD cb) {
	if (cb == 4) {
		memcpy(pb, Random4, 4);
		return;
	}

	if (cb == 8) {
		memcpy(pb, Random8, 8);
		return;
	}

	if (cb == 0x10) {
		memcpy(pb, Random16, 0x10);
		return;
	}

	if (cb == 0x14) {
		memcpy(pb, Random20, 0x14);
		return;
	}

	if (cb == 0x60) {
		memcpy(pb, Random96, 0x60);
		return;
	}

	XeCryptRandom(pb, cb);
}

int (*NetDll_XNetDnsLookupStub)(XNCALLER_TYPE xnc, LPCSTR pszHost, WSAEVENT hEvent, XNDNS** ppXNDns) = 0;

int NetDll_XNetDnsLookupHook(XNCALLER_TYPE xnc, LPCSTR pszHost, WSAEVENT hEvent, XNDNS** ppXNDns) {
	XNDNS* pXNDns = new XNDNS();

	pXNDns->iStatus = 0;
	pXNDns->cina = 1;
	pXNDns->aina->S_un.S_un_b.s_b1 = 192;
	pXNDns->aina->S_un.S_un_b.s_b2 = 168;
	pXNDns->aina->S_un.S_un_b.s_b3 = 0;
	pXNDns->aina->S_un.S_un_b.s_b4 = 230;

	*ppXNDns = pXNDns;

	g_pXNDns.push_back(pXNDns);

	return  0;
}

int (*NetDll_XNetDnsReleaseStub)(XNCALLER_TYPE xnc, XNDNS* pXNDns) = 0;

int NetDll_XNetDnsReleaseHook(XNCALLER_TYPE xnc, XNDNS* pXNDns) {
	if (g_pXNDns.size() > 0) {
		for (size_t i = 0; i < g_pXNDns.size(); i++) {
			if (pXNDns == g_pXNDns[i]) {
				delete[] g_pXNDns[i];
				g_pXNDns[i] = 0;

				g_pXNDns.erase(g_pXNDns.begin());

				return 0;
			}
		}
	}

	return NetDll_XNetDnsReleaseStub(xnc, pXNDns);
}

namespace CXnIp {
	void (*SecRegSetKeyStub)(DWORD pThis, BYTE* pbSecReg, BYTE* pHmacKey, DWORD cbHmacKey, BYTE* pbDH, DWORD cbDH, DWORD r9) = 0;

	void SecRegSetKeyHook(DWORD pThis, BYTE* pbSecReg, BYTE* pHmacKey, DWORD cbHmacKey, BYTE* pbDH, DWORD cbDH, DWORD r9) {
		SecRegSetKeyStub(pThis, pbSecReg, pHmacKey, cbHmacKey, pbDH, cbDH, r9);

		CSecReg* SecReg = new CSecReg();
		SecReg->pbData = pbSecReg;
		g_SecRegs.push_back(SecReg);
	}

	void (*IpCalcIvAtSeqStub)(DWORD pThis, BYTE* pbInp, DWORD cbInp, DWORD dwSeq, BYTE* pbOut) = 0;

	void IpCalcIvAtSeqHook(DWORD pThis, BYTE* pbInp, DWORD cbInp, DWORD dwSeq, BYTE* pbOut) {
		IpCalcIvAtSeqStub(pThis, pbInp, cbInp, dwSeq, pbOut);

		DbgPrint("\n\n");
		DbgPrint("SEQ: 0x%08X\n", dwSeq);
		for (int i = 0; i < (int)cbInp; i++) {
			DbgPrint("%02X", pbInp[i]);
		}
		DbgPrint("\n");
		for (int i = 0; i < (int)cbInp; i++) {
			DbgPrint("%02X", pbOut[i]);
		}
		DbgPrint("\n\n");
	}

	void (*IpCryptStub)(DWORD pThis, BYTE* pbKey, DWORD cbKey, BYTE* pbIV, DWORD cbIV, BYTE* pbData, DWORD cbData, BOOL fEncrypt) = 0;

	void IpCryptHook(DWORD pThis, BYTE* pbKey, DWORD cbKey, BYTE* pbIV, DWORD cbIV, BYTE* pbData, DWORD cbData, BOOL fEncrypt) {
		IpCryptStub(pThis, pbKey, cbKey, pbIV, cbIV, pbData, cbData, fEncrypt);

		DbgPrint("\n\n");
		for (int i = 0; i < (int)cbKey; i++) {
			DbgPrint("%02X", pbKey[i]);
		}
		DbgPrint("\n");
		for (int i = 0; i < (int)cbIV; i++) {
			DbgPrint("%02X", pbIV[i]);
		}
		DbgPrint("\n");
		for (int i = 0; i < (int)cbData; i++) {
			DbgPrint("%02X", pbData[i]);
		}
		DbgPrint("\n\n");
	}
}

bool InstallHooks() {
	// XeCryptHmacShaVerify
	//*(QWORD*)0x81D1079C = 0x386000014E800020;

	// XkerbVerifyApReply: clientTime and clientUsec verification
	//*(WORD*)0x81B73CE4 = 0x4800;

	if (!Tools::PatchModuleImport(MODULE_XAM, MODULE_KERNEL, 394, XeCryptRandomHook)) {
		return false;
	}

	//if (!Tools::HookFunctionStart(Globals::hXam, 67, &NetDll_XNetDnsLookupHook, &NetDll_XNetDnsLookupStub)) {
		//return false;
	//}

	//if (!Tools::HookFunctionStart(Globals::hXam, 68, &NetDll_XNetDnsReleaseHook, &NetDll_XNetDnsReleaseStub)) {
		//return false;
	//}

	if (!Tools::HookFunctionStart(0x81872620, &CXnIp::SecRegSetKeyHook, &CXnIp::SecRegSetKeyStub)) {
		return false;
	}

	if (!Tools::HookFunctionStart(0x81873CB0, &CXnIp::IpCalcIvAtSeqHook, &CXnIp::IpCalcIvAtSeqStub)) {
		return false;
	}

	if (!Tools::HookFunctionStart(0x81871D78, &CXnIp::IpCryptHook, &CXnIp::IpCryptStub)) {
		return false;
	}

	return true;
}
