#Requires -Version 7.0
param(
    [Parameter(Mandatory)][string]$Payload,
    [string]$Iscc="$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    [switch]$Smoke
)
# A separate AppId, no registry entry, no previous install path and no shortcuts.
# Never start a device server or load code from a user's installed application.
$ErrorActionPreference='Stop'
$source=(Resolve-Path -LiteralPath $Payload).Path
$props=([xml](Get-Content -Raw "$PSScriptRoot/../Directory.Build.props")).Project.PropertyGroup
$relative="engine\$($props.EngineDirectory)\AdbWinUsbApi.dll"
$area=Join-Path (Resolve-Path "$PSScriptRoot/../artifacts").Path ("installer-test-"+[guid]::NewGuid())
$app=Join-Path $area 'Thử nâng cấp'
$bin=Join-Path $area 'bin'
$oldDll=Join-Path $app 'engine\AdbWinUsbApi.dll'
$newDll=Join-Path $app $relative
$exe=Join-Path $app 'BDuongStacks.exe'
$lib=Join-Path $app 'BDuongStacks.dll'
$profile=Join-Path $app 'keep.me'
New-Item -ItemType Directory -Path $bin,(Split-Path -Parent $oldDll) -Force |Out-Null
& "$PSScriptRoot/compile-installer.ps1" -SandboxTest -Payload $source -OutputDir $bin -Version $props.Version -Iscc $Iscc
$setup=Join-Path $bin 'SandboxSetup.exe'

function Invoke-TestSetup([string]$Case,[string]$Marker,[switch]$Failure,[switch]$Inject) {
    $log=Join-Path $area "$Case.log"
    $argsList=@('/VERYSILENT','/NORESTART','/SUPPRESSMSGBOXES',('/DIR="'+$app+'"'),('/LOG="'+$log+'"'))
    if ($Inject) { $argsList+='/FailAfterVerify=1' }
    $p=Start-Process -FilePath $setup -WindowStyle Hidden -ArgumentList $argsList -PassThru
    if (!$p.WaitForExit(90000)) {throw "Setup timed out $Case"}
    if (($p.ExitCode -ne 0) -ne [bool]$Failure -or !(Select-String -LiteralPath $log -SimpleMatch $Marker -Quiet)) {
        throw "Unexpected exit $($p.ExitCode) for $Case, see $log"
    }
}

function Confirm-File([string]$Path,[string]$Hash) {
    if (!(Test-Path -LiteralPath $Path -PathType Leaf) -or (Get-FileHash -LiteralPath $Path).Hash -ne $Hash) {
        throw "Unexpected file $Path"
    }
}

function Confirm-OldState {
    Confirm-File $exe $oldExeHash
    Confirm-File $lib $oldLibHash
    Confirm-File $oldDll $dllHash
    Confirm-File $profile $privateHash
    if (@(Get-ChildItem -LiteralPath $app -Recurse -File -Force).Count -ne 4) {throw 'Partial upgrade'}
}

function Invoke-WithMappedImage([string]$Path,[scriptblock]$Action) {
    # The bundled Windows USB library is x86. Map it as an image without running DllMain.
    $child=@'
$ErrorActionPreference='Stop'
Add-Type -TypeDefinition 'using System; using System.Runtime.InteropServices; public static class Probe { [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] public static extern IntPtr LoadLibraryExW(string path, IntPtr unused, uint flags); [DllImport("kernel32.dll")] public static extern bool FreeLibrary(IntPtr handle); }'
$h=[Probe]::LoadLibraryExW($env:BD_DLL_PROBE,[IntPtr]::Zero,1)
if ($h -eq [IntPtr]::Zero) {throw 'Cannot map DLL'}
try { [Console]::WriteLine('OK'); $null=[Console]::ReadLine() } finally { [void][Probe]::FreeLibrary($h) }
'@
    $psi=[Diagnostics.ProcessStartInfo]::new("$env:WINDIR/SysWOW64/WindowsPowerShell/v1.0/powershell.exe")
    $psi.UseShellExecute=$false
    $psi.CreateNoWindow=$true
    $psi.RedirectStandardInput=$true
    $psi.RedirectStandardOutput=$true
    $psi.Environment['BD_DLL_PROBE']=$Path
    foreach ($item in @('-NoProfile','-NonInteractive','-Command',$child)) {$psi.ArgumentList.Add($item)}
    $holder=[Diagnostics.Process]::Start($psi)
    try {
        $ready=$holder.StandardOutput.ReadLineAsync()
        if (!$ready.Wait(15000) -or $ready.Result -ne 'OK') {throw 'Test image did not load'}
        & $Action
        if ($holder.HasExited) {throw 'Setup interrupted the DLL owner'}
    } finally {
        $holder.StandardInput.Close()
        [void]$holder.WaitForExit(5000)
        $holder.Dispose()
    }
}

Copy-Item -LiteralPath (Join-Path $source $relative) -Destination $oldDll
Set-Content -LiteralPath $exe -Value 'previous executable'
Set-Content -LiteralPath $lib -Value 'previous library'
Set-Content -LiteralPath $profile -Value 'unmanaged data'
$dllHash=(Get-FileHash -LiteralPath $oldDll).Hash
$oldExeHash=(Get-FileHash -LiteralPath $exe).Hash
$oldLibHash=(Get-FileHash -LiteralPath $lib).Hash
$privateHash=(Get-FileHash -LiteralPath $profile).Hash
$busy=[IO.File]::Open($exe,'Open','Read','Read')
try {
    Invoke-TestSetup 'busy' 'BD preflight stopped' -Failure
    Confirm-OldState
} finally { $busy.Dispose() }
Write-Host 'PASS · a locked changed executable stops before writing'
Invoke-TestSetup 'rollback' 'BD rollback complete' -Failure -Inject
if (!(Select-String -LiteralPath "$area/rollback.log" -SimpleMatch 'BD simulated failure after writes' -Quiet)) {throw 'Failure was not injected'}
Confirm-OldState
Write-Host 'PASS · failure after all writes restores both replaced files and removes additions'

if (!('BDInstallerProbe' -as [type])) {
    Add-Type -TypeDefinition @'
using System.Runtime.InteropServices;
public static class BDInstallerProbe {
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
    private static extern bool DeleteFileW(string name);
    public static int TryDelete(string name) {
        return DeleteFileW(name) ? 0 : Marshal.GetLastWin32Error();
    }
}
'@
}
Invoke-WithMappedImage $oldDll {
    # This is a disposable copy made above. Reproduce the exact Win32 failure first.
    if ([BDInstallerProbe]::TryDelete($oldDll) -ne 5) {throw 'Expected DeleteFile error 5 on the mapped test copy'}
    Invoke-TestSetup 'legacy' 'BD payload verified'
    Confirm-File $oldDll $dllHash
    Confirm-File $newDll $dllHash
}
Write-Host 'PASS · DeleteFile code 5 reproduced, upgrade succeeds with old AdbWinUsbApi.dll still loaded'
[IO.File]::SetLastWriteTimeUtc($newDll,[DateTime]::UtcNow.AddDays(-20))
$stamp=[IO.File]::GetLastWriteTimeUtc($newDll)
Invoke-WithMappedImage $newDll {
    Invoke-TestSetup 'identical' 'BD payload verified'
    if ([IO.File]::GetLastWriteTimeUtc($newDll) -ne $stamp) {throw 'Identical DLL rewritten'}
    Confirm-File $newDll $dllHash
}
Write-Host 'PASS · current mapped USB DLL preserved byte-for-byte with original timestamp'
Set-Content -LiteralPath $newDll -Value 'damaged'
Invoke-TestSetup 'repair' 'BD payload verified'
foreach ($file in (Get-ChildItem -LiteralPath $source -Recurse -File)) {
    Confirm-File (Join-Path $app ([IO.Path]::GetRelativePath($source,$file.FullName))) (Get-FileHash -LiteralPath $file.FullName).Hash
}
Confirm-File $profile $privateHash
Write-Host 'PASS · repair restores damaged DLL and all payload hashes match'
if ($Smoke) {& "$PSScriptRoot/smoke.ps1" -AppPath $exe}
$remove=Join-Path $app 'unins000.exe'
$p=Start-Process -FilePath $remove -WindowStyle Hidden -ArgumentList '/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART' -Wait -PassThru
if ($p.ExitCode -or (Test-Path -LiteralPath $exe) -or (Test-Path -LiteralPath $newDll)) {throw 'Uninstall failed'}
Confirm-File $profile $privateHash
Confirm-File $oldDll $dllHash
Write-Host 'PASS · sandbox uninstall preserves unmanaged data and legacy engine'
