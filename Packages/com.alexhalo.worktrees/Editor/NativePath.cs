using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Alexhalo.Worktrees
{
    static class NativePath
    {
        const uint BackupSemantics = 0x02000000;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern SafeFileHandle CreateFileW(string path, uint access, FileShare share, IntPtr security, FileMode mode, uint flags, IntPtr template);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern int GetFinalPathNameByHandleW(SafeFileHandle file, [Out] char[] path, int size, int flags);

        public static string Final(string path)
        {
            using (SafeFileHandle file = CreateFileW(path, 0, FileShare.ReadWrite | FileShare.Delete, IntPtr.Zero, FileMode.Open, BackupSemantics, IntPtr.Zero))
            {
                if (file.IsInvalid) return null;
                var buffer = new char[512];
                int length = GetFinalPathNameByHandleW(file, buffer, buffer.Length, 0);
                if (length > buffer.Length)
                {
                    buffer = new char[length];
                    length = GetFinalPathNameByHandleW(file, buffer, buffer.Length, 0);
                }
                if (length == 0 || length >= buffer.Length) return null;
                string final = new string(buffer, 0, length);
                if (final.StartsWith(@"\\?\UNC\", StringComparison.Ordinal)) return @"\\" + final.Substring(8);
                return final.StartsWith(@"\\?\", StringComparison.Ordinal) ? final.Substring(4) : final;
            }
        }
    }
}
