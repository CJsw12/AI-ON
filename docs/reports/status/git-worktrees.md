# Git·워크트리 상태 (2026-12-11)

## main
- 홈 PC(home-claude-opus55)의 main은 2026-12-11에 origin/main(`3094630`, Vercel 실시간 통계 선점)과 같게 맞췄고 작업트리는 깨끗하다.
- 활성 선점: home-claude-opus55 — `Tools/PlayAnalytics/`, `Server/ai-proxy/analytics.mjs`, `Server/ai-proxy/analytics.test.mjs`, `Assets/Scripts/GameController.Analytics.cs`, `Assets/Scripts/GameController.PeerStats.cs`, `docs/plans/Vercel-Live-Stats-Handoff.md`.

## 워크트리 규칙
- 필요하면 워크트리(Orca `--worktree new-child`)를 만들어 작업한다. 작업이 main에 반영되면 그 워크트리와 로컬 브랜치를 바로 지운다(`orca worktree rm --worktree path:<경로> --delete-branch`).
- 워커는 변경을 커밋하지 않은 채 남기고 코디네이터가 main에 옮기는 경우가 많다. 그래서 "브랜치가 main의 조상"만으로 지우지 않는다. 남은 미커밋 파일이 main 또는 main 이력에 있는지 파일별로 확인한 뒤 지운다.

## 남아 있는 워크트리 (홈 PC Orca)
| 이름 | 브랜치 | 상태 |
|---|---|---|
| `vercel-live-stats` | `NopepYCO/vercel-live-stats` | 진행 중. Codex 워커가 Vercel 실시간 통계 구현([vercel-play-stats.md](vercel-play-stats.md)). 끝나면 main 반영 후 삭제 |
| `shim-reaction` | `NopepYCO/shim-reaction` | main에 없는 미커밋 작업: `Assets/Scripts/ProfessorReactions.cs`, `Tests/ProfessorReactions.Tests.ps1`, `GameAiMode.cs` 수정, `docs/plans/ShimHanmoe-Reaction-Lines.md` 수정. 기준 커밋 `71be823`(2026-12-02) |
| `sign-examples` | `NopepYCO/sign-examples` | main에 없는 커밋 `6dc260c`(수어 예시 영상 4개, 국립국어원 CC BY-NC-ND 2.0 KR, 손 골격 좌표·추출 도구) + 미커밋 `GameController.SignExamples.cs`, `Sign/SignExampleLibrary.cs`, `Tests/SignExamples.Tests.ps1` |

2026-12-10 정리: `fit-report`, `heart-lines`, `sign-lenient`, `unity-heart`, `unity-heart2`, `vercel-dashboard`, `wearos-heart` 7개는 내용이 모두 main에 있음을 파일별로 확인하고 워크트리·로컬 브랜치를 삭제했다(원격 브랜치는 원래 없음). 옛 `AGENTS.md`에 덧붙였던 설명 몇 줄은 이후 AGENTS.md 정리(핵심본)로 빠진 상태다.

## 로컬 WIP 백업 브랜치 `wip/local-main-20261210` (홈 PC에만 있음, 푸시 안 함)
- 커밋 `8ea4c3e`. 홈 PC main 작업트리에 커밋 없이 남아 있던 변경 123개 파일(+5,231/−1,826)을 버리지 않고 보존한 것이다.
- 내용: 2026-12-10 17시경 비효율 코드 분석 터미널들의 리팩터링(약 100개 파일: Unity C#, `Tools/PlayAnalytics`, `Tools/SignTrain`, `Tools/Voice`, `VoiceTTS`, WearOS Kotlin), 19시경 및 그 이전 워치 자동 연결(`WatchDiscovery.cs`/`.kt`, 테스트), 심박 HUD 수정, `docs/plans/General-Education-Sign-Plan.md`.
- origin/main `3c48f03`(효율 감사 Phase 1~3)과 같은 파일 30개가 겹치고 내용이 다르다. 같은 감사에서 나온 이전 작업으로 보이며, `3c48f03`에 들어가지 않은 변경이 남아 있을 수 있다(미확인).
- 이어서 쓰려면 이 브랜치를 워크트리로 꺼내 origin/main 위로 rebase하고 충돌을 푼다. 버릴지는 작업 주인이 정한다.
