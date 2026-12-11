# AI-ON 작업 규칙 (도메인 핵심본)

한국어로 답하고 쓴다. Unity `6000.3.23f1`.

## 1. 협업·실행·보안 (자동 검사 불가 판단 규칙)
- 시작 시 `PROGRESS.md`(Done/Blockers/Next Steps)와 `bash Tools/agent-sync.sh status`를 확인한다. `NOT SET UP`이면 에이전트 ID를 받아 `Tools/setup-git-unity.ps1` 실행 전까지 편집하지 않는다.
- **Orca 워커**(Task/Dispatch ID 있음): 허용 파일만 수정, 범위 밖·모호 시 `orca orchestration ask` 후 턴 종료, Unity 미실행, 종료 시 변경·검증 실제 결과·미검증 보고.
- **단독 실행**: 커밋·푸시는 사용자 요청 시만. 남의 미커밋 변경/stash를 건드리지 않는다. 경로 지정 커밋(`git add -A`/강제 푸시 금지). 푸시 직전 `PROGRESS.md`에 5줄 이내(줄당 200자 이하, `플레이 방법` 포함)로 덧붙인다.
- 마크다운 허용 경로는 `Tests/RepoHygiene.Tests.ps1`로 강제한다. 끝난 계획은 `docs/plans/`에서 삭제한다.
- **개인정보·안전**: 참여자 수어 CSV·`Logs/SignPlay/`·`Logs/WatchSensors/`를 열람하거나 채팅·Git에 올리지 않는다. 엔딩 조건은 플레이어에게 공개하지 않는다. PC/학교 보안 정책을 우회하지 않는다.

## 2. 검증
- `Tests/*.ps1` 전수(`powershell -NoProfile -ExecutionPolicy Bypass -File <파일>`) exit 0 + `git diff --check`.
- `.cs` 변경 시 에디터가 열려 있으면 `Import-Module ./Tools/codemode/Unity.psm1; Invoke-UnityRecompile`로 컴파일 오류 0 확인(`AiProfessor`/`CoffeeRecipeSO` 경고는 기존 경고).
- PS 테스트 통과는 Unity 실기 동작을 보장하지 않는다. 확인하지 않은 것은 "미검증"으로 적고, 실패한 테스트를 약화하지 않는다.
- 시선 추적 오차(px)는 자세·표본이 다르면 전후 개선율로 해석하지 않는다.

## 3. 도메인 규칙 (자동 린트가 못 잡는 판단·UX 기준)
> 구조·금지 API·스토리 불변식은 `Tests/MiniGameRules.Tests.ps1`, `Tests/MiniGameSkip.Tests.ps1`, `Tests/StoryInvariants.Tests.ps1`, `Tests/ProfessorPersonality.Tests.ps1`, `Tests/VoiceCoverage.Tests.ps1`, `Tests/MajorFitReport.Tests.ps1`이 강제한다.

- **화면·IMGUI**: 논리 캔버스 1280×900, 미니게임 그리기 영역 `x 100..1180, y 115..770`(호스트 패널·제목·결과 버튼·아이콘과 겹치지 않게). AI/네트워크 실패 시 오프라인 fallback 유지. 에셋 추가 시 `.meta` 함께 커밋.
- **미니게임 UX**: 외부 에셋 없이 `Box`·`NovelUI` 사용, 팔레트 `#ff8fb1` `#e0457b` `#fffaf5` `#ffe3ec` `#8ec9ff` `#8fdcc0` `#ffe08a`. 30초~1분 안에 끝나고 `Done=true`, `Delta`(0~2), `Summary`, `Replies`(교수 0 엄격 `~합니다`, 교수 1 유쾌 `~해요/~죠!`), `CountsForStat`, 실패 시 `ExplainFailure(원인, 해결)`, `OnSkip()` 정리. `Done` 이후 입력 차단.
- **스토리 톤**: 대사 60자·선택지 30자 안팎, 선택지 태도 분명히(AI 모드 판정 기준). 교수 사진·배경은 1698×926 투명/영문 키(`Tools/generate_portrait_faces.py`).

## 4. 도구 진입점 (상세는 각 스크립트·진행 중 계획 참조)
- Unity CLI: `Tools/codemode/Unity.psm1` (`Get-Command -Module Unity`)
- 음성·TTS: `Tools/Voice/export_lines.ps1`, `generate.py`(심한뫼), `generate_azure.py`(나머지 31명), `Server/ai-proxy/worker.js`
- 수어·워치·시선·AR: `Tools/SignTrain/`, `Tools/WearOS/`, `Tools/Analyze-GazeLab.ps1`, `Tools/ArCodeLab/`, `docs/plans/iPhone-Gaze-Handoff.md`, `docs/plans/Watch-Connection-Handoff.md`
- 플레이 통계: `Tools/PlayAnalytics/`(`dashboard.html`, `local-admin.mjs`, `node --test Tools/PlayAnalytics/*.test.mjs`, `Server/ai-proxy/analytics.test.mjs`) · Vercel 배포 `Tools/PlayAnalytics/vercel.json`(Root Directory `Tools/PlayAnalytics`, `/` 대시보드 + `api/` 함수·`/stats`·`/login`, 저장소 Upstash Redis REST, 환경 변수 `ANALYTICS_ADMIN_PASSWORD`·`ANALYTICS_INGEST_KEY`·`KV_REST_API_URL/TOKEN`) https://ai-on-aion-eea7.vercel.app (게임 "온라인" = 이 주소, 프로젝트 `aion-eea7/ai-on`, 이 폴더가 바뀐 푸시만 배포, 설정 변경은 화면 Redeploy가 아니라 푸시로 반영)
