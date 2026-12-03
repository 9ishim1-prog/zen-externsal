param([Parameter(Mandatory = $true)][int]$ProcId)

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Text;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class T
{
    public delegate bool EP(IntPtr h, IntPtr p);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EP cb, IntPtr p);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowTextW(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
    [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint f, uint dx, uint dy, uint d, UIntPtr e);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("gdi32.dll")] public static extern bool BitBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, uint rop);

    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L,T,R,B; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X,Y; }

    public static IntPtr Menu(uint pid)
    {
        IntPtr found = IntPtr.Zero;
        EnumWindows(delegate (IntPtr h, IntPtr p) {
            uint o; GetWindowThreadProcessId(h, out o);
            if (o != pid) return true;
            RECT r; GetWindowRect(h, out r);
            if (r.R - r.L > 850 && r.R - r.L < 950 && IsWindowVisible(h)) { found = h; return false; }
            return true;
        }, IntPtr.Zero);
        return found;
    }

    public static string Pixel(IntPtr h, int x, int y)
    {
        RECT c; GetClientRect(h, out c);
        using (var bmp = new Bitmap(c.R - c.L, c.B - c.T, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bmp))
        {
            var dc = g.GetHdc();
            PrintWindow(h, dc, 2);
            g.ReleaseHdc(dc);
            var p = bmp.GetPixel(x, y);
            return string.Format("{0},{1},{2}", p.R, p.G, p.B);
        }
    }
}
'@

[T]::SetProcessDPIAware() | Out-Null

$hwnd = [T]::Menu([uint32]$ProcId)
if ($hwnd -eq [IntPtr]::Zero) { Write-Host "menu not found"; exit 1 }

$r = New-Object T+RECT
[T]::GetWindowRect($hwnd, [ref]$r) | Out-Null
Write-Host ("menu 0x{0:X} at ({1},{2}) size {3}x{4}" -f $hwnd.ToInt64(), $r.L, $r.T, ($r.R-$r.L), ($r.B-$r.T))

# Skeleton toggle track centre, client space
$cx = 492; $cy = 201
Write-Host ("before pixel ({0},{1}) = {2}" -f $cx, $cy, [T]::Pixel($hwnd, $cx, $cy))

$old = New-Object T+POINT
[T]::GetCursorPos([ref]$old) | Out-Null
[T]::SetCursorPos($r.L + $cx, $r.T + $cy) | Out-Null
Start-Sleep -Milliseconds 250
[T]::mouse_event(0x0002, 0, 0, 0, [UIntPtr]::Zero)
Start-Sleep -Milliseconds 70
[T]::mouse_event(0x0004, 0, 0, 0, [UIntPtr]::Zero)
Start-Sleep -Milliseconds 350
[T]::SetCursorPos($old.X, $old.Y) | Out-Null
Start-Sleep -Milliseconds 250

Write-Host ("after  pixel ({0},{1}) = {2}" -f $cx, $cy, [T]::Pixel($hwnd, $cx, $cy))
