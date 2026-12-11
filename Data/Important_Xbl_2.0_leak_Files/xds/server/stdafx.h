// stdafx.h : include file for standard system include files,
// or project specific include files that are used frequently, but
// are changed infrequently
//

#pragma once
#ifdef UNICODE
#undef UNICODE
#endif

#ifdef _UNICODE
#undef _UNICODE
#endif

#include <stdio.h>
#include <tchar.h>
#include <stdlib.h>

#define INCL_WINSOCK_API_TYPEDEFS 1
#include <winsock2.h>
#include <wsockntp.h>
#include <Iphlpapi.h>

#include <xonlinep.h>
#include <winsock2.h>
#include <xmgmt.h>
#include <xeventids.h>

#include <xlocks.h>
#include <xalloc.h>

#import "CommonConfig.tlb" raw_interfaces_only, no_smart_pointers
#include <commonconfig.h>

#ifndef ASSERT
#define ASSERT XOMASSERT
#endif

#ifndef ARRAY_ELEMENTS
#define ARRAY_ELEMENTS(x) (sizeof(x)/sizeof(x[0]))
#endif

using namespace xlocks;
