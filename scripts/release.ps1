#Requires -Version 7.0
param([switch]$Publish, [switch]$Prerelease)
$ErrorActionPreference='Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    if (([xml](Get-Content -Raw Directory.Build.props)).Project.PropertyGroup.ProductChannel -cne 'Community') {
        throw 'Do not publish previews to the Community update feed.'
    }
    $repo='dangbinhduongwork-ai/BDuongStacks'
    if ((git remote get-url origin) -ne "https://github.com/$repo.git") { throw 'Unexpected remote' }
    $version=([xml](Get-Content -Raw Directory.Build.props)).Project.PropertyGroup.Version
    $tag="v$version"
    if($tag -notmatch '^v\d+\.\d+\.\d+$'){throw 'Version'}
    $dir=Get-Content artifacts/current-package.txt
    $commit=git rev-parse HEAD
    if((git status --porcelain) -or (Get-Content "$dir/../revision.txt") -ne $commit){throw 'Package the clean release revision first.'}
    if((git rev-parse origin/main) -ne $commit -or (git branch --show-current) -ne 'main'){throw 'Push main first.'}
    $notes=Get-Content "docs/releases/$tag.md" -Raw
    $base="BDuongStacks-$version-win-x64"
    $payloads=@("$base.zip","$base-Setup.exe","Files-$tag.sha256")
    foreach($source in Get-Content "$PSScriptRoot/delta-bases.txt"){
        if(!$source){continue}
        if($source -notmatch '^\d+\.\d+\.\d+$' -or [version]$source -ge [version]$version){throw "Invalid delta source"}
        $payloads+="BDuongStacks-$version-from-$source.zip"
    }
    $allowed=$payloads+@("SHA256SUMS.txt","SHA256SUMS.sig")
    if (Get-ChildItem $dir -File | Where-Object { $_.Name -cnotin $allowed }) { throw 'Unexpected package file' }
    $sums=@(Get-Content -LiteralPath "$dir/SHA256SUMS.txt")
    if ($sums.Count -ne $payloads.Count -or (Get-Item "$dir/SHA256SUMS.txt").Length -gt 4096) {throw 'Unexpected checksums'}
    foreach($name in $payloads){
        $hash=(Get-FileHash "$dir/$name").Hash
        if($sums -notcontains "$hash  $name"){ throw "Checksum mismatch $name" }
    }
    & "$PSScriptRoot/installer-signing.ps1" -Path "$dir/$base-Setup.exe"
    & "$PSScriptRoot/sign.ps1" -Directory $dir
    $files=@(Get-ChildItem $dir -File)
    if ($files.Count -ne $allowed.Count) {throw 'Incomplete release'}
    $state=if ($Prerelease) { 'prerelease' } else { 'latest' }
    if(!$Publish){Write-Host "Checked $tag at $commit ($state). Use -Publish only when authorized.";return}
    $api="https://api.github.com/repos/$repo/releases"
    $token=$env:GH_TOKEN
    if(!$token){
        $env:GIT_TERMINAL_PROMPT='0'
        $env:GCM_INTERACTIVE='Never'
        $request=@('protocol=https','host=github.com',"path=$repo.git",'')
        $auth=$request | git credential fill
        $token=($auth | Where-Object { $_.StartsWith('password=') }) -replace '^password=',''
    }
    if(!$token){throw 'Sign in to GitHub using Git Credential Manager or set GH_TOKEN'}
    $headers=@{Authorization="Bearer $token";Accept='application/vnd.github+json'}
    $existing=Invoke-RestMethod -Headers $headers -Uri "$($api)?per_page=100"
    $draft=$existing | Where-Object tag_name -eq $tag | Select-Object -First 1
    if($draft -and (!$draft.draft -or $draft.target_commitish -ne $commit)){throw 'Release already published or belongs to another revision.'}
    if(!$draft){
        $refs=git ls-remote --tags origin "refs/tags/$tag"
        if($LASTEXITCODE -or $refs){throw 'Refusing to reuse a remote tag'}
        $body=@{tag_name=$tag;target_commitish=$commit;name="BDuongStacks $version · Windows x64";body=$notes;draft=$true;prerelease=$true} | ConvertTo-Json
        $draft=Invoke-RestMethod -Headers $headers -Uri $api -Method Post -Body $body -ContentType 'application/json; charset=utf-8'
    }
    foreach($file in $files){
        $asset=$draft.assets | Where-Object name -eq $file.Name
        if(!$asset){
            $url="https://uploads.github.com/repos/$repo/releases/$($draft.id)/assets?name=$($file.Name)"
            $asset=Invoke-RestMethod -Headers $headers -Uri $url -Method Post -InFile $file.FullName -ContentType 'application/octet-stream' -TimeoutSec 600
        }
        $digest='sha256:'+(Get-FileHash $file.FullName).Hash.ToLower()
        if($asset.digest -ne $digest -or $asset.size -ne $file.Length){throw "Upload mismatch $($file.Name)"}
        Write-Host "Verified $($file.Name)"
    }
    $uploaded=Invoke-RestMethod -Headers $headers -Uri "$api/$($draft.id)"
    if(!$uploaded.draft -or $uploaded.assets.Count -ne $files.Count -or $uploaded.target_commitish -ne $commit) {throw 'Unexpected draft state'}
    $visibility = @{
        draft=$false
        prerelease=[bool]$Prerelease
        make_latest=if ($Prerelease) {'false'} else {'true'}
    } | ConvertTo-Json -Compress
    $result=Invoke-RestMethod -Headers $headers -Uri "$api/$($draft.id)" -Method Patch -ContentType 'application/json' -Body $visibility
    if($result.draft -or $result.prerelease -ne [bool]$Prerelease -or $result.tag_name -ne $tag -or
        $result.target_commitish -ne $commit){throw 'Release did not publish as requested'}
    Write-Host $result.html_url
} finally { $token=$null;$headers=$null;$auth=$null;Pop-Location }

