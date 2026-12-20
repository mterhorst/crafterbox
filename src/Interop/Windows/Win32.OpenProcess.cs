using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

namespace CrafterBox.Interop.Windows
{
    public static partial class Win32Interop
    {
        [LibraryImport("kernel32.dll", SetLastError = true)]
        public static partial SafeProcessHandle OpenProcess(ProcessAccessFlags dwDesiredAccess, [MarshalAs(UnmanagedType.Bool)] bool bInheritHandle, int dwProcessId);


        [Flags]
        public enum ProcessAccessFlags : uint
        {
            QueryInformation = 0x0400,
            VmRead = 0x0010,
        }

        public enum ProcessInformationClass
        {
            ProcessBasicInformation = 0,
        }
    }
}
