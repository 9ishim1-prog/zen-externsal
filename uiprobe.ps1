param(
    [Parameter(Mandatory = $true)][int]$ProcId,
    [string]$Out = "C:\Users\zen\ZenExternal\ui.png"
)

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Text;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public sealed class UiWin
{
    public IntPtr Hwnd;
    public string Title;
    public string Class;
    public int X, Y, W, H;
    public bool Visible;
    public override string ToString()
    {
        return string.Format("0x{0:X} {1}x{2} at {3},{4} vis={5} [{6}] '{7}'",
            Hwnd.ToInt64(), W, H, X, Y, Visible, Class, Title);
    }
}

public static class UiProbe
{
    public delegate bool EnumProc(IntPtr h, IntPtr p);

    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr p);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowTextW(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassNameW(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] public static extern bool BitBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, uint rop);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr dc, uint flags);

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int L, T, R, B; }

    public static List<UiWin> List(uint pid)
    {
        var found = new List<UiWin>();
        EnumWindows(delegate (IntPtr h, IntPtr p)
        {
            uint owner;
            GetWindowThreadProcessId(h, out owner);
            if (owner != pid) return true;

            var t = new StringBuilder(256);
            GetWindowTextW(h, t, 256);
            var c = new StringBuilder(256);
            GetClassNameW(h, c, 256);
            RECT r;
            GetWindowRect(h, out r);

            var w = new UiWin();
            w.Hwnd = h;
            w.Title = t.ToString();
            w.Class = c.ToString();
            w.X = r.L; w.Y = r.T; w.W = r.R - r.L; w.H = r.B - r.T;
            w.Visible = IsWindowVisible(h);
            found.Add(w);
            return true;
        }, IntPtr.Zero);
        return found;
    }

    public static void Capture(IntPtr hwnd, string path)
    {
        RECT c;
        GetClientRect(hwnd, out c);
        int w = Math.Max(1, c.R - c.L);
        int h = Math.Max(1, c.B - c.T);
        var dc = GetDC(hwnd);
        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bmp))
        {
            var dest = g.GetHdc();
            if (!PrintWindow(hwnd, dest, 2))
                BitBlt(dest, 0, 0, w, h, dc, 0, 0, 0x00CC0020);
            g.ReleaseHdc(dest);
            bmp.Save(path, ImageFormat.Png);
        }
        ReleaseDC(hwnd, dc);
    }
}
'@

[UiProbe]::SetProcessDPIAware() | Out-Null
$wins = [UiProbe]::List([uint32]$ProcId)
$wins | ForEach-Object { Write-Host $_ }
$target = $wins | Where-Object { $_.Visible -and $_.W -gt 800 -and $_.W -lt 1000 -and $_.H -gt 500 -and $_.H -lt 700 -and $_.Class -like "WindowsForms*" } | Select-Object -First 1
if ($target -eq $null) { Write-Host "no form window"; exit 1 }

Write-Host ("capturing 0x{0:X} {1}x{2} -> {3}" -f $target.Hwnd.ToInt64(), $target.W, $target.H, $Out)
[UiProbe]::Capture($target.Hwnd, $Out)
