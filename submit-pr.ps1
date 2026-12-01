param(
    [string]$Branch = "feature/ui-01-12"
)

$ErrorActionPreference = "Stop"
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$ClientId = "Ov23li4g1C3hqWizG52D"
$Scopes = "repo workflow user:email"

function Get-TokenFile {
    $dir = Join-Path $env:USERPROFILE ".internship-portal"
    if (-not (Test-Path $dir)) {
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
    }
    return Join-Path $dir "credentials.json"
}

function Save-Token {
    param([string]$Token, [string]$Login, [string]$Email)
    try {
        $payload = [ordered]@{
            token    = $Token
            login    = $Login
            email    = $Email
            saved_at = (Get-Date -Format "yyyy-MM-dd HH:mm:ss")
        } | ConvertTo-Json
        [System.IO.File]::WriteAllText((Get-TokenFile), $payload, [System.Text.UTF8Encoding]::new($false))
    } catch {
        Write-Host "[WARN] Khong the luu token: $_"
    }
}

function Load-Token {
    foreach ($name in @("GH_TOKEN", "GITHUB_TOKEN")) {
        $val = [Environment]::GetEnvironmentVariable($name)
        if (-not [string]::IsNullOrWhiteSpace($val)) {
            return $val.Trim()
        }
    }
    $path = Get-TokenFile
    if (Test-Path $path) {
        try {
            $data = Get-Content $path -Raw -Encoding UTF8 | ConvertFrom-Json
            if ($data.token) { return [string]$data.token }
        } catch {}
    }
    return $null
}

function Clear-Token {
    $path = Get-TokenFile
    if (Test-Path $path) {
        Remove-Item $path -Force -ErrorAction SilentlyContinue
    }
}

function Invoke-GitHubApi {
    param(
        [string]$Url,
        [string]$Method = "GET",
        [object]$Body = $null,
        [hashtable]$Headers = @{},
        [string]$ContentType = "application/json"
    )
    $reqHeaders = @{
        "Accept"               = "application/vnd.github+json"
        "User-Agent"           = "InternshipPortal-Tool/1.0"
        "X-GitHub-Api-Version" = "2022-11-28"
    }
    foreach ($k in $Headers.Keys) {
        $reqHeaders[$k] = $Headers[$k]
    }

    $params = @{
        Uri         = $Url
        Method      = $Method
        Headers     = $reqHeaders
        TimeoutSec  = 30
        UseBasicParsing = $true
    }
    if ($null -ne $Body) {
        if ($ContentType -eq "application/x-www-form-urlencoded") {
            $params["Body"] = $Body
            $params["ContentType"] = $ContentType
        } else {
            $json = if ($Body -is [string]) { $Body } else { ($Body | ConvertTo-Json -Depth 5) }
            $params["Body"] = [System.Text.Encoding]::UTF8.GetBytes($json)
            $params["ContentType"] = "application/json; charset=utf-8"
        }
    }

    try {
        $resp = Invoke-WebRequest @params
        $parsed = if ($resp.Content) { $resp.Content | ConvertFrom-Json } else { $null }
        return @{ Status = [int]$resp.StatusCode; Data = $parsed }
    } catch [System.Net.WebException] {
        $webResp = $_.Exception.Response
        $statusCode = if ($webResp) { [int]$webResp.StatusCode } else { 0 }
        $raw = ""
        if ($webResp) {
            try {
                $reader = New-Object System.IO.StreamReader($webResp.GetResponseStream())
                $raw = $reader.ReadToEnd()
                $reader.Close()
            } catch {}
        }
        $parsed = $null
        if ($raw) {
            try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = @{ message = $raw } }
        }
        return @{ Status = $statusCode; Data = $parsed }
    }
}

function Get-AuthenticatedUser {
    param([string]$Token)
    $res = Invoke-GitHubApi -Url "https://api.github.com/user" -Headers @{ "Authorization" = "Bearer $Token" }
    if ($res.Status -eq 200 -and $res.Data.login) {
        return $res.Data
    }
    return $null
}

function Start-DeviceFlow {
    Write-Host ""
    Write-Host "=============================================================="
    Write-Host "  UY QUYEN GITHUB BANG DEVICE CODE"
    Write-Host "=============================================================="

    $encodedScope = [System.Uri]::EscapeDataString($Scopes)
    $formBody = "client_id=$ClientId&scope=$encodedScope"
    $res = Invoke-GitHubApi -Url "https://github.com/login/device/code" -Method "POST" `
        -Body $formBody -ContentType "application/x-www-form-urlencoded" `
        -Headers @{ "Accept" = "application/json" }

    if ($res.Status -ne 200 -or -not $res.Data.device_code) {
        throw "Khong the khoi tao Device Flow: $($res.Data | ConvertTo-Json -Compress)"
    }

    $userCode = [string]$res.Data.user_code
    $deviceCode = [string]$res.Data.device_code
    $uri = if ($res.Data.verification_uri) { [string]$res.Data.verification_uri } else { "https://github.com/login/device" }
    $interval = if ($res.Data.interval) { [int]$res.Data.interval } else { 5 }
    $expiresIn = if ($res.Data.expires_in) { [int]$res.Data.expires_in } else { 900 }

    # Copy ma vao clipboard roi doc lai de chac chan (khong bao "da copy" khi that ra chua copy)
    $copied = $false
    try {
        Set-Clipboard -Value $userCode
        Start-Sleep -Milliseconds 200
        $copied = ((Get-Clipboard) -join "").Trim() -eq $userCode
    } catch {}
    if (-not $copied) {
        try { $userCode | clip; Start-Sleep -Milliseconds 200; $copied = ((Get-Clipboard) -join "").Trim() -eq $userCode } catch {}
    }

    Write-Host ""
    Write-Host "  1. Mo trang xac nhan:  $uri" -ForegroundColor Cyan
    Write-Host "  2. Nhap ma uy quyen:   $userCode" -ForegroundColor Yellow
    if ($copied) {
        Write-Host "     Da copy ma vao Clipboard, chi can bam Ctrl+V tren trang GitHub." -ForegroundColor Green
    } else {
        Write-Host "     Khong copy duoc vao Clipboard, hay go tay ma o tren." -ForegroundColor Red
    }
    Write-Host ""
    Write-Host "  Trinh duyet dang tu dong mo trang web..."
    Write-Host "  He thong dang cho ban bam [Authorize] tren GitHub..."
    Write-Host ""

    try {
        Start-Process $uri | Out-Null
    } catch {}

    $deadline = (Get-Date).AddSeconds($expiresIn)
    while ((Get-Date) -lt $deadline) {
        Start-Sleep -Seconds $interval
        $pollBody = "client_id=$ClientId&device_code=$([System.Uri]::EscapeDataString($deviceCode))&grant_type=$([System.Uri]::EscapeDataString('urn:ietf:params:oauth:grant-type:device_code'))"
        $poll = Invoke-GitHubApi -Url "https://github.com/login/oauth/access_token" -Method "POST" `
            -Body $pollBody -ContentType "application/x-www-form-urlencoded" `
            -Headers @{ "Accept" = "application/json" }

        if ($poll.Data.access_token) {
            return [string]$poll.Data.access_token
        }

        $err = [string]$poll.Data.error
        if ($err -eq "authorization_pending") { continue }
        if ($err -eq "slow_down") {
            $interval = if ($poll.Data.interval) { [int]$poll.Data.interval } else { $interval + 5 }
            continue
        }
        $desc = if ($poll.Data.error_description) { $poll.Data.error_description } else { $err }
        throw "Loi xac thuc: $desc"
    }

    throw "Ma Device Code da het han truoc khi ban hoan tat xac nhan."
}

function Get-AuthToken {
    $token = Load-Token
    if ($token) {
        $user = Get-AuthenticatedUser -Token $token
        if ($user) {
            Write-Host "[AUTH] Da nhan dien tai khoan GitHub: $($user.login)"
            return @{ Token = $token; User = $user }
        }
        Write-Host "[AUTH] Token luu tren may da het han, tien hanh cap quyen moi..."
        Clear-Token
    }

    $token = Start-DeviceFlow
    $user = Get-AuthenticatedUser -Token $token
    if (-not $user) { $user = @{ login = "unknown"; email = "" } }
    Save-Token -Token $token -Login ([string]$user.login) -Email ([string]$user.email)
    Write-Host "[OK] Uy quyen thanh cong cho tai khoan: $($user.login)"
    return @{ Token = $token; User = $user }
}

function Get-RepoSlug {
    $url = (& git remote get-url origin 2>$null | Out-String).Trim()
    while (-not $url) {
        Write-Host ""
        Write-Host "[CHU Y] Chua cau hinh Git Remote 'origin' cho kho nay."
        $entered = (Read-Host "Nhap URL GitHub repository (vd: https://github.com/Username/InternshipPortal)").Trim()
        if ($entered) {
            & git remote add origin $entered
            if ($LASTEXITCODE -eq 0) { $url = $entered }
        }
    }

    if ($url -match "github\.com[:/]([^/]+)/([^/\.]+)(?:\.git)?") {
        return @{ Url = $url; Owner = $Matches[1]; Repo = $Matches[2] }
    }
    throw "Khong nhan dien duoc dinh dang GitHub tu URL: $url"
}

Write-Host "==================================================="
Write-Host " [1/3] Kiem tra uy quyen GitHub..."
Write-Host "==================================================="
$auth = Get-AuthToken
$token = $auth.Token
$user = $auth.User

Write-Host ""
Write-Host "==================================================="
Write-Host " [2/3] Day ma nguon len GitHub..."
Write-Host "==================================================="
$slug = Get-RepoSlug
$owner = $slug.Owner
$repo = $slug.Repo

$authPushUrl = "https://x-access-token:$token@github.com/$owner/$repo.git"
Write-Host "Dang day nhanh $Branch len $owner/$repo..."
$prevEap = $ErrorActionPreference
$ErrorActionPreference = "Continue"
$pushOutput = & git push $authPushUrl "$($Branch):$($Branch)" --force 2>&1 | Out-String
$pushExit = $LASTEXITCODE
$ErrorActionPreference = $prevEap

$prHead = $Branch
$prHeadQuery = "$($owner):$($Branch)"

if ($pushExit -ne 0) {
    $safeOutput = $pushOutput -replace [regex]::Escape($token), "***"
    $login = [string]$user.login
    $isDenied = ($safeOutput -match "403|Permission .* denied") -and $login -and ($login -ne "unknown") -and ($login -ne $owner)

    if ($isDenied) {
        Write-Host "[INFO] Tai khoan '$login' khong co quyen push truc tiep vao $owner/$repo. Thu fork ve '$login/$repo'..."
        $headers = @{ "Authorization" = "Bearer $token" }
        $forkRes = Invoke-GitHubApi -Url "https://api.github.com/repos/$owner/$repo/forks" -Method "POST" -Headers $headers -Body @{}

        if ($forkRes.Status -in @(200, 201, 202)) {
            $forkRepo = if ($forkRes.Data.name) { [string]$forkRes.Data.name } else { $repo }
            $forkPushUrl = "https://x-access-token:$token@github.com/$login/$forkRepo.git"

            # Doi GitHub tao xong fork (neu moi tao)
            $forkPushExit = 1
            for ($i = 0; $i -lt 5; $i++) {
                if ($i -gt 0) { Start-Sleep -Seconds 2 }
                $prevEap2 = $ErrorActionPreference
                $ErrorActionPreference = "Continue"
                $forkOut = & git push $forkPushUrl "$($Branch):$($Branch)" --force 2>&1 | Out-String
                $forkPushExit = $LASTEXITCODE
                $ErrorActionPreference = $prevEap2
                if ($forkPushExit -eq 0) { break }
            }

            if ($forkPushExit -eq 0) {
                Write-Host "[OK] Da push thanh cong len fork $login/$forkRepo ($Branch)!"
                $prHead = "$($login):$($Branch)"
                $prHeadQuery = "$($login):$($Branch)"
            } else {
                $safeForkOut = $forkOut -replace [regex]::Escape($token), "***"
                Write-Host "[ERROR] Khong the push len fork $login/$forkRepo`: $safeForkOut"
                exit 1
            }
        } else {
            Write-Host "[ERROR] Khong co quyen push vao $owner/$repo cho tai khoan '$login'."
            Write-Host "        Chi tiet: $safeOutput"
            Write-Host "[HINT] Ban co the:"
            Write-Host "       1) Neu muon dung tai khoan khac co quyen ghi vao $owner/$repo, hay xoa file:"
            Write-Host "          $(Get-TokenFile)"
            Write-Host "          roi chay lai script va dang nhap dung tai khoan tren GitHub."
            Write-Host "       2) Hoac bam Fork thu cong tren GitHub roi chay: gh repo fork $owner/$repo --remote"
            exit 1
        }
    } else {
        Write-Host "[ERROR] Loi khi day code: $safeOutput"
        exit 1
    }
} else {
    Write-Host "[OK] Da push thanh cong nhanh $Branch!"
}

Write-Host ""
Write-Host "==================================================="
Write-Host " [3/3] Tu dong tao Pull Request vao main..."
Write-Host "==================================================="
$headers = @{ "Authorization" = "Bearer $token" }
$repoRes = Invoke-GitHubApi -Url "https://api.github.com/repos/$owner/$repo" -Headers $headers
$baseBranch = if ($repoRes.Data -and $repoRes.Data.default_branch) { [string]$repoRes.Data.default_branch } else { "main" }

$pullsRes = Invoke-GitHubApi -Url "https://api.github.com/repos/$owner/$repo/pulls?head=$prHeadQuery&base=$baseBranch&state=open" -Headers $headers
if ($pullsRes.Status -eq 200 -and $pullsRes.Data -and $pullsRes.Data.Count -gt 0) {
    $prUrl = [string]$pullsRes.Data[0].html_url
    Write-Host ""
    Write-Host "[OK] Pull Request da co san tren GitHub:"
    Write-Host "     => $prUrl"
    try { Start-Process $prUrl | Out-Null } catch {}
    exit 0
}

$prTitle = if ($env:PR_TITLE) { $env:PR_TITLE } else { "style(ui): cap nhat giao dien (01/12)" }
$prBody = if ($env:PR_BODY) { $env:PR_BODY.Replace("\n", "`n") } else { "Cap nhat giao dien (01/12)." }

$createRes = Invoke-GitHubApi -Url "https://api.github.com/repos/$owner/$repo/pulls" -Method "POST" `
    -Headers $headers `
    -Body @{
        title = $prTitle
        head  = $prHead
        base  = $baseBranch
        body  = $prBody
    }

if ($createRes.Status -eq 201 -and $createRes.Data.html_url) {
    $prUrl = [string]$createRes.Data.html_url
    Write-Host ""
    Write-Host "==================================================="
    Write-Host " [THANH CONG] DA TU DONG TAO PULL REQUEST!"
    Write-Host " URL: $prUrl"
    Write-Host "==================================================="
    try { Start-Process $prUrl | Out-Null } catch {}
} else {
    $compareUrl = "https://github.com/$owner/$repo/compare/$baseBranch...$prHead`?expand=1"
    Write-Host "[NOTE] Link tao PR tren trinh duyet: $compareUrl"
    try { Start-Process $compareUrl | Out-Null } catch {}
}
