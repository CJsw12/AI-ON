# 궁합 리포트 한마디 — Azure 31명 생성 인계

요청서 `docs/plans/TTS-Request-FitReport-Lines.md`. 심한뫼 24줄은 이미 올라가 있음(CosyVoice). 남은 것은 31명 x 24줄 = 744줄(Azure). 이 PC(`AZURE_SPEECH_KEY`, `AZURE_SPEECH_REGION` 설정된 PC)에서 진행한다.

## 순서
1. `git pull`. `Tools/Voice/ExportLines.cs`의 `Collect`에서 `lines.AddRange(s.EndingLines[p]);` 바로 뒤에 아래를 넣는다(문구 정본은 `MajorFitReport.Comments`).
```csharp
        // Major-fit report "교수님 한마디": fixed pool, {학과} becomes this professor's department.
        for (int level = 0; level < 3; level++)
            for (int style = 0; style < 4; style++)
                foreach (string comment in MajorFitReport.Comments(level, style, p))
                    lines.Add(comment.Replace("{학과}", s.Name));
```
2. 31명 대사 내보내기: `Tools/Voice/azure/voices.json`의 Id마다 `powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Voice/export_lines.ps1 -Voice <Id>` (심한뫼 제외).
3. 생성: `uv run --with requests --with soundfile --with numpy --with pyloudnorm --with faster-whisper python Tools/Voice/generate_azure.py --all --asr` (없는 클립만 만든다. 먼저 `--dry-run` 으로 줄 수 확인: 교수당 24줄 증가).
4. 각 교수 `.ogg.meta` 가 있는지 확인(없으면 기존 meta 복사 후 guid 교체). 학과 이름("스마트시스템공학과" 등)이 정확히 읽히는지 몇 개 듣기.
5. `Tests/*.ps1` 전부 통과(VoiceCoverage 포함) 후 `ExportLines.cs` + 새 클립을 **같은 커밋**으로 푸시. 지켜야 할 것: 키는 저장소·로그에 쓰지 말 것.
6. 용량 보고: 추가 `.ogg` 개수·총 용량·총 재생 시간, 10MB 넘는 파일 없음. `agent-sync send home-claude-opus55 "<요약>"`.

## 보낼 프롬프트 (그대로 복사)
> git pull 후 docs/plans/TTS-FitReport-Azure-Handoff.md 와 docs/plans/TTS-Request-FitReport-Lines.md 를 읽고 그대로 진행해 주세요. 심한뫼는 이미 끝났고, Azure 31명 x 24줄(744줄)만 이 PC에서 만들면 됩니다. AZURE_SPEECH_KEY/AZURE_SPEECH_REGION 환경 변수가 설정돼 있는지 먼저 확인하고(값은 출력하지 말 것), 없으면 멈춰서 알려 주세요. Tests/*.ps1 전부 통과한 뒤에 커밋·푸시하고 요청서 6절 형식으로 보고해 주세요.
