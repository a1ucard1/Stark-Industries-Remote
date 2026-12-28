using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly:AssemblyCompany("Stark Industries")]
[assembly:AssemblyTitle("Stark Remote")]
[assembly:AssemblyProduct("Stark Remote")]
[assembly:AssemblyVersion("2.2.2.0")]

// Runs as the signed-in user for the legacy desktop shortcut only.
// Never touch service settings, remote-session windows or configuration files.
static class Launcher {
    delegate bool WindowVisitor(IntPtr window, IntPtr data);
    [StructLayout(LayoutKind.Sequential)]
    struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] static extern bool EnumWindows(WindowVisitor visitor, IntPtr data);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr window, int command);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window, out Rect rect);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out int pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr window, StringBuilder text, int length);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr window, StringBuilder text, int length);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr window, int command);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll",SetLastError=true)] static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int w, int h, int flags);

    static readonly string Client = Path.Combine(Environment.GetFolderPath(
        Environment.Is64BitOperatingSystem ? Environment.SpecialFolder.ProgramFilesX86 :
        Environment.SpecialFolder.ProgramFiles), "RustDesk", "RustDesk.exe");

    static bool IsMain(IntPtr window) {
        const int Owner = 4;
        if (!IsWindowVisible(window) || GetWindow(window,Owner) != IntPtr.Zero) return false;
        var buffer = new StringBuilder(128);
        GetClassName(window,buffer,buffer.Capacity);
        if (buffer.ToString() != "H-SMILE-FRAME") return false;
        GetWindowText(window,buffer,buffer.Capacity);
        if (buffer.ToString() != "RustDesk") return false;
        int pid;
        if (GetWindowThreadProcessId(window,out pid)==0) return false;
        try {
            using (var app=Process.GetProcessById(pid))
                return String.Equals(app.MainModule.FileName,Client,StringComparison.OrdinalIgnoreCase);
        } catch (ArgumentException) { return false; }
          catch (InvalidOperationException) { return false; }
          catch (Win32Exception) { return false; }
    }

    static IntPtr FindMain() {
        IntPtr found=IntPtr.Zero;
        EnumWindows(delegate(IntPtr window,IntPtr data) {
            if (!IsMain(window)) return true;
            found=window;
            return false;
        },IntPtr.Zero);
        return found;
    }

    // Keep a reachable title bar on any display, including displays to the left
    // of the primary. Do not rely on the bounding box of all screens combined.
    static Rectangle Placement(Rectangle current, Rectangle[] areas, Rectangle primary) {
        var title = new Rectangle(current.X,current.Y,current.Width,32);
        foreach (var area in areas) {
            Rectangle part=Rectangle.Intersect(title,area);
            if (part.Width>=120 && part.Height>=16) return current;
        }
        int w=Math.Min(primary.Width,current.Width);
        int h=Math.Min(primary.Height,current.Height);
        return new Rectangle(primary.X+(primary.Width-w)/2,primary.Y+(primary.Height-h)/2,w,h);
    }

    static void Reveal(IntPtr window) {
        const int Restore=9, NoZOrder=4, NoActivate=16, AsyncPosition=0x4000;
        if (IsIconic(window)) {
            ShowWindowAsync(window,Restore);
            for(int i=0;i<30 && IsIconic(window);i++) Thread.Sleep(50);
        }
        Rect r;
        if (!IsMain(window) || IsIconic(window) || !GetWindowRect(window,out r)) return;
        var current=Rectangle.FromLTRB(r.Left,r.Top,r.Right,r.Bottom);
        var areas=Array.ConvertAll(Screen.AllScreens,screen=>screen.WorkingArea);
        var target=Placement(current,areas,Screen.PrimaryScreen.WorkingArea);
        if (current!=target && !SetWindowPos(window,IntPtr.Zero,target.X,target.Y,target.Width,target.Height,
                                            NoZOrder|NoActivate|AsyncPosition))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        SetForegroundWindow(window);
    }

    static void Open() {
        IntPtr window=FindMain();
        if (window==IntPtr.Zero) {
            using (Process.Start(new ProcessStartInfo(Client) {
                UseShellExecute=false, WorkingDirectory=Path.GetDirectoryName(Client)
            })) {}
            var elapsed=Stopwatch.StartNew();
            do {
                Thread.Sleep(120);
                window=FindMain();
            } while (window==IntPtr.Zero && elapsed.ElapsedMilliseconds<20000);
            if (window==IntPtr.Zero) throw new TimeoutException();
            // Sciter applies its saved position during page initialization.
            Thread.Sleep(350);
        }
        Reveal(window);
        Thread.Sleep(350);
        if (IsMain(window) && !IsIconic(window)) Reveal(window);
    }

    [STAThread] static int Main() {
        bool first;
        using (var instance=new Mutex(true,@"Local\StarkRemote.DesktopLauncher",out first)) {
            if (!first) return 0;
            try { Open(); return 0; }
            catch(Exception ex) {
                string lang=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                string message=lang=="de" ? "Das RustDesk-Fenster konnte nicht geöffnet werden." :
                    lang=="ru" ? "Не удалось открыть окно RustDesk." : "Could not open the RustDesk window.";
                MessageBox.Show(message+Environment.NewLine+ex.Message,"Stark Remote",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                return 1;
            } finally { instance.ReleaseMutex(); }
        }
    }
}
