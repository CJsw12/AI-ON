$ErrorActionPreference = 'Stop'
$source = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $PSScriptRoot '../Assets/Scripts/StretchPractice.cs')

if ($source -notmatch 'DrawWebcamPose\(camera\);') {
    throw '웹캠 따라 하기 화면에 관절 표시 호출이 없습니다.'
}
if ($source -notmatch 'if \(!HasLivePose\) return;') {
    throw '새 관절 좌표가 없으면 연결선을 숨겨야 합니다.'
}

if ($source -notmatch 'webcamJoints\[joint\]\s*=\s*frame\.position\s*\+') {
    throw '관절점과 연결선은 미리보기 원점을 포함한 같은 캔버스 좌표를 사용해야 합니다.'
}

$edgeList = [regex]::Match($source, 'PoseBones\s*=\s*\{([^}]+)\}').Groups[1].Value
foreach ($bone in @('11, 13', '13, 15', '12, 14', '14, 16', '11, 23', '12, 24', '23, 25', '25, 27', '24, 26', '26, 28')) {
    if ($edgeList -notmatch "(?:^|,)\s*$bone\s*(?:,|$)") {
        throw "스켈레톤에 관절 연결이 빠졌습니다 ($bone)."
    }
}
$detailList = [regex]::Match($source, 'PoseDetailBones\s*=\s*\{([^}]+)\}').Groups[1].Value
$connected = @([regex]::Matches("$edgeList,$detailList", '\d+') | ForEach-Object { [int]$_.Value } | Sort-Object -Unique)
if ($connected.Count -ne 33 -or $connected[0] -ne 0 -or $connected[-1] -ne 32) {
    throw '스켈레톤에 얼굴·손끝·발을 포함한 자세 추적점 33개가 연결되어야 합니다.'
}

Write-Output '스트레칭 웹캠 관절 표시 연결 점검 통과'
