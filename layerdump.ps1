param([long]$Hwnd = 0)

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Runtime.InteropServices;
public static class WinDump {
    [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] public static extern uint GetPixel(IntPtr dc, int x, int y);

    public static string Pixel(IntPtr hwnd, int x, int y) {
        var dc = GetDC(hwnd);
        var v = GetPixel(dc, x, y);
        ReleaseDC(hwnd, dc);
        return string.Format("rgb({0},{1},{2})", v & 0xFF, (v >> 8) & 0xFF, (v >> 16) & 0xFF);
    }

    public static int CountNonBlack(IntPtr hwnd, int x0, int y0, int x1, int y1) {
        var dc = GetDC(hwnd);
        int n = 0;
        for (int y = y0; y < y1; y += 2)
            for (int x = x0; x < x1; x += 2) {
                var v = GetPixel(dc, x, y);
                if ((v & 0xFFFFFF) != 0) n++;
            }
        ReleaseDC(hwnd, dc);
        return n;
    }

    public static void Save(IntPtr hwnd, string path, int w, int h) {
        var dc = GetDC(hwnd);
        using (var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bmp)) {
            var hdc = g.GetHdc();
            BitBlt(hdc, 0, 0, w, h, dc, 0, 0, 0x00CC0020);
            g.ReleaseHdc(hdc);
            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
        ReleaseDC(hwnd, dc);
    }

    [DllImport("gdi32.dll")] public static extern bool BitBlt(IntPtr dst, int x, int y, int w, int h, IntPtr src, int sx, int sy, uint rop);
}
'@

Add-Type -AssemblyName System.Drawing

$h = [IntPtr]$Hwnd
Write-Host ("hwnd 0x{0:X}" -f $Hwnd)
Write-Host ("pixel 30,23   = " + [WinDump]::Pixel($h, 30, 23))
Write-Host ("pixel 100,100 = " + [WinDump]::Pixel($h, 100, 100))
Write-Host ("pixel 60,50   = " + [WinDump]::Pixel($h, 60, 50))
Write-Host ("pixel 1280,684= " + [WinDump]::Pixel($h, 1280, 684))
Write-Host ("non-black in 0..400 x 0..400 = " + [WinDump]::CountNonBlack($h, 0, 0, 400, 400))
[WinDump]::Save($h, "C:\Users\zen\ZenExternal\layer.png", 2560, 1440)
Write-Host "saved layer.png"
