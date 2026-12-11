# Vercel 플레이 통계 상태 (2026-12-11)

## 요약
- 주소 https://ai-on-aion-eea7.vercel.app · Vercel 프로젝트 `aion-eea7/ai-on` · Root Directory `Tools/PlayAnalytics`.
- **실시간 통계 배포·Vercel 설정 완료.** 다른 Wi-Fi에서도 `/stats`가 열린다. 게임 PC의 실제 전송과 화면 확인만 남았다(아래 "남은 확인").
- `Tools/PlayAnalytics/`가 바뀐 main 푸시만 배포된다(`vercel.json`의 `ignoreCommand`). 설정·환경 변수 변경도 화면의 Redeploy가 아니라 푸시로 반영한다.

## 경로
| 경로 | 내용 | 접근 |
|---|---|---|
| `/` | 관리자 대시보드(`dashboard.html` 정적 파일) | 누구나 열지만 데이터는 로그인 후. `api/events`가 401이면 `login`으로 이동 |
| `/login`, `/logout` | 관리자 로그인·로그아웃(`api/login.mjs`, `api/logout.mjs`로 rewrite) | `ANALYTICS_ADMIN_PASSWORD`, HMAC 서명 쿠키 12시간 |
| `/stats` | 학생 페이지 "다른 체험자들은?"(`api/stats.mjs`) | 누구나 |
| `GET /api/public-stats` | 공개 합계 | 누구나. ID·PC 이름 없음, 모의 기록 제외, 20건 미만 평균 숨김 |
| `POST /api/events` | 게임 기록 전송 | 헤더 `X-AION-Key` = `ANALYTICS_INGEST_KEY` |
| `GET /api/events` | 전체 기록 | 관리자 로그인만 |
| `GET /api/health` | 상태 확인 | 누구나 |

## 코드 (2026-12-11 main `03784df`, `b47aed2`)
- `Tools/PlayAnalytics/api/*.mjs`: Vercel Functions(`events`, `public-stats`, `health`, `login`, `logout`, `stats`). 웹 표준 `GET`/`POST` 핸들러다.
- `analytics-server.mjs`: Cloudflare(`/analytics`)와 Vercel(접두사 없음)이 함께 쓰는 핸들러다. `Server/ai-proxy/analytics.mjs`는 이것을 다시 내보내기만 하므로 Worker 동작은 그대로다.
- `redis-store.mjs`: Upstash Redis REST(`HSETNX`로 기록 ID 중복 제거, `HVALS`로 목록). npm 의존성이 없다. `vercel-handler.mjs`가 저장소를 연결한다.
- 게임(`GameController.Analytics.cs`): "온라인" = `https://ai-on-aion-eea7.vercel.app`. `aion-ai-proxy` 주소를 직접 넣으면 지금처럼 `/analytics`로 보낸다. 그 밖의 인터넷 주소로는 보내지 않는다.
- 테스트: `redis-store.test.mjs`, `vercel-api.test.mjs`. 실행은 `node --test Tools/PlayAnalytics/*.test.mjs Server/ai-proxy/analytics.test.mjs`.
- 결정(2026-12-11):
  1. `/`는 지금 대시보드를 유지한다.
  2. 홈 PC 로컬 서버의 기존 기록 약 6건(시험용)은 옮기지 않는다.
  3. "온라인"은 Vercel로 보낸다.

## Vercel 설정 — 2026-12-11 완료 (sehun-claude-opus55)
- Production에 Upstash Redis `aion-analytics`를 연결했다. 환경 변수는 아래와 같다.
  - Upstash가 넣어 준 것: `KV_REST_API_URL`, `KV_REST_API_TOKEN`, `KV_REST_API_READ_ONLY_TOKEN`, `KV_URL`, `REDIS_URL`
  - 직접 추가한 것(sensitive): `ANALYTICS_ADMIN_PASSWORD`, `ANALYTICS_INGEST_KEY`
- 코드는 `KV_REST_API_URL`·`KV_REST_API_TOKEN`을 읽는다. `UPSTASH_REDIS_REST_URL`·`UPSTASH_REDIS_REST_TOKEN`도 받는다.
- 비밀값은 세훈 PC에만 있다. 게임 PC 운영자와 관리자에게 개인 메시지로만 전달하고 채팅·Git에 올리지 않는다.
  - 게임 PC: 설정 → 시연 서버 설정에 `ANALYTICS_INGEST_KEY`와 같은 값을 넣는다.
  - 관리자: `/login`에서 `ANALYTICS_ADMIN_PASSWORD`를 쓴다.

## 배포 확인 (2026-12-11, curl, `b47aed2` 배포 후)
- `/api/health`는 200 `{"ok":true}`다.
- `/api/public-stats`는 200이고 학과별 합계가 모두 0이다. 저장소가 없으면 503이므로, Upstash에서 읽기가 된다는 뜻이다.
- `/stats`, `/login`, `/`는 200이다.
- 로그인 없이 `GET /api/events`를 부르면 401이다.
- 전송 키 없이 `POST /api/events`를 부르면 401 `venue key required`다. 전송 키가 없으면 503이므로, 키가 설정돼 있다는 뜻이다.
- `/dashboard`는 307로 `/`에 보내진다.
- 소스 파일(`/analytics-server.mjs`, `/redis-store.mjs`, `/vercel.json` 등)은 404다. `X-Robots-Tag: noindex`, `Cache-Control: no-store`가 붙는다.
- 자동 검사:
  - node 32/32 통과
  - `Tests/*.ps1` 46종 exit 0
  - Unity 배치 컴파일 OK(푸시 훅)
  - `git diff --check` 통과

## 남은 확인 (전송 키가 있는 사람, 인계 문서 6절)
1. 게임 PC(다른 Wi-Fi)에서 설정 → 시연 서버 설정 → "온라인" + 전송 키 → 맛보기 1회 → 10초 안에 `/stats` 숫자가 오른다.
2. 같은 기록을 다시 보내도 늘지 않는다. 키가 틀리면 게임에 "전송 키가 맞지 않아요"가 뜬다.
3. 관리자 로그인 후 `/`에서 기록이 실시간으로 보인다.
4. 브라우저·휴대폰 화면과 Unity 실기 전송은 아직 미검증이다.

## 주의
- 기록이 외부 저장소(Upstash)에 쌓인다. 행사 후 삭제 등 보관 기간을 정해야 한다(미정).
- Vercel에는 Cloudflare 같은 요청 제한 바인딩이 없다. 비밀번호가 틀리면 400ms를 기다리게만 한다. 그래서 관리자 비밀번호는 길게 정한다.
- 공개 합계 규칙(`publicStats`)은 바꾸지 않는다.
