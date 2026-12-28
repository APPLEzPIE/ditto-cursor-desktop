#Requires -Version 7.3
# No remote writes without -Publish.
param([switch]$Publish, [string]$MakeNsis = 'makensis.exe')
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$repo = 'APPLEzPIE/ditto-cursor-desktop'

function Assert-CleanMain {
    $branch = git branch --show-current
    if ($LASTEXITCODE -or $branch -ne 'main') { throw 'Release from main only.' }
    $changes = git status --porcelain
    if ($LASTEXITCODE -or $changes) { throw 'Commit pending changes before publishing.' }
}

Push-Location $PSScriptRoot
try {
    if ($Publish) { Assert-CleanMain }
    $exe = Join-Path $PWD 'DittoCursorWorkArea.exe'
    & ./desktop/build.ps1 -Test -Output $exe
    $version = ([version](Get-Item $exe).VersionInfo.FileVersion).ToString(3)
    $tag = "v$version"
    $package = "DittoCursor-$version-Setup.exe"
    & $MakeNsis /V2 setup.nsi
    if ($LASTEXITCODE) { throw 'NSIS failed.' }
    $digest = 'sha256:' + (Get-FileHash $package -Algorithm SHA256).Hash.ToLowerInvariant()
    Write-Host "$package $digest"
    if (!$Publish) { return }

    Assert-CleanMain
    $origin = git remote get-url --push origin
    if ($origin -notin @("https://github.com/$repo.git","https://github.com/$repo","git@github.com:$repo.git")) {
        throw 'Unexpected push destination.'
    }
    $latest = gh release view --repo $repo --json tagName --jq '.tagName'
    if ($LASTEXITCODE -or [version]$version -le [version]$latest.TrimStart('v')) { throw 'Increase AssemblyVersion first.' }
    $notes = Join-Path $PWD "releases/$tag.md"
    if (!(Test-Path -LiteralPath $notes)) { throw "Missing release notes $notes" }

    git push --atomic origin HEAD:refs/heads/main "HEAD:refs/tags/$tag"
    if ($LASTEXITCODE) { throw 'Push failed.' }
    gh release create $tag $package --draft --verify-tag --repo $repo --title "Ditto Cursor $version" --notes-file $notes
    if ($LASTEXITCODE) { throw 'Draft creation failed.' }
    $draft = gh release view $tag --repo $repo --json assets,isDraft | ConvertFrom-Json
    $asset = @($draft.assets | Where-Object { $_.name -eq $package })
    if (!$draft.isDraft -or $asset.Count -ne 1 -or $asset[0].digest -ne $digest) {
        throw 'Asset verification failed. The draft was not published.'
    }
    gh release edit $tag --repo $repo --draft=false --latest
    if ($LASTEXITCODE) { throw 'Publication failed.' }
    $published = gh api "repos/$repo/releases/latest" | ConvertFrom-Json
    if ($published.tag_name -ne $tag -or $published.assets.digest -notcontains $digest) {
        throw 'Check the latest release before retrying.'
    }
    Write-Host $published.html_url
}
finally { Pop-Location }
