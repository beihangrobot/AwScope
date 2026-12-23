param(
    [Parameter(Mandatory = $true)][string]$OutFile
)

# Local verification helper: the CUA window screenshot reports WINDOW_CHANGED on
# the AwAUI window, so this copies the screen rectangle of the *current foreground
# window* (we bring AwScope to the foreground via CUA before calling it).

Add-Type -AssemblyName System.Drawing

if (-not ("ForegroundShotNative" -as [type])) {
    Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class ForegroundShotNative
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [DllImport("user32.dll")]
    public static extern bool SetProcessDPIAware();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetWindowText(IntPtr hWnd, System.Text.StringBuilder text, int count);
}
"@
}

[ForegroundShotNative]::SetProcessDPIAware() | Out-Null
$hwnd = [ForegroundShotNative]::GetForegroundWindow()
$sb = New-Object System.Text.StringBuilder 512
[ForegroundShotNative]::GetWindowText($hwnd, $sb, 512) | Out-Null
$title = $sb.ToString()
$rect = New-Object ForegroundShotNative+RECT
if (-not [ForegroundShotNative]::GetWindowRect($hwnd, [ref]$rect)) { throw "GetWindowRect failed." }
$w = $rect.Right - $rect.Left
$h = $rect.Bottom - $rect.Top
if ($w -le 0 -or $h -le 0) { throw "Invalid window rect: ${w}x${h}" }

$bmp = New-Object System.Drawing.Bitmap($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.CopyFromScreen($rect.Left, $rect.Top, 0, 0, (New-Object System.Drawing.Size($w, $h)), [System.Drawing.CopyPixelOperation]::SourceCopy)
$dir = Split-Path -Parent $OutFile
if ($dir -and -not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
$bmp.Save($OutFile, [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose()
$bmp.Dispose()
Write-Host "CAPTURED $OutFile ${w}x${h} rect=($($rect.Left),$($rect.Top)) title=$title"
