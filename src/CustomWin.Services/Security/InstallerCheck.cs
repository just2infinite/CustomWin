using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
namespace CustomWin.Services.Security;

public sealed record SignatureInfo(bool Trusted, string? Publisher);

/// <summary>Verifies the Authenticode signature of a downloaded installer with Windows' own WinVerifyTrust.</summary>
public static class InstallerCheck
{
    static readonly Guid GenericVerifyV2 = new("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct WINTRUST_FILE_INFO
    {
        public uint cbStruct;
        [MarshalAs(UnmanagedType.LPWStr)] public string pcwszFilePath;
        public IntPtr hFile;
        public IntPtr pgKnownSubject;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct WINTRUST_DATA
    {
        public uint cbStruct;
        public IntPtr pPolicyCallbackData;
        public IntPtr pSIPClientData;
        public uint dwUIChoice;
        public uint fdwRevocationChecks;
        public uint dwUnionChoice;
        public IntPtr pFile;
        public uint dwStateAction;
        public IntPtr hWVTStateData;
        public IntPtr pwszURLReference;
        public uint dwProvFlags;
        public uint dwUIContext;
        public IntPtr pSignatureSettings;
    }

    [DllImport("wintrust.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    static extern int WinVerifyTrust(IntPtr hwnd, [MarshalAs(UnmanagedType.LPStruct)] Guid action, ref WINTRUST_DATA data);

    /// <summary>True only when the file has a valid, trusted signature that has not been tampered with.</summary>
    public static SignatureInfo Inspect(string path)
    {
        bool trusted = false;
        IntPtr pFile = Marshal.AllocHGlobal(Marshal.SizeOf<WINTRUST_FILE_INFO>());
        try
        {
            var fi = new WINTRUST_FILE_INFO { cbStruct = (uint)Marshal.SizeOf<WINTRUST_FILE_INFO>(), pcwszFilePath = path };
            Marshal.StructureToPtr(fi, pFile, false);
            var data = new WINTRUST_DATA
            {
                cbStruct = (uint)Marshal.SizeOf<WINTRUST_DATA>(),
                dwUIChoice = 2,                // WTD_UI_NONE
                fdwRevocationChecks = 0,       // WTD_REVOKE_NONE
                dwUnionChoice = 1,             // WTD_CHOICE_FILE
                pFile = pFile,
                dwStateAction = 1,             // WTD_STATEACTION_VERIFY
                dwProvFlags = 0x10             // WTD_REVOCATION_CHECK_NONE
            };
            trusted = WinVerifyTrust(IntPtr.Zero, GenericVerifyV2, ref data) == 0;
            data.dwStateAction = 2;            // WTD_STATEACTION_CLOSE
            WinVerifyTrust(IntPtr.Zero, GenericVerifyV2, ref data);
        }
        catch { trusted = false; }
        finally
        {
            try { Marshal.DestroyStructure<WINTRUST_FILE_INFO>(pFile); } catch { }
            Marshal.FreeHGlobal(pFile);
        }
        return new SignatureInfo(trusted, trusted ? Publisher(path) : null);
    }

    /// <summary>Display name of the signer (informational; the trust decision comes from WinVerifyTrust).</summary>
    static string? Publisher(string path)
    {
        try
        {
#pragma warning disable SYSLIB0057
            using var cert = new X509Certificate2(X509Certificate.CreateFromSignedFile(path));
#pragma warning restore SYSLIB0057
            return cert.GetNameInfo(X509NameType.SimpleName, false);
        }
        catch { return null; }
    }
}
