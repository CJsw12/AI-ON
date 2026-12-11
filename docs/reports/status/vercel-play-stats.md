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

## 실시간 통계 (다른 Wi-Fi에서도 `/stats`) — 구현 중
- 설계·할 일·완료 확인: `docs/plans/Vercel-Live-Stats-Handoff.md`(Kimdohun03, 2026-12-11).
- 2026-12-11 Codex 워커가 워크트리 `vercel-live-stats`에서 구현 중이다. 범위는 아래와 같다.
  - `Tools/PlayAnalytics/api/*.mjs`에 Vercel Functions를 만든다.
  - 공용 핸들러를 `Tools/PlayAnalytics/analytics-server.mjs`로 옮긴다. `Server/ai-proxy/analytics.mjs`는 다시 내보내기만 하므로 Worker 동작은 그대로다.
  - Upstash Redis REST 저장소(`redis-store.mjs`, npm 의존성 없음)를 붙인다.
  - 게임의 "온라인" 주소를 Vercel로 바꾼다.
  - 테스트를 추가한다.
- 결정(2026-12-11, 사용자가 코디네이터에게 위임):
  1. `/`는 지금 대시보드를 그대로 둔다. `api/events`가 401이면 로그인으로 가므로 데이터는 관리자만 본다. 학생용은 `/stats`다.
  2. 홈 PC 로컬 서버의 기존 기록(약 6건, 시험용)은 옮기지 않는다.
  3. 게임의 "온라인" 버튼은 `https://ai-on-aion-eea7.vercel.app`로 보낸다. `aion-ai-proxy` 주소를 직접 입력하면 지금처럼 그 주소의 `/analytics`로 보낸다.
- 아직 없음: Vercel 쪽 저장소 연결과 비밀값(아래). 이것이 없으면 배포 후에도 `/api/events`·`/api/public-stats`가 503("storage not configured")이다.

## Vercel 권한자가 직접 할 일
1. Vercel 프로젝트 `ai-on` → Storage(Marketplace)에서 Upstash Redis를 연결한다. 코드는 `KV_REST_API_URL`·`KV_REST_API_TOKEN` 또는 `UPSTASH_REDIS_REST_URL`·`UPSTASH_REDIS_REST_TOKEN`을 읽는다.
2. Production 환경 변수 두 개를 추가한다. 값은 채팅·Git에 올리지 않는다.
   - `ANALYTICS_ADMIN_PASSWORD`: 관리자 비밀번호
   - `ANALYTICS_INGEST_KEY`: 게임 전송 키. 게임 설정 → 시연 서버 설정에 같은 값을 넣는다.
3. 환경 변수는 다음 배포부터 적용된다. `Tools/PlayAnalytics`를 바꾼 main 푸시가 있어야 새 배포가 생긴다.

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
