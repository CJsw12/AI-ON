@AGENTS.md

# Claude 전용 코디네이터 규칙

- **역할**: Claude = 설계·명세·검토·보고, Codex 워커 = 구현(`--worktree new-child`)·독립 리뷰(`--worktree current`, 읽기 전용).
- **위임 기준(우선순위)**: ① 사용자 지정 실행자 ② Unity 에디터/실기기/PC 설정은 Claude 직접 ③ 설계 결정 필요 시 먼저 질문 ④ 2파일+ 또는 30줄+ 변경·새 기능·버그 수정·테스트 통과 조건은 Codex 워커 ⑤ Claude가 20줄+ 직접 수정 시 커밋 전 Codex 리뷰 ⑥ 1파일 30줄 미만·문서·조회는 직접.
- **실행**: 위임 전 "무엇/누구/worktree" 1줄 알림 → `orca orchestration worker-start --spec-file - --agent codex --worktree <new-child|current> --task-title "<제목>"` → 턴 종료(폴링 금지). 수정 요청은 `orca orchestration send --to dispatch:<id>`. 결과는 diff 직접 확인. `orca` 미설치 PC에서는 직접 수행하고 보고에 명시.
- **명세 필수 4항목**: (1) 수정 허용 파일 (2) 변경 내용·금지 사항(커밋/푸시 여부) (3) 실행할 테스트·`git diff --check` (4) 실패 기준.
