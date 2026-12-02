$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$sources = @('SignExampleLibrary.cs', 'SignFeatures.cs', 'SignVote.cs', 'SignRuleClassifier.cs') | ForEach-Object { Join-Path $repo "Assets/Scripts/Sign/$_" }
Add-Type -Path $sources
$expected = @{
    'ㅂ' = '오른 주먹의 1·2·3·4지를 펴서 붙여 손바닥이 밖으로 손끝이 위로 향하게 세운다.'
    'ㅇ' = '손바닥이 밖으로 향하게 펴서 세운 오른손의 1·5지 끝을 맞대어 동그라미를 만들어 보인다.'
    'ㅎ' = '오른 주먹의 5지를 펴서 바닥이 밖으로 향하게 세운다.'
    'ㄹ' = '오른 주먹의 1·2·3지를 펴서 벌려 손끝이 왼쪽으로 손등이 밖으로 향하게 한다.'
    'ㅅ' = '오른 주먹의 1·2지를 펴서 벌려 등이 밖으로 끝이 아래로 향하게 한다.'
}
foreach ($label in $expected.Keys) { if ([SignExampleLibrary]::Description($label) -cne $expected[$label]) { throw "설명 불일치: $label" } }
if ([SignExampleLibrary]::FingerGuide -cne '1지 검지 · 2지 중지 · 3지 약지 · 4지 소지 · 5지 엄지') { throw '손가락 안내 불일치' }
$library = [SignExampleLibrary]::new()
foreach ($item in @(@('b','ㅂ'), @('ng','ㅇ'), @('h','ㅎ'), @('r','ㄹ'), @('s','ㅅ'))) {
    $key = $item[0]; $label = $item[1]
    $path = Join-Path $repo "Assets/StreamingAssets/SignExamples/$key.json"
    $data = Get-Content -LiteralPath $path -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($data.fps -le 0 -or $data.width -le 0 -or $data.height -le 0 -or $data.frames.Count -le 0) { throw "$key 메타데이터 오류" }
    $example = [SignExample]::new(); $example.fps = $data.fps; $example.width = $data.width; $example.height = $data.height; $example.duration = $data.duration
    $frames = [System.Collections.Generic.List[SignExampleFrame]]::new(); $correct = 0; $handTimes = [System.Collections.Generic.List[double]]::new()
    foreach ($frame in $data.frames) {
        $f = [SignExampleFrame]::new(); $f.t = $frame.t; $f.handedness = $frame.handedness
        if ($null -ne $frame.landmarks) {
            if ($frame.landmarks.Count -ne 63) { throw "$key 랜드마크 길이 오류" }
            $f.landmarks = [float[]]$frame.landmarks; $handTimes.Add($f.t)
            $features = $null
            if ([SignFeatures]::TryCompute($f.landmarks, $data.width, $data.height, [SignHandedness]::IsLeft($f.handedness), [ref]$features) -and [SignRuleClassifier]::Classify($features) -ceq $label) { $correct++ }
        }
        $frames.Add($f)
    }
    $example.frames = $frames.ToArray(); $library.Register($label, "$key.webm", $example)
    if (-not $library.HasVideo($label) -or $library.Get($label).video -cne "$key.webm") { throw "$key 등록 오류" }
    if ($example.FrameAt(0) -ne $example.frames[0] -or $example.FrameAt($example.duration) -ne $example.frames[-1] -or $null -ne $example.FrameAt(-0.01) -or $null -ne $example.FrameAt($example.duration + 0.01)) { throw "$key 시간 경계 오류" }
    $start = 0.0; $end = 0.0
    if (-not $example.HandRange([ref]$start, [ref]$end) -or $start -ne $handTimes[0] -or $end -ne $handTimes[$handTimes.Count - 1]) { throw "$key 손 구간 오류" }
    $rep = $example.Representative()
    if ($null -eq $rep -or $rep.landmarks.Length -ne 63 -or $rep.t -lt $start -or $rep.t -gt $end) { throw "$key 대표 손 모양 오류" }
    if ($correct -lt 30) { throw "$key 규칙 분류 $correct 개 (최소 30)" }
    Write-Host "$key 규칙 분류 $correct 개"
}
if ($library.HasVideo('ㅁ')) { throw '등록하지 않은 글자는 영상이 없어야 합니다' }
Write-Host 'SignExamples 검사 통과'
