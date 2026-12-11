#include "stdafx.h"

BOOL(*SetOptValByName)(const char* Option, DWORD* Value) = 0;

BYTE StubSection[0x1000] = { 0 };
DWORD StubIndex = 0;

bool Tools::FileExists(const char* FilePath) {
	HANDLE File = CreateFile(FilePath, GENERIC_READ, 0, 0, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, 0);

	if (File == INVALID_HANDLE_VALUE) {
		if (GetLastError() != ERROR_ACCESS_DENIED) {
			return false;
		}
	}

	CloseHandle(File);
	return true;
}

HRESULT Tools::CreateSymbolicLink(const char* Drive, const char* Device) {
	if (FileExists(Drive)) {
		return S_OK;
	}

	char Link[MAX_PATH];
	sprintf_s(Link, MAX_PATH, OBJ_SYS_STRING, Drive);

	ANSI_STRING LinkName;
	ANSI_STRING DeviceName;
	RtlInitAnsiString(&LinkName, Link);
	RtlInitAnsiString(&DeviceName, Device);

	return ObCreateSymbolicLink(&LinkName, &DeviceName);
}

bool Tools::MountPath() {
	LDR_DATA_TABLE_ENTRY* Module = (LDR_DATA_TABLE_ENTRY*)Globals::hModule;

	if (Module == 0) {
		return false;
	}

	std::wstring ws;

	ws = Module->FullDllName.Buffer;
	std::string FullDllName(ws.begin(), ws.end());

	ws = Module->BaseDllName.Buffer;
	std::string BaseDllName(ws.begin(), ws.end());

	size_t i = FullDllName.find(BaseDllName);

	if (i == std::string::npos) {
		return false;
	}

	FullDllName.erase(i, FullDllName.length());

	i = BaseDllName.find(".xex");

	if (i == std::string::npos) {
		return false;
	}

	BaseDllName.erase(i, BaseDllName.length());
	BaseDllName.append(":");

	return CreateSymbolicLink(BaseDllName.c_str(), FullDllName.c_str()) == S_OK;
}

bool Tools::ReadFile(const char* FilePath, void* Buffer, DWORD Size) {
	HANDLE File = CreateFile(FilePath, GENERIC_READ, FILE_SHARE_READ, 0, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, 0);

	if (File == INVALID_HANDLE_VALUE) {
		return false;
	}

	DWORD FileSize = Size,
		ReadSize = 0;

	if (!::ReadFile(File, Buffer, FileSize, &ReadSize, 0)) {
		CloseHandle(File);
		return false;
	}

	CloseHandle(File);
	return true;
}

bool Tools::WriteFile(const char* FilePath, const void* Buffer, DWORD Size) {
	HANDLE File = CreateFile(FilePath, GENERIC_WRITE, FILE_SHARE_WRITE, 0, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, 0);

	if (File == INVALID_HANDLE_VALUE) {
		return false;
	}

	DWORD FileSize = Size,
		WriteSize = 0;

	if (!::WriteFile(File, Buffer, FileSize, &WriteSize, 0)) {
		CloseHandle(File);
		return false;
	}

	CloseHandle(File);
	return true;
}

BYTE Tools::CharToByte(char Char) {
	if (Char >= '0' && Char <= '9') {
		return Char - '0';
	}

	if (Char >= 'A' && Char <= 'F') {
		return (Char - 'A') + 10;
	}

	if (Char >= 'a' && Char <= 'f') {
		return (Char - 'a') + 10;
	}

	return Char;
}

void Tools::SetLiveBlock(bool State) {
	if (SetOptValByName == 0) {
		SetOptValByName = (BOOL(*)(const char*, DWORD*))ResolveFunction(MODULE_LAUNCH, 10);
	}

	if (SetOptValByName != 0) {
		DWORD Value = State ? 1 : 0;

		SetOptValByName("liveblock", (DWORD*)&Value);
		SetOptValByName("livestrong", (DWORD*)&Value);
	}
}

DWORD Tools::ResolveFunction(HANDLE Module, int Ordinal) {
	if (Module == 0) {
		return 0;
	}

	return (DWORD)GetProcAddress((HMODULE)Module, (LPCSTR)Ordinal);
}

DWORD Tools::ResolveFunction(const char* ModuleName, int Ordinal) {
	HMODULE Module = GetModuleHandle(ModuleName);

	if (Module == 0) {
		return 0;
	}

	return (DWORD)GetProcAddress(Module, (LPCSTR)Ordinal);
}

void Tools::PatchInJump(DWORD* Address, DWORD Destination, bool Linked) {
	if (Destination & 0x8000) {
		Address[0] = 0x3D600000 + (((Destination >> 16) & 0xFFFF) + 1);
	}
	else {
		Address[0] = 0x3D600000 + ((Destination >> 16) & 0xFFFF);
	}

	Address[1] = 0x396B0000 + (Destination & 0xFFFF);
	Address[2] = 0x7D6903A6;
	Address[3] = 0x4E800420;

	if (Linked) {
		Address[3] += 1;
	}

	doSync(Address);
}

bool Tools::PatchModuleImport(HANDLE Module, const char* ImportedModuleName, int Ordinal, void* Destination) {
	DWORD ImportAddress = ResolveFunction(GetModuleHandle(ImportedModuleName), Ordinal);

	if (ImportAddress == 0) {
		return false;
	}

	XEX_IMPORT_DESCRIPTOR* ImportDesc = (XEX_IMPORT_DESCRIPTOR*)RtlImageXexHeaderField(((LDR_DATA_TABLE_ENTRY*)Module)->XexHeaderBase, XEX_HEADER_IMPORTS);

	if (ImportDesc == 0) {
		return false;
	}

	XEX_IMPORT_TABLE* ImportTable = (XEX_IMPORT_TABLE*)((BYTE*)ImportDesc + sizeof(*ImportDesc) + ImportDesc->NameTableSize);

	for (DWORD i = 0; i < ImportDesc->ModuleCount; i++) {
		for (WORD j = 0; j < ImportTable->ImportCount; j++) {
			DWORD StubAddress = *((DWORD*)ImportTable->ImportStubAddr[j]);

			if (ImportAddress != StubAddress) {
				continue;
			}

			StubAddress = (DWORD)ImportTable->ImportStubAddr[j + 1];
			PatchInJump((DWORD*)StubAddress, (DWORD)Destination, false);

			j = ImportTable->ImportCount;
		}

		ImportTable = (XEX_IMPORT_TABLE*)((BYTE*)ImportTable + ImportTable->TableSize);
	}

	return true;
}

bool Tools::PatchModuleImport(const char* ModuleName, const char* ImportedModuleName, int Ordinal, void* Destination) {
	LDR_DATA_TABLE_ENTRY* Module = (LDR_DATA_TABLE_ENTRY*)GetModuleHandle(ModuleName);

	if (Module == 0) {
		return false;
	}

	return PatchModuleImport(Module, ImportedModuleName, Ordinal, Destination);
}

bool Tools::HookFunctionStart(DWORD Address, void* Destination, void* SaveStub) {
	if (Address == 0) {
		return false;
	}

	if (*(DWORD*)SaveStub == 0) {
		DWORD StubAddress = (DWORD)&StubSection[StubIndex];

		DWORD FunctionAddress,
			BranchAddress,
			Size = 0;

		for (int i = 0; i < 4; i++) {
			FunctionAddress = Address + (i * 4);

			BYTE b = *(BYTE*)FunctionAddress;

			if (b == 0x48 || b == 0x4B) {
				DWORD Offset = *(DWORD*)FunctionAddress;

				Offset &= 0x00FFFFFF;

				if (b != 0x48 && Offset & 0x800000) {
					Offset |= 0xFF000000;
				}

				if (Offset & 1) {
					Offset -= 1;
				}

				BranchAddress = FunctionAddress + Offset;

				bool Linked = (*(DWORD*)FunctionAddress & 1) != 0;
				PatchInJump((DWORD*)(StubAddress + Size), BranchAddress, Linked);
				Size += 0x10;

				if (!Linked) {
					PatchInJump((DWORD*)Address, (DWORD)Destination, false);
					return true;
				}
			}
			else if (*(DWORD*)FunctionAddress == 0) {
				break;
			}
			else {
				*(DWORD*)(StubAddress + Size) = *(DWORD*)FunctionAddress;
				Size += 4;
			}
		}

		DWORD JumpAddress = Address + 0x10;

		if (JumpAddress & 0x8000) {
			*(DWORD*)(StubAddress + Size) = 0x3D800000 + (((JumpAddress >> 16) & 0xFFFF) + 1);
		}
		else {
			*(DWORD*)(StubAddress + Size) = 0x3D800000 + ((JumpAddress >> 16) & 0xFFFF);
		}
		Size += 4;

		*(DWORD*)(StubAddress + Size) = 0x398C0000 + (JumpAddress & 0xFFFF);
		Size += 4;

		*(DWORD*)(StubAddress + Size) = 0x7D8903A6;
		Size += 4;

		*(DWORD*)(StubAddress + Size) = 0x4E800420;
		Size += 4;

		doSync((void*)StubAddress);

		*(DWORD*)SaveStub = StubAddress;

		StubIndex += Size;
		StubIndex += 4;
	}

	PatchInJump((DWORD*)Address, (DWORD)Destination, false);

	return true;
}

bool Tools::HookFunctionStart(HANDLE Module, int Ordinal, void* Destination, void* SaveStub) {
	if (Module == 0) {
		return false;
	}

	DWORD Address = ResolveFunction(Module, Ordinal);

	if (Address == 0) {
		return false;
	}

	return HookFunctionStart(Address, Destination, SaveStub);
}
