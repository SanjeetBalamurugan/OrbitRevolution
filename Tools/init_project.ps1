param(
    [Parameter(Mandatory = $true)]
    [string]$Name,

    [string]$Namespace = "",
    [string]$Title = "",

    [string]$OldName = "StudioGame",
    [string]$OldNamespace = "Studio.Game",
    [string]$OldTitle = "Studio Game",

    [string[]]$IgnorePaths = @(),
    [switch]$KeepScript
)

$ErrorActionPreference = "Stop"

if ($Name -cnotmatch '^[A-Za-z][A-Za-z0-9]*$') {
    throw "Invalid project name."
}

if (-not $Namespace) {
    $Namespace = $Name
}

if ($Namespace -cnotmatch '^[A-Za-z][A-Za-z0-9]*(\.[A-Za-z][A-Za-z0-9]*)*$') {
    throw "Invalid namespace."
}

if (-not $Title) {
    $Title = $Name -creplace '([a-z0-9])([A-Z])', '$1 $2'
}

if (-not $OldName -or -not $OldNamespace -or -not $OldTitle) {
    throw "Old project identifiers cannot be empty."
}

$self = $PSCommandPath
$root = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$utf8 = [System.Text.UTF8Encoding]::new($false)

function Get-RelPath([string]$FullPath) {
    return [IO.Path]::GetRelativePath(
        $root, $FullPath
    ).Replace('\', '/')
}

# Ignore paths are additive.
$ignore = [System.Collections.Generic.List[string]]::new()

foreach ($p in @(
    '.git',
    '.godot',
    '.vs',
    '.idea',
    'bin',
    'obj',
    '_Source',
    'GDCommon',
    'GDCommons',
    '.github/workflows',
    'builds'
)) {
    $ignore.Add($p)
}

foreach ($p in $IgnorePaths) {
    $normalized = $p.Replace('\', '/').Trim('/')

    if ($normalized) {
        $ignore.Add($normalized)
    }
}

# Protect registered submodules.
$gm = Join-Path $root ".gitmodules"

if (Test-Path -LiteralPath $gm) {
    foreach ($line in Get-Content -LiteralPath $gm) {
        if ($line -match '^\s*path\s*=\s*(.+?)\s*$') {
            $p = $Matches[1].Trim('"').Replace('\', '/').Trim('/')
            $ignore.Add($p)
        }
    }
}

function Test-Ignored([string]$FullPath) {
    $rel = Get-RelPath $FullPath

    foreach ($q in $ignore) {
        if ($rel.Equals($q, [StringComparison]::OrdinalIgnoreCase)) {
            return $true
        }

        if ($rel.StartsWith("$q/", [StringComparison]::OrdinalIgnoreCase)) {
            return $true
        }

        if (("/$rel/").IndexOf(
            "/$q/",
            [StringComparison]::OrdinalIgnoreCase
        ) -ge 0) {
            return $true
        }
    }

    return $false
}

# Traverse only permitted directories.
function Get-ProjectFiles([string]$Directory) {
    foreach ($item in Get-ChildItem -LiteralPath $Directory -Force) {

        if (Test-Ignored $item.FullName) {
            continue
        }

        # Never follow symbolic links or junctions.
        if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) {
            continue
        }

        if ($item.PSIsContainer) {

            # Protect nested repositories.
            if (Test-Path -LiteralPath (Join-Path $item.FullName ".git")) {
                continue
            }

            Get-ProjectFiles $item.FullName
        }
        elseif ($item.FullName -ne $self) {
            $item
        }
    }
}

$textExt = [System.Collections.Generic.HashSet[string]]::new(
    [StringComparer]::OrdinalIgnoreCase
)

foreach ($ext in @(
    '.cs', '.csproj', '.sln', '.slnx',
    '.godot', '.tscn', '.tres',
    '.gd', '.gdshader', '.gdshaderinc',
    '.cfg', '.csv', '.md',
    '.yml', '.yaml', '.json',
    '.vdf', '.txt', '.props', '.targets'
)) {
    [void]$textExt.Add($ext)
}

$files = @(Get-ProjectFiles $root)

Write-Host "Skipping: $($ignore -join ', ')"

# Prepare single-pass replacements to prevent cascading changes.
$replacements = [System.Collections.Generic.Dictionary[string,string]]::new(
    [StringComparer]::Ordinal
)

$replacements.Add($OldNamespace, $Namespace)
$replacements.Add($OldTitle, $Title)
$replacements.Add($OldName, $Name)

$pattern = (
    $replacements.Keys |
    Sort-Object Length -Descending |
    ForEach-Object { [regex]::Escape($_) }
) -join '|'

$matcher = [regex]::new($pattern)

# Check filename conflicts before changing anything.
foreach ($f in $files) {
    if (-not $f.Name.Contains($OldName)) {
        continue
    }

    $newName = $f.Name.Replace($OldName, $Name)
    $destination = Join-Path $f.DirectoryName $newName

    if ($newName -ne $f.Name -and
        (Test-Path -LiteralPath $destination)) {
        throw "Rename destination already exists: $destination"
    }
}

# Replace project identifiers.
foreach ($f in $files) {
    if (-not $textExt.Contains($f.Extension)) {
        continue
    }

    $text = [IO.File]::ReadAllText($f.FullName)

    # Never modify Git LFS pointers.
    if ($text.StartsWith(
        "version https://git-lfs.github.com/spec/v1"
    )) {
        continue
    }

    $new = $matcher.Replace($text, {
        param($match)
        return $replacements[$match.Value]
    })

    if ($new -cne $text) {
        [IO.File]::WriteAllText(
            $f.FullName, $new, $utf8
        )

        Write-Host "Updated: $(Get-RelPath $f.FullName)"
    }
}

# Rename project files.
foreach ($f in $files) {
    if (-not $f.Name.Contains($OldName)) {
        continue
    }

    $newName = $f.Name.Replace($OldName, $Name)

    if ($newName -ceq $f.Name) {
        continue
    }

    Rename-Item `
        -LiteralPath $f.FullName `
        -NewName $newName

    Write-Host "Renamed: $($f.Name) -> $newName"
}

# Validate the initialized project.
if (-not (Test-Path -LiteralPath (
    Join-Path $root "$Name.csproj"
))) {
    throw "Initialized C# project was not found."
}

if (-not (Test-Path -LiteralPath (
    Join-Path $root "project.godot"
))) {
    throw "Godot project was not found."
}

# Remove stale root-level caches.
foreach ($d in @('.godot', 'bin', 'obj')) {
    $path = Join-Path $root $d

    if (Test-Path -LiteralPath $path) {
        Remove-Item -LiteralPath $path -Recurse -Force
    }
}

if (-not $KeepScript) {
    Remove-Item -LiteralPath $self -Force
}

Write-Host ""
Write-Host "Initialization complete."
Write-Host "Project:   $Name"
Write-Host "Namespace: $Namespace"
Write-Host "Title:     $Title"
Write-Host ""
Write-Host "Next: configure the Steam App ID and open Godot."
