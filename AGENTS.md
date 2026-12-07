# AI-ON 작업 규칙 (모든 에이전트 공통)

한국어로 답하고 쓴다. Unity `6000.3.23f1`. 이 파일이 규칙·도구 사용법의 정본이고, Claude 전용 코디네이터 규칙만 `CLAUDE.md`에 있다.

## 1. 문서 정책
- 마크다운은 이 파일(규칙·도구), `PROGRESS.md`(현재 상태), `docs/plans/`(진행 중 계획)에만 쓴다. 예외: `README.md`, `CLAUDE.md`, 라이선스·고지, 제출용 보고서(`docs/reports/`, `docs/report/`, `docs/voice/`), `Assets/StreamingAssets/SignData/README.md`.
- 새 도구는 7절에 3~8줄로 추가한다. 인수인계·리뷰·조사는 `PROGRESS.md`나 해당 계획 문서에 적고, 끝난 계획은 지운다(git 기록에 남음).

## 2. 시작할 때
- `PROGRESS.md`의 Done / Blockers / Next Steps를 읽는다. 시선 추적 작업이면 `docs/plans/iPhone-Gaze-Handoff.md` 최신 절도 읽는다.
- `bash Tools/agent-sync.sh status`로 새 커밋과 선점을 확인한다(Claude는 SessionStart 훅이 실행). `NOT SET UP`이면 사용자에게 에이전트 ID를 받아 `Tools/setup-git-unity.ps1` 실행을 요청하고, 끝날 때까지 편집하지 않는다.
- 팀원 커밋을 받았으면 Done의 새 항목으로 **새 기능 요약 + 플레이 방법 + 미검증 부분**을 사용자에게 짧게 알린다(Orca 워커면 생략).

## 3. 실행 방식
**Orca 워커** (프롬프트에 Task / Dispatch ID): 명세의 범위와 허용 파일만 바꾼다. 범위 밖·모호·모순이면 추측하지 말고 `orca orchestration ask` 후 턴을 끝낸다. 커밋·푸시·브랜치·stash·선점·`PROGRESS.md`·계획 문서 수정은 명세에 있을 때만, Unity는 실행하지 않는다. 끝나면 `worker_done`으로 (1) 변경 파일·요지 (2) 검증 명령과 실제 결과(exit code, 실패 출력) (3) 미검증 항목·위험을 보고한다. 실패·건너뜀·부분 통과는 그대로 적는다.

**단독 실행**
- 커밋·푸시는 사용자가 요청할 때만. 푸시 전 `git fetch`로 원격을 보고, 팀원 커밋이 같은 파일·기능을 건드렸으면 사용자에게 묻는다. 아니면 최신 `origin/main`에 합치고 4절 검증을 다시 통과시킨 뒤 푸시한다.
- 시작 전 `git status`를 본다. 내 작업이 아닌 미커밋 변경과 stash는 적용·되돌리기·덮어쓰기를 하지 않는다.
- `PROGRESS.md`는 작업을 마치거나 푸시하기 직전에 한 번 갱신하고, 기능을 추가했으면 `플레이 방법` 한 줄을 적는다.

## 4. 검증
- `Tests/*.ps1` 전부(현재 25종)를 `powershell -NoProfile -ExecutionPolicy Bypass -File <파일>`로 실행해 모두 exit 0, 그리고 `git diff --check` 통과.
- `.cs`를 바꿨고 에디터가 열려 있으면 `Invoke-UnityRecompile`(7절)로 컴파일 오류 0을 확인한다. AiProfessor/CoffeeRecipeSO 경고는 기존 경고다.
- PS 테스트 통과는 Unity 컴파일·실기기 동작을 보장하지 않는다. 확인하지 않은 것은 "미검증"으로 적고, 실패한 검사를 약하게 바꾸지 않는다.
- 시선 추적 오차(px)는 자세·표본이 다르면 전후 개선율로 해석하지 않는다.
- 에디터 검사 메뉴(Play 끈 상태): `Tools → Checks → Bug Hunt Guidance`, `Minigame Failure Lessons`, `Gaze Lab`.

## 5. 협업 (agent-sync: 모든 PC가 `main`에서 동시 작업)
- 처음 한 번(PC·폴더마다): `powershell -NoProfile -ExecutionPolicy Bypass -File Tools/setup-git-unity.ps1 -AgentId <이름>-<도구>-<모델>`. 훅·ID·`pull.rebase`·Unity Smart Merge를 이 폴더 `.git`에 설정하고 개발 도구를 설치한다(7절, `-SkipTools`로 생략). Unity가 기본 위치가 아니면 `-EditorPath`. 한 폴더에서 여러 도구를 쓰면 환경 변수 `AION_AGENT_ID`로 ID를 나눈다.
- 매번: `status` → `claim "<작업>" <경로>...`(폴더는 끝에 `/`, 학과·기능 단위로 크게) → 작업 → `finish "<메시지>" <경로>...`(커밋·해제·푸시). 접으면 `release`, 오래 걸리면 `heartbeat`(8시간 무갱신은 STALE). 미푸시 커밋이 있으면 거절된다. 겹치면 `send <상대 ID> "<메시지>"`, 타이머로 반복 확인하지 않는다. Play Mode·에디터 검사 전후로 `editor acquire "<목적>"` / `editor release`.
- 훅이 막는 것: 남이 선점한 경로, 유료 UI 팩(`Assets/Resources/UI/`, Git 밖)·카톡 로그, `.meta` 짝 불일치, LFS 밖 10MB 초과, 푸시 시 테스트·Unity 컴파일 실패. 우회 변수(`ALLOW_*`, `AION_SKIP_*`)는 사람이 동의했을 때만 쓰고 커밋 메시지나 `PROGRESS.md`에 적는다. 훅은 pwsh·Unity·`Library/`가 없으면 경고만 하고 통과하므로 직접 확인한다.
- 커밋은 경로를 지정한다(`git add -A`/`.`/`-f`, `main` 강제 푸시 금지). 검사를 통과한 단위마다 작게 커밋·푸시한다.
- 병합이 어려운 파일(`.unity`, `.prefab`, `.controller`, `ProjectSettings/*`, `Packages/manifest.json`, `packages-lock.json`)은 파일 단위로 선점하고 바로 푸시·해제한다. 내 선점 밖 충돌은 풀지 말고 `git rebase --abort` 후 `send`.
- 큰 바이너리는 커밋 전에 팀에 확인하고, 계속 둘 파일이면 `.gitattributes` LFS에 먼저 등록한다.
- `PROGRESS.md`는 선점하지 않으며 `merge=union`이다. 덧붙여 쓰고, 항목 5줄·줄당 200자 안쪽, 긴 로그는 경로만.

## 6. 코드 규칙
### 6.1 공통
- `Assets/Scenes/Main.unity` 하나의 `GameController`(partial 여러 파일)가 `OnGUI` IMGUI로 모든 화면을 그린다. 논리 캔버스 1280×900, `Screen.width` 직접 사용 금지.
- `OnGUI`에서 매 프레임 `new GUIStyle` 등 할당 금지(정적 캐싱). AI/네트워크 실패 시 오프라인 fallback 유지.
- 에셋을 추가하면 `.meta`도 커밋한다. 리소스는 `Assets/Resources/`에서 `Resources.Load` 키(파일 이름)로 읽는다.

### 6.2 미니게임 (`MiniGame` 상속 클래스 1개)
- 기준: `Assets/Scripts/MiniGames.cs`(`MiniGame`, `MiniGameTheme`, `MiniGames.Create`), 예시 `CardMatch`·`LoopTiming`·`CoffeeOrder`·`BugHunt`. 클래스 이름·생성자(`: base(theme)`)는 `MiniGames.Create`와 맞춘다.
- `MonoBehaviour`·씬·프리팹·Canvas·UI Toolkit 금지, IMGUI만. 그릴 영역 x 100~1180, y 115~770(호스트가 패널 `(60,40,1160,830)`, 제목 y 58~102, 결과 버튼 `(980,790,210,50)`, 아이콘 `(1228,10)`·`(1228,62)`을 그림).
- 시간은 `MiniGame.Now`만(설정 창이 열리면 멈춤). `Time.*`·`Update`·코루틴 금지. 입력은 `GUI.Button`/`Event.current`. 외부 에셋 없이 `Box`·`NovelUI`(`Fill`, `Card`, `Heart`, `Pill`, `Button`). 색: `#ff8fb1` `#e0457b` `#fffaf5` `#ffe3ec` `#8ec9ff` `#8fdcc0` `#ffe08a`.
- 30초~1분 안에 반드시 끝나고 `Done=true`, `Delta` 0~2, `Summary` 한 줄, `Replies = Theme.Replies ?? new[]{...}`(교수 2×점수 3), `CountsForStat`(기본 `Delta>0`)을 채운다. `Title`은 덮어쓰지 않는다. 끝난 뒤엔 결과만 그리고 입력을 받지 않는다.
- 학과별 글자는 `Theme`에서 읽고 null이면 컴퓨터공학 기본값. 새 글자는 `MiniGameTheme`에 필드 추가. 교수 0번 엄격("~합니다"), 1번 유쾌("~해요/~죠!").
- 전공 경험은 `MiniGames.Create(..., experienced:)`. 실패 복습은 `ExplainFailure(원인, 해결)`. 확인: 타이틀 → 미니게임 → 학과 탭 → 게임(모든 학과 탭에서 글자 확인).

### 6.3 학과 스토리 (`Assets/Scripts/Stories/<학부>/○○Story.cs`)
- 틀 `Stories/Story.cs`, 예시 `Stories/Engineering/SmartSystemsStory.cs`. 학부 폴더 `Engineering`/`Natural`/`HumanSocial`/`ArtsSports`. 새 학과는 `Stories.All` **맨 끝에만** 추가(순서가 바뀌면 저장·도감이 어긋남).
- 6챕터×2 = 12자리(`(챕터-1)×2+단계`; 단계 0은 `Dialogue` 뒤, 1은 결과 대사와 `FollowUp` 뒤). 구성: 선택지 6·문제 3·미니게임 3(일반 학과 전용 1+공용 2, 물리학과 `ImpactLab` 3), 배치는 다른 학과와 다르게.
- 선택지·문제 직전 줄에 교수가 있어야 한다. 교수 없는 줄은 `HiddenDialogue`/`HiddenFollowUp`. 대사 60자, 선택지 30자 안팎. `Experienced*` 대사는 챕터별 줄 수를 기본과 같게.
- 형식: `"화자|대사"`, `"교수|엄격|유쾌"`, `"신입생 단톡방|a / b / c"`. `FollowUp`은 나레이션 또는 `동기:`/`나:`/`선배:`/`사장님:`/`교수님: 엄격|유쾌`.
- 스탯 `q` 질문·`t` 협업·`i` 관심·`s` 혼자: 각 3곳 이상, 음수 점수 선택지 2곳 이상. 선택지 `Options` 2~3, `Scores[교수][선택]` -2~+2, `Stats`, `Replies`. AI 모드가 태도로 판정하므로 선택지 태도를 분명히, 장면은 답할 수 있는 질문으로 끝낸다.
- 문제: `Major` 입력형(`Accepted` 소문자·공백 없이 모든 표기), `Minor` 객관식(`Answer` 위치를 바꿈). 정답 +2, 오답 감점 없음, 오답 반응에 정답과 이유. 미니게임 자리는 `MiniGameTheme{ Kind, Title, Place, Note("챕터 N · 설명"), Pairs(카드 6쌍), Replies }`, 커피 첫 잔은 교수 것.
- 엔딩(위부터): 1 호감도≤0 / 8 ≥10·q,t,i 각 2↑ / 7 ≥7·i 2↑ / 6 ≥6·t 2↑·q 1↑ / 5 q 3↑ / 4 s 3↑ / 3 t 2↑ / 2 그 밖. `EndingNames` 8(12자), `EndingText` 8(`교수님:` 줄 정확히 하나), `EndingLines` 2×8. 엔딩 조건은 플레이어에게 공유하지 않는다.
- 전개·배경·교수 이름·사진 키는 기존 학과와 겹치지 않게(기존 `*Story.cs`로 확인). `Mood`는 `Campus`/`Study`/`Crisis`, `chapter == 7`은 엔딩.

### 6.4 이미지
- 교수 사진 `Image = "ProfessorPark"` → `ProfessorPark{,Happy,Frown}Transparent.png`. 투명 PNG 1698×926, 상반신 가운데, 머리 끝 y 60, 690px쯤부터 흐림, 세 표정 위치 동일. 배경도 1698×926 영문 이름. 얼굴 크롭표는 `Tools/generate_portrait_faces.py`.

## 7. 도구 사용법
**오프라인 플레이 통계**: Unity 설정 → 플레이 통계 기록에서 동의하고, 플레이 후 통계 기록 폴더 열기로 월별 `play-YYYY-MM.jsonl`을 복사한다.
심박은 실행마다 별도로 동의한 경우에만 합계와 횟수를 기록한다. 실측 평균은 해당 기간에 실측 요약 5건 이상이 있어야 표시된다.
운영 PC에서 `Tools/PlayAnalytics/dashboard.html`을 열고 파일을 선택한다. 브라우저 메모리에서 ID 중복을 제거하며 모의 심박은 따로 집계한다.
병합 검증은 `node --test Tools/PlayAnalytics/merge.test.mjs`로 실행한다.
**로컬 자동 집계 시제품**: `node Tools/PlayAnalytics/local-admin.mjs`(127.0.0.1:8790, 기록 `Logs/PlayAnalyticsServer/`) 실행 후 `http://127.0.0.1:8790/`에 로그인한다. 비밀번호는 환경 변수 `AION_ADMIN_PASSWORD` 또는 실행 때 콘솔에 표시되는 임시값이다.
Unity는 통계 동의 + 설정의 `로컬 시연 서버로 자동 전송`을 켰을 때만 월별 파일에 먼저 저장한 뒤 같은 ID로 보내고, 실패하면 30초마다 다시 보낸다. 끄면 대기열을 비운다.
모의 PC는 `node Tools/PlayAnalytics/mock-client.mjs --pc A --count 3`(`--count 0`은 보관분만, `--resend`는 중복 검사). 검사 `node --test Tools/PlayAnalytics/local-admin.test.mjs`. 외부 공개·배포 전 단계다.
같은 공유기 모드는 `--lan`으로 실행하며, 콘솔에 표시된 LAN 주소와 행사 전송 키(`AION_INGEST_KEY` 또는 임시값)를 각 PC의 설정 → 플레이 통계 기록 → 시연 서버 설정에 입력한다. 사설 IP만 받고, 관리자 페이지는 서버 PC에서만 열린다(`--admin-from-lan`으로 해제).
학생 휴대폰은 같은 Wi-Fi에서 `/stats`(설정 화면 QR)를 연다. 다른 기기 접속에는 서버 PC 방화벽의 TCP 8790 인바운드(개인 네트워크) 허용이 필요하며, 사용자가 직접 설정한다. LAN HTTP 전송을 위해 Player Settings의 HTTP 허용을 `Always allowed`로 둔다.

**학과 궁합 리포트**: 엔딩에서 리포트를 열고 학과별 마지막 결과를 엔딩 도감에서 다시 볼 수 있다.
학과 과목·성향과 게임 매핑은 `Assets/Scripts/MajorFitData.cs`, 계산·문구는 `MajorFitReport.cs`에 있다.
회차 기록은 기존 저장 슬롯과 별도로 보관하며, 검사는 `Tests/MajorFitReport.Tests.ps1`을 실행한다.

**개발 도구 설치** (근거 `docs/plans/Dev-Tooling.md`): `Tools/setup-dev.ps1`(setup-git-unity가 호출)이 빠진 필수 도구 Git·Git LFS·PowerShell 7·rg·uv·.NET SDK 10·Unity CLI·Serena를 winget/uv로 설치하고 Unity 스킬을 에이전트에 넣는다. `-IncludeOptional`은 gh·Node·Unity Hub·RTK 추가, `-CheckOnly`는 점검만(exit 2 = 필수 누락). UAC와 로그인(`gh auth login`, `unity auth login`)은 본인이 한다.

**Unity CLI 코드모드** (에디터가 열려 있어야 함): MCP 대신 스크립트로 호출을 묶고 요약만 출력한다.
```powershell
Import-Module ./Tools/codemode/Unity.psm1
Wait-UnityReady; $r = Invoke-UnityRecompile; if ($r.failed) { $r.errors | Select-Object -First 5 }
Get-UnityConsole -Level error -Tail 20; Invoke-UnityEval 'return UnityEditor.EditorBuildSettings.scenes.Length;'
```
함수 목록은 `Get-Command -Module Unity`, 나머지 약 190개 명령은 `Invoke-UnityCommand '<group> <name>' @{...}`(목록 `unity command`, 인자 `--help`). 캡처는 `Save-UnityGameView`(→ `Logs/codemode/`). `confirm=true`가 필요한 파괴적 명령은 사용자 지시가 있을 때만.

**Serena** (C# 심볼·참조, 읽기 전용): Claude Code는 `.mcp.json`으로 등록된다(첫 사용 시 승인). Codex는 `~/.codex/config.toml`에 `[mcp_servers.serena]` `command = "serena"`, `args = ["start-mcp-server", "--project-from-cwd", "--context=codex"]`, `env.PYTHONUTF8 = "1"`. 공유 설정 `.serena/project.yml`은 `read_only: true`(편집은 기본 도구로 해서 선점 훅을 지킨다)와 `ignore_all_files_in_gitignore: false`(git 무시된 `.csproj`를 읽기 위해)를 바꾸지 않는다. `.slnx/.csproj`가 없으면 `Sync-UnityProjectFiles`. Claude에서는 `serena_repl` 하나로 쓰며 `s.lsp.find_symbol`/`find_referencing_symbols`/`get_symbols_overview` 결과를 `print` 대신 마지막 식으로 돌려준다. 텍스트는 rg, 심볼·참조는 Serena.

**수어 지문자** (`Assets/Scripts/Sign/`, 계획·학습 가이드·팀 모임 대본·학습 PC 지시 통합 `docs/plans/Sign-Fingerspelling.md`, 맨 위 "읽는 법" 표부터): Play → `Tools → Sign → Recorder`에서 가명·세션·글자 목록(예 `주먹,보자기,검지,_other`) 입력, 손 추적 시작, 글자별 3회 이상 녹화(창 포커스 시 Space). 참여자 동의를 먼저 받는다. `Tools/SignData/raw/<사람>/<세션>.csv`(Git 제외)를 `Assets/StreamingAssets/SignData/`로 복사 → 미니게임 → 하이라이트 → 수어 지문자(기본 0.4초 유지 = 정답). 측정 `Tools/SignTrain/Measure-SignKnn.ps1`, MLP 학습 `Tools/SignTrain/train_mlp.py`(통합 문서 2부). 녹화 점검 `Tools/SignTrain/Check-SignRecording.ps1 -Person <가명> -Labels "<글자들>,_other"`(좌표는 출력하지 않음, 종료 코드 0 정상·1 형식 오류·2 횟수 부족). 팀원 개인 녹화 방법과 에이전트 보조 규칙은 `docs/plans/Sign-Data-Recording-Guide.md`. **참여자 CSV는 열어 읽거나 채팅·Git에 올리지 않는다.**
연습 화면에서 국립국어원 한국수어사전 예시 영상·골격을 비교한다(CC BY-NC-ND 2.0 KR, SignExamples/NOTICE.txt). 영상 추가 시 extract_video_landmarks.py로 JSON을 만들어 같은 폴더에 둔다.

게임은 기본 너그러운 판정(목표 인지·40%·0.4초·12초·아깝게 인정)을 사용하며 측정·녹화는 엄격하다.
녹화 데이터가 없으면 게임은 규칙 분류기(`SignRuleClassifier`, ㅂ·ㅇ·ㅎ·ㄹ·ㅅ)로 돌고, 데이터가 있으면 화면 오른쪽 아래 버튼으로 규칙/k-NN을 바꾼다. 에디터·개발 빌드에서 `기록`을 켜면 제시 글자와 관절 좌표가 `<exe 폴더 또는 프로젝트>/Logs/SignPlay/<시각>.jsonl`(한 줄 한 프레임, 필드는 `Tests/Fixtures/sign-rule-frames.json`과 같음)에 쌓이고, `그 외 손 모양`을 켠 동안은 `expected=_other`로 기록되며 채점·시간이 멈춘다. 이 파일도 참여자 데이터라 같은 규칙을 따른다.

**워치 심박·움직임** (`Tools/WearOS/HeartRateStreamer/` Kotlin 앱, PC 수신 `Assets/Scripts/HeartRate*.cs`·`WatchImu*.cs`, 실기·Unity 화면 연동 미검증): 워치(Wear OS 3+, 같은 Wi-Fi)가 UDP 11126으로 심박(1Hz, JSON)과 가속도·자이로(10Hz, `"k":"imu"`)를 보낸다. 빌드 `JAVA_HOME`=Android Studio `jbr`, `ANDROID_HOME`=`%LOCALAPPDATA%\Android\Sdk`로 `gradlew.bat testDebugUnitTest assembleDebug`. 설치 `adb pair/connect` → `adb install -r app-debug.apk` → `adb shell pm grant kr.aion.heartstream android.permission.BODY_SENSORS`(API 36은 `android.permission.health.READ_HEART_RATE`) → `adb shell am start -n kr.aion.heartstream/.MainActivity --es host <PC IPv4> --ei port 11126` → 워치에서 시작. 워치 로그 `adb exec-out run-as kr.aion.heartstream cat files/diag.log`.
심박 패킷을 받으면 화면 우하단에 심박 HUD가 표시되며, 효과를 끄면 하트가 정지한다. 측정이 30초 안쪽으로 끊기면 표시만 직전 값 근처로 채우며 게임 판정에는 실제 값만 사용한다.
워치 없이 `Tools/WearOS/Send-FakeHeartRate.ps1 [-Pattern flat|ramp|dropout] [-WithImu]`로 가짜 송신, `Tools/WearOS/Record-WatchSensors.ps1`로 받은 패킷을 `Logs/WatchSensors/`에 기록(건강 정보, Git·채팅 금지). PC 방화벽은 UDP 11126 인바운드만 허용한다.

두 시선 게임에서 심박이 기준 대비 +6/+12bpm(기회 순간 −3) 상승하면 '나' 속마음이 표시되며 점수에는 영향이 없다. `Tools/WearOS/Send-FakeHeartRate.ps1 -Pattern ramp`로 확인한다.

**교수 눈 움직임 프레임** (`Tools/EyeAnim/make_eye_frames.py`, 눈빛 맞추기): 교수 기본 사진에서 MediaPipe로 눈을 찾아 시선 방향별 27프레임(좌우 9 × 위아래 3)을 왜곡으로 만들어 `Assets/Resources/EyeAnim/<사진키>_EyeFrames.jpg`·`_Eyes.txt`로 저장한다.
실행 `uv run --python 3.12 --with mediapipe --with opencv-python-headless --with numpy python Tools/EyeAnim/make_eye_frames.py Professor<이름>Transparent ...`. 얼굴이 작으면 `ProfessorMatchEyes.cs` 눈 위치로 확대해 다시 찾는다.
새 이미지는 Unity가 `.meta`를 만든 뒤 `nPOTScale 0`·`enableMipMap 0`·`wrapU/V 1`로 바꾼다(`Tests/EyeAnimFrames.Tests.ps1`가 검사). 심한뫼는 실제 영상을 쓰므로 만들지 않는다.

**Gaze Lab**: Play → 시선 추적 테스트 → 연결·보정 → `움직이는 공 · 로그` → 경로·주기·시간·실험 이름 → 기록, 노란 공만 본다. 로그 `Logs/GazeLab/`, 분석 `Tools/Analyze-GazeLab.ps1 [-Iterations 10] [-Csv <파일> -WindowSeconds 10000]`. 같은 장치·자세·보정·경로의 baseline과만 비교하고, `metrics_available=false`는 오차 0이 아니다.

**iPhone 시선 연결** (VTube Studio, 장애는 `docs/plans/iPhone-Gaze-Handoff.md`): Wi-Fi는 iPhone 앱 `3rd Party PC Clients` 켜기 → Unity 시선 테스트 → iPhone 추적 → **iPhone의 Wi-Fi IPv4**와 앱 포트(보통 21412) → 보정. PC 수신은 UDP 11125, 같은 로컬망 필요(게스트 Wi-Fi·AP 격리·VPN·방화벽 Block 확인, 방화벽 전체를 끄지 않음). USB는 Apple Devices와 VTube Studio PC 앱 → 양쪽 Connect USB(iPhone 먼저) → PC 앱 `Allow Plugin API access`(보통 8001) → Unity에서 연결 후 `AI-ON Gaze Test` 허용(실기 미검증). 무료 버전은 5분 뒤 끊길 수 있다.

**교수 목소리** (`Professor.Voice`, 현재 `ShimHanmoe`): 음성 `Assets/Resources/Voice/<Voice>/<해시>.ogg`, 목록 `lines.txt`. 대사를 고치면 `.\Tools\Voice\export_lines.ps1 -Voice ShimHanmoe` → `<voice-clone>\cosyvoice\.venv\Scripts\python.exe Tools\Voice\generate.py Tools\Voice\ShimHanmoe.lines.txt Assets\Resources\Voice\ShimHanmoe`(바뀐 것만, `--force`는 전부, 읽는 법은 `SAY` 표) → `.ogg.meta`까지 커밋. TTS 환경 설치는 `docs/plans/TTS-Local-Setup.md`.
심한뫼는 위 CosyVoice 경로를 유지하며, 나머지 31명은 `Tools/Voice/azure/voices.json`의 Azure 한국어 음성 배정을 사용한다.
먼저 `powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Voice/export_lines.ps1 -Voice <Id>`로 대사를 추출한다. 키와 지역은 사용자 PC의 `AZURE_SPEECH_KEY`, `AZURE_SPEECH_REGION` 환경 변수에만 둔다(Windows 사용자 환경 변수도 읽음).
실행 예: `uv run --with requests --with soundfile --with numpy --with pyloudnorm python Tools/Voice/generate_azure.py --voice LeeMyeonghee --dry-run`. 확인 후 `--dry-run`을 빼면 생성하며, `--all`은 심한뫼를 제외한 전원, `--force`는 기존 음성도 다시 생성한다.
요청 간격은 최소 3.1초이며, WAV를 교수별 `−20 + 20*log10(1 + volume/100)` LUFS 목표로 정규화한 뒤 피크를 −1 dBFS로 제한해 24kHz mono OGG Vorbis로 저장한다. 측정 불가한 짧은 음성은 같은 목표값을 RMS 기준으로 적용한다.
실패한 대사는 목록과 기존 오디오를 유지한다. 더 이상 쓰지 않는 `.ogg`와 짝 `.ogg.meta`는 지우므로, 생성 결과와 변경 파일을 확인한다. 로그는 Git에서 제외된 `Logs/Voice/`에 저장한다.
선택 검사: uv에 `--with faster-whisper`를 추가하고 스크립트에 `--asr`를 붙이면 small CPU int8로 받아쓰며, `Logs/Voice/azure-asr-<Id>.tsv`에서 CER 0.25 초과를 표시한다. 최초 모델 다운로드가 필요하며 기본값은 꺼짐이다.

**AI 모드 서버** (`Server/ai-proxy/`, Cloudflare Worker): `gpt-6.1-terra`(12초, 하루 500회) → 실패 시 `gemini-3.1-flash-lite`. 키는 Cloudflare 비밀 설정에만 둔다. 배포: `npx wrangler login` → `npx wrangler secret put GEMINI_API_KEY`/`OPENAI_API_KEY` → `npx wrangler deploy`(주소는 `AiProfessor.ProxyEndpoint`). 설정에 개인 Gemini 키가 있으면 서버를 거치지 않는다.
스토리 AI 자유 답변은 `POST /tts`에서 Azure 음성을 받는다. 비밀값 `AZURE_SPEECH_KEY`, `AZURE_SPEECH_REGION`을 서버에 설정하고, 교수 설정은 `Server/ai-proxy/voices.json`을 원본과 동일하게 유지한다.
온라인 플레이 통계는 같은 Worker의 `/analytics/`(관리자, 비밀값 `ANALYTICS_ADMIN_PASSWORD`)·`/analytics/stats`(공개)·`/analytics/api/events`(수집, 비밀값 `ANALYTICS_INGEST_KEY`를 `X-AION-Key`로)다. 기록은 `AnalyticsRelay` Durable Object(SQLite)에 ID 단위로 저장한다.
검증·공개 합계·페이지는 `Tools/PlayAnalytics/analytics-core.mjs`를 로컬 서버와 공유하며, 검사는 `node --test Server/ai-proxy/analytics.test.mjs`다. 게임은 시연 서버 설정에서 `온라인`과 전송 키를 입력하면 이 주소로만 보낸다.
`TTS_DAILY_LIMIT`은 UTC 기준 하루 요청 상한(기본 300회, 0이면 끔)이다. 심한뫼·미등록 교수 및 음성 실패·시간 초과·429는 자막으로만 진행하며, 힌트·별도 질문 화면·고정 대사에는 적용하지 않는다.

**로컬 음성 입력·대화** (`Tools/StorySpeech/`, Windows 확인용): `transcribe.py --worker`는 faster-whisper 1.2.1·av 16.1.0·small CPU int8 모델을 유지한다. 첫 실행 모델 다운로드 후 캐시를 우선 사용한다.
스토리 AI 자유 대답에서 자동 음성 입력을 켜면 발화 뒤 1.3초 침묵 감지 → 인식 문장 1.5초 표시 → 기존 채점으로 전송한다. 마이크 이름 버튼으로 장치를 바꾸고 감도를 조절한다.
타이틀 → `교수님께 질문하기`는 학과·교수 선택 후 키보드로 질문하고 글로 답변받는 별도 화면이다. 마이크·TTS를 사용하지 않고 스토리 점수에 반영하지 않는다.
스토리 마이크의 정확도 우선 옵션은 medium 모델을 처음 다운로드한다(큰 모델·CPU 처리 지연 및 인식률 미검증). 기본값은 small이다. uv·Python 도구가 있는 로컬 PC용이다. 배포 빌드에는 도구 동봉이 추가로 필요하다. 자동 검사 `Tests/SpeechTurnGate.Tests.ps1`, 실마이크 인식률은 별도 확인한다.

**AR 코드 실행 실험실** (로컬 비교용): 미니게임 → 컴퓨터공학과 → AR 코드 실행 실험실. 기존 AI 조교 실습·스토리는 유지한다. PC 한 줄 실행과 휴대폰 변수 상자를 동기화한다.
휴대폰 QR은 HTTP 안내/3D 미리보기로 연결한다. 실제 카메라 AR은 페이지의 HTTPS 안내에서 로컬 개발 인증서를 사용자가 직접 신뢰한 뒤 Hiro 학습 카드를 비춘다. 신뢰 저장소는 자동 변경하지 않는다.
인증서 도구 `Tools/ArCodeLab/make_certificate.py`(uv cryptography), 키·PFX는 Git 제외 Library/ArCodeLab에만 둔다. 인증서 7일 만료·IP 변경 시 다시 준비한다. 영상은 기기 안에서만 처리한다.
AR.js 3.4.7·Three.js r128 및 라이선스는 Assets/StreamingAssets/ArCodeLab에 로컬 배포한다. 코드 계산은 CodeLabTrace, AI는 실행 상태 설명만 담당한다. 검사: Tests/CodeLabTrace.Tests.ps1.

## 8. 환경 주의
- 방화벽·네트워크 같은 PC 설정은 Git에 없다. 다른 PC에 그대로 적용된다고 가정하지 않는다. 학교/관리 PC 보안 정책을 우회하지 않는다.
