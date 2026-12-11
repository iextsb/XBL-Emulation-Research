#pragma once

extern BOOL(*SetOptValByName)(const char* Option, DWORD* Value);

extern BYTE StubSection[0x1000];
extern DWORD StubIndex;

class Tools {
public:
	static bool FileExists(const char* FilePath);
	static HRESULT CreateSymbolicLink(const char* Drive, const char* Device);
	static bool MountPath();
	static bool ReadFile(const char* FilePath, void* Buffer, DWORD Size);
	static bool WriteFile(const char* FilePath, const void* Buffer, DWORD Size);
	static BYTE CharToByte(char Char);
	static void SetLiveBlock(bool State);
	static DWORD ResolveFunction(HANDLE Module, int Ordinal);
	static DWORD ResolveFunction(const char* ModuleName, int Ordinal);
	static void PatchInJump(DWORD* Address, DWORD Destination, bool Linked);
	static bool PatchModuleImport(HANDLE Module, const char* ImportedModuleName, int Ordinal, void* Destination);
	static bool PatchModuleImport(const char* ModuleName, const char* ImportedModuleName, int Ordinal, void* Destination);
	static bool HookFunctionStart(DWORD Address, void* Destination, void* SaveStub);
	static bool HookFunctionStart(HANDLE Module, int Ordinal, void* Destination, void* SaveStub);
};
