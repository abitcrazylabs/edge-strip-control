using System;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

// Native libraries are only loaded from the Windows System32 folder, never from the
// application folder or the current directory (prevents DLL planting).
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace EdgeStripControl.Platform.Native
{
    /// <summary>Kernel32 declarations (file handles and I/O cancellation).</summary>
    internal static partial class NativeMethods
    {
        /// <summary>GENERIC_READ access right.</summary>
        public const uint GenericRead = 0x80000000;

        /// <summary>GENERIC_WRITE access right.</summary>
        public const uint GenericWrite = 0x40000000;

        /// <summary>FILE_SHARE_READ.</summary>
        public const uint FileShareRead = 0x00000001;

        /// <summary>FILE_SHARE_WRITE.</summary>
        public const uint FileShareWrite = 0x00000002;

        /// <summary>OPEN_EXISTING creation disposition.</summary>
        public const uint OpenExisting = 3;

        /// <summary>FILE_FLAG_OVERLAPPED: asynchronous I/O completed by the system thread pool.</summary>
        public const uint FileFlagOverlapped = 0x40000000;

        /// <summary>ERROR_INSUFFICIENT_BUFFER.</summary>
        public const int ErrorInsufficientBuffer = 122;

        /// <summary>ERROR_NO_MORE_ITEMS.</summary>
        public const int ErrorNoMoreItems = 259;

        /// <summary>Opens a device.</summary>
        /// <param name="fileName">The device interface path.</param>
        /// <param name="desiredAccess">Requested access; 0 for query only.</param>
        /// <param name="shareMode">Sharing mode.</param>
        /// <param name="securityAttributes">Must be <see cref="IntPtr.Zero"/>.</param>
        /// <param name="creationDisposition">Must be <see cref="OpenExisting"/>.</param>
        /// <param name="flagsAndAttributes">Flags such as <see cref="FileFlagOverlapped"/>.</param>
        /// <param name="templateFile">Must be <see cref="IntPtr.Zero"/>.</param>
        /// <returns>The handle; check <see cref="SafeHandle.IsInvalid"/>.</returns>
        [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern SafeFileHandle CreateFile(
            string fileName,
            uint desiredAccess,
            uint shareMode,
            IntPtr securityAttributes,
            uint creationDisposition,
            uint flagsAndAttributes,
            IntPtr templateFile);

        /// <summary>Cancels all pending I/O issued by this process on the handle.</summary>
        /// <param name="file">The handle.</param>
        /// <param name="overlapped"><see cref="IntPtr.Zero"/> to cancel every request on the handle.</param>
        /// <returns><see langword="true"/> on success.</returns>
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool CancelIoEx(SafeFileHandle file, IntPtr overlapped);
    }
}
