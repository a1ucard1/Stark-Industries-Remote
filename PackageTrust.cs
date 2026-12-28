using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;

// Authenticode using Windows' policy provider on the same file held open for hashing.
// No dependency on a specific version of PowerShell or its security cmdlets.
internal static class PackageTrust {
    [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
    struct FileInfo {
        public uint Size;
        [MarshalAs(UnmanagedType.LPWStr)] public string Path;
        public IntPtr Handle, Subject;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct TrustData {
        public uint Size;
        public IntPtr Policy, Client;
        public uint UI, Revocation, Choice;
        public IntPtr File;
        public uint Action;
        public IntPtr State, URL;
        public uint Flags, Context;
    }

    [DllImport("wintrust.dll", ExactSpelling=true)]
    static extern int WinVerifyTrust(IntPtr window, ref Guid policy, ref TrustData data);

    internal static void Verify(string path) {
        var policy = new Guid("00AAC56B-CD44-11D0-8CC2-00C04FC295EE");
        var file = new FileInfo { Size=(uint)Marshal.SizeOf(typeof(FileInfo)), Path=Path.GetFullPath(path) };
        var data = new TrustData {
            Size=(uint)Marshal.SizeOf(typeof(TrustData)),
            UI=2, Choice=1, Action=1, Revocation=1, Flags=0x80 // silent, file, verify, chain excluding root
        };
        data.File=Marshal.AllocHGlobal((int)file.Size);
        try {
            Marshal.StructureToPtr(file,data.File,false);
            try {
                int result=WinVerifyTrust(new IntPtr(-1),ref policy,ref data);
                if(result!=0) throw new InvalidDataException("Authenticode 0x"+result.ToString("X8"));
            } finally {
                data.Action=2; // WTD_STATEACTION_CLOSE
                WinVerifyTrust(new IntPtr(-1),ref policy,ref data);
                Marshal.DestroyStructure(data.File,typeof(FileInfo));
            }
        } finally { Marshal.FreeHGlobal(data.File); }

        using (var signer=X509Certificate.CreateFromSignedFile(path)) {
            if(!signer.Subject.StartsWith("CN=Purslane, O=Purslane,",StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Unexpected publisher for RustDesk.");
        }
    }
}
