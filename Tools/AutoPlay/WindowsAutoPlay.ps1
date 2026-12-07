param([string]$ReportOnly, [string]$PlayerPath, [string]$BuildOnly, [string]$LoadFolder, [string]$Snapshot)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../..").Path
$reportRoot = Join-Path $root 'AutoPlayReports'
$settingsPath = Join-Path $reportRoot 'launcher_settings.json'
$inv = [Globalization.CultureInfo]::InvariantCulture
$scriptPath = $PSCommandPath
$profileNames = [ordered]@{ balanced = '균형'; rush = '러시'; grow = '성장'; careful = '신중' }

# ───────────────────────── 공통: 숫자·결과 읽기 ─────────────────────────

function Num($text) {
    $value = 0.0
    if ([double]::TryParse([string]$text, [Globalization.NumberStyles]::Float, $inv, [ref]$value)) { return $value }
    return 0.0
}
function Median($values) {
    $list = @($values | Sort-Object)
    if (!$list.Count) { return $null }
    $mid = [int][Math]::Floor($list.Count / 2)
    if ($list.Count % 2) { return [double]$list[$mid] }
    return ([double]$list[$mid - 1] + [double]$list[$mid]) / 2
}
function Avg($values) {
    $list = @($values)
    if (!$list.Count) { return $null }
    return ($list | Measure-Object -Average).Average
}
function ReadCsv($path) {
    if (!(Test-Path -LiteralPath $path)) { return @() }
    try { return @(Import-Csv -LiteralPath $path -Encoding UTF8) } catch { return @() }
}
# 한 판의 결과: run.csv + waves.csv + milestones.csv (게임 폴더 하나)
function Read-Result($runCsv) {
    $row = @(ReadCsv $runCsv) | Select-Object -First 1
    if (!$row) { return $null }
    $dir = Split-Path -LiteralPath $runCsv
    $waveCount = [int](Num $row.wave_count); if ($waveCount -le 0) { $waveCount = 8 }
    return [pscustomobject]@{
        Dir = $dir; Run = $row; WaveCount = $waveCount
        Win = ([int](Num $row.waves)) -ge $waveCount
        Waves = @(ReadCsv (Join-Path $dir 'waves.csv'))
        Milestones = @(ReadCsv (Join-Path $dir 'milestones.csv'))
    }
}
function Read-Results($folder) {
    @(Get-ChildItem -LiteralPath $folder -Filter run.csv -File -Recurse -ErrorAction SilentlyContinue | ForEach-Object { Read-Result $_.FullName } | Where-Object { $_ })
}
# 종료 사유 → 짧은 결과
function Classify($result) {
    if (!$result) { return '오류' }
    $ending = [string]$result.Run.ending
    if ($result.Win) { return '격퇴' }
    if ($ending -match '^예외') { return '오류' }
    if ($ending -match '^사용자 중지') { return '중지' }
    return '미달'
}
function Batch-Setting($folder, $name) {
    $file = Join-Path $folder 'batch.txt'
    if (!(Test-Path -LiteralPath $file)) { return $null }
    $line = @(Get-Content -LiteralPath $file -Encoding UTF8 | Where-Object { $_ -like "$name=*" }) | Select-Object -First 1
    if ($line) { return $line.Substring($name.Length + 1) }
    return $null
}

# ───────────────────────── 집계 표 ─────────────────────────

function Profile-Stats($results) {
    foreach ($g in ($results | Group-Object { $_.Run.profile })) {
        $wins = @($g.Group | Where-Object Win)
        [pscustomobject]@{
            Profile = $g.Name; Count = $g.Count; Wins = $wins.Count
            Rate = $wins.Count / $g.Count
            AvgTime = Avg ($wins | ForEach-Object { Num $_.Run.play_min })
            MedTime = Median ($wins | ForEach-Object { Num $_.Run.play_min })
            Days = Avg ($wins | ForEach-Object { Num $_.Run.days })
            Floors = Avg ($g.Group | ForEach-Object { Num $_.Run.floors })
            WavesAvg = Avg ($g.Group | ForEach-Object { Num $_.Run.waves })
            Lv = Avg ($g.Group | ForEach-Object { Num $_.Run.lv_avg })
            Wipes = Avg ($g.Group | ForEach-Object { Num $_.Run.wipes })
            Gold = Avg ($g.Group | ForEach-Object { Num $_.Run.gold })
            Wall = Avg ($g.Group | ForEach-Object { Num $_.Run.wall_min })
        }
    }
}
function Fmt($value, $format) { if ($null -eq $value) { return '—' }; return $value.ToString($format) }
function Delta($now, $baseline) {
    if (!$baseline -or !$baseline.ContainsKey($now.Profile)) { return '—' }
    $b = $baseline[$now.Profile]
    $parts = @(('격퇴율 {0:+0;-0;0}%p' -f (($now.Rate - $b.Rate) * 100)))
    if ($null -ne $now.AvgTime -and $null -ne $b.AvgTime) { $parts += ('시간 {0:+0.0;-0.0;0}분' -f ($now.AvgTime - $b.AvgTime)) }
    return $parts -join ' · '
}
function Profile-Rows($results, $baseline) {
    $out = New-Object Collections.ArrayList
    foreach ($s in (Profile-Stats $results)) {
        [void]$out.Add(@($s.Profile, $s.Count, "$($s.Wins)/$($s.Count)", ('{0:P0}' -f $s.Rate), (Fmt $s.AvgTime '0.0'), (Fmt $s.MedTime '0.0'), (Fmt $s.Days '0.0'),
            (Fmt $s.Floors '0.0'), (Fmt $s.Lv '0.0'), (Fmt $s.Wipes '0.0'), (Fmt $s.Gold 'N0'), (Fmt $s.Wall '0.0'), (Delta $s $baseline)))
    }
    return , $out
}
function Wave-Rows($results) {
    $out = New-Object Collections.ArrayList
    $firsts = @{} # wave → play_min of each run's first hold
    foreach ($r in $results) {
        $seen = @{}
        foreach ($w in $r.Waves) {
            $n = [int](Num $w.wave)
            if ($w.result -ne '격퇴' -or $seen.ContainsKey($n)) { continue }
            $seen[$n] = $true
            if (!$firsts.ContainsKey($n)) { $firsts[$n] = New-Object Collections.ArrayList }
            [void]$firsts[$n].Add((Num $w.play_min))
        }
    }
    $rows = @($results | ForEach-Object { $_.Waves })
    foreach ($g in ($rows | Group-Object { [int](Num $_.wave) } | Sort-Object { [int]$_.Name })) {
        $held = @($g.Group | Where-Object result -eq '격퇴')
        $first = if ($firsts.ContainsKey([int]$g.Name)) { $firsts[[int]$g.Name] } else { @() }
        [void]$out.Add(@("$($g.Name)차", $g.Count, $held.Count, ($g.Count - $held.Count), ('{0:P0}' -f ($held.Count / $g.Count)),
            (Fmt (Avg ($g.Group | ForEach-Object { Num $_.lv_avg })) '0.0'), (Fmt (Avg ($g.Group | ForEach-Object { Num $_.defenders })) '0'),
            (Fmt (Avg ($g.Group | ForEach-Object { Num $_.fallen })) '0.0'), "$($first.Count)/$($results.Count)", (Fmt (Median $first) '0.0')))
    }
    return , $out
}
function Milestone-Rows($results) {
    $rows = @(foreach ($r in $results) { foreach ($m in ($r.Milestones | Where-Object { $_.event -notlike '*(종료)' })) { [pscustomobject]@{ Event = $m.event; Min = Num $m.play_min; Day = Num $m.day; Lv = Num $m.lv_avg } } })
    $out = New-Object Collections.ArrayList
    foreach ($g in ($rows | Group-Object Event | Sort-Object { Median ($_.Group | ForEach-Object Min) })) {
        $mins = @($g.Group | ForEach-Object Min)
        [void]$out.Add(@($g.Name, "$($g.Count)/$($results.Count)", (Fmt (Median ($g.Group | ForEach-Object Day)) '0'), (Fmt (Median $mins) '0.0'),
            (Fmt (($mins | Measure-Object -Minimum).Minimum) '0.0'), (Fmt (($mins | Measure-Object -Maximum).Maximum) '0.0'), (Fmt (Median ($g.Group | ForEach-Object Lv)) '0.0')))
    }
    return , $out
}

# 비교 기준: 같은 난이도의 바로 전 배치 (runs.csv가 있는 것)
function Find-Baseline($folder) {
    if (!(Test-Path -LiteralPath $reportRoot)) { return $null }
    $name = Split-Path -Leaf $folder
    $difficulty = Batch-Setting $folder 'difficulty'; if (!$difficulty) { $difficulty = '보통' }
    foreach ($dir in (Get-ChildItem -LiteralPath $reportRoot -Directory -Filter 'win_*' | Where-Object { $_.Name -lt $name } | Sort-Object Name -Descending)) {
        $d = Batch-Setting $dir.FullName 'difficulty'; if (!$d) { $d = '보통' }
        if ($d -ne $difficulty -or !(Test-Path (Join-Path $dir.FullName 'runs.csv'))) { continue }
        $results = @(ReadCsv (Join-Path $dir.FullName 'runs.csv') | Where-Object { $_.profile } | ForEach-Object {
            $count = [int](Num $_.wave_count); if ($count -le 0) { $count = 8 }
            [pscustomobject]@{ Run = $_; WaveCount = $count; Win = ([int](Num $_.waves)) -ge $count }
        })
        if ($results.Count -lt 3) { continue } # (a smoke test is no baseline)
        $stats = @{}
        foreach ($s in (Profile-Stats $results)) { $stats[$s.Profile] = $s }
        return [pscustomobject]@{ Name = $dir.Name; Stats = $stats; Count = $results.Count }
    }
    return $null
}

function Md-Table($header, $rows) {
    $lines = @(('| ' + ($header -join ' | ') + ' |'), ('|' + (($header | ForEach-Object { '---' }) -join '|') + '|'))
    foreach ($r in $rows) { $lines += ('| ' + (($r | ForEach-Object { [string]$_ }) -join ' | ') + ' |') }
    return $lines
}

# 배치 폴더 하나 → 통합 CSV + briefing.md
function Report($folder, $baseline) {
    $results = @(Read-Results $folder)
    if (!$results.Count) { return '저장된 결과 없음. 런을 선택해 기록 탭과 worker 로그를 확인하세요.' }
    $results | ForEach-Object { $_.Run | Select-Object @{ n = 'run'; e = { $_.profile + ' / ' + $_.seed } }, * } |
        Export-Csv (Join-Path $folder 'runs.csv') -Encoding UTF8 -NoTypeInformation
    if ($null -eq $baseline) { $baseline = Find-Baseline $folder }
    $base = if ($baseline) { $baseline.Stats } else { $null }
    $lines = @('# 자동 플레이 테스트 브리핑', '', "저장된 결과: $($results.Count)판")
    $settings = Join-Path $folder 'batch.txt'
    if (Test-Path $settings) { $lines += '', ((Get-Content $settings -Encoding UTF8) -join ' · ') }
    if ($baseline) { $lines += "비교 기준: $($baseline.Name) ($($baseline.Count)판)" }
    $lines += '', '## 프로필별 결과', ''
    $lines += Md-Table @('프로필', '표본', '최종 격퇴', '격퇴율', '격퇴 평균(분)', '격퇴 중앙(분)', '격퇴 일차', '돌파 층', '평균 Lv', '전멸', '최종 금화', '계산(분)', '기준 대비') (Profile-Rows $results $base)
    $lines += '', ('종료 사유: ' + (($results | Group-Object { $_.Run.ending } | Sort-Object Count -Descending | ForEach-Object { "$($_.Name) $($_.Count)판" }) -join ' · '))
    $waveRows = (Wave-Rows $results)
    if ($waveRows.Count) {
        $lines += '', '## 웨이브', ''
        $lines += Md-Table @('웨이브', '시도', '격퇴', '실패', '시도당 격퇴', '평균 Lv', '방어 인원', '평균 쓰러짐', '격퇴한 판', '첫 격퇴 중앙(분)') $waveRows
        $hardest = $waveRows | Sort-Object { Num ($_[4] -replace '[^\d.]', '') } | Select-Object -First 1
        if ($hardest) { $lines += '', "가장 막힌 웨이브: $($hardest[0]) (시도당 격퇴 $($hardest[4]), 실패 $($hardest[3])회)" }
    }
    $mileRows = (Milestone-Rows $results)
    if ($mileRows.Count) {
        $lines += '', '## 진행 시점 (중앙값)', ''
        $lines += Md-Table @('사건', '도달 판', '일차', '플레이(분)', '최소', '최대', '평균 Lv') $mileRows
    }
    $runDirs = @($results | ForEach-Object Dir)
    foreach ($name in @('economy', 'coverage', 'milestones', 'boss_portal', 'tournaments', 'outliers', 'waves')) {
        $rows = @(foreach ($dir in $runDirs) {
            $file = Join-Path $dir "$name.csv"
            if (Test-Path -LiteralPath $file) { ReadCsv $file | Select-Object @{ n = 'run'; e = { $dir.Substring($folder.Length + 1) } }, * }
        })
        if ($rows.Count) { $rows | Export-Csv (Join-Path $folder ($name + '_all.csv')) -NoTypeInformation -Encoding UTF8 }
        if ($name -eq 'economy' -and $rows.Count) {
            $ledger = @($rows | Group-Object resource, category | ForEach-Object {
                [pscustomobject]@{ resource = $_.Group[0].resource; category = $_.Group[0].category
                    income = ($_.Group | ForEach-Object { Num $_.in } | Measure-Object -Sum).Sum; expense = ($_.Group | ForEach-Object { Num $_.out } | Measure-Object -Sum).Sum }
            })
            $ledger | Export-Csv (Join-Path $folder 'economy_totals.csv') -NoTypeInformation -Encoding UTF8
            $gold = @($ledger | Where-Object resource -eq '금화')
            if ($gold.Count) {
                $lines += '', '## 금화 흐름 (판당 평균)', ''
                $n = $results.Count
                $top = @($gold | Sort-Object { $_.income + $_.expense } -Descending | Select-Object -First 10 | ForEach-Object {
                    , @($_.category, ('{0:N0}' -f ($_.income / $n)), ('{0:N0}' -f ($_.expense / $n)), ('{0:N0}' -f (($_.income - $_.expense) / $n))) })
                $lines += Md-Table @('항목', '수입', '지출', '순') $top
            }
            $lines += '', '## 그 밖의 재화'
            foreach ($r in ($ledger | Where-Object resource -ne '금화' | Group-Object resource)) {
                $a = $r.Group | Sort-Object income -Descending | Select-Object -First 1
                $b = $r.Group | Sort-Object expense -Descending | Select-Object -First 1
                $lines += "- $($r.Name): 최대 수입 $($a.category) ($($a.income)), 최대 지출 $($b.category) ($($b.expense))"
            }
        }
        if ($name -eq 'coverage' -and $rows.Count) {
            $never = @($rows | Group-Object action | Where-Object { !($_.Group | Where-Object { (Num $_.done) -gt 0 }) } | ForEach-Object Name)
            $lines += '', ('성공 기록이 없는 시도: ' + $(if ($never.Count) { $never -join ', ' } else { '없음' }))
        }
        if ($name -eq 'outliers' -and $rows.Count) {
            $lines += '', '## 밸런스 검토 후보 (개별 판 기준)'
            foreach ($item in ($rows | Group-Object what, name | Sort-Object Count -Descending | Select-Object -First 10)) {
                $candidate = $item.Group[0]
                $lines += "- $($candidate.what) — $($candidate.name): $(@($item.Group.run | Sort-Object -Unique).Count)판에서 검출"
            }
        }
    }
    $result = $lines -join [Environment]::NewLine
    Set-Content -LiteralPath (Join-Path $folder 'briefing.md') -Value $result -Encoding UTF8
    return $result
}

# ───────────────────────── 빌드 (작업용 사본 .validate) ─────────────────────────

function Find-Unity {
    $version = ((Get-Content (Join-Path $root 'ProjectSettings/ProjectVersion.txt') | Where-Object { $_ -like 'm_EditorVersion:*' }) -split ':\s*')[1].Trim()
    $hubs = @("$env:ProgramFiles\Unity\Hub\Editor", 'D:\Program Files\Unity\Hub\Editor')
    $secondary = Join-Path $env:APPDATA 'UnityHub\secondaryInstallPath.json'
    if (Test-Path $secondary) { try { $hubs = @((Get-Content $secondary -Raw | ConvertFrom-Json)) + $hubs } catch { } }
    foreach ($hub in $hubs) {
        if (!$hub) { continue }
        $exe = Join-Path $hub "$version\Editor\Unity.exe"
        if (Test-Path -LiteralPath $exe) { return $exe }
    }
    return $null
}

if ($BuildOnly) {
    $log = Join-Path $root 'AutoPlayBuild\launcher_build.log'
    New-Item -ItemType Directory -Force (Split-Path $log) | Out-Null
    Set-Content -LiteralPath $log -Value '' -Encoding UTF8
    function Say($text) { Add-Content -LiteralPath $log -Value ('{0:HH:mm:ss} {1}' -f (Get-Date), $text) -Encoding UTF8 }
    try {
        $copy = Join-Path $root '.validate'
        if (!(Test-Path (Join-Path $copy 'Assets'))) { throw '작업용 사본(.validate)이 없습니다. 에디터의 자동 플레이 창에서 사본을 먼저 만드세요.' }
        $busy = @(Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object { $_.CommandLine -like '*.validate*' })
        if ($busy.Count) { throw '다른 Unity가 작업용 사본을 쓰는 중입니다. 끝난 뒤 다시 빌드하세요.' }
        $unity = Find-Unity
        if (!$unity) { throw 'ProjectVersion.txt 버전의 Unity.exe를 찾지 못했습니다.' }
        Say '사본 동기화 중'
        foreach ($pair in @(@('Assets\_project\1.Script', @('/XD', 'Capture')), @('Assets\_project\Data\SoulMercenaries', @()), @('Assets\Resources', @()))) {
            $robo = @((Join-Path $root $pair[0]), (Join-Path $copy $pair[0]), '/E', '/NFL', '/NDL', '/NJH', '/NJS', '/NP') + $pair[1]
            & robocopy @robo | Out-Null
            if ($LASTEXITCODE -ge 8) { throw "사본 동기화 실패: $($pair[0]) (robocopy $LASTEXITCODE)" }
        }
        $backend = if ((Split-Path -Leaf $BuildOnly) -eq 'IL2CPP') { 'il2cpp' } else { 'mono' }
        $unityLog = Join-Path $copy 'autoplay_build.log'
        for ($try = 1; $try -le 2; $try++) {
            Remove-Item -LiteralPath $unityLog -ErrorAction SilentlyContinue
            Say $(if ($try -eq 1) { 'Unity 빌드 중' } else { 'Unity가 빌드 전에 멈춰 한 번 더 시도' })
            $argLine = '-batchmode -nographics -projectPath "{0}" -buildTarget Win64 -executeMethod SoulAutoPlay.SoulAutoPlayBuild.Build -autoplayBackend {1} -autoplayBuildOut "{2}" -logFile "{3}"' -f $copy, $backend, $BuildOnly, $unityLog
            $p = Start-Process -FilePath $unity -ArgumentList $argLine -WindowStyle Hidden -PassThru
            $p.WaitForExit()
            $text = if (Test-Path $unityLog) { [IO.File]::ReadAllText($unityLog) } else { '' }
            if ($text -match 'AUTOPLAY BUILD Succeeded') { Say '빌드 완료'; exit 0 }
            if ($text -match 'AUTOPLAY BUILD|error CS') { break }
            Start-Sleep -Seconds 8
        }
        $reason = @($text -split "`n" | Where-Object { $_ -match 'error CS|BuildFailedException:|^Exception:' } | Select-Object -First 3) -join ' / '
        if (!$reason) { $reason = '.validate\autoplay_build.log 확인' }
        throw "빌드 실패 — $reason"
    } catch { Say $_.Exception.Message; exit 1 }
}

if ($ReportOnly) { Report (Resolve-Path -LiteralPath $ReportOnly).Path $null; return }

# ───────────────────────── 창 ─────────────────────────

Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type -ReferencedAssemblies System.Windows.Forms -TypeDefinition @'
using System;
using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Forms;
public class SoulListSorter : IComparer
{
    public int Column; public bool Desc;
    static bool Key(string s, out double v)
    {
        v = 0;
        var m = Regex.Match(s ?? "", @"-?\d[\d,]*(\.\d+)?");
        return m.Success && double.TryParse(m.Value.Replace(",", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out v);
    }
    public int Compare(object a, object b)
    {
        var x = ((ListViewItem)a).SubItems; var y = ((ListViewItem)b).SubItems;
        string sx = Column < x.Count ? x[Column].Text : "", sy = Column < y.Count ? y[Column].Text : "";
        double vx, vy;
        int r = Key(sx, out vx) && Key(sy, out vy) ? vx.CompareTo(vy) : 0;
        if (r == 0) r = string.Compare(sx, sy, StringComparison.CurrentCulture);
        return Desc ? -r : r;
    }
}
'@
[Windows.Forms.Application]::EnableVisualStyles()

$saved = $null
if (Test-Path $settingsPath) { try { $saved = Get-Content $settingsPath -Raw -Encoding UTF8 | ConvertFrom-Json } catch { } }
function Saved($name, $fallback) { if ($saved -and $null -ne $saved.$name) { return $saved.$name }; return $fallback }

$form = New-Object Windows.Forms.Form
$form.Text = 'Soul AutoPlay — Windows 테스트'
$form.Font = New-Object Drawing.Font('Malgun Gothic', 9)
$form.ClientSize = New-Object Drawing.Size(1180, 820)
$form.MinimumSize = New-Object Drawing.Size(960, 640)
$form.StartPosition = 'CenterScreen'
function Control($type, $caption, $x, $y, $w, $h, $anchor) {
    $c = New-Object "Windows.Forms.$type"
    $c.Text = $caption
    $c.SetBounds($x, $y, $w, $h)
    if ($anchor) { $c.Anchor = $anchor }
    $form.Controls.Add($c)
    return $c
}
function Number($x, $y, $w, $min, $max, $value, $decimals) {
    $n = Control NumericUpDown '' $x $y $w 24
    $n.DecimalPlaces = $decimals; $n.Minimum = $min; $n.Maximum = $max
    $n.Value = [decimal][Math]::Min($max, [Math]::Max($min, [double]$value))
    return $n
}

# 1행: 실행 파일 · 빌드
$null = Control Label '실행 파일' 12 16 75 21
$exe = Control TextBox '' 90 12 780 24 'Top, Left, Right'
$exe.Text = @('IL2CPP/SoulAutoPlay.exe', 'Mono/SoulAutoPlay.exe', 'SoulAutoPlay.exe') | ForEach-Object { Join-Path "$root/AutoPlayBuild" $_ } | Where-Object { Test-Path $_ } | Select-Object -First 1
if (Saved 'exe' $null) { if (Test-Path (Saved 'exe' '')) { $exe.Text = Saved 'exe' '' } }
if ($PlayerPath) { $exe.Text = $PlayerPath }
$browse = Control Button '찾기' 878 11 70 26 'Top, Right'
$build = Control Button '빌드' 954 11 70 26 'Top, Right'
$buildInfo = Control Label '' 90 40 1080 18 'Top, Left, Right'
$buildInfo.ForeColor = [Drawing.Color]::DimGray

# 2행: 프로필 · 시드 · 난이도 · 직업
$null = Control Label '프로필' 12 68 75 21
$checks = [ordered]@{}
$x = 90
foreach ($key in $profileNames.Keys) {
    $checks[$key] = Control CheckBox $profileNames[$key] $x 64 62 24
    $x += 66
}
$picked = @(Saved 'profiles' @('balanced'))
foreach ($key in $checks.Keys) { $checks[$key].Checked = $picked -contains $key }
$null = Control Label '시드' 366 68 36 21
$seeds = Control TextBox (Saved 'seeds' '1-3') 406 64 150 24
$null = Control Label '난이도' 572 68 50 21
$difficulty = Control ComboBox '' 624 64 90 24
$difficulty.DropDownStyle = 'DropDownList'
[void]$difficulty.Items.AddRange(@('보통', '어려움', '최상'))
$difficulty.SelectedIndex = [int](Saved 'difficulty' 0)
$null = Control Label '직업' 730 68 36 21
$bundles = Control ComboBox '' 768 64 150 24
$bundles.DropDownStyle = 'DropDownList'
[void]$bundles.Items.AddRange(@('난이도 해금 기준', '전 직업'))
$bundles.SelectedIndex = [int](Saved 'bundles' 0)

# 3행: 숫자 설정
$null = Control Label '일수 상한' 12 100 75 21
$days = Number 90 96 65 1 365 (Saved 'days' 20) 0
$null = Control Label '동시 실행' 170 100 70 21
$cpu = [Environment]::ProcessorCount
$parallel = Number 245 96 60 1 ([Math]::Max(20, $cpu)) (Saved 'parallel' ([Math]::Min(10, $cpu))) 0
$null = Control Label '골드 배율' 320 100 70 21
$gold = Number 395 96 65 0.1 100 (Saved 'gold' 1) 2
$null = Control Label '판당 상한(분)' 475 100 95 21
$wall = Number 572 96 65 1 1440 (Saved 'wall' 120) 0
$null = Control Label '시드당 반복' 652 100 80 21
$repeats = Number 734 96 55 1 100 (Saved 'repeats' 1) 0
$lowPriority = Control CheckBox '낮은 우선순위' 806 98 120 22
$lowPriority.Checked = [bool](Saved 'lowPriority' $true)

# 4행: 버튼
$start = Control Button '실행' 12 132 100 30
$stop = Control Button '중지' 118 132 100 30
$copy = Control Button '브리핑 복사' 236 132 110 30
$open = Control Button '결과 폴더' 352 132 100 30
$load = Control Button '이전 결과' 458 132 100 30
$stop.Enabled = $false

# 5행: 진행
$bar = Control ProgressBar '' 12 172 260 20
$progress = Control Label '대기 중' 282 174 890 20 'Top, Left, Right'

# 아래: 런 목록 / 탭
$split = New-Object Windows.Forms.SplitContainer
$split.SetBounds(12, 200, 1156, 608)
$split.Anchor = 'Top, Bottom, Left, Right'
$split.Orientation = 'Horizontal'
$form.Controls.Add($split)
$split.SplitterDistance = 300

function New-List($columns) {
    $lv = New-Object Windows.Forms.ListView
    $lv.View = 'Details'; $lv.FullRowSelect = $true; $lv.HideSelection = $false; $lv.MultiSelect = $false; $lv.GridLines = $true
    $lv.Dock = 'Fill'
    foreach ($column in $columns) { [void]$lv.Columns.Add($column[0], [int]$column[1]) }
    $sorter = New-Object SoulListSorter
    $lv.Tag = $sorter
    $lv.Add_ColumnClick({
        param($s, $e)
        $sort = $s.Tag
        if ($sort.Column -eq $e.Column) { $sort.Desc = !$sort.Desc } else { $sort.Column = $e.Column; $sort.Desc = $false }
        $s.ListViewItemSorter = $sort
        $s.Sort()
    })
    return $lv
}
function Fill($lv, $rows) {
    $lv.BeginUpdate()
    try {
        $lv.ListViewItemSorter = $null
        $lv.Items.Clear()
        foreach ($r in $rows) {
            $item = $lv.Items.Add([string]$r[0])
            for ($i = 1; $i -lt $r.Count; $i++) { [void]$item.SubItems.Add([string]$r[$i]) }
        }
    } finally { $lv.EndUpdate() }
}
function New-Text {
    $t = New-Object Windows.Forms.RichTextBox
    $t.Dock = 'Fill'; $t.ReadOnly = $true; $t.WordWrap = $false; $t.ScrollBars = 'Both'; $t.BackColor = [Drawing.Color]::White
    return $t
}

$C = @{ Run = 0; Result = 1; Time = 2; Floor = 3; Wave = 4; Lv = 5; Tier = 6; Gold = 7; Wall = 8; State = 9 }
$list = New-List @(@('런', 150), @('결과', 50), @('게임 시간', 90), @('층', 40), @('웨이브', 60), @('평균 Lv', 60), @('토너먼트', 75), @('금화', 85), @('실제 경과', 75), @('현재 상태', 420))
$split.Panel1.Controls.Add($list)
$menu = New-Object Windows.Forms.ContextMenuStrip
$menuFolder = $menu.Items.Add('폴더 열기')
$menuLog = $menu.Items.Add('로그 열기')
$menuSummary = $menu.Items.Add('요약 파일 열기')
$list.ContextMenuStrip = $menu

$tabs = New-Object Windows.Forms.TabControl
$tabs.Dock = 'Fill'
$split.Panel2.Controls.Add($tabs)
function Tab($title, $control) {
    $page = New-Object Windows.Forms.TabPage $title
    $page.Controls.Add($control)
    $tabs.TabPages.Add($page)
    return $page
}
$detail = New-Text
$null = Tab '선택한 런' $detail
$summaryPanel = New-Object Windows.Forms.Panel
$summaryPanel.Dock = 'Fill'
$summaryList = New-List @(@('프로필', 60), @('완료', 45), @('최종 격퇴', 70), @('격퇴율', 55), @('격퇴 평균(분)', 90), @('격퇴 중앙(분)', 90), @('격퇴 일차', 65), @('돌파 층', 60), @('평균 Lv', 60), @('전멸', 50), @('최종 금화', 80), @('계산(분)', 65), @('기준 대비', 240))
$baselineLabel = New-Object Windows.Forms.Label
$baselineLabel.Dock = 'Top'; $baselineLabel.Height = 22; $baselineLabel.ForeColor = [Drawing.Color]::DimGray; $baselineLabel.Padding = New-Object Windows.Forms.Padding(4, 4, 0, 0)
$summaryPanel.Controls.Add($summaryList)
$summaryPanel.Controls.Add($baselineLabel)
$null = Tab '프로필 요약' $summaryPanel
$waveList = New-List @(@('웨이브', 60), @('시도', 50), @('격퇴', 50), @('실패', 50), @('시도당 격퇴', 85), @('평균 Lv', 60), @('방어 인원', 70), @('평균 쓰러짐', 80), @('격퇴한 판', 75), @('첫 격퇴 중앙(분)', 115))
$null = Tab '웨이브' $waveList
$mileList = New-List @(@('사건', 180), @('도달 판', 70), @('일차', 50), @('플레이(분)', 80), @('최소', 60), @('최대', 60), @('평균 Lv', 60))
$null = Tab '진행 시점' $mileList
$briefing = New-Text
$null = Tab '브리핑' $briefing
$logBox = New-Text
$null = Tab '기록' $logBox

function Log($text) {
    $logBox.AppendText(('{0:HH:mm:ss} {1}' -f (Get-Date), $text) + [Environment]::NewLine)
}

# ── 상태 ──
$state = @{
    folder = $null; queue = [Collections.Generic.Queue[string]]::new(); active = @{}; rows = @{}; remaining = @{}; results = @{}
    fail = 0; done = 0; next = 0; total = 0; report = ''; cancel = $false; baseline = $null; started = $null; walls = [Collections.Generic.List[double]]::new()
    build = $null; runAfterBuild = $false; dirty = $false; summaryAt = [datetime]::MinValue
}
$timer = New-Object Windows.Forms.Timer
$timer.Interval = 800
$buildTimer = New-Object Windows.Forms.Timer
$buildTimer.Interval = 1000

function Save-Settings {
    try {
        New-Item -ItemType Directory -Force $reportRoot | Out-Null
        [pscustomobject]@{
            exe = $exe.Text; profiles = @($checks.Keys | Where-Object { $checks[$_].Checked }); seeds = $seeds.Text
            difficulty = $difficulty.SelectedIndex; bundles = $bundles.SelectedIndex; days = [int]$days.Value; parallel = [int]$parallel.Value
            gold = [double]$gold.Value; wall = [int]$wall.Value; repeats = [int]$repeats.Value; lowPriority = $lowPriority.Checked
        } | ConvertTo-Json | Set-Content -LiteralPath $settingsPath -Encoding UTF8
    } catch { }
}

# ── 빌드 정보: 빌드 시각과 그 뒤에 바뀐 게임 파일 ──
function Stale-Files {
    $player = $exe.Text
    $info = if ($player) { Join-Path (Split-Path $player) 'build.txt' } else { $null }
    if (!$info -or !(Test-Path -LiteralPath $info)) { return $null }
    $time = [datetime]::ParseExact((Get-Content -LiteralPath $info -TotalCount 1).Trim(), 'yyyy-MM-dd HH:mm:ss', $inv)
    @(Get-ChildItem -LiteralPath (Join-Path $root 'Assets\_project\1.Script'), (Join-Path $root 'Assets\_project\Data\SoulMercenaries') -Recurse -File -ErrorAction SilentlyContinue |
        Where-Object { ($_.Extension -eq '.cs' -or $_.Extension -eq '.asset') -and $_.LastWriteTime -gt $time -and $_.FullName -notmatch '\\Editor\\' } | Sort-Object LastWriteTime -Descending)
}
function Refresh-BuildInfo {
    $player = $exe.Text
    $info = if ($player) { Join-Path (Split-Path $player) 'build.txt' } else { $null }
    if (!$info -or !(Test-Path -LiteralPath $info)) { $buildInfo.Text = '빌드 정보 없음'; $buildInfo.ForeColor = [Drawing.Color]::Firebrick; return }
    $lines = @(Get-Content -LiteralPath $info)
    $stale = @(Stale-Files)
    $state.stale = $stale.Count
    if ($stale.Count) {
        $names = ($stale | Select-Object -First 3 | ForEach-Object Name) -join ', '
        $buildInfo.Text = "빌드 $($lines[0]) · $($lines[1]) · 빌드 후 바뀐 게임 파일 $($stale.Count)개 ($names$(if ($stale.Count -gt 3) { ' …' }))"
        $buildInfo.ForeColor = [Drawing.Color]::Firebrick
    } else {
        $buildInfo.Text = "빌드 $($lines[0]) · $($lines[1]) · 최신"
        $buildInfo.ForeColor = [Drawing.Color]::DimGray
    }
}

function Set-Busy($running) {
    $start.Enabled = !$running -and !$state.build
    $build.Enabled = !$running -and !$state.build
    $load.Enabled = !$running
    $stop.Enabled = $running
}

function Start-Build($thenRun) {
    $player = $exe.Text
    $out = if ($player) { Split-Path $player } else { Join-Path $root 'AutoPlayBuild\Mono' }
    try {
        $script = $scriptPath
        $state.build = Start-Process powershell.exe -ArgumentList ('-NoProfile -ExecutionPolicy RemoteSigned -File "{0}" -BuildOnly "{1}"' -f $script, $out) -WindowStyle Hidden -PassThru
        $null = $state.build.Handle
        $state.runAfterBuild = $thenRun
        $state.buildStarted = Get-Date
        Set-Busy $false
        $buildTimer.Start()
        Log "빌드 시작 → $out"
    } catch { $progress.Text = "빌드 실행 실패: $($_.Exception.Message)" }
}
$build.Add_Click({ Start-Build $false })
$buildTimer.Add_Tick({
    $p = $state.build
    if (!$p) { $buildTimer.Stop(); return }
    $log = Join-Path $root 'AutoPlayBuild\launcher_build.log'
    $last = if (Test-Path $log) { @(Get-Content -LiteralPath $log -Encoding UTF8 | Where-Object { $_ }) | Select-Object -Last 1 } else { '' }
    $elapsed = (Get-Date) - $state.buildStarted
    if (!$p.HasExited) { $progress.Text = "빌드 중 $([int]$elapsed.TotalMinutes)분 $($elapsed.Seconds)초 · $last"; return }
    $buildTimer.Stop()
    $ok = $p.ExitCode -eq 0
    $state.build = $null
    Log $last
    $progress.Text = $(if ($ok) { '빌드 완료' } else { $last })
    Refresh-BuildInfo
    Set-Busy $false
    if ($ok -and $state.runAfterBuild) { Start-Run }
})

$browse.Add_Click({
    $dialog = New-Object Windows.Forms.OpenFileDialog
    $dialog.Filter = '테스트 실행 파일|SoulAutoPlay.exe'
    if ($dialog.ShowDialog() -eq 'OK') { $exe.Text = $dialog.FileName; Refresh-BuildInfo }
    $dialog.Dispose()
})
$copy.Add_Click({ if ($state.report) { [Windows.Forms.Clipboard]::SetText($state.report) } })
$open.Add_Click({ if ($state.folder) { Invoke-Item -LiteralPath $state.folder } })

# ── 런 목록의 한 줄 ──
function Row-Folder($row) { return [string]$row.Name }
function Selected-Row { if ($list.SelectedItems.Count) { return $list.SelectedItems[0] }; return $null }
function Open-Path($path) { if ($path -and (Test-Path -LiteralPath $path)) { Invoke-Item -LiteralPath $path } }
$menuFolder.Add_Click({ $r = Selected-Row; if ($r) { Open-Path (Row-Folder $r) } })
$menuLog.Add_Click({ $r = Selected-Row; if ($r) { Open-Path (@(Get-ChildItem -LiteralPath (Row-Folder $r) -Filter 'worker_*.log' -ErrorAction SilentlyContinue) | Select-Object -First 1).FullName } })
$menuSummary.Add_Click({ $r = Selected-Row; if ($r) { Open-Path (@(Get-ChildItem -LiteralPath (Row-Folder $r) -Filter 'summary.txt' -Recurse -ErrorAction SilentlyContinue) | Select-Object -First 1).FullName } })
$list.Add_DoubleClick({ $r = Selected-Row; if ($r) { Open-Path (Row-Folder $r) } })
$list.Add_SelectedIndexChanged({ $r = Selected-Row; if ($r) { $detail.Text = [string]$r.Tag } })

$colors = @{ '격퇴' = [Drawing.Color]::ForestGreen; '미달' = [Drawing.Color]::DarkOrange; '오류' = [Drawing.Color]::Firebrick; '중지' = [Drawing.Color]::Gray }

function Job-Label($job, $count) {
    $parts = $job.Split(':')
    $name = if ($profileNames.Contains($parts[0])) { $profileNames[$parts[0]] } else { $parts[0] }
    if ($state.repeats -gt 1) { return "$name #$($parts[1]) · $count/$($state.repeats)" }
    return "$name #$($parts[1])"
}

# 끝난 판 하나를 줄에 채움 (결과·색·요약)
function Finish-Row($row, $folder, $exitText, $result) {
    if (!$result) {
        $file = @(Get-ChildItem -LiteralPath $folder -Filter run.csv -File -Recurse -ErrorAction SilentlyContinue) | Select-Object -First 1
        if ($file) { $result = Read-Result $file.FullName }
    }
    $kind = Classify $result
    $row.SubItems[$C.Result].Text = $kind
    $row.ForeColor = $colors[$kind]
    if ($result) {
        $r = $result.Run
        $state.results[$result.Dir] = $result
        $row.SubItems[$C.Time].Text = "$($r.days)일 · $('{0:0}' -f (Num $r.play_min))분"
        $row.SubItems[$C.Floor].Text = $r.floors
        $row.SubItems[$C.Wave].Text = "$($r.waves)/$($result.WaveCount)"
        $row.SubItems[$C.Lv].Text = '{0:0.0}' -f (Num $r.lv_avg)
        $row.SubItems[$C.Gold].Text = '{0:N0}' -f (Num $r.gold)
        $row.SubItems[$C.Wall].Text = '{0:0.0}분' -f (Num $r.wall_min)
        $row.SubItems[$C.State].Text = $r.ending
        $summary = Join-Path $result.Dir 'summary.txt'
        $row.Tag = if (Test-Path -LiteralPath $summary) { [IO.File]::ReadAllText($summary) } else { $r.ending }
    } else {
        $row.SubItems[$C.State].Text = $exitText
        $log = @(Get-ChildItem -LiteralPath $folder -Filter 'worker_*.log' -ErrorAction SilentlyContinue) | Select-Object -First 1
        $tail = if ($log) { @(Get-Content -LiteralPath $log.FullName -Encoding UTF8 -ErrorAction SilentlyContinue | Where-Object { $_ -match 'Exception|Error|error|AUTOPLAY' } | Select-Object -Last 25) -join [Environment]::NewLine } else { '' }
        $row.Tag = $exitText + [Environment]::NewLine + [Environment]::NewLine + $tail
        Log "$($row.Text): $exitText"
    }
    if ($row.Selected) { $detail.Text = [string]$row.Tag }
}

function Refresh-Summary {
    $state.dirty = $false; $state.summaryAt = Get-Date
    $results = @($state.results.Values)
    $base = if ($state.baseline) { $state.baseline.Stats } else { $null }
    Fill $summaryList (Profile-Rows $results $base)
    Fill $waveList (Wave-Rows $results)
    Fill $mileList (Milestone-Rows $results)
    $baselineLabel.Text = if ($state.baseline) { "비교 기준: $($state.baseline.Name) ($($state.baseline.Count)판, 같은 난이도의 직전 배치)" } else { '비교 기준 없음 (같은 난이도의 이전 배치 없음)' }
}

# ── 실행 ──
function Start-Run {
    try {
        $player = Get-Item -LiteralPath $exe.Text
        if ($player.Name -ne 'SoulAutoPlay.exe' -or !(Test-Path (Join-Path $player.DirectoryName 'SoulAutoPlay_Data'))) { throw '유효한 테스트 빌드의 SoulAutoPlay.exe를 선택하세요.' }
        $ids = @(foreach ($part in $seeds.Text.Split(',')) {
            if ($part.Trim() -notmatch '^(\d{1,9})(?:-(\d{1,9}))?$') { throw '시드는 1-5 또는 1,3,7 형식으로 입력하세요.' }
            $a = [int]$Matches[1]
            $b = if ($Matches[2]) { [int]$Matches[2] } else { $a }
            if ($b -lt $a -or ($b - $a) -ge 1000) { throw '시드 범위는 오름차순, 최대 1,000개입니다.' }
            $a..$b
        })
        $state.queue.Clear()
        foreach ($key in $checks.Keys) {
            if ($checks[$key].Checked) { foreach ($id in ($ids | Sort-Object -Unique)) { $state.queue.Enqueue(('{0}:{1}' -f $key, $id)) } }
        }
        if (!$state.queue.Count) { throw '프로필을 하나 이상 선택하세요.' }
        Save-Settings
        $state.remaining = @{}; $state.rows = @{}; $state.results = @{}; $state.walls.Clear()
        $list.Items.Clear(); $detail.Clear(); $briefing.Clear()
        $state.repeats = [int]$repeats.Value; $state.total = $state.queue.Count * $state.repeats; $state.done = 0; $state.next = 0; $state.fail = 0; $state.cancel = $false; $state.report = ''
        $state.player = $player; $state.limit = [int]$parallel.Value; $state.started = Get-Date
        $rate = $gold.Value.ToString($inv)
        $diffArg = @('normal', 'hard', 'extreme')[$difficulty.SelectedIndex]
        $bundleArg = if ($bundles.SelectedIndex -eq 1) { 4 } else { 0 }
        $state.args = "-autoplayDays $($days.Value) -autoplayWall $($wall.Value) -autoplayGoldRate $rate -autoplayDifficulty $diffArg -autoplayBundles $bundleArg"
        $state.folder = Join-Path $reportRoot ('win_' + (Get-Date -Format 'yyyyMMdd_HHmmss_fff'))
        New-Item -ItemType Directory -Path $state.folder | Out-Null
        $buildLine = if (Test-Path (Join-Path $player.DirectoryName 'build.txt')) { (Get-Content (Join-Path $player.DirectoryName 'build.txt') -TotalCount 1) } else { '?' }
        @("jobs=$($state.total)", "profiles=$((@($checks.Keys | Where-Object { $checks[$_].Checked }) | ForEach-Object { $profileNames[$_] }) -join ',')", "seeds=$($seeds.Text)",
            "difficulty=$($difficulty.Text)", "jobs_open=$($bundles.Text)", "days=$($days.Value)", "goldRate=$rate", "workers=$($state.limit)", "repeats=$($state.repeats)", "build=$buildLine") |
            Set-Content (Join-Path $state.folder 'batch.txt') -Encoding UTF8
        $state.baseline = Find-Baseline $state.folder
        Refresh-Summary
        $bar.Maximum = [Math]::Max(1, $state.total); $bar.Value = 0
        Log "실행: $($state.total)판 · $($difficulty.Text) · $($bundles.Text) · 동시 $($state.limit) → $(Split-Path -Leaf $state.folder)"
        Set-Busy $true
        $timer.Start()
    } catch { $progress.Text = $_.Exception.Message }
}
$start.Add_Click({
    Refresh-BuildInfo
    if ($state.stale) {
        $answer = [Windows.Forms.MessageBox]::Show("빌드 후 게임 파일 $($state.stale)개가 바뀌었습니다. 빌드한 뒤 실행할까요?`n(아니요: 지금 빌드로 실행)", '테스트 빌드', 'YesNoCancel', 'Question')
        if ($answer -eq 'Cancel') { return }
        if ($answer -eq 'Yes') { Start-Build $true; return }
    }
    Start-Run
})

function Stop-Workers {
    $state.cancel = $true
    $state.queue.Clear()
    $state.stopAt = [DateTime]::UtcNow.AddSeconds(10)
    $stop.Enabled = $false
    foreach ($id in $state.active.Keys) {
        New-Item -ItemType File -Force (Join-Path $state.active[$id].Folder "status_$id.txt.stop") | Out-Null
    }
    Log '중지 요청'
}
$stop.Add_Click({ Stop-Workers })
$form.Add_FormClosing({
    param($sender, $eventArgs)
    Save-Settings
    if ($timer.Enabled) {
        $eventArgs.Cancel = $true
        if (!$state.cancel) { Stop-Workers }
    }
})

# 이전 배치를 창에 불러와 다시 집계
function Load-Batch($folder) {
        $state.folder = $folder; $state.results = @{}; $state.repeats = 1
        $list.Items.Clear(); $detail.Clear()
        foreach ($file in (Get-ChildItem -LiteralPath $folder -Filter run.csv -File -Recurse)) {
            $result = Read-Result $file.FullName
            if (!$result) { continue }
            $workFolder = Split-Path $result.Dir
            $row = $list.Items.Add("$($result.Run.profile) #$($result.Run.seed)")
            $row.Name = $workFolder
            for ($col = 1; $col -lt $C.Count; $col++) { [void]$row.SubItems.Add('—') }
            Finish-Row $row $workFolder '' $result
        }
        if ($list.Items.Count) { $list.Items[0].Selected = $true }
        $state.baseline = Find-Baseline $folder
        Refresh-Summary
        $state.report = Report $folder $state.baseline
        $briefing.Text = $state.report
        $progress.Text = "불러옴: $(Split-Path -Leaf $folder) · $($state.results.Count)판"
        Log $progress.Text
}
$load.Add_Click({
    $dialog = New-Object Windows.Forms.FolderBrowserDialog
    $dialog.SelectedPath = $reportRoot
    $dialog.Description = '불러올 배치 폴더 (AutoPlayReports\win_*)'
    if ($dialog.ShowDialog() -eq 'OK') { Load-Batch $dialog.SelectedPath }
    $dialog.Dispose()
})

$timer.Add_Tick({
    $finished = $false
    foreach ($id in @($state.active.Keys)) {
        $p = $state.active[$id].Process
        if ($state.cancel -and [DateTime]::UtcNow -ge $state.stopAt -and !$p.HasExited) {
            try { $p.Kill() } catch { if (!$p.HasExited) { Log $_.Exception.Message } }
        }
        if ($p.HasExited) {
            $worker = $state.active[$id]
            $file = @(Get-ChildItem -LiteralPath $worker.Folder -Filter run.csv -File -Recurse -ErrorAction SilentlyContinue) | Select-Object -First 1
            $result = if ($file) { Read-Result $file.FullName } else { $null }
            $ok = $p.ExitCode -eq 0 -and $result -and $result.Run.ending -notmatch '^(예외|사용자 중지)'
            if (!$state.cancel) {
                if ($ok -and $state.remaining[$worker.Job] -lt $state.repeats) { $state.queue.Enqueue($worker.Job) }
                elseif (!$ok) {
                    $state.fail++
                    $state.total -= ($state.repeats - $state.remaining[$worker.Job])
                }
            }
            if ($result) { $state.walls.Add(((Get-Date) - $worker.Started).TotalMinutes) }
            Finish-Row $state.rows[$id] $worker.Folder "결과 없음 · 종료 코드 $($p.ExitCode)" $result
            $p.Dispose()
            $state.active.Remove($id)
            $state.done++
            $finished = $true
        }
    }
    if ($finished) { $state.dirty = $true }
    if ($state.dirty -and ((Get-Date) - $state.summaryAt).TotalSeconds -ge 3) { Refresh-Summary }
    while ($state.queue.Count -and $state.active.Count -lt $state.limit) {
        $job = $state.queue.Dequeue()
        $state.next++
        $id = $state.next
        if (!$state.remaining.ContainsKey($job)) { $state.remaining[$job] = 0 }
        $state.remaining[$job]++
        $workerFolder = Join-Path $state.folder ('run_{0:D5}' -f $id)
        New-Item -ItemType Directory -Path $workerFolder | Out-Null
        $log = Join-Path $workerFolder "worker_$id.log"
        $row = $list.Items.Add((Job-Label $job $state.remaining[$job]))
        $row.Name = $workerFolder
        for ($col = 1; $col -lt $C.Count; $col++) { [void]$row.SubItems.Add('—') }
        $row.SubItems[$C.Result].Text = '진행'
        $row.SubItems[$C.State].Text = '실행 준비'
        $state.rows[$id] = $row
        if ($list.SelectedItems.Count -eq 0) { $row.Selected = $true }
        try {
            $argsLine = '-batchmode -nographics -autoplayJobs {0} {1} -autoplayOut "{2}" -autoplayWorker {3} -logFile "{4}"' -f $job, $state.args, $workerFolder, $id, $log
            $p = Start-Process -FilePath $state.player.FullName -WorkingDirectory $state.player.DirectoryName -ArgumentList $argsLine -WindowStyle Hidden -PassThru
            $null = $p.Handle # (keeps the exit code readable after it ends)
            if ($lowPriority.Checked) { try { $p.PriorityClass = 'BelowNormal' } catch { } }
            $state.active[$id] = @{ Process = $p; Job = $job; Folder = $workerFolder; Started = Get-Date }
        } catch {
            $state.fail++; $state.done++; $state.total -= ($state.repeats - $state.remaining[$job])
            $row.SubItems[$C.Result].Text = '오류'; $row.ForeColor = $colors['오류']; $row.SubItems[$C.State].Text = $_.Exception.Message
            Add-Content -LiteralPath $log -Value $_.Exception.Message -Encoding UTF8
            Log "$($row.Text): $($_.Exception.Message)"
        }
    }
    # 진행 표시: 끝난 판 / 전체, 경과, 남은 시간 예상
    $elapsed = (Get-Date) - $state.started
    $text = "종료 $($state.done)/$($state.total) · 실행 $($state.active.Count) · 대기 $($state.queue.Count) · 오류 $($state.fail) · 경과 $([int]$elapsed.TotalMinutes)분"
    $wins = @($state.results.Values | Where-Object Win).Count
    if ($state.results.Count) { $text += " · 격퇴 $wins/$($state.results.Count)" }
    $left = $state.total - $state.done
    if ($state.walls.Count -and $left -gt 0 -and !$state.cancel) {
        $eta = ($state.walls | Measure-Object -Average).Average * $left / [Math]::Max(1, [Math]::Min($state.limit, $left))
        $text += " · 남은 시간 약 $([int][Math]::Ceiling($eta))분"
    }
    if ($state.cancel) { $text += ' · 중지 요청 (결과 저장 대기)' }
    $progress.Text = $text
    $bar.Maximum = [Math]::Max(1, $state.total); $bar.Value = [Math]::Min($bar.Maximum, $state.done)
    $list.BeginUpdate()
    try {
        foreach ($id in $state.active.Keys) {
            $row = $state.rows[$id]
            $status = Join-Path $state.active[$id].Folder "status_$id.txt"
            $row.SubItems[$C.Wall].Text = '{0:0.0}분' -f ((Get-Date) - $state.active[$id].Started).TotalMinutes
            if (!(Test-Path -LiteralPath $status)) { continue }
            $quiet = ((Get-Date) - (Get-Item -LiteralPath $status).LastWriteTime).TotalSeconds
            $fields = @((Get-Content -LiteralPath $status -Raw -Encoding UTF8 -ErrorAction SilentlyContinue) -split [char]9)
            if ($fields.Count -lt 9) { continue }
            $row.SubItems[$C.Time].Text = if ($fields.Count -ge 17) { "$($fields[3])일 $($fields[13])" } else { "$($fields[3])일" }
            $row.SubItems[$C.Floor].Text = $fields[5]
            $row.SubItems[$C.Wave].Text = if ($fields[4] -like '*/*') { $fields[4] } else { "$($fields[4])/8" }
            $row.SubItems[$C.Lv].Text = $fields[7]
            $row.SubItems[$C.Tier].Text = if ($fields.Count -ge 17) { $fields[15] } else { '—' }
            $row.SubItems[$C.Gold].Text = ('{0:N0}' -f [long](Num $fields[8]))
            $stateText = if ($fields.Count -ge 17 -and $fields[2] -eq '진행 중') { $fields[14] } else { $fields[2] }
            if ($quiet -ge 90) { $stateText = "응답 없음 $([int]$quiet)초 · $stateText" }
            $row.SubItems[$C.State].Text = $stateText
            $row.Tag = (@("$($fields[1]) · $($fields[3])일 · 웨이브 $($row.SubItems[$C.Wave].Text) · $($fields[5])층 · 출정 $($fields[9]) · 플레이 $($fields[10])분 · 토너먼트 $($row.SubItems[$C.Tier].Text) · 금화 $($row.SubItems[$C.Gold].Text) · 계산 $($fields[12])ms/파티분") + @($fields | Select-Object -Skip 17) | Where-Object { $_ }) -join [Environment]::NewLine
            if ($row.Selected -and $detail.Text -ne $row.Tag) { $detail.Text = $row.Tag }
        }
    } finally { $list.EndUpdate() }
    if (!$state.queue.Count -and !$state.active.Count) {
        $timer.Stop()
        Set-Busy $false
        Refresh-Summary
        if ($state.cancel) { $progress.Text += ' · 중지됨' }
        try {
            $state.report = Report $state.folder $state.baseline
            $briefing.Text = $state.report
            $tabs.SelectedIndex = 4
        } catch { $briefing.Text = "결과 합치기 실패: $($_.Exception.Message)" }
        Log "끝: $($state.results.Count)판 저장 · 격퇴 $(@($state.results.Values | Where-Object Win).Count)"
        [Media.SystemSounds]::Asterisk.Play()
    }
})

$exe.Add_Leave({ Refresh-BuildInfo })
$form.Add_Shown({
    Refresh-BuildInfo; Set-Busy $false
    if ($LoadFolder) { Load-Batch (Resolve-Path -LiteralPath $LoadFolder).Path }
    if ($Snapshot) { # (checking the layout: every tab drawn to PNGs, then closed)
        Log "난이도=$($difficulty.Text) 직업=$($bundles.Text)"
        Set-Content -LiteralPath ($Snapshot -replace '\.png$', '.txt') -Encoding UTF8 -Value (@($detail.Text, '-----', $briefing.Text, '-----', $logBox.Text) -join [Environment]::NewLine)
        [Windows.Forms.Application]::DoEvents()
        for ($i = 0; $i -lt $tabs.TabCount; $i++) {
            $tabs.SelectedIndex = $i
            [Windows.Forms.Application]::DoEvents()
            $image = New-Object Drawing.Bitmap($form.Width, $form.Height)
            $form.DrawToBitmap($image, (New-Object Drawing.Rectangle(0, 0, $form.Width, $form.Height)))
            $image.Save(($Snapshot -replace '\.png$', "_$i.png"))
            $image.Dispose()
        }
        $form.Close()
    }
})
[void]$form.ShowDialog()
