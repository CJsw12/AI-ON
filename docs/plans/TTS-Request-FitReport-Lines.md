# 요청: 학과 궁합 리포트 "교수님 한마디" 음성 생성 (교수 32명, 심한뫼 포함)

작성 2026-11-29 · 요청 home-claude-opus55(사용자 NopepYCO 대리) · 받는 쪽: TTS 담당 에이전트(sh-com-claude)

## 1. 배경
- 엔딩 뒤에 **학과 궁합 리포트**가 새로 들어간다(기획 `docs/plans/Major-Fit-Report-Plan.md`). 리포트 화면에서 그 회차 교수가 대화창으로 "교수님 한마디"를 말한다.
- 이 한마디는 고정 문구 풀에서 고른다(AI는 번호만 고름). 문구가 고정이라 **미리 녹음을 만들 수 있다.** 지금은 녹음이 없어 무음이다.
- 같은 시기에 추가된 **시선 게임 '나' 속마음 대사**(`HeartLineTrigger.cs`, 예: "교수님…!")는 **플레이어 대사라 교수 음성 대상이 아니다.** 이번 요청 범위에서 뺀다.

## 2. 선행 조건 (확인 후 시작)
- 리포트 코드가 `main`에 푸시돼 있어야 한다: `Assets/Scripts/MajorFitReport.cs`(문구 풀 `MajorFitReport.Comments(level, style, professor)`), `Assets/Scripts/MajorFitData.cs`.
  - `git log --oneline -- Assets/Scripts/MajorFitReport.cs`로 커밋이 보이면 시작한다. 없으면 대기하고 요청자에게 `send`.
- 문구가 바뀌면 녹음도 다시 만들어야 하므로, **시작 직전 문구 풀을 다시 읽는다**(이 문서의 예시와 달라도 코드가 정본).

## 3. 만들 대사
교수 한 명마다 **24줄** = 궁합 3단계 × 공부 스타일 4 × 문구 2. 교수 성격은 학과 안의 교수 번호로 정해진다(0번 엄격 "~합니다", 1번 유쾌 "~해요!").
- 문구 안의 `{학과}`는 **그 교수의 학과 이름**으로 바꾼 문장이 실제 화면 대사다(예: 컴퓨터공학과 교수 → "질문을 망설이지 않는 학생은 컴퓨터공학과에서 가장 빨리 성장합니다.").
- 합계 **32명 × 24 = 768줄**(교수마다 다른 문장이라 중복 없음).
- 이 줄들은 리포트 전용이라 스토리 대사 목록에는 없다.

예시(엄격, 잘 맞아요·질문형): "질문을 망설이지 않는 학생은 {학과}에서 가장 빨리 성장합니다."
예시(유쾌, 다른 길도·팀플형): "팀플 능력자인 건 확실해요! 그 능력이 빛날 학과도 찾아봐요!"

## 4. 해 줄 일
1. **대사 내보내기 확장**: `Tools/Voice/ExportLines.cs`의 `Collect(Story s, int p, List<string> lines)`에서, 각 교수에 대해 `MajorFitReport.Comments(level, style, p)`(level 0~2, style 0~3)의 모든 문구를 `{학과}`→`s.Name`으로 바꿔 `lines.Add`한다. 결과적으로 `export_lines.ps1 -Voice <Id>`가 이 24줄을 포함해야 한다.
2. **생성**: 지금 쓰는 엔진 그대로 교수별로 바뀐 것만 생성한다.
   - 31명: Azure TTS(`Tools/Voice/generate_azure.py`, 목소리 설정 `Tools/Voice/azure/voices.json`).
   - **심한뫼(ShimHanmoe)**: 지금 쓰는 엔진 그대로(사용자 본인 녹음 복제 경로, `docs/plans/TTS-Voice-Production.md` 8절). 읽는 법이 필요한 단어는 기존 `SAY` 규칙에 추가.
   - 출력은 기존 규칙대로 `Assets/Resources/Voice/<Id>/<MD5 앞 12자리>.ogg` + `lines.txt`, `.ogg.meta`까지.
3. **검사**:
   - `Tests/VoiceCoverage.Tests.ps1` PASS(새 768줄 포함 전부 연결). 내보내기 확장과 녹음은 **같은 커밋**으로 올린다(확장만 먼저 올리면 이 테스트가 실패한다).
   - 기존 ASR 검사(`Tools/Voice/check_asr.py` 또는 `generate_azure.py`의 보고)로 글자 오류율을 확인하고, 학과 이름(예: "스마트시스템공학과", "미디어커뮤니케이션학과")이 정확히 읽히는지 몇 개 직접 들어 본다.
   - `Tests/*.ps1` 전부 exit 0.
4. **용량 보고**: 추가된 `.ogg` 개수·총 용량·총 재생 시간. 10MB 넘는 단일 파일 없음 확인.

## 5. 재생 연결 (요청자 쪽에서 처리, 참고만)
리포트 화면이 한마디를 보여 줄 때 해당 교수 음성으로 재생하는 코드는 요청자(home) 쪽에서 넣는다. 녹음이 아직 없을 때는 지금처럼 무음으로 동작한다. 녹음이 올라오면 화면에서 재생되는지 함께 확인한다.

## 6. 보고
`agent-sync send home-claude-opus55 "<요약>"` 또는 PROGRESS.md Done 항목으로:
- 생성한 교수 수·줄 수(32명·768줄 목표), 실패·건너뛴 줄과 이유
- VoiceCoverage 결과(예: 3050/3050), ASR 요약, 직접 들어 본 줄 수
- 엔진별 생성 시간·용량
- 확인하지 못한 것은 "미검증"으로
