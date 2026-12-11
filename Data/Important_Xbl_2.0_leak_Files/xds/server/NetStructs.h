//-----------------------------------------------------------------------------
//  Microsoft (R) Xbox Diagnostics Server (XDS) (tm). 
//  Copyright (C) 2002. All rights reserved.
//
//  FILE: NetStructs.h
//
//  Structures for internet/ethernet packets.  NOTE:  these structures and 
//      Macros were acquired from Sg.hand XGGTest.h
//-----------------------------------------------------------------------------

#pragma once

//-----------------------------------------------------------------------------
//  Include
//-----------------------------------------------------------------------------
#include <xonlinep.h>

//-----------------------------------------------------------------------------
//  Definitions
//-----------------------------------------------------------------------------

#define FINLINE __forceinline

#define dimensionof(x)          (sizeof((x))/sizeof(*(x)))
#define BIT(n)                  (1u << (n))
#define ROUNDUP4(count)         (((count) + 3) & ~3)
#define ROUNDUP8(count)         (((count) + 7) & ~7)
#define IsListNull(_ple)        ((_ple)->Flink == NULL)

#define HTONL_(ul) \
    ((ULONG)((((ul) >> 24) & 0x000000FFL) | (((ul) >>  8) & 0x0000FF00L) | \
             (((ul) <<  8) & 0x00FF0000L) | (((ul) << 24))))

#define NTOHL_(ul) HTONL_(ul)

#define HTONS_(us) \
    ((USHORT)((((us) >> 8) & 0x00FF) | (((us) << 8) & 0xFF00)))

#define NTOHS_(us) HTONS_(us)

#define ISIEEEHDR(pb) ( NTOHS(((CEnetHdr*)pb)->_wType) <= ENET_DATA_MAXSIZE )

#define ARP_OP_REQUEST      HTONS(1)    // opcodes
#define ARP_OP_REPLY        HTONS(2)

#define ARP_HWTYPE_ENET     HTONS(1)    // hardware address spaces
#define ARP_HWTYPE_802      HTONS(6)

#define ETHERNET_HEADER_TYPE_NORMAL             0
#define ETHERNET_HEADER_TYPE_IEEE               1

/*
 * Constants and structures defined by the internet system,
 * Per RFC 790, September 1981, taken from the BSD file netinet/in.h.
 *   From winsock2.h
 */

/*
 * Protocols
 */
#define IPPROTO_IP              0               /* dummy for IP */
#define IPPROTO_ICMP            1               /* control message protocol */
#define IPPROTO_IGMP            2               /* internet group management protocol */
#define IPPROTO_GGP             3               /* gateway^2 (deprecated) */
#define IPPROTO_TCP             6               /* tcp */
#define IPPROTO_PUP             12              /* pup */
#define IPPROTO_UDP             17              /* user datagram protocol */
#define IPPROTO_IDP             22              /* xns idp */
#define IPPROTO_ND              77              /* UNOFFICIAL net disk proto */

#define IPPROTO_RAW             255             /* raw IP packet */
#define IPPROTO_MAX             256


//-----------------------------------------------------------------------------
//  Functions
//-----------------------------------------------------------------------------

FINLINE ULONG  HTONL(ULONG  ul) { return(HTONL_(ul)); }
FINLINE ULONG  NTOHL(ULONG  ul) { return(NTOHL_(ul)); }
FINLINE USHORT HTONS(USHORT us) { return(HTONS_(us)); }
FINLINE USHORT NTOHS(USHORT us) { return(NTOHS_(us)); }


//-----------------------------------------------------------------------------
//  Types/Structures
//-----------------------------------------------------------------------------

#pragma pack (push, 1)

//-----------------------------------------------------------------------------
//  Constants
//-----------------------------------------------------------------------------
const DWORD c_dwARPPacketSize               = 28;
const BYTE  c_rgVMAC[6]                     = {0x00,0x11,0x22,0x33,0x44,0x55};
const DWORD c_dwMAX_MTU_ETHERNET            = 1500;         // 1500 is max size packet

//-----------------------------------------------------------------------------
//
// CIpAddr
//
// This struct was ripped from Dinarte's very functional CIpAddr.  It is in 
// fact the same structure which comes with lots of cool helper functions.
//
// It essentially represents an IP address
//
//-----------------------------------------------------------------------------
struct CIpAddr
{
    union
    {
        BYTE        _ab[4];
        DWORD       _dw;
    };

    #define IPADDR_BROADCAST            CIpAddr(HTONL(0xFFFFFFFF))
    #define IPADDR_LOOPBACK             CIpAddr(HTONL(0x7F000001))
    #define IPADDR_CLASSA_NETMASK       CIpAddr(HTONL(0xFF000000))
    #define IPADDR_CLASSB_NETMASK       CIpAddr(HTONL(0xFFFF0000))
    #define IPADDR_CLASSC_NETMASK       CIpAddr(HTONL(0xFFFFFF00))
    #define IPADDR_CLASSD_NETMASK       CIpAddr(HTONL(0xF0000000))
    #define IPADDR_CLASSD_NETID         CIpAddr(HTONL(0xE0000000))
    #define IPADDR_LOOPBACK_NETID       CIpAddr(HTONL(0x7F000000))

    FINLINE operator DWORD () const { return(_dw); }
    FINLINE DWORD operator = (DWORD & dw) { return(_dw = dw); }
    FINLINE CIpAddr(DWORD dw) { _dw = dw; }
    FINLINE CIpAddr() {}

    FINLINE BOOL IsBroadcast() const { return(_dw == IPADDR_BROADCAST); }
    FINLINE BOOL IsMulticast() const { return(IsClassD() && !IsBroadcast()); }
    FINLINE BOOL IsLoopback() const { return((_dw & IPADDR_CLASSA_NETMASK) == IPADDR_LOOPBACK_NETID); }
    FINLINE BOOL IsClassA() const { return((_dw & HTONL(0x80000000)) == HTONL(0x00000000)); }
    FINLINE BOOL IsClassB() const { return((_dw & HTONL(0xC0000000)) == HTONL(0x80000000)); }
    FINLINE BOOL IsClassC() const { return((_dw & HTONL(0xE0000000)) == HTONL(0xC0000000)); }
    FINLINE BOOL IsClassD() const { return((_dw & HTONL(0xF0000000)) == HTONL(0xE0000000)); }
    FINLINE BOOL IsValidMask() const { DWORD dw = ~NTOHL(_dw); return((dw & (dw + 1)) == 0); }
           BOOL IsValidAddr() const;
    char * Str() const;
};


//-----------------------------------------------------------------------------
//
// CEnetAddr
//
// This represents a very robust ethernet address struct, ripped from Dinarte.
//
//-----------------------------------------------------------------------------
struct CEnetAddr
{
    BYTE _ab[6];

    FINLINE BOOL IsEqual(const CEnetAddr & ea) const { return(memcmp(_ab, ea._ab, sizeof(_ab)) == 0); }
    FINLINE BOOL IsEqual(const BYTE * pb) const { return(memcmp(_ab, pb, sizeof(_ab)) == 0); }
    FINLINE void SetBroadcast()                { *(DWORD *)&_ab[0] = 0xFFFFFFFF; *(WORD *)&_ab[4] = 0xFFFF; }
    FINLINE void SetZero()                     { *(DWORD *)&_ab[0] = 0x00000000; *(WORD *)&_ab[4] = 0x0000; }
    FINLINE BOOL IsBroadcast() const           { return(*(DWORD *)&_ab[0] == 0xFFFFFFFF && *(WORD *)&_ab[4] == 0xFFFF); }
    FINLINE BOOL IsMulticast() const           { return((_ab[0] & 1) != 0); }
    FINLINE BOOL IsZero() const                { return(*(DWORD *)&_ab[0] == 0 && *(WORD *)&_ab[4] == 0); }
    
    char * Str() const;
};

//-----------------------------------------------------------------------------
//
// CIpHdr
//
// This struct stores an IP header
//
//-----------------------------------------------------------------------------
struct CIpHdr
{
    BYTE            _bVerHdr;       // Version & header length
    BYTE            _bTos;          // Type of service
    WORD            _wLen;          // Total length including IP header
    WORD            _wId;           // Identification
    WORD            _wFragOff;      // Flags and fragment offset
    BYTE            _bTtl;          // Time to live
    BYTE            _bProtocol;     // Protocol
    WORD            _wChecksum;     // Header checksum
    CIpAddr         _ipaSrc;        // Source address
    CIpAddr         _ipaDst;        // Destination address

    FINLINE UINT    GetHdrLen()     { return((_bVerHdr & 0xF) << 2); }
};

//-----------------------------------------------------------------------------
//
// ENET_HEADER
//
// This struct stores an Ethernet header
//
//-----------------------------------------------------------------------------
#define ENET_DATA_MAXSIZE   1500
#define ENET_TYPE_IP        HTONS_(0x0800)
#define ENET_TYPE_ARP       HTONS_(0x0806)

struct CEnetHdr
{
    CEnetAddr       _eaDst;
    CEnetAddr       _eaSrc;
    WORD            _wType;
};

struct CIeeeHdr : public CEnetHdr
{
    BYTE            _bDsap;         // 0xAA
    BYTE            _bSsap;         // 0xAA
    BYTE            _bControl;      // 0x03
    BYTE            _bOrgCode[3];   // 0x00 0x00 0x00
    WORD            _wTypeIeee;

    FINLINE BOOL IsEnetFrame()   { return(*(DWORD *)&_bDsap == 0x0003AAAA && *(WORD *)&_bOrgCode[1] == 0); }
    FINLINE BOOL IsValid()       { return(NTOHS(_wType) > ENET_DATA_MAXSIZE || IsEnetFrame()); }
};

// ---------------------------------------------------------------------------------------
// CIpPort
// ---------------------------------------------------------------------------------------

struct CIpPort
{
    WORD    _w;

    FINLINE operator WORD () { return (_w); }
    FINLINE WORD operator = (WORD & w) { return(_w = w); }
    FINLINE CIpPort(WORD w) { _w = w; }
    FINLINE CIpPort() {}
};


// UDP/TCP Pseudo Header in Network Byte Order -------------------------------------------

struct CPseudoHeader
{
    CIpAddr         _ipaSrc;
    CIpAddr         _ipaDst;
    BYTE            _bZero;
    BYTE            _bProtocol;
    WORD            _wLen;
};


//-----------------------------------------------------------------------------
//
// CUdpHdr
//
// This struct stores a UDP header
//
//-----------------------------------------------------------------------------
struct CUdpHdr
{
    CIpPort         _ipportSrc;     // Source port
    CIpPort         _ipportDst;     // Destination port
    WORD            _wLen;          // Datagram length including UDP header
    WORD            _wChecksum;     // Datagram checksum
};


//-----------------------------------------------------------------------------
//
// CArpMsg 
//
// This struct stores an ARP message
//
//-----------------------------------------------------------------------------
struct CArpMsg
{
    WORD            _wHrd;      // hardware address space
    WORD            _wPro;      // protocol address space (ENET_TYPE_IP)
    BYTE            _bHln;      // hardware address length (6)
    BYTE            _bPln;      // protocol address length (4)
    WORD            _wOp;       // opcode
    CEnetAddr       _eaSender;  // sender's hardware address
    DWORD         _ipaSender; // sender's protocol address
    CEnetAddr       _eaTarget;  // target's hardware address
    DWORD         _ipaTarget; // target's protocol address
};


//-----------------------------------------------------------------------------
//
// CIcmpHdr 
//
// ICMP header structure
//
//-----------------------------------------------------------------------------
class CIcmpHdr
{
    // Definitions -----------------------------------------------------------------------

    #define ICMPTYPE_ECHO_REPLY                 0
    #define ICMPTYPE_DESTINATION_UNREACHABLE    3
    #define   ICMPCODE_NET_UNREACHABLE          0
    #define   ICMPCODE_HOST_UNREACHABLE         1
    #define   ICMPCODE_PROTOCOL_UNREACHABLE     2
    #define   ICMPCODE_PORT_UNREACHABLE         3
    #define   ICMPCODE_CANT_FRAGMENT_WITH_DF    4
    #define   ICMPCODE_SRCROUTE_FAILED          5
    #define   ICMPCODE_DEST_NET_UNKNOWN         6
    #define   ICMPCODE_DEST_HOST_UNKNOWN        7
    #define   ICMPCODE_SRC_HOST_ISOLATED        8
    #define   ICMPCODE_DEST_NET_PROHIBITED      9
    #define   ICMPCODE_DEST_HOST_PROHIBITED     10
    #define   ICMPCODE_NET_UNREACHABLE_TOS      11
    #define   ICMPCODE_HOST_UNREACHABLE_TOS     12
    #define ICMPTYPE_SOURCE_QUENCH              4
    #define ICMPTYPE_REDIRECT                   5
    #define   ICMPCODE_REDIRECT_NET             0
    #define   ICMPCODE_REDIRECT_HOST            1
    #define   ICMPCODE_REDIRECT_NET_TOS         2
    #define   ICMPCODE_REDIRECT_HOST_TOS        3
    #define ICMPTYPE_ECHO_REQUEST               8
    #define ICMPTYPE_ROUTER_ADVERTISEMENT       9
    #define ICMPTYPE_ROUTER_SOLICIATION         10
    #define ICMPTYPE_TIME_EXCEEDED              11
    #define   ICMPCODE_TTL_EXCEEDED             0
    #define   ICMPCODE_REASSEMBLY_TIMEOUT       1
    #define ICMPTYPE_PARAMETER_PROBLEM          12
    #define   ICMPCODE_PTR_INDICATES_ERROR      0
    #define   ICMPCODE_MISSING_REQD_OPTION      1
    #define ICMPTYPE_TIMESTAMP_REQUEST          13
    #define ICMPTYPE_TIMESTAMP_REPLY            14
    #define ICMPTYPE_INFORMATION_REQUEST        15
    #define ICMPTYPE_INFORMATION_REPLY          16
    #define ICMPTYPE_ADDRESSMASK_REQUEST        17
    #define ICMPTYPE_ADDRESSMASK_REPLY          18

    // Data ------------------------------------------------------------------------------

public:

    BYTE            _bType;         // One of ICMPTYPE_* above
    BYTE            _bCode;         // One of ICMPCODE_* above
    WORD            _wChecksum;     // Checksum
    DWORD           _dwData;        // Data (depends on _bType)

};


#pragma pack (pop)

