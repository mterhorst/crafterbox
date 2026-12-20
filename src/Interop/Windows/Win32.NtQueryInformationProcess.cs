using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

namespace CrafterBox.Interop.Windows
{
    public static partial class Win32Interop
    {
        [LibraryImport("ntdll.dll", SetLastError = true)]
        public static partial int NtQueryInformationProcess(SafeProcessHandle processHandle,
                                                            int processInformationClass,
                                                            ref ProcessBasicInformation processInformation,
                                                            int processInformationLength,
                                                            out int returnLength);
    }
}
