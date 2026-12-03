param(
    [Parameter(Mandatory = $true)][int]$ProcId
)

Add-Type -AssemblyName System.Windows.Forms
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Text;
using System.Collections.Generic;
using System.Runtime.InteropServices;

public sealed class W { public IntPtr H; public string T; public int X,Y,Wd,Ht; public bool V;
  public override string ToString(){ return string.Format("0x{0:X} {1}x{2} '{3}' vis={4}", H.ToInt64(), Wd, Ht, T, V); } }

public static class A
{
    public delegate bool EP(IntPtr h, IntPtr p);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EP cb, IntPtr p);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowTextW(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassNameW(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr h);
    [DllImport("user32.dll")] public static extern bool AttachThreadInput(uint a, uint b, bool attach);
    [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();

    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L,T,R,B; }

    public static List<W> List(uint pid)
    {
        var l = new List<W>();
        EnumWindows(delegate (IntPtr h, IntPtr p) {
            uint o; GetWindowThreadProcessId(h, out o);
            if (o != pid) return true;
            var t = new StringBuilder(256); GetWindowTextW(h, t, 256);
            var c = new StringBuilder(256); GetClassNameW(h, c, 256);
            RECT r; GetWindowRect(h, out r);
            var w = new W(); w.H = h; w.T = t.ToString();
            w.X = r.L; w.Y = r.T; w.Wd = r.R - r.L; w.Ht = r.B - r.T; w.V = IsWindowVisible(h);
            l.Add(w); return true;
        }, IntPtr.Zero);
        return l;
    }

    public static bool Focus(IntPtr h)
    {
        ShowWindow(h, 9);
        BringWindowToTop(h);
        uint my = GetCurrentThreadId();
        uint fpid; uint tpid;
        uint fg = GetWindowThreadProcessId(GetForegroundWindow(), out fpid);
        uint target = GetWindowThreadProcessId(h, out tpid);

        AttachThreadInput(my, fg, true);
        AttachThreadInput(my, target, true);
        bool ok = SetForegroundWindow(h);
        AttachThreadInput(my, fg, false);
        AttachThreadInput(my, target, false);

        System.Threading.Thread.Sleep(250);
        return GetForegroundWindow() == h;
    }
}
'@

$wins = [A]::List([uint32]$ProcId)
$wins | ForEach-Object { Write-Host $_ }

$login = $wins | Where-Object { $_.V -and $_.Wd -gt 380 -and $_.Wd -lt 430 -and $_.Ht -gt 440 -and $_.Ht -lt 500 } | Select-Object -First 1
if ($login -eq $null) { Write-Host "login window not found"; exit 1 }

if (-not [A]::Focus($login.H)) { Write-Host "could not focus login"; exit 1 }
Write-Host "login focused"

[System.Windows.Forms.SendKeys]::SendWait("^awronguser{TAB}bad{ENTER}")
Start-Sleep -Milliseconds 900

$after = [A]::List([uint32]$ProcId) | Where-Object { $_.V -and $_.Wd -gt 380 }
Write-Host "after wrong attempt:"
$after | ForEach-Object { Write-Host $_ }
if ($after | Where-Object { $_.Wd -gt 850 }) { Write-Host "FAIL: logged in with wrong creds"; exit 2 }
Write-Host "wrong creds rejected"

[System.Windows.Forms.SendKeys]::SendWait("+{TAB}^azenishim{TAB}123456{ENTER}")
Start-Sleep -Milliseconds 1600

$final = [A]::List([uint32]$ProcId) | Where-Object { $_.V -and $_.Wd -gt 200 -and $_.Ht -gt 200 }
Write-Host "after correct login:"
$final | ForEach-Object { Write-Host $_ }

$menu = $final | Where-Object { $_.Wd -gt 850 -and $_.Wd -lt 950 } | Select-Object -First 1
if ($menu -eq $null) { Write-Host "FAIL: menu window missing"; exit 3 }
Write-Host ("OK menu = 0x{0:X} {1}x{2}" -f $menu.H.ToInt64(), $menu.Wd, $menu.Ht)
