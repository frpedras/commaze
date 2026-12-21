# TwitchAuth.ps1
# Twitch Device Code authentication and persistent token management.
# Compatible with Windows PowerShell 5.1.

$ErrorActionPreference = 'Stop'

# --------------------------------------------------
# CONFIGURATION
# --------------------------------------------------

$ClientId = 'v3eiw7cl2xijex1zl9mr7f5gm2a9ba'
$Scopes = 'user:read:chat'

$TokenDirectory = Join-Path $env:LOCALAPPDATA 'Commaze\Twitch'
$TokenFile = Join-Path $TokenDirectory 'refresh-token.dat'

$LauncherPath = Join-Path $PSScriptRoot '..\..\LaunchUnity.ps1'

# --------------------------------------------------
# DPAPI TOKEN STORAGE
# --------------------------------------------------

Add-Type -AssemblyName System.Security

function Save-RefreshToken {
    param([string]$RefreshToken)

    $bytes = [System.Text.Encoding]::UTF8.GetBytes($RefreshToken)

    $encrypted = [System.Security.Cryptography.ProtectedData]::Protect(
        $bytes,
        $null,
        [System.Security.Cryptography.DataProtectionScope]::CurrentUser
    )

    if (!(Test-Path $TokenDirectory)) {
        New-Item -ItemType Directory -Path $TokenDirectory -Force | Out-Null
    }

    $tempFile = "$TokenFile.tmp"

    [System.IO.File]::WriteAllBytes($tempFile, $encrypted)

    Move-Item -LiteralPath $tempFile -Destination $TokenFile -Force
}

function Get-RefreshToken {

    if (!(Test-Path $TokenFile)) {
        return $null
    }

    try {
        $encrypted = [System.IO.File]::ReadAllBytes($TokenFile)

        $bytes = [System.Security.Cryptography.ProtectedData]::Unprotect(
            $encrypted,
            $null,
            [System.Security.Cryptography.DataProtectionScope]::CurrentUser
        )

        return [System.Text.Encoding]::UTF8.GetString($bytes)
    }
    catch {
        throw 'Could not decrypt the saved Twitch token. You may need to authenticate again.'
    }
}

# --------------------------------------------------
# TWITCH DEVICE CODE AUTHENTICATION
# --------------------------------------------------

function Get-NewTokens {

    Write-Host ''
    Write-Host 'Starting Twitch authentication...' -ForegroundColor Cyan

    $device = Invoke-RestMethod `
        -Uri 'https://id.twitch.tv/oauth2/device' `
        -Method POST `
        -ContentType 'application/x-www-form-urlencoded' `
        -Body @{
            client_id = $ClientId
            scopes = $Scopes
        }

    Write-Host ''
    Write-Host 'Please authorize Commaze on Twitch.' -ForegroundColor Yellow
    Write-Host "Code: $($device.user_code)"
    Write-Host "URL: $($device.verification_uri)"
    Write-Host ''

    Start-Process $device.verification_uri

    $deadline = (Get-Date).AddSeconds($device.expires_in)
    $interval = $device.interval

    while ((Get-Date) -lt $deadline) {

        Start-Sleep -Seconds $interval

        try {
            $result = Invoke-RestMethod `
                -Uri 'https://id.twitch.tv/oauth2/token' `
                -Method POST `
                -ContentType 'application/x-www-form-urlencoded' `
                -Body @{
                    client_id = $ClientId
                    device_code = $device.device_code
                    grant_type = 'urn:ietf:params:oauth:grant-type:device_code'
                    scopes = $Scopes
                }

            return $result
        }
        catch {
            $errorText = $_.ErrorDetails.Message

            if ($errorText -match 'authorization_pending') {
                Write-Host 'Waiting for Twitch authorization...'
                continue
            }

            if ($errorText -match 'slow_down') {
                $interval += 5
                continue
            }

            throw 'Twitch authentication failed. Please try again.'
        }
    }

    throw 'Twitch authorization expired. Please launch again.'
}

# --------------------------------------------------
# REFRESH ACCESS TOKEN
# --------------------------------------------------

function Get-RefreshedTokens {
    param([string]$RefreshToken)

    return Invoke-RestMethod `
        -Uri 'https://id.twitch.tv/oauth2/token' `
        -Method POST `
        -ContentType 'application/x-www-form-urlencoded' `
        -Body @{
            client_id = $ClientId
            grant_type = 'refresh_token'
            refresh_token = $RefreshToken
        }
}

# --------------------------------------------------
# MAIN
# --------------------------------------------------

try {

    Write-Host ''
    Write-Host '=== COMMAZE TWITCH AUTHENTICATION ===' -ForegroundColor Cyan

    $refreshToken = Get-RefreshToken
    $tokens = $null

    if ($refreshToken) {

        Write-Host 'Found saved Twitch credentials. Refreshing...'

        try {
            $tokens = Get-RefreshedTokens -RefreshToken $refreshToken
        }
        catch {
            $errorText = $_.ErrorDetails.Message

            if ($errorText -match 'Invalid refresh token|invalid_grant') {
                Write-Host 'Saved refresh token is no longer valid.' -ForegroundColor Yellow
                $tokens = Get-NewTokens
            }
            else {
                throw 'Could not refresh Twitch authentication. Check your internet connection and try again.'
            }
        }
    }
    else {
        Write-Host 'No saved Twitch credentials found.'
        $tokens = Get-NewTokens
    }

    if (!$tokens.access_token -or !$tokens.refresh_token) {
        throw 'Twitch did not return a valid token pair.'
    }

    if ($tokens.scope -notcontains $Scopes) {
        throw 'The Twitch token does not contain the required user:read:chat permission. Please authorize again.'
    }

    # Save the rotated refresh token before doing anything else.
    Save-RefreshToken -RefreshToken $tokens.refresh_token

    # Make the access token available to Unity and its child processes.
    $env:TWITCH_USER_ACCESS_TOKEN = $tokens.access_token

    Write-Host ''
    Write-Host 'Twitch authentication successful!' -ForegroundColor Green
    Write-Host 'Starting Unity...'

    if (!(Test-Path $LauncherPath)) {
        throw "Unity launcher not found: $LauncherPath"
    }

    & $LauncherPath

}
catch {
    Write-Host ''
    Write-Host "ERROR: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}