param(
    [string]$OutputDir = "D:\software\Installed\FerroWin",
    [string]$ZipOutput = "",
    [string]$Version = "1.1.0",
    [switch]$SkipPublish,
    [switch]$SkipZip
)

$ErrorActionPreference = "Stop"
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
Add-Type -AssemblyName System.IO.Compression.FileSystem

$RepoRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($ZipOutput)) {
    $ZipOutput = Join-Path $RepoRoot "publish\FerroWin-v$Version-win-x64-bundle.zip"
}

$ToolsRoot = Join-Path $OutputDir "tools"
New-Item -ItemType Directory -Force -Path $ToolsRoot | Out-Null

# Use GITHUB_TOKEN or gh auth token for generous API rate limits (5,000 req/hr).
$Token = $env:GITHUB_TOKEN
if ([string]::IsNullOrWhiteSpace($Token)) {
    try {
        $ghTok = (gh auth token 2>$null)
        if ($LASTEXITCODE -eq 0 -and -not [string]::IsNullOrWhiteSpace($ghTok)) {
            $Token = $ghTok.Trim()
        }
    } catch {}
}

$Headers = @{
    "User-Agent" = "FerroWin-BundleBuilder/$Version"
    "Accept"     = "application/vnd.github+json"
}
if (-not [string]::IsNullOrWhiteSpace($Token)) {
    $Headers["Authorization"] = "Bearer $Token"
}

$ExcludedTokens = @(
    "arm64", "aarch64", "i686", "armv7", "loongarch", "powerpc", "riscv",
    "setup", ".msi", ".deb", ".rpm", ".dmg", ".tar.gz", ".tar.xz",
    ".sha256", ".minisig", ".sigstore", ".pdb", ".sum", ".sig", "-symbols", "checksum",
    "linux", "darwin", "macos", "apple", "android", "freebsd", "netbsd", "gnu"
)

# Exact catalog synchronized with src/FerroWin/Catalog/ToolCatalog.cs
$Tools = @(
    @{ Id="smooth";            Name="Smooth (Custom)";   Repo="naserme/smooth-custom";      Folder="Smooth";          Exe="smooth.exe";            Regex='^smooth\.exe$';                                          Cli=$false; Companions=@() },
    @{ Id="komorebi";          Name="Komorebi";          Repo="LGUG2Z/komorebi";            Folder="Komorebi";        Exe="komorebi.exe";          Regex='^komorebi-.*-x86_64-pc-windows-msvc\.zip$';              Cli=$false; Companions=@("komorebic*.exe","komorebi-bar.exe") },
    @{ Id="whkd";              Name="whkd";              Repo="LGUG2Z/whkd";                Folder="whkd";            Exe="whkd.exe";              Regex='^whkd-.*-x86_64-pc-windows-msvc\.zip$';                  Cli=$false; Companions=@() },
    @{ Id="ropy";              Name="Ropy";              Repo="weihyo/ropy";                Folder="Ropy";            Exe="ropy.exe";              Regex='^ropy-x86_64-pc-windows-msvc\.zip$';                       Cli=$false; Companions=@() },
    @{ Id="kanata";            Name="Kanata";            Repo="jtroo/kanata";               Folder="Kanata";          Exe="kanata.exe";            Regex='^windows-binaries-x64\.zip$';                              Cli=$false; Companions=@() },
    @{ Id="appswitcher";       Name="AppSwitcher";       Repo="vyom027/AppSwitcher";        Folder="AppSwitcher";     Exe="AppSwitcher.exe";       Regex='^AppSwitcher-Rust-.*-win-x64\.exe$';                       Cli=$false; Companions=@() },
    @{ Id="arke";              Name="Arke";              Repo="Koimsurai/Arke";             Folder="Arke";            Exe="arke.exe";              Regex='^arke\.exe$';                                            Cli=$false; Companions=@() },
    @{ Id="argus";             Name="Argus";             Repo="Ray-lea/Argus";              Folder="Argus";           Exe="Argus.exe";             Regex='^Argus_.*_x64\.exe$';                                      Cli=$false; Companions=@() },
    @{ Id="oculante";          Name="Oculante";          Repo="woelper/oculante";           Folder="Oculante";        Exe="oculante.exe";          Regex='^oculante\.exe$';                                        Cli=$false; Companions=@() },
    @{ Id="rustnotepad";       Name="RustNotepad";       Repo="natebru/RustNotepad";        Folder="RustNotepad";     Exe="RustNotepad.exe";       Regex='^RustNotepad-.*-windows-x64\.zip$';                        Cli=$false; Companions=@() },
    @{ Id="alacritty";         Name="Alacritty";         Repo="alacritty/alacritty";        Folder="Alacritty";       Exe="alacritty.exe";         Regex='^Alacritty-.*-portable\.exe$';                             Cli=$false; Companions=@() },
    @{ Id="rustdesk";          Name="RustDesk";          Repo="rustdesk/rustdesk";          Folder="RustDesk";        Exe="rustdesk.exe";          Regex='^rustdesk-.*-x86_64\.exe$';                                Cli=$false; Companions=@() },
    @{ Id="jiffshot";          Name="Jiffshot";          Repo="Devolutions/jiffshot";       Folder="Jiffshot";        Exe="jiffshot.exe";          Regex='^Devolutions\.Jiffshot-windows-x64-[0-9.]+\.zip$';         Cli=$false; Companions=@() },
    @{ Id="rust-image-viewer"; Name="Rust Image Viewer"; Repo="Cosmokud/rust-image-viewer"; Folder="RustImageViewer"; Exe="rust-image-viewer.exe"; Regex='^rust-image-viewer\.exe$';                               Cli=$false; Companions=@() },
    @{ Id="renotepad";         Name="RE:Notepad";        Repo="nikkoxgonzales/RENotepad";   Folder="RENotepad";       Exe="RENotepad.exe";         Regex='^RENotepad-.*-portable\.zip$';                             Cli=$false; Companions=@() },
    @{ Id="ferrispad";         Name="FerrisPad";         Repo="fedro86/ferrispad";          Folder="FerrisPad";       Exe="FerrisPad.exe";         Regex='^FerrisPad-.*-windows-x64\.exe$';                          Cli=$false; Companions=@() },
    @{ Id="wezterm";           Name="WezTerm";           Repo="wezterm/wezterm";            Folder="WezTerm";         Exe="wezterm-gui.exe";       Regex='^WezTerm-windows-.*\.zip$';                                Cli=$false; Companions=@("wezterm.exe","wezterm-mux-server.exe") },
    @{ Id="spacedrive";        Name="Spacedrive";        Repo="spacedriveapp/spacedrive";   Folder="Spacedrive";      Exe="sd-desktop.exe";        Regex='^Spacedrive-.*-windows-x86_64\.zip$';                      Cli=$false; Companions=@() },
    @{ Id="zed";               Name="Zed";               Repo="zed-industries/zed";         Folder="Zed";             Exe="Zed.exe";               Regex='^Zed-x86_64\.exe$';                                        Cli=$false; Companions=@() },
    @{ Id="lapce";             Name="Lapce";             Repo="lapce/lapce";                Folder="Lapce";           Exe="lapce.exe";             Regex='^Lapce-windows-portable\.zip$';                            Cli=$false; Companions=@() },
    @{ Id="ripgrep";           Name="ripgrep";           Repo="BurntSushi/ripgrep";         Folder="RustCliBin";      Exe="rg.exe";                Regex='^ripgrep-.*-x86_64-pc-windows-msvc\.zip$';               Cli=$true;  Companions=@() },
    @{ Id="fd";                Name="fd";                Repo="sharkdp/fd";                 Folder="RustCliBin";      Exe="fd.exe";                Regex='^fd-.*-x86_64-pc-windows-msvc\.zip$';                    Cli=$true;  Companions=@() },
    @{ Id="bottom";            Name="bottom";            Repo="ClementTsang/bottom";        Folder="RustCliBin";      Exe="btm.exe";               Regex='^bottom_x86_64-pc-windows-msvc\.zip$';                     Cli=$true;  Companions=@() },
    @{ Id="dust";              Name="dust";              Repo="bootandy/dust";              Folder="RustCliBin";      Exe="dust.exe";              Regex='^dust-.*-x86_64-pc-windows-msvc\.zip$';                  Cli=$true;  Companions=@() },
    @{ Id="dua";               Name="dua";               Repo="Byron/dua-cli";              Folder="RustCliBin";      Exe="dua.exe";               Regex='^dua-.*-x86_64-pc-windows-msvc\.zip$';                   Cli=$true;  Companions=@() },
    @{ Id="ouch";              Name="ouch";              Repo="ouch-org/ouch";              Folder="RustCliBin";      Exe="ouch.exe";              Regex='^ouch-x86_64-pc-windows-msvc\.zip$';                       Cli=$true;  Companions=@() },
    @{ Id="nushell";           Name="Nushell";           Repo="nushell/nushell";            Folder="RustCliBin";      Exe="nu.exe";                Regex='^nu-.*-x86_64-pc-windows-msvc\.zip$';                    Cli=$true;  Companions=@() }
)

function Test-SafeAsset([string]$AssetName, [string]$Pattern) {
    $lower = $AssetName.ToLowerInvariant()
    foreach ($tok in $ExcludedTokens) {
        if ($lower.Contains($tok)) { return $false }
    }
    return ($AssetName -imatch $Pattern)
}

function Ensure-KanataConfig([string]$KanataDir) {
    $cfg = Join-Path $KanataDir "kanata.kbd"
    if (-not (Test-Path $cfg)) {
        $content = @"
;; Safe default pass-through config generated by FerroWin.
(defcfg
  process-unmapped-keys yes
)

(defsrc
  caps
)

(deflayer default
  caps
)
"@
        [System.IO.File]::WriteAllText($cfg, $content)
    }
}

if (-not $SkipPublish) {
    Write-Host "`n[1/3] Publishing FerroWin v$Version to $OutputDir ..." -ForegroundColor Cyan
    $csproj = Join-Path $RepoRoot "src\FerroWin\FerroWin.csproj"
    dotnet publish $csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o $OutputDir
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }
}

$ManifestPath = Join-Path $ToolsRoot "manifest.json"
$ExistingManifest = @{}
if (Test-Path $ManifestPath) {
    try {
        $parsed = Get-Content $ManifestPath -Raw | ConvertFrom-Json
        if ($parsed.tools) {
            foreach ($prop in $parsed.tools.PSObject.Properties) {
                $ExistingManifest[$prop.Name] = $prop.Value
            }
        }
    } catch {}
}

Write-Host "`n[2/3] Resolving & downloading $($Tools.Count) Rust tools into $ToolsRoot ..." -ForegroundColor Cyan
$ManifestTools = [ordered]@{}
foreach ($k in $ExistingManifest.Keys) {
    $ManifestTools[$k] = $ExistingManifest[$k]
}
$Summary = @()
$Failed = @()
$PendingDownloads = @()

function Save-ManifestNow {
    $manifestObj = [ordered]@{
        bundleVersion = $Version
        generatedAt   = (Get-Date).ToUniversalTime().ToString("o")
        tools         = $ManifestTools
    }
    $manifestJson = $manifestObj | ConvertTo-Json -Depth 6
    [System.IO.File]::WriteAllText($ManifestPath, $manifestJson, (New-Object System.Text.UTF8Encoding($false)))
}

foreach ($t in $Tools) {
    $targetDir = Join-Path $ToolsRoot $t.Folder
    New-Item -ItemType Directory -Force -Path $targetDir | Out-Null
    $finalExe = Join-Path $targetDir $t.Exe

    try {
        $apiUrl = "https://api.github.com/repos/$($t.Repo)/releases/latest"
        $rel = Invoke-RestMethod -Uri $apiUrl -Headers $Headers -Method Get
        $tag = [string]$rel.tag_name

        $asset = $rel.assets | Where-Object { Test-SafeAsset $_.name $t.Regex } | Select-Object -First 1
        if (-not $asset) {
            throw "No matching Windows x64 portable asset found in $tag (regex: $($t.Regex))"
        }

        $relPath = "$($t.Folder)/$($t.Exe)"
        $alreadyCurrent = $false
        if ($ExistingManifest.ContainsKey($t.Id) -and (Test-Path $finalExe)) {
            $prev = $ExistingManifest[$t.Id]
            if ($prev.version -eq $tag -and $prev.assetName -eq $asset.name) {
                $alreadyCurrent = $true
            }
        }

        if ($alreadyCurrent) {
            Write-Host "  [SKIP] $($t.Name) $tag (already bundled)" -ForegroundColor DarkGray
            $sizeMb = [Math]::Round((Get-Item $finalExe).Length / 1MB, 2)
            $Summary += [PSCustomObject]@{ Id = $t.Id; Version = $tag; ExeMb = $sizeMb; Status = "SKIP" }
        } else {
            $ext = [System.IO.Path]::GetExtension($asset.name)
            $tmpFile = Join-Path ([System.IO.Path]::GetTempPath()) ("ferrowin_bnd_" + $t.Id + $ext)
            $PendingDownloads += @{ Tool = $t; Tag = $tag; Asset = $asset; TargetDir = $targetDir; FinalExe = $finalExe; RelPath = $relPath; TmpFile = $tmpFile; Ext = $ext }
        }
    } catch {
        Write-Host "  [FAIL] $($t.Name) (resolve): $($_.Exception.Message)" -ForegroundColor Red
        $Failed += "$($t.Id): $($_.Exception.Message)"
        $Summary += [PSCustomObject]@{ Id = $t.Id; Version = "-"; ExeMb = 0; Status = "FAIL" }
    }
}

# Download pending assets in parallel batches of 2 with resume, stall protection & retries.
$MaxParallel = 2
$Active = @()
$Queue = New-Object System.Collections.Queue
foreach ($item in $PendingDownloads) { $Queue.Enqueue($item) }

function Complete-DownloadItem($entry) {
    $t = $entry.Tool
    $tmpFile = $entry.TmpFile
    try {
        $entry.Proc.WaitForExit()
        $exitCode = $entry.Proc.ExitCode
        if ($exitCode -ne 0 -or -not (Test-Path $tmpFile) -or (Get-Item $tmpFile).Length -eq 0) {
            throw "curl exited with code $exitCode"
        }

        if ($entry.Ext -ieq ".zip") {
            $tmpExt = Join-Path ([System.IO.Path]::GetTempPath()) ("ferrowin_ext_" + $t.Id + "_" + [Guid]::NewGuid().ToString("N"))
            New-Item -ItemType Directory -Force -Path $tmpExt | Out-Null
            [System.IO.Compression.ZipFile]::ExtractToDirectory($tmpFile, $tmpExt)

            $allExes = Get-ChildItem -Path $tmpExt -Filter "*.exe" -Recurse -File
            $srcExe = $allExes | Where-Object { $_.Name -ieq $t.Exe } | Select-Object -First 1
            if (-not $srcExe -and $t.Id -eq "kanata") {
                $srcExe = $allExes | Where-Object { $_.Name -like "kanata*.exe" } |
                    Sort-Object @{E={ if ($_.Name -match "wintype") {1} else {0} }}, @{E={ if ($_.Name -match "cmd") {1} else {0} }}, @{E={$_.Name.Length}} |
                    Select-Object -First 1
            }
            if (-not $srcExe) {
                $srcExe = $allExes | Where-Object { $_.BaseName -match [Regex]::Escape([System.IO.Path]::GetFileNameWithoutExtension($t.Exe)) } | Select-Object -First 1
            }
            if (-not $srcExe -and @($allExes).Count -eq 1) {
                $srcExe = @($allExes)[0]
            }
            if (-not $srcExe) {
                $msi = Get-ChildItem -Path $tmpExt -Filter "*.msi" -Recurse -File | Select-Object -First 1
                if ($msi) {
                    $tmpMsi = Join-Path $tmpExt "_msi_extracted"
                    New-Item -ItemType Directory -Force -Path $tmpMsi | Out-Null
                    Write-Host "  [MSI ] Extracting portable payload from $($msi.Name)..." -ForegroundColor Cyan
                    $mp = Start-Process -FilePath "msiexec.exe" -ArgumentList "/a `"$($msi.FullName)`" /qn TARGETDIR=`"$tmpMsi`"" -Wait -NoNewWindow -PassThru
                    if ($mp.ExitCode -eq 0) {
                        $allExes = Get-ChildItem -Path $tmpMsi -Filter "*.exe" -Recurse -File
                        $srcExe = $allExes | Where-Object { $_.Name -ieq $t.Exe } | Select-Object -First 1
                        if (-not $srcExe) {
                            $srcExe = $allExes | Where-Object { $_.BaseName -match [Regex]::Escape([System.IO.Path]::GetFileNameWithoutExtension($t.Exe)) } | Select-Object -First 1
                        }
                    }
                }
            }
            if (-not $srcExe) {
                throw "Could not find $($t.Exe) inside $($entry.Asset.name)"
            }

            Copy-Item -Path $srcExe.FullName -Destination $entry.FinalExe -Force

            if (-not $t.Cli) {
                $srcDir = $srcExe.DirectoryName
                Get-ChildItem -Path $srcDir -Filter "*.dll" -File | ForEach-Object {
                    Copy-Item -Path $_.FullName -Destination (Join-Path $entry.TargetDir $_.Name) -Force
                }
                foreach ($cp in $t.Companions) {
                    Get-ChildItem -Path $srcDir -Filter $cp -File | ForEach-Object {
                        Copy-Item -Path $_.FullName -Destination (Join-Path $entry.TargetDir $_.Name) -Force
                    }
                }
            }

            Remove-Item -Path $tmpExt -Recurse -Force -ErrorAction SilentlyContinue
        } else {
            Copy-Item -Path $tmpFile -Destination $entry.FinalExe -Force
        }

        Remove-Item -Path $tmpFile -Force -ErrorAction SilentlyContinue
        if ($t.Id -eq "kanata") { Ensure-KanataConfig $entry.TargetDir }

        $script:ManifestTools[$t.Id] = [ordered]@{
            version      = $entry.Tag
            assetName    = $entry.Asset.name
            relativePath = $entry.RelPath
            installedAt  = (Get-Date).ToUniversalTime().ToString("o")
        }
        Save-ManifestNow

        $sizeMb = [Math]::Round((Get-Item $entry.FinalExe).Length / 1MB, 2)
        Write-Host "  [DONE] $($t.Name) $($entry.Tag) ($sizeMb MB)" -ForegroundColor Green
        $script:Summary += [PSCustomObject]@{ Id = $t.Id; Version = $entry.Tag; ExeMb = $sizeMb; Status = "OK" }
    } catch {
        Write-Host "  [FAIL] $($t.Name): $($_.Exception.Message)" -ForegroundColor Red
        $script:Failed += "$($t.Id): $($_.Exception.Message)"
        $script:Summary += [PSCustomObject]@{ Id = $t.Id; Version = "-"; ExeMb = 0; Status = "FAIL" }
    }
}

Write-Host "  Downloading $($Queue.Count) pending tool(s) with concurrency=$MaxParallel..." -ForegroundColor Cyan
while ($Queue.Count -gt 0 -or $Active.Count -gt 0) {
    while ($Queue.Count -gt 0 -and $Active.Count -lt $MaxParallel) {
        $item = $Queue.Dequeue()
        $mb = [Math]::Round($item.Asset.size / 1MB, 1)
        $resumeFlag = if (Test-Path $item.TmpFile) { "-C - " } else { "" }
        Write-Host "  [GET ] $($item.Tool.Name) $($item.Tag) ($mb MB) -> $($item.Asset.name)" -ForegroundColor Yellow
        $dlUrl = if (-not [string]::IsNullOrWhiteSpace($Token) -and -not [string]::IsNullOrWhiteSpace($item.Asset.url)) { $item.Asset.url } else { $item.Asset.browser_download_url }
        $authPart = if (-not [string]::IsNullOrWhiteSpace($Token) -and -not [string]::IsNullOrWhiteSpace($item.Asset.url)) { "-H `"Authorization: Bearer $Token`" -H `"Accept: application/octet-stream`" " } else { "" }
        $argStr = "-sSL --fail --retry 5 --retry-delay 3 --connect-timeout 20 --speed-limit 5120 --speed-time 45 $authPart$resumeFlag-o `"$($item.TmpFile)`" `"$dlUrl`""
        $p = Start-Process -FilePath "curl.exe" -ArgumentList $argStr -NoNewWindow -PassThru
        # Access Handle early so PowerShell 5.1 preserves ExitCode reliably after exit.
        $null = $p.Handle
        $item.Proc = $p
        $Active += $item
    }

    Start-Sleep -Milliseconds 700
    $stillRunning = @()
    foreach ($entry in $Active) {
        if ($entry.Proc.HasExited) {
            Complete-DownloadItem $entry
        } else {
            $stillRunning += $entry
        }
    }
    $Active = $stillRunning
}

Save-ManifestNow

Write-Host "`nBundled Summary ($($ManifestTools.Count)/$($Tools.Count)):" -ForegroundColor Cyan
$Summary | Format-Table -AutoSize

if (-not $SkipZip) {
    Write-Host "`n[3/3] Creating offline bundle archive: $ZipOutput ..." -ForegroundColor Cyan
    $zipDir = Split-Path -Parent $ZipOutput
    New-Item -ItemType Directory -Force -Path $zipDir | Out-Null
    if (Test-Path $ZipOutput) { Remove-Item $ZipOutput -Force }
    [System.IO.Compression.ZipFile]::CreateFromDirectory($OutputDir, $ZipOutput, [System.IO.Compression.CompressionLevel]::Optimal, $true)
    $zipSizeMb = [Math]::Round((Get-Item $ZipOutput).Length / 1MB, 2)
    Write-Host "Archive ready: $ZipOutput ($zipSizeMb MB)" -ForegroundColor Green
}

if ($Failed.Count -gt 0) {
    Write-Host "`nFailures ($($Failed.Count)):" -ForegroundColor Red
    $Failed | ForEach-Object { Write-Host "  - $_" -ForegroundColor Red }
    exit 1
}
