<#
.SYNOPSIS
    在校园网（github.com 直连被拦）时把提交推送到 GitHub。

.DESCRIPTION
    现象：git push 报 fatal: unable to connect to github.com:443
    原因：DNS 把 github.com 解析到被校园网拦掉的入口，而 GitHub 其它入口是通的。

    做法：
      1. 先试直连；
      2. 不通就逐个试已知入口（140.82.112.3 等），用
         -c http.curloptResolve=github.com:443:<ip> 让 git 连通的 IP，
         TLS 仍按 github.com 校验（不是关闭安全验证）；
      3. 每轮失败等 15 秒；
      4. 最后比对远端与本地 HEAD。

.PARAMETER Rounds
    重试轮数，默认 5。

.EXAMPLE
    ./scripts/push.ps1

.EXAMPLE
    ./scripts/push.ps1 -Rounds 10
#>
[CmdletBinding()]
param(
    [int]$Rounds = 5,
    [string]$Remote = 'origin',
    [string]$Branch = ''
)

# 原生命令（git/curl）把 stderr 当错误输出，Stop 会让脚本直接中断；这里靠 $LASTEXITCODE 判断结果
$ErrorActionPreference = 'Continue'

function Write-Step([string]$Text) { Write-Host "==> $Text" -ForegroundColor Cyan }
function Write-Ok([string]$Text) { Write-Host "  OK  $Text" -ForegroundColor Green }
function Write-Note([string]$Text) { Write-Host "  !!  $Text" -ForegroundColor Yellow }
function Write-Dim([string]$Text) { Write-Host "      $Text" -ForegroundColor DarkGray }

$repoRoot = Split-Path -Parent $PSScriptRoot

if (-not (Test-Path (Join-Path $repoRoot '.git'))) {
    Write-Error "没找到 Git 仓库：$repoRoot"
}

Push-Location $repoRoot

try {
    if ([string]::IsNullOrWhiteSpace($Branch)) {
        $Branch = (git rev-parse --abbrev-ref HEAD).Trim()
    }

    $localHead = (git rev-parse HEAD).Trim()

    Write-Step "仓库：$repoRoot"
    Write-Host "  分支：$Branch"
    Write-Host "  本地 HEAD：$($localHead.Substring(0, 7))"

    $dirty = git status --porcelain
    if ($dirty) {
        Write-Note '还有未提交的改动，本次只推已提交的部分：'
        $dirty | Select-Object -First 8 | ForEach-Object { Write-Dim $_ }
    }

    $candidates = @('140.82.112.3', '140.82.113.3', '140.82.114.4')

    try {
        $dns = (Resolve-DnsName github.com -Type A -ErrorAction SilentlyContinue | Where-Object { $_.IPAddress } | Select-Object -First 1).IPAddress
        if ($dns -and $candidates -notcontains $dns) { $candidates += $dns }
    } catch {
        # 解析失败不影响主流程
    }

    function Test-GitHubIp([string]$Ip) {
        if (Get-Command curl.exe -ErrorAction SilentlyContinue) {
            $code = & curl.exe -sS -o NUL -w '%{http_code}' --max-time 6 --resolve "github.com:443:$Ip" https://github.com/ 2>$null
            return $code -in @('200', '301', '302')
        }

        $tcp = Test-NetConnection -ComputerName $Ip -Port 443 -WarningAction SilentlyContinue
        return [bool]$tcp.TcpTestSucceeded
    }

    $pushed = $false
    $usedIp = $null

    for ($round = 1; $round -le $Rounds -and -not $pushed; $round++) {
        Write-Step "第 $round/$Rounds 轮"

        git push $Remote $Branch 2>&1 | Out-Null

        if ($LASTEXITCODE -eq 0) {
            Write-Ok '直连推送成功'
            $pushed = $true
        } else {
            Write-Note '直连失败，尝试其它 GitHub 入口…'

            foreach ($ip in $candidates) {
                if (-not (Test-GitHubIp $ip)) {
                    Write-Dim "$ip 不可达，跳过"
                    continue
                }

                Write-Dim "使用入口 $ip"
                git -c "http.curloptResolve=github.com:443:$ip" push $Remote $Branch 2>&1 | Out-Null

                if ($LASTEXITCODE -eq 0) {
                    Write-Ok "推送成功（经 $ip）"
                    $pushed = $true
                    $usedIp = $ip
                    break
                }

                Write-Note "经 $ip 推送失败"
            }
        }

        if (-not $pushed -and $round -lt $Rounds) {
            Write-Dim '等 15 秒再试…'
            Start-Sleep -Seconds 15
        }
    }

    Write-Step '校验远端与本地是否一致'

    $remoteHead = $null

    if ($usedIp) {
        $line = (git -c "http.curloptResolve=github.com:443:$usedIp" ls-remote --heads $Remote $Branch 2>$null | Select-Object -First 1)
    } else {
        $line = (git ls-remote --heads $Remote $Branch 2>$null | Select-Object -First 1)
    }

    if ($line) { $remoteHead = ($line -split '\s+')[0] }

    if (-not $pushed) {
        Write-Host ''
        Write-Host '推送没有成功。' -ForegroundColor Red
        Write-Host '可选办法：' -ForegroundColor Yellow
        Write-Host '  1. 切到手机热点再跑一次'
        Write-Host '  2. 稍后再试（校园网时好时坏）'
        Write-Host '  3. 用代理：$env:HTTPS_PROXY = "http://127.0.0.1:端口"'
        exit 1
    }

    if ($remoteHead -and $remoteHead -eq $localHead) {
        Write-Ok "已同步：$($localHead.Substring(0, 7)) = $Remote/$Branch"
    } elseif ($remoteHead) {
        Write-Note "推送命令成功，但远端 HEAD 是 $($remoteHead.Substring(0, 7))"
    } else {
        Write-Dim '拿不到远端 HEAD（网络抖动），以推送结果为准'
    }

    Write-Dim 'CI 会在几十秒内自动跑'
    exit 0
}
finally {
    Pop-Location
}