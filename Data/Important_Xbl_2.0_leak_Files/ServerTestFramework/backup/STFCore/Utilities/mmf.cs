using System;
using System.Runtime.InteropServices;

namespace MemoryMappedFile
{
    /// <summary>
    /// Summary description for Class1.
    /// </summary>
    unsafe public class MMF
    {
        #region Constants
        protected class Constants
        {
            public static void * INVALID_HANDLE_VALUE = (void *) -1;
            public const uint SDDL_REVISION_1     = 1;

            public const uint LMEM_FIXED          = 0x0000;
            public const uint LMEM_MOVEABLE       = 0x0002;
            public const uint LMEM_NOCOMPACT      = 0x0010;
            public const uint LMEM_NODISCARD      = 0x0020;
            public const uint LMEM_ZEROINIT       = 0x0040;
            public const uint LMEM_MODIFY         = 0x0080;
            public const uint LMEM_DISCARDABLE    = 0x0F00;
            public const uint LMEM_VALID_FLAGS    = 0x0F72;
            public const uint LMEM_INVALID_HANDLE = 0x8000;
            public const uint LHND                = (LMEM_MOVEABLE | LMEM_ZEROINIT);
            public const uint LPTR                = (LMEM_FIXED | LMEM_ZEROINIT);

            public const uint NONZEROLHND         = (LMEM_MOVEABLE);
            public const uint NONZEROLPTR         = (LMEM_FIXED);


            public const uint PAGE_READWRITE      = 0x04;
        
            public const uint DELETE                           = 0x00010000;
            public const uint READ_CONTROL                     = 0x00020000;
            public const uint WRITE_DAC                        = 0x00040000;
            public const uint WRITE_OWNER                      = 0x00080000;
            public const uint SYNCHRONIZE                      = 0x00100000;

            public const uint STANDARD_RIGHTS_REQUIRED         = 0x000F0000;
            public const uint SECTION_QUERY       = 0x0001;
            public const uint SECTION_MAP_WRITE   = 0x0002;
            public const uint SECTION_MAP_READ    = 0x0004;
            public const uint SECTION_MAP_EXECUTE = 0x0008;
            public const uint SECTION_EXTEND_SIZE = 0x0010;
            public const uint SECTION_ALL_ACCESS = (STANDARD_RIGHTS_REQUIRED|SECTION_QUERY|
                SECTION_MAP_WRITE |      
                SECTION_MAP_READ |       
                SECTION_MAP_EXECUTE |    
                SECTION_EXTEND_SIZE);
            public const uint FILE_MAP_ALL_ACCESS = SECTION_ALL_ACCESS;
        };
        #endregion

        #region Imported System APIs
        [StructLayout(LayoutKind.Sequential)]
        private struct SECURITY_ATTRIBUTES
        {
            public uint nLength;  
            public IntPtr lpSecurityDescriptor;  
            public bool bInheritHandle;
        };

        [DllImport("kernel32.dll", EntryPoint="MapViewOfFile", SetLastError=true)]
        private static extern byte* MapViewOfFile(void* hFileMappingObject,
            uint dwDesiredAccess,
            uint dwFileOffsetHigh,
            uint dwFileOffsetLow,
            uint dwNumberOfBytesToMap);

        [DllImport("advapi32.dll", EntryPoint="ConvertStringSecurityDescriptorToSecurityDescriptorW", SetLastError=true, CharSet=CharSet.Unicode)]
        private static extern bool MakeSecurityDescriptor(string StringSecurityDescriptor,
            uint StringSDRevision,
            out IntPtr lpSecurityDescriptor,
            uint *SecurityDescriptorSize
            );

        [DllImport("kernel32.dll", EntryPoint="UnmapViewOfFile", SetLastError=true)]
        private static extern bool UnmapViewOfFile(void* lpBaseAddress);

        [DllImport("kernel32.dll", EntryPoint="CloseHandle", SetLastError=true)]
        private static extern uint CloseHandle(void* handle);

        [DllImport("kernel32.dll", EntryPoint="LocalFree", SetLastError=true)]
        private static extern void* LocalFree(void* handle);

        [DllImport("kernel32.dll", EntryPoint="LocalAlloc", SetLastError=true)]
        private static extern void* LocalAlloc(uint uFlags, uint uBytes);

        [DllImport("kernel32.dll", EntryPoint="CreateFileMappingW", SetLastError=true, CharSet=CharSet.Unicode)]
        private static extern void* CreateFileMapping(void* hFile, 
            IntPtr lpAttributes,
            uint flProtect,
            uint dwMaximumSizeHigh,
            uint dwMaximumSizeLow,
            string name);

        [DllImport("kernel32.dll", EntryPoint="OpenFileMapping", SetLastError=true, CharSet=CharSet.Unicode)]
        private static extern void* OpenFileMapping(uint dwDesiredAccess, bool bInheritHandle, string name);
        #endregion

        const string Name = "Global\\FakeSG1";
        byte	*data;
        uint    addr;
        void	*hMapFile;
        uint    _Size;
        SECURITY_ATTRIBUTES *pSA;

        string firstCallCallstack = null;

        public MMF()
        {
            addr = 0;
            data = null;
            _Size = 0;
            pSA = (SECURITY_ATTRIBUTES *) LocalAlloc(Constants.LPTR, (uint) sizeof(SECURITY_ATTRIBUTES));
            pSA->bInheritHandle = false;
            pSA->lpSecurityDescriptor = IntPtr.Zero;
            pSA->nLength = 0;
        }

        // [lifted from ms-help://MS.VSCC.2003/MS.MSDNQTR.2003FEB.1033/security/security/creating_a_dacl.htm]
        // CreateMyDACL.
        //    Create a security descriptor that contains the DACL you want.
        //    This function uses SDDL to make Deny and Allow ACEs.
        //
        // Parameter:
        //    SECURITY_ATTRIBUTES * pSA
        //    Pointer to a SECURITY_ATTRIBUTES structure. It is the caller's
        //    responsibility to properly initialize the structure and to free 
        //    the structure's lpSecurityDescriptor member when the caller has
        //    finished using it. To free the structure's lpSecurityDescriptor 
        //    member, call the LocalFree function.
        // 
        // Return value:
        //    FALSE if the address to the structure is NULL. 
        //    Otherwise, this function returns the value from the
        //    ConvertStringSecurityDescriptorToSecurityDescriptor function.
        void CreateMyDACL()
        {
            // Define the SDDL for the DACL. This example sets 
            // the following access:
            //     Built-in guests are denied all access.
            //     Anonymous logon is denied all access.
            //     Authenticated users are allowed read/write/execute access.
            //     Administrators are allowed full control.
            // Modify these values as needed to generate the proper
            // DACL for your application. 
            /*
            System.Security.Principal.WindowsIdentity wi = System.Security.Principal.WindowsIdentity.GetCurrent();
            if(wi != null)
                throw new Exception(wi.Name + " " + wi.IsAnonymous + " " + wi.IsAuthenticated + " " + wi.IsGuest + " " + wi.IsSystem);
            */
            string szSD = "D:AR" +       // Discretionary ACL with auto inherit req
               // "(D;OICI;GA;;;BG)" +     // Deny access to built-in guests
                //TEXT("(D;OICI;GA;;;AN)")     // Deny access to anonymous logon
                //"(A;OICI;GRGWGX;;;AU)" +  // Allow read/write/execute to authenticated users
                //"(A;OICI;GA;;;BA)" +    // Allow full control to administrators
                //"(A;OICI;GA;;;SU)" +    // Allow full control to service logon users
                "(A;OICI;GA;;;WD)" +    // Allow full control to everyone
                "(A;OICI;GA;;;SY)";    // Allow full control to local system 

            if (!MakeSecurityDescriptor(
                szSD,
                Constants.SDDL_REVISION_1,
                out pSA->lpSecurityDescriptor,
                null))
                throw ExceptLastError(string.Format("ConvertStringSecurityDescriptorToSecurityDescriptor failed.\nSDDL:\n{0}\n", szSD));
        }

        Exception ExceptLastError(string message)
        {
            return new Exception(string.Format("{0}  Last error was: {1}", message, Convert.ToString(System.Runtime.InteropServices.Marshal.GetLastWin32Error())));
        }


        public void Create(uint size)
        {
            if(hMapFile == null)
            {
                firstCallCallstack=new System.Diagnostics.StackFrame().ToString();

                _Size=size;

                pSA->nLength = (uint) sizeof(SECURITY_ATTRIBUTES);
                pSA->bInheritHandle = false;  

                CreateMyDACL();
                IntPtr p = (IntPtr) pSA;
                if ((hMapFile = CreateFileMapping(Constants.INVALID_HANDLE_VALUE, p, Constants.PAGE_READWRITE, 0, _Size, Name)) == null)
                    throw ExceptLastError("Could not create file mapping object.");

                Map();
            }
            else
            {
                try
                {
                    throw new Exception("Second caller callstack.");
                }
                catch(Exception e)
                {
                    string s = "An additional call to MMF.Create occurred:\n" + firstCallCallstack + "\n-\n" + e.Message + "\n"+ e.StackTrace;
                    System.Diagnostics.EventLog evt = new System.Diagnostics.EventLog("Application", ".", "MMF");
                    evt.WriteEntry(s, System.Diagnostics.EventLogEntryType.Warning);
                }

            }
        }

        void Map()
        {
            if ((data = MapViewOfFile(hMapFile, Constants.FILE_MAP_ALL_ACCESS, 0, 0, 0)) == null)
            {
                CloseHandle(hMapFile);
                hMapFile = null;
                Close();

                throw ExceptLastError("Failed to map a view of the file.");
            }
            addr = (uint) data;
        }

        public uint Size
        {
            get{return _Size;}
        }

        public byte *GetData()
        {
            return data;
        }

        public bool DoesFileExist()
        {
            hMapFile = OpenFileMapping(Constants.PAGE_READWRITE, false, Name);

            if (hMapFile == null) 
            { 
                return false;
            }
            CloseHandle(hMapFile);
            hMapFile = null;
            return true;
        }

        public void Close()
        {
            if(pSA != null)
            {
                if (pSA->lpSecurityDescriptor != IntPtr.Zero)
                {
                    // Free the memory allocated for the SECURITY_DESCRIPTOR.
                    LocalFree((void *) pSA->lpSecurityDescriptor);
                }
                LocalFree(pSA);
				pSA = null;
            }

            if (hMapFile != null)
            {
                bool res = UnmapViewOfFile(data);
                if(!res)
                    throw ExceptLastError("UnmapViewOfFile failed!!!!");
                CloseHandle(hMapFile);
                hMapFile = null;
            }
        }

        ~MMF()
        {
            Close();
        }
    }
}
