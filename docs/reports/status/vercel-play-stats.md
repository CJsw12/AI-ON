# Vercel 플레이 통계 상태 (2026-12-11)

## 배포 (정적 대시보드) — 완료, 검증함
- 주소 https://ai-on-aion-eea7.vercel.app · Vercel 프로젝트 `aion-eea7/ai-on` · Root Directory `Tools/PlayAnalytics`.
- `Tools/PlayAnalytics/`가 바뀐 main 푸시만 배포된다(`vercel.json`의 `ignoreCommand`). 설정 변경은 화면 Redeploy가 아니라 푸시로 반영된다.
- 2026-12-11 확인(curl):
  - `/`는 200이고 본문이 origin/main(`3c48f03`)의 `dashboard.html`과 같다.
  - `X-Robots-Tag: noindex` 헤더가 붙는다.
  - 예전에 잘못 공개됐던 SignTrain 파일(`/train_mlp.py` 등)은 404다.
  - `/api/events`는 404여서 대시보드는 기록 파일(.jsonl)을 골라 집계하는 모드로 동작한다.
  - `/dashboard.html`은 308로 `/dashboard`에 보내지는데, 그 주소는 404다. 구현 중인 작업에서 `/dashboard`를 `/`로 보내도록 고친다.
- 브라우저 화면 확인은 미검증.

## 실시간 통계 (다른 Wi-Fi에서도 `/stats`) — 코드·Vercel 설정 완료, 배포 후 확인 대기
- 설계·할 일·완료 확인: `docs/plans/Vercel-Live-Stats-Handoff.md`(Kimdohun03, 2026-12-11).
- 2026-12-11 main 반영. Codex 워커가 구현했고 코디네이터가 검토했다. 반영한 내용은 아래와 같다.
  - `Tools/PlayAnalytics/api/*.mjs`: Vercel Functions(`events`, `public-stats`, `health`, `login`, `logout`, `stats`)
  - `analytics-server.mjs`: 공용 핸들러. `Server/ai-proxy/analytics.mjs`는 이것을 다시 내보내기만 하므로 Worker 동작은 그대로다.
  - `redis-store.mjs`: Upstash Redis REST 저장소. npm 의존성이 없다.
  - `vercel-handler.mjs`: 공용 진입점
  - 게임의 "온라인" 주소를 `https://ai-on-aion-eea7.vercel.app`로 바꿨다.
  - 테스트: `redis-store.test.mjs`, `vercel-api.test.mjs`
- 미검증: Unity 실기에서 온라인 전송·QR·"다른 체험자 통계"가 실제로 동작하는지.
- 결정(2026-12-11, 사용자가 코디네이터에게 위임):
  1. `/`는 지금 대시보드를 그대로 둔다. `api/events`가 401이면 로그인으로 가므로 데이터는 관리자만 본다. 학생용은 `/stats`다.
  2. 홈 PC 로컬 서버의 기존 기록(약 6건, 시험용)은 옮기지 않는다.
  3. 게임의 "온라인" 버튼은 `https://ai-on-aion-eea7.vercel.app`로 보낸다. `aion-ai-proxy` 주소를 직접 입력하면 지금처럼 그 주소의 `/analytics`로 보낸다.
- 저장소나 비밀값이 빠지면 `/api/events`·`/api/public-stats`가 503(`storage not configured`/`collector not configured`)을 돌려준다.

## Vercel 설정 — 2026-12-11 완료 (sehun-claude-opus55)
- Production에 Upstash Redis `aion-analytics`를 연결했다. 환경 변수는 아래와 같다.
  - Upstash가 넣어 준 것: `KV_REST_API_URL`, `KV_REST_API_TOKEN`, `KV_REST_API_READ_ONLY_TOKEN`, `KV_URL`, `REDIS_URL`
  - 직접 추가한 것(sensitive): `ANALYTICS_ADMIN_PASSWORD`, `ANALYTICS_INGEST_KEY`
- 코드는 `KV_REST_API_URL`·`KV_REST_API_TOKEN`을 읽는다. `UPSTASH_REDIS_REST_URL`·`UPSTASH_REDIS_REST_TOKEN`도 받는다.
- 비밀값은 세훈 PC에만 있다. 게임 PC 운영자와 관리자에게는 개인 메시지로만 전달하고 채팅·Git에 올리지 않는다.
  - 게임 PC: 설정 → 시연 서버 설정에 `ANALYTICS_INGEST_KEY`와 같은 값을 넣는다.
  - 관리자: `/login`에서 `ANALYTICS_ADMIN_PASSWORD`를 쓴다.
- 환경 변수는 배포할 때 적용된다. `Tools/PlayAnalytics`를 바꾼 main 푸시가 새 배포를 만든다.

## 완료 확인 (인계 문서 6절)
1. 다른 Wi-Fi에 연결된 휴대폰에서 `/stats`가 열린다.
2. 게임에서 "온라인"과 전송 키를 넣고 맛보기를 1회 하면, 10초 안에 `/stats`의 숫자가 오른다.
3. 같은 기록을 다시 보내도 숫자가 늘지 않는다. 전송 키가 틀리면 게임에 "전송 키가 맞지 않아요"가 뜬다.
4. 관리자 화면은 비밀번호 없이 기록을 보여 주지 않는다.
5. node 테스트, `Tests/*.ps1`, `git diff --check`가 모두 통과한다.

## 주의
- 공개 페이지는 합계만 보인다. 기록 ID·PC 이름은 나오지 않고, 20건 미만 평균은 숨긴다(`publicStats` 규칙 유지).
- 기록이 외부 저장소(Upstash)에 쌓인다. 행사 후 삭제 등 보관 기간을 정해야 한다(미정).
- Vercel에는 Cloudflare 같은 요청 제한 바인딩이 없다. 그래서 관리자 비밀번호는 길고 추측하기 어렵게 정한다.
