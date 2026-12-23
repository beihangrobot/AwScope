param(
    [Parameter(Mandatory = $true)][long]$Hwnd,
    [Parameter(Mandatory = $true)][string]$OutFile
)

# Whole-window capture (including the custom title bar) via PrintWindow(PW_RENDERFULLCONTENT).
# Works without foreground focus and returns the exact physical window bitmap.
# The CUA window screenshot reports WINDOW_CHANGED for AwAUI windows in this environment.

Add-Type -AssemblyName System.Drawing
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class AwWindowPrintShot
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [DllImport("user32.dll")]
    public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint flags);

    [DllImport("user32.dll")]
    public static extern bool SetProcessDPIAware();
}
"@

[AwWindowPrintShot]::SetProcessDPIAware() | Out-Null
$h = [IntPtr]$Hwnd
$r = New-Object AwWindowPrintShot+RECT
if (-not [AwWindowPrintShot]::GetWindowRect($h, [ref]$r)) { throw "GetWindowRect failed for $Hwnd" }
$w = $r.Right - $r.Left
$hgt = $r.Bottom - $r.Top
if ($w -le 0 -or $hgt -le 0) { throw "Invalid window rect: ${w}x${hgt}" }

$bmp = New-Object System.Drawing.Bitmap($w, $hgt)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$hdc = $g.GetHdc()
try { $ok = [AwWindowPrintShot]::PrintWindow($h, $hdc, 2) }
finally { $g.ReleaseHdc($hdc) }
$g.Dispose()
if (-not $ok) { throw "PrintWindow failed for $Hwnd" }

$dir = Split-Path -Parent $OutFile
if ($dir -and -not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
$bmp.Save($OutFile, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
Write-Host "CAPTURED $OutFile ${w}x${hgt} rect=($($r.Left),$($r.Top)) hwnd=$Hwnd"
