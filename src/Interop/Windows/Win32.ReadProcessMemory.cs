using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

namespace CrafterBox.Interop.Windows
{
    public static partial class Win32Interop
    {
        [LibraryImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static partial bool ReadProcessMemory(SafeProcessHandle hProcess,
                                                     nint lpBaseAddress,
                                                     [Out] byte[] lpBuffer,
                                                     int dwSize,
                                                     out int lpNumberOfBytesRead);
    }
}
