Stop-Process -Name CatCursorPet -Force -ErrorAction SilentlyContinue
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
$b = Join-Path $dir 'cursors\original_arrow.txt'
$v = 'C:\Windows\cursors\aero_arrow.cur'
if (Test-Path -LiteralPath $b) {
    $t = (Get-Content -LiteralPath $b -Raw).Trim()
    if ($t) { $v = $t }
}
Set-ItemProperty -Path 'HKCU:\Control Panel\Cursors' -Name Arrow -Value $v
$sig = '[DllImport("user32.dll")] public static extern bool SystemParametersInfo(uint a, uint b, System.IntPtr c, uint d);'
Add-Type -MemberDefinition $sig -Name U -Namespace Win32Native
[Win32Native.U]::SystemParametersInfo(0x57, 0, [IntPtr]::Zero, 3) | Out-Null