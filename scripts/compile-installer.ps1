#Requires -Version 7.0
param(
    [Parameter(Mandatory)][string]$Payload,
    [Parameter(Mandatory)][string]$OutputDir,
    [Parameter(Mandatory)][string]$Version,
    [string]$Iscc="$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    [switch]$SandboxTest
)
$ErrorActionPreference='Stop'
if ($Version -notmatch '^\d+\.\d+\.\d+$') {throw 'Invalid version'}
$root=(Resolve-Path -LiteralPath $Payload).Path
$out=(Resolve-Path -LiteralPath $OutputDir).Path
$work=Join-Path (Split-Path -Parent $out) ("inno-"+[guid]::NewGuid())
New-Item -ItemType Directory -Path $work | Out-Null
$rows=[Collections.Generic.List[string]]::new()
$cleanup=[Collections.Generic.List[string]]::new()
$directories=[Collections.Generic.HashSet[string]]::new()
# One ordered table feeds both preflight and Inno, with the executable installed last.
$items=Get-ChildItem -LiteralPath $root -File -Recurse -Force |
    Sort-Object { $_.Name -eq 'BDuongStacks.exe' },FullName
foreach ($item in $items) {
    $path=[IO.Path]::GetRelativePath($root,$item.FullName)
    if ($path -notmatch '^[A-Za-z0-9._ +()\\-]+$') {throw "Unsupported package path $path"}
    $dir=[IO.Path]::GetDirectoryName($path)
    while ($dir) {
        [void]$directories.Add($dir)
        $dir=[IO.Path]::GetDirectoryName($dir)
    }
    $rows.Add((Get-FileHash -LiteralPath $item.FullName).Hash + ' ' + $path)
    $cleanup.Add('Type: files; Name: "{app}\'+$path+'"')
}
foreach ($dir in ($directories | Sort-Object -Descending)) {
    $cleanup.Add('Type: dirifempty; Name: "{app}\'+$dir+'"')
}
if (!$rows.Count -or !$rows[$rows.Count-1].EndsWith(' BDuongStacks.exe')) {throw 'Missing application entry point'}
$rows | Set-Content "$work\bd-files.txt" -Encoding ascii
$cleanup | Set-Content "$work\bd-files.iss" -Encoding utf8BOM
$flags=@('/Qp',"/DVersion=$Version","/DPayload=$root","/DPlanDir=$work","/O$out")
if ($SandboxTest) {$flags+= '/DSandboxTest'}
& $Iscc @flags "$PSScriptRoot\installer.iss"
if ($LASTEXITCODE) {throw 'Installer failed'}
