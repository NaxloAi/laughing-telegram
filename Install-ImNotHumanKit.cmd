@echo off
setlocal
set "NHK_INSTALLER=%~f0"
set "NHK_GAME_DIR=%~1"
powershell.exe -NoLogo -NoProfile -Sta -Command "$source = [IO.File]::ReadAllText($env:NHK_INSTALLER); $body = $source.Substring($source.LastIndexOf([char]10 + '# NHK POWERSHELL') + 1); & ([scriptblock]::Create($body))"
set "NHK_EXIT=%ERRORLEVEL%"
if not "%~1"=="" if not defined NHK_NO_PAUSE pause
exit /b %NHK_EXIT%
# NHK POWERSHELL
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

function Find-Game {
    $libraries = @(
        (Get-ItemPropertyValue 'HKCU:\Software\Valve\Steam' -Name SteamPath -ErrorAction SilentlyContinue)
        (Get-ItemPropertyValue 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam' -Name InstallPath -ErrorAction SilentlyContinue)
    ) | Where-Object { $_ }

    foreach ($steam in @($libraries)) {
        $config = Join-Path $steam 'steamapps\libraryfolders.vdf'
        if (Test-Path -LiteralPath $config -PathType Leaf) {
            $libraries += [regex]::Matches([IO.File]::ReadAllText($config), '(?m)^\s*"path"\s+"([^"]+)"') |
                ForEach-Object { $_.Groups[1].Value.Replace('\\', '\') }
        }
    }

    foreach ($library in ($libraries | Select-Object -Unique)) {
        $manifest = Join-Path $library 'steamapps\appmanifest_3180070.acf'
        if (!(Test-Path -LiteralPath $manifest -PathType Leaf)) { continue }
        $match = [regex]::Match([IO.File]::ReadAllText($manifest), '(?m)^\s*"installdir"\s+"([^"]+)"')
        if (!$match.Success) { continue }
        $folder = Join-Path $library ('steamapps\common\' + $match.Groups[1].Value)
        if (Test-Path -LiteralPath (Join-Path $folder 'NoImNotAHuman.exe') -PathType Leaf) { return $folder }
        if ((Test-Path -LiteralPath (Join-Path $folder 'GameAssembly.dll') -PathType Leaf) -and
            (Get-ChildItem -LiteralPath $folder -Filter '*.exe' -File -ErrorAction SilentlyContinue |
                Where-Object { $_.Name -notmatch 'CrashHandler|UnityCrash' } | Select-Object -First 1)) { return $folder }
    }
}

function Download-Verified($url, $destination, $sha256) {
    Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $destination -TimeoutSec 60
    $stream = [IO.File]::OpenRead($destination)
    $hash = [Security.Cryptography.SHA256]::Create()
    try { $actual = [BitConverter]::ToString($hash.ComputeHash($stream)).Replace('-', '') }
    finally { $hash.Dispose(); $stream.Dispose() }
    if ($actual -ne $sha256) {
        throw "Download verification failed for $([IO.Path]::GetFileName($destination))."
    }
}

function Resolve-GameFolder([string]$folder) {
    $folder = $folder.Trim().Trim('"')
    if (!$folder -or !(Test-Path -LiteralPath $folder -PathType Container)) {
        throw 'Choose the folder that contains NoImNotAHuman.exe.'
    }
    $folder = (Resolve-Path -LiteralPath $folder).ProviderPath
    $preferredExe = Join-Path $folder 'NoImNotAHuman.exe'
    $gameExe = $null
    if (Test-Path -LiteralPath $preferredExe -PathType Leaf) {
        $gameExe = Get-Item -LiteralPath $preferredExe
    }
    else {
        $gameExe = Get-ChildItem -LiteralPath $folder -Filter '*.exe' -File -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -notmatch 'CrashHandler|UnityCrash' } |
            Select-Object -First 1
    }
    if (!$gameExe) {
        throw 'Game executable was not found in this folder. Expected NoImNotAHuman.exe next to GameAssembly.dll.'
    }
    $metadataFile = Get-ChildItem -Path (Join-Path $folder '*_Data\il2cpp_data\Metadata\global-metadata.dat') -File -ErrorAction SilentlyContinue |
        Select-Object -First 1
    if (!(Test-Path -LiteralPath (Join-Path $folder 'GameAssembly.dll') -PathType Leaf) -or !$metadataFile) {
        throw 'This mod requires an installed Windows IL2CPP copy of the game. In Steam > Properties > Betas, select None.'
    }
    return $folder
}

function Install-ImNotHumanKit([string]$folder, [scriptblock]$status) {
    & $status 8 'Checking the game and prerequisites...'
    $game = Resolve-GameFolder $folder
    $gameExeName = 'NoImNotAHuman'
    $detectedExe = Get-ChildItem -LiteralPath $game -Filter '*.exe' -File -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -eq 'NoImNotAHuman.exe' } |
        Select-Object -First 1
    if (!$detectedExe) {
        $detectedExe = Get-ChildItem -LiteralPath $game -Filter '*.exe' -File -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -notmatch 'CrashHandler|UnityCrash' } |
            Select-Object -First 1
    }
    if ($detectedExe) { $gameExeName = $detectedExe.BaseName }
    if (Get-Process -Name $gameExeName, 'NoImNotAHuman' -ErrorAction SilentlyContinue) {
        throw 'Close the game completely, then try again.'
    }
    $runtimeRoot = Join-Path $env:ProgramW6432 'dotnet\shared\Microsoft.WindowsDesktop.App'
    if (!(Get-ChildItem -LiteralPath $runtimeRoot -Directory -ErrorAction SilentlyContinue | Where-Object Name -Like '6.0.*')) {
        throw 'Install the .NET 6 Desktop Runtime (x64) from https://dotnet.microsoft.com/en-us/download/dotnet/6.0 and try again.'
    }

    $loaderEntry = Join-Path $game 'version.dll'
    $loaderCore = Join-Path $game 'MelonLoader\net6\MelonLoader.dll'
    $hasMelonLoader = (Test-Path -LiteralPath $loaderEntry -PathType Leaf) -and
                      (Test-Path -LiteralPath $loaderCore -PathType Leaf)
    if (!$hasMelonLoader -and (Test-Path -LiteralPath $loaderEntry)) {
        throw 'A different loader or a partial install already uses version.dll. Repair or remove that loader, then retry.'
    }

    $tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\') + '\'
    $temp = New-Item -ItemType Directory -Path (Join-Path $tempRoot ('ImNotHumanKit-' + [guid]::NewGuid()))
    try {
        $plugin = Join-Path $temp.FullName 'ImNotHumanKit.dll'
        & $status 23 'Downloading and verifying Im Not Human Kit...'
        $sums = Join-Path $temp.FullName 'SHA256SUMS.txt'
        Invoke-WebRequest -UseBasicParsing -Uri 'https://github.com/NaxloAi/laughing-telegram/releases/download/v0.1.1/SHA256SUMS.txt' -OutFile $sums -TimeoutSec 60
        $expectedHashLine = Get-Content -LiteralPath $sums | Where-Object { $_ -match 'ImNotHumanKit\.dll\s*$' } | Select-Object -First 1
        if (!$expectedHashLine) { throw 'SHA256SUMS.txt in the release does not list ImNotHumanKit.dll.' }
        $expectedHash = ($expectedHashLine.Trim() -split '\s+')[0]
        Download-Verified 'https://github.com/NaxloAi/laughing-telegram/releases/download/v0.1.1/ImNotHumanKit.dll' $plugin $expectedHash

        if (!$hasMelonLoader) {
            & $status 48 'Downloading and verifying MelonLoader...'
            $archive = Join-Path $temp.FullName 'MelonLoader.zip'
            Download-Verified 'https://github.com/LavaGang/MelonLoader/releases/download/v0.7.3/MelonLoader.x64.zip' $archive '5B2B2F3D1CD42B59EC886C5BDC2663EDAE87A0097A4F4A8F58C0965A99DDA416'
            $extract = Join-Path $temp.FullName 'loader'
            Add-Type -AssemblyName System.IO.Compression.FileSystem
            [IO.Compression.ZipFile]::ExtractToDirectory($archive, $extract)
        }
        else {
            & $status 58 'Using the existing MelonLoader installation.'
        }

        if (Get-Process -Name $gameExeName, 'NoImNotAHuman' -ErrorAction SilentlyContinue) {
            throw 'The game started while setup was downloading. Close the game and retry.'
        }

        & $status 76 'Installing the mod...'
        if (!$hasMelonLoader) {
            Copy-Item -LiteralPath (Join-Path $extract 'MelonLoader') -Destination $game -Recurse -Force
        }
        $mods = Join-Path $game 'Mods'
        New-Item -ItemType Directory -Path $mods -Force | Out-Null
        $target = Join-Path $mods 'ImNotHumanKit.dll'
        $staged = Join-Path $mods ('.ImNotHumanKit-' + [guid]::NewGuid() + '.tmp')
        try {
            Copy-Item -LiteralPath $plugin -Destination $staged
            if (Test-Path -LiteralPath $target -PathType Leaf) {
                $backup = $staged + '.bak'
                [IO.File]::Replace($staged, $target, $backup)
                Remove-Item -LiteralPath $backup -Force -ErrorAction SilentlyContinue
            }
            else {
                [IO.File]::Move($staged, $target)
            }
        }
        finally {
            if (Test-Path -LiteralPath $staged -PathType Leaf) {
                Remove-Item -LiteralPath $staged -Force -ErrorAction SilentlyContinue
            }
        }
        if (!$hasMelonLoader) {
            Copy-Item -LiteralPath (Join-Path $extract 'version.dll') -Destination $loaderEntry
        }

        & $status 100 'Installed. Launch the game from Steam, wait for the main menu, and press F5.'
    }
    finally {
        $tempPath = [IO.Path]::GetFullPath($temp.FullName)
        if ($tempPath.StartsWith($tempRoot, [StringComparison]::OrdinalIgnoreCase) -and $temp.Name -like 'ImNotHumanKit-*') {
            Remove-Item -LiteralPath $tempPath -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
}

function Show-Setup {
    Add-Type -AssemblyName System.Windows.Forms,System.Drawing
    [System.Windows.Forms.Application]::EnableVisualStyles()

    $ink = [Drawing.ColorTranslator]::FromHtml('#161A21')
    $surface = [Drawing.ColorTranslator]::FromHtml('#202731')
    $field = [Drawing.ColorTranslator]::FromHtml('#171E27')
    $line = [Drawing.ColorTranslator]::FromHtml('#4A5768')
    $muted = [Drawing.ColorTranslator]::FromHtml('#B9C4D3')
    $white = [Drawing.ColorTranslator]::FromHtml('#F7F1E8')
    $copper = [Drawing.ColorTranslator]::FromHtml('#FBB579')
    $errorColor = [Drawing.ColorTranslator]::FromHtml('#FFAA9B')
    $form = New-Object Windows.Forms.Form
    $form.Text = 'Im Not Human Kit Setup'
    $form.ClientSize = [Drawing.Size]::new(688, 416)
    $form.StartPosition = 'CenterScreen'
    $form.FormBorderStyle = 'FixedDialog'
    $form.AutoScaleMode = 'Dpi'
    $form.MaximizeBox = $false
    $form.BackColor = $ink
    $form.ForeColor = $white
    $form.Font = [Drawing.Font]::new('Segoe UI', 10)
    $form.Tag = $false
    $headingFont = [Drawing.Font]::new('Segoe UI', 22, [Drawing.FontStyle]::Bold)
    $boldFont = [Drawing.Font]::new('Segoe UI', 10, [Drawing.FontStyle]::Bold)

    function New-SetupPanel($parent, [int]$x, [int]$y, [int]$width, [int]$height, [Drawing.Color]$background) {
        $control = New-Object Windows.Forms.Panel
        $control.SetBounds($x, $y, $width, $height)
        $control.BackColor = $background
        $parent.Controls.Add($control)
        return $control
    }

    function New-SetupLabel($parent, [string]$text, [int]$x, [int]$y, [int]$width, [int]$height) {
        $control = New-Object Windows.Forms.Label
        $control.Text = $text
        $control.SetBounds($x, $y, $width, $height)
        $parent.Controls.Add($control)
        return $control
    }

    function New-SetupButton($parent, [string]$text, [int]$x, [int]$y, [int]$width, [switch]$Primary) {
        $control = New-Object Windows.Forms.Button
        $control.Text = $text
        $control.SetBounds($x, $y, $width, 40)
        $control.FlatStyle = 'Flat'
        $control.BackColor = $surface
        $control.ForeColor = $white
        $control.FlatAppearance.BorderColor = $line
        $control.FlatAppearance.MouseOverBackColor = [Drawing.ColorTranslator]::FromHtml('#303A48')
        $control.FlatAppearance.MouseDownBackColor = $field
        if ($Primary) {
            $control.Font = $boldFont
            $control.BackColor = $copper
            $control.ForeColor = $ink
            $control.FlatAppearance.BorderSize = 0
            $control.FlatAppearance.MouseOverBackColor = [Drawing.ColorTranslator]::FromHtml('#FFC997')
            $control.FlatAppearance.MouseDownBackColor = [Drawing.ColorTranslator]::FromHtml('#E69B61')
        }
        $parent.Controls.Add($control)
        return $control
    }

    $null = New-SetupPanel $form 26 23 38 3 $copper
    $title = New-SetupLabel $form 'Install Im Not Human Kit' 23 30 636 48
    $title.Font = $headingFont
    $intro = New-SetupLabel $form 'Set up the Im Not Human Kit mod for your installed copy of the game.' 25 86 635 27
    $intro.ForeColor = $muted

    $location = New-SetupPanel $form 26 126 636 126 $surface
    $folderLabel = New-SetupLabel $location 'Game folder' 15 13 250 22
    $folderLabel.Font = $boldFont

    $pathBox = New-Object Windows.Forms.TextBox
    $pathBox.AccessibleName = 'Game folder path'
    $pathBox.SetBounds(18, 46, 502, 27)
    $pathBox.BackColor = $field
    $pathBox.ForeColor = $white
    $location.Controls.Add($pathBox)
    $pathBox.Text = [string](Find-Game)
    $browse = New-SetupButton $location 'Browse...' 532 38 86
    $detect = New-SetupButton $location 'Detect Steam' 18 83 126
    $detect.Height = 31
    $hint = New-SetupLabel $location 'Select the folder containing NoImNotAHuman.exe.' 156 89 456 26
    $hint.ForeColor = $muted

    $statusCard = New-SetupPanel $form 26 266 636 88 $surface
    $statusTitle = New-SetupLabel $statusCard 'Ready to install' 15 10 464 21
    $statusTitle.Font = $boldFont
    $percentage = New-SetupLabel $statusCard '' 522 10 96 21
    $percentage.TextAlign = 'MiddleRight'
    $percentage.ForeColor = $copper
    $progressTrack = New-SetupPanel $statusCard 18 38 600 4 $line
    $progress = New-SetupPanel $progressTrack 0 0 0 4 $copper
    $feedback = New-SetupLabel $statusCard '' 15 49 608 37
    $feedback.ForeColor = $muted

    $close = New-SetupButton $form 'Close' 26 366 92
    $openFolder = New-SetupButton $form 'Open folder' 381 366 115
    $openFolder.Visible = $false
    $install = New-SetupButton $form 'Install mod' 510 366 152 -Primary
    $form.AcceptButton = $install
    $form.CancelButton = $close

    function Set-SetupState([string]$heading, [string]$detail, [int]$step = 0, [switch]$Failure) {
        $statusTitle.Text = $heading
        $statusTitle.ForeColor = if ($Failure) { $errorColor } elseif ($step -eq 100) { $copper } else { $white }
        $feedback.Text = $detail
        $percentage.Text = if ($step -gt 0) { "$step%" } else { '' }
        $progress.Width = [int]($progressTrack.ClientSize.Width * $step / 100)
    }

    $close.Add_Click({ $form.Close() })
    $form.Add_FormClosing({ param($sender, $eventArgs) if ($form.Tag) { $eventArgs.Cancel = $true } })
    $pathBox.Add_TextChanged({
        $install.Enabled = !$form.Tag -and ![string]::IsNullOrWhiteSpace($pathBox.Text)
        $openFolder.Visible = $false
        Set-SetupState 'Ready to install' 'Confirm the game folder, then select Install mod.'
    })
    $install.Enabled = ![string]::IsNullOrWhiteSpace($pathBox.Text)
    $initialDetail = if ($install.Enabled) {
        'Steam folder detected. Confirm the location or select Browse to change it.'
    } else {
        'Use Browse to locate your installed game, then select Install mod.'
    }
    Set-SetupState 'Ready to install' $initialDetail
    $openFolder.Add_Click({ Start-Process -FilePath 'explorer.exe' -ArgumentList ('"' + $pathBox.Text + '"') })
    $browse.Add_Click({
        $picker = New-Object Windows.Forms.FolderBrowserDialog
        $picker.Description = 'Select the folder containing NoImNotAHuman.exe'
        $picker.ShowNewFolderButton = $false
        if ($pathBox.Text -and (Test-Path -LiteralPath $pathBox.Text -PathType Container)) { $picker.SelectedPath = $pathBox.Text }
        try {
            if ($picker.ShowDialog($form) -eq 'OK') { $pathBox.Text = $picker.SelectedPath }
        }
        finally { $picker.Dispose() }
    })
    $detect.Add_Click({
        $detected = Find-Game
        if ($detected) {
            $pathBox.Text = $detected
            Set-SetupState 'Steam installation found' 'Confirm the folder, then select Install mod.'
        }
        else {
            Set-SetupState 'Select the game folder' 'Steam installation was not found. Use Browse to choose the folder manually.'
        }
    })
    $install.Add_Click({
        $form.Tag = $true
        $openFolder.Visible = $false
        $install.Text = 'Installing...'
        foreach ($control in @($pathBox, $browse, $detect, $install, $close)) { $control.Enabled = $false }
        try {
            Install-ImNotHumanKit $pathBox.Text {
                param($step, $detail)
                Set-SetupState 'Installing Im Not Human Kit' $detail $step
                $form.Update()
                $statusCard.Refresh()
            }
            Set-SetupState 'Installation complete' 'Launch the game from Steam, wait for the main menu, and press F5.' 100
            $openFolder.Visible = $true
        }
        catch {
            Set-SetupState 'Installation needs attention' $_.Exception.Message -Failure
        }
        finally {
            $form.Tag = $false
            $install.Text = 'Install mod'
            foreach ($control in @($pathBox, $browse, $detect, $install, $close)) { $control.Enabled = $true }
        }
    })
    try { $null = $form.ShowDialog() }
    finally {
        $form.Dispose()
        $headingFont.Dispose()
        $boldFont.Dispose()
    }
}

try {
    if ($env:NHK_GAME_DIR) {
        Install-ImNotHumanKit $env:NHK_GAME_DIR { param($step, $detail) Write-Host "[$step%] $detail" }
    }
    else {
        Show-Setup
    }
    exit 0
}
catch {
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
}
