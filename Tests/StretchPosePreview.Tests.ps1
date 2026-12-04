$ErrorActionPreference = 'Stop'
$source = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $PSScriptRoot '../Assets/Scripts/StretchPractice.cs')

if ($source -notmatch 'DrawWebcamPose\(camera\);') {
    throw '웹캠 따라 하기 화면에 관절 표시 호출이 없습니다.'
}
if ($source -notmatch 'if \(!HasLivePose\) return;') {
    throw '새 관절 좌표가 없으면 연결선을 숨겨야 합니다.'
}

$edgeList = [regex]::Match($source, 'PoseBones\s*=\s*\{([^}]+)\}').Groups[1].Value
foreach ($bone in @('11, 13', '13, 15', '12, 14', '14, 16', '11, 23', '12, 24', '23, 25', '25, 27', '24, 26', '26, 28')) {
    if ($edgeList -notmatch "(?:^|,)\s*$bone\s*(?:,|$)") {
        throw "스켈레톤에 관절 연결이 빠졌습니다 ($bone)."
    }
}
Write-Output '스트레칭 웹캠 관절 표시 연결 점검 통과'
