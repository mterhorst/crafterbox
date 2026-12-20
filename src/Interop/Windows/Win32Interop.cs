using Microsoft.Win32.SafeHandles;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace CrafterBox.Interop.Windows
{
    [SupportedOSPlatform("windows")]
    public static partial class Win32Interop
    {
        public static string GetProcessCommandLine(SafeProcessHandle processHandle)
        {
            IntPtr pebAddress = GetPebAddress(processHandle);
            IntPtr processParametersAddress = ReadIntPtr(processHandle, pebAddress + s_pebProcessParametersOffset);
            return ReadUnicodeString(processHandle, processParametersAddress + s_processParametersCommandLineOffset) ?? "";
        }

        private static IntPtr GetPebAddress(SafeProcessHandle processHandle)
        {
            var pbi = new ProcessBasicInformation();
            int status = NtQueryInformationProcess(processHandle, (int)ProcessInformationClass.ProcessBasicInformation, ref pbi, Marshal.SizeOf<ProcessBasicInformation>(), out _);

            if (status != 0) // 0 is NTSTATUS_SUCCESS
            {
                throw new Win32Exception(status, $"NtQueryInformationProcess failed with status: {status:X8}");
            }

            return pbi.PebBaseAddress;
        }

        private static string ReadUnicodeString(SafeProcessHandle processHandle, IntPtr unicodeStringAddress)
        {
            var commandLineStruct = ReadStructure<UnicodeString>(processHandle, unicodeStringAddress);

            if (commandLineStruct.Buffer == IntPtr.Zero || commandLineStruct.Length == 0)
            {
                return string.Empty;
            }

            byte[] buffer = new byte[commandLineStruct.Length];
            if (!ReadProcessMemory(processHandle, commandLineStruct.Buffer, buffer, buffer.Length, out int bytesRead) || bytesRead == 0)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), $"Failed to read command line buffer at {commandLineStruct.Buffer}.");
            }

            return Encoding.Unicode.GetString(buffer);
        }

        private static IntPtr ReadIntPtr(SafeProcessHandle processHandle, IntPtr address)
        {
            byte[] buffer = new byte[IntPtr.Size];
            if (!ReadProcessMemory(processHandle, address, buffer, buffer.Length, out int bytesRead) || bytesRead != IntPtr.Size)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), $"Failed to read pointer at {address}.");
            }

            return IntPtr.Size == 8 ? (IntPtr)BitConverter.ToInt64(buffer, 0) : BitConverter.ToInt32(buffer, 0);
        }

        private static T ReadStructure<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.NonPublicConstructors)] T>(SafeProcessHandle processHandle, IntPtr address) where T : struct
        {
            int size = Marshal.SizeOf<T>();
            byte[] buffer = new byte[size];

            if (!ReadProcessMemory(processHandle, address, buffer, buffer.Length, out int bytesRead) || bytesRead != size)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), $"Failed to read structure {typeof(T).Name} at {address}.");
            }

            GCHandle handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
            try
            {
                return Marshal.PtrToStructure<T>(handle.AddrOfPinnedObject());
            }
            finally
            {
                handle.Free();
            }
        }

        private static readonly int s_pebProcessParametersOffset = Environment.Is64BitProcess ? 0x20 : 0x10;
        private static readonly int s_processParametersCommandLineOffset = Environment.Is64BitProcess ? 0x70 : 0x40;
    }
}
