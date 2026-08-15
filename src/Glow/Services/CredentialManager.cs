using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Glow.Services;

public static class CredentialManager
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct CREDENTIAL
    {
        public int Flags;
        public int Type;
        public IntPtr TargetName;
        public IntPtr Comment;
        public long LastWritten;
        public int CredentialBlobSize;
        public IntPtr CredentialBlob;
        public int Persist;
        public int AttributeCount;
        public IntPtr Attributes;
        public IntPtr TargetAlias;
        public IntPtr UserName;
    }

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredRead(string target, int type, int flags, out IntPtr credential);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredWrite(ref CREDENTIAL credential, int flags);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredDelete(string target, int type, int flags);

    [DllImport("advapi32.dll")]
    private static extern void CredFree(IntPtr buffer);

    private const int TypeGeneric = 1;
    private const int PersistLocalMachine = 2;

    public static string? Read(string target)
    {
        if (!CredRead(target, TypeGeneric, 0, out var ptr)) return null;
        try
        {
            var cred = Marshal.PtrToStructure<CREDENTIAL>(ptr);
            if (cred.CredentialBlob == IntPtr.Zero || cred.CredentialBlobSize <= 0) return null;
            var bytes = new byte[cred.CredentialBlobSize];
            Marshal.Copy(cred.CredentialBlob, bytes, 0, cred.CredentialBlobSize);
            return Encoding.Unicode.GetString(bytes).TrimEnd('\0');
        }
        finally
        {
            CredFree(ptr);
        }
    }

    public static void Write(string target, string secret)
    {
        if (string.IsNullOrEmpty(secret))
        {
            Delete(target);
            return;
        }
        var bytes = Encoding.Unicode.GetBytes(secret);
        var cred = new CREDENTIAL
        {
            Type = TypeGeneric,
            TargetName = Marshal.StringToCoTaskMemUni(target),
            CredentialBlobSize = bytes.Length,
            CredentialBlob = Marshal.AllocCoTaskMem(bytes.Length),
            Persist = PersistLocalMachine
        };
        try
        {
            Marshal.Copy(bytes, 0, cred.CredentialBlob, bytes.Length);
            if (!CredWrite(ref cred, 0))
                throw new InvalidOperationException("Failed to save key to Windows Credential Store (code " + Marshal.GetLastWin32Error() + ").");
        }
        finally
        {
            Marshal.FreeCoTaskMem(cred.CredentialBlob);
            Marshal.FreeCoTaskMem(cred.TargetName);
        }
    }

    public static void Delete(string target) => CredDelete(target, TypeGeneric, 0);
}