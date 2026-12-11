#pragma once

#include <xtl.h>
#include <stdio.h>
#include <string>
#include <vector>
#include <xbdm.h>
#include <xkelib.h>

#include "Globals.h"
#include "Tools.h"
#include "Hooks.h"

#pragma pack(1)
struct CSecReg {
	BYTE* pbData;
};
#pragma pack()

extern std::vector<CSecReg*> g_SecRegs;
