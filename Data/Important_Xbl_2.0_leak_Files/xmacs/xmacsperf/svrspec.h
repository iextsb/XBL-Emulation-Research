#ifdef DEFINE_NAMES

WCHAR szDataMutexName[] = L"Shared Mutex for XMACSPERF Data Collection";
WCHAR szPerfInfoMutexName[] = L"XMACSPERF_INFO_MUTEX";
WCHAR szRegistryMutexName[] = L"XMACSPERF_REGISTRY_MUTEX";
WCHAR szRegistryPathToPerformanceKeys[] = L"SYSTEM\\CurrentControlSet\\Services\\XMACS\\Performance";
WCHAR szCounterDataSharedMemory[] = L"XMACSPERF PerfAPI Counter Data ShMem";
WCHAR szGlobalInfoSharedMemory[] = L"XMACSPERF PerfAPI Global Info ShMem";

#else

extern WCHAR szDataMutexName[];
extern WCHAR szPerfInfoMutexName[];
extern WCHAR szRegistryMutexName[];
extern WCHAR szRegistryPathToPerformanceKeys[];
extern WCHAR szCounterDataSharedMemory[];
extern WCHAR szGlobalInfoSharedMemory[];

#endif

#define PERF_APP_NAME "XMACSPERF"
#define WIDE_PERF_APP_NAME L"XMACSPERF"

#define MAX_PERF_OBJECTS                2
#define MAX_COUNTERS                    80
#define MAX_INSTANCES_PER_OBJECT        32

//
// Only allow a 24 character maximum on the instance name. Perfmon has trouble dealing with long
// names anyway, so if we're presented with a longer one, we truncate it. However, we attempt to
// make the truncated name unique again if possible. This value should be a multiple of 4 characters
// for perfmon not to complain.
//
#define MAX_INSTANCE_NAME               24
