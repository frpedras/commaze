param(
    [switch]$CheckOnly
)

$ErrorActionPreference = 'Stop'

try {
    $projectPath = (Resolve-Path -LiteralPath $PSScriptRoot).Path
    $versionFile = Join-Path $projectPath 'ProjectSettings\ProjectVersion.txt'
    $versionLine = Get-Content -LiteralPath $versionFile |
        Where-Object { $_ -match '^m_EditorVersion:\s*(\S+)\s*$' } |
        Select-Object -First 1
    if (-not $versionLine -or $versionLine -notmatch '^m_EditorVersion:\s*(\S+)\s*$') {
        throw 'Could not determine the Unity version from ProjectSettings/ProjectVersion.txt.'
    }
    $version = $Matches[1]

    $editorPath = $env:UNITY_EDITOR_PATH
    if ([string]::IsNullOrWhiteSpace($editorPath)) {
        $editorPath = Join-Path $env:ProgramFiles "Unity\Hub\Editor\$version\Editor\Unity.exe"
    }
    if (-not (Test-Path -LiteralPath $editorPath -PathType Leaf)) {
        throw "Unity $version was not found at '$editorPath'. Set UNITY_EDITOR_PATH to the full path of the matching Unity.exe and run the launcher again."
    }
    $editorPath = (Resolve-Path -LiteralPath $editorPath).Path

    if ($CheckOnly) {
        Write-Output "Unity Editor: $editorPath"
        Write-Output "Project: $projectPath"
        exit 0
    }

    Start-Process -FilePath $editorPath -ArgumentList @('-projectPath', ('"{0}"' -f $projectPath)) -WorkingDirectory $projectPath
    Write-Output "Opened Unity $version for $projectPath."
}
catch {
    Write-Error $_.Exception.Message -ErrorAction Continue
    exit 1
}
