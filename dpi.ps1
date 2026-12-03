param([int]$ProcId)

Add-Type -TypeDefinition @'
using System;
using System.Text;
using System.Collections.Generic;
using System.Runtime.InteropServices;

public static class DpiProbe
{
    public delegate bool EP(IntPtr h, IntPtr p);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EP cb, IntPtr p);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowTextW(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll")] public static extern int GetDpiForSystem();
    [DllImport("user32.dll")] public static extern int GetDpiForWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetThreadDpiAwarenessContext();
    [DllImport("user32.dll")] public static extern int GetAwarenessFromDpiAwarenessContext(IntPtr c);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L,T,R,B; }

    public static string Report(uint pid)
    {
        var sb = new StringBuilder();
        sb.AppendFormat("dpi(system)={0} metrics={1}x{2} virtual={3}x{4} aware={5}\n",
            GetDpiForSystem(), GetSystemMetrics(0), GetSystemMetrics(1),
            GetSystemMetrics(78), GetSystemMetrics(79),
            GetAwarenessFromDpiAwarenessContext(GetThreadDpiAwarenessContext()));

        EnumWindows(delegate (IntPtr h, IntPtr p) {
            uint o; GetWindowThreadProcessId(h, out o);
            if (o != pid) return true;
            var t = new StringBuilder(128); GetWindowTextW(h, t, 128);
            RECT r; GetWindowRect(h, out r);
            if (r.R - r.L > 200)
                sb.AppendFormat("0x{0:X} '{1}' rect=({2},{3})->({4},{5}) dpi={6}\n",
                    h.ToInt64(), t, r.L, r.T, r.R, r.B, GetDpiForWindow(h));
            return true;
        }, IntPtr.Zero);
        return sb.ToString();
    }
}
'@

$pid0 = $ProcId
Write-Host "before:"
Write-Host ([DpiProbe]::Report([uint32]$pid0))
Write-Host ("SetProcessDPIAware -> " + [DpiProbe]::SetProcessDPIAware())
Write-Host "after:"
Write-Host ([DpiProbe]::Report([uint32]$pid0))
