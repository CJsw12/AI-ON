# 열린 항목 (2026-12-11)

## 사용자·권한자가 할 일
- **Vercel 저장소·비밀값**: Upstash Redis 연결, `ANALYTICS_ADMIN_PASSWORD`·`ANALYTICS_INGEST_KEY` 추가([vercel-play-stats.md](vercel-play-stats.md)).
- **Azure 음성 키**(sh-com-claude 요청, 2026-11-29): 궁합 리포트 한마디 31명×24=744줄 Azure 생성이 sh-com PC에 `AZURE_SPEECH_KEY`/`AZURE_SPEECH_REGION`이 없어 막혀 있다. 키가 있는 PC에서 `Tools/Voice/export_lines.ps1 -Voice <Id>` 후 `generate_azure.py --all`, 또는 sh-com PC에 키 설정. `VoiceCoverage` 테스트 때문에 클립과 코드는 같은 커밋이어야 한다.
- **보관 기간**: Vercel에 쌓일 플레이 기록의 보관 기간(예: 행사 후 삭제)을 정한다.

## 주인이 결정해야 할 작업
- **`wip/local-main-20261210`**(홈 PC 로컬 브랜치): 효율 리팩터링 이전 작업과 워치 자동 연결 작업을 보존해 두었다. 살릴지 버릴지 정한다([git-worktrees.md](git-worktrees.md)).
- **`shim-reaction` 워크트리**: 교수 반응 대사(`ProfessorReactions.cs`) 미커밋 작업을 main에 반영할지 정한다.
- **`sign-examples` 워크트리**: 국립국어원 수어 예시 영상(CC BY-NC-ND 2.0 KR) 커밋 `6dc260c`와 미커밋 코드를 반영할지 정한다. 라이선스는 비영리·변경 금지 조건이다.

## 진행 중
- **Vercel 실시간 통계 구현**(Codex 워커, 워크트리 `vercel-live-stats`): 코디네이터(home-claude-opus55)가 변경을 확인하고 테스트한 뒤 main에 반영·푸시하고 워크트리를 삭제한다. 이후 C# 컴파일과 게임 실기 전송을 확인한다(미검증).

## 오래된 결함 (`PROGRESS.md` 4절 요약)
- iPhone 시선: 머리 위치에 따라 포인터가 움직인다(미해결).
- 웹캠: 얼굴 자동 크롭·MJPG 읽기·자세 기반 보정을 Unity Play에서 확인해야 한다.
- 외부 패키지 의존 스크립트(UnitEye·하드웨어 브리지)는 CLI 빌드에서 빠져 있다. 최종 패키징 때 점검이 필요하다.
- 다음 작업 목록은 `PROGRESS.md` 5절을 본다.
