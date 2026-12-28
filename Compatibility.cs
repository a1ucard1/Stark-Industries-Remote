using System;
using System.IO;
using System.Threading;
using System.Diagnostics;
using System.ServiceProcess;

partial class Setup {
    // The AnyCPU bootstrapper runs in the OS's native CLR. Flutter no longer
    // targets Windows 7, so use the legacy x86 Sciter client on both editions.
    static readonly Version OS = Environment.OSVersion.Version;
    static readonly bool LegacyWindows = OS.Major < 10;
    static readonly bool UseX86 = NeedsX86(OS, Environment.Is64BitOperatingSystem);
    const string LegacyHash = "DCA7952826F226CDED9840240F47064ACFA851DCFAADFB7D34DB6CC46617B1D2";
    const string LegacyName = "rustdesk-1.5.5-x86-sciter.exe";

    static bool NeedsX86(Version version, bool is64Bit) {
        return !is64Bit || version.Major < 10;
    }

    static string ProgramDirectory(bool x86) {
        return Environment.GetFolderPath(x86 && Environment.Is64BitOperatingSystem ?
            Environment.SpecialFolder.ProgramFilesX86 : Environment.SpecialFolder.ProgramFiles);
    }
    static string RustDeskAt(bool x86) {
        return Path.Combine(ProgramDirectory(x86),"RustDesk","RustDesk.exe");
    }

    static bool IsSupported(Version version) {
        return version >= new Version(6,1,7601);
    }

    static void CheckWindows() {
        if(!IsSupported(OS)) throw new PlatformNotSupportedException(
            T("Windows 7 Service Pack 1 or later required.",
              "Windows 7 mit Service Pack 1 oder neuer erforderlich.",
              "Требуется Windows 7 с пакетом обновления 1 или новее."));
    }

    // The portable EXE spawns a second process. Exit code 0 alone is not
    // evidence of an installation. Wait for the registered service as well.
    static bool ClientReady() {
        if(!File.Exists(App)) return false;
        using(var service=new ServiceController("RustDesk")) {
            try { return service.Status == ServiceControllerStatus.Running; }
            catch(InvalidOperationException) { return false; }
        }
    }

    static void WaitForClient(Func<bool> ready,int timeoutMs) {
        var clock=Stopwatch.StartNew();
        while(!ready()) {
            if(clock.ElapsedMilliseconds >= timeoutMs)
                throw new System.TimeoutException(T("RustDesk service did not start. Check the Windows installation.",
                    "RustDesk-Dienst nicht gestartet. Bitte die Installation prüfen.",
                    "Служба RustDesk не запустилась. Проверьте установку."));
            Thread.Sleep(500);
        }
    }

    static void InstallVerified(string file) {
        if(UseX86) {
            Run(file,"--silent-install",240000);
        } else {
            Run(Path.Combine(Environment.SystemDirectory,"msiexec.exe"),
                "/i \""+file+"\" /qn /norestart DESKTOPSHORTCUTS=\"\"",240000);
            using(var service=new ServiceController("RustDesk")){
                if(service.Status==ServiceControllerStatus.Stopped)service.Start();
            }
        }
        WaitForClient(ClientReady,180000);
    }
}
