# Vercel 실시간 플레이 통계 인계 (2026-12-11, 작성: Claude)

> **2026-12-11 진행(home-claude-opus55)**: 5절 "코드" 항목은 구현해 main에 반영했다(`Tools/PlayAnalytics/api/*.mjs`, `analytics-server.mjs`, `redis-store.mjs`, `vercel-handler.mjs`, 게임 "온라인" = Vercel). 4절은 1) `/`는 지금 대시보드 유지 2) 기존 기록 옮기지 않음 3) "온라인" = Vercel로 정했다. 5절 "Vercel 프로젝트 권한자" 항목은 sehun-claude-opus55가 2026-12-11 완료했다(Upstash Redis `aion-analytics`, 비밀값은 세훈 PC에만). **남은 것: 6절 완료 확인.** 상태는 `docs/reports/status/vercel-play-stats.md`.

## 1. 목표
다른 Wi-Fi·다른 PC·휴대폰에서도 학생용 "다른 체험자 통계"를 **실시간**으로 보게 한다.
- 지금: `http://<서버 PC>:8790/stats` (이 PC의 `local-admin.mjs --lan`, 같은 공유기에서만 열림)
- 목표: `https://ai-on-aion-eea7.vercel.app/stats` (어디서나 열림, 10초마다 갱신, 화면은 지금과 같음)
- 게임 PC는 어느 Wi-Fi에서든 기록을 Vercel로 보낸다.

## 2. 현재 상태 (먼저 읽기)
| 항목 | 상태 |
|---|---|
| Vercel 프로젝트 `aion-eea7/ai-on` | 연결됨. Root Directory `Tools/PlayAnalytics`. 지금은 `dashboard.html`만 정적 배포(파일을 골라 집계) |
| 공통 로직 `Tools/PlayAnalytics/analytics-core.mjs` | 기록 검증 `validMetric`, 공개 합계 `publicStats`(모의 기록 제외·20건 미만 평균 숨김), 학생 페이지 `publicPage()`, 로그인 페이지 `loginPage()`. Node·Worker 공용(전용 API 없음) |
| 같은 경로 규칙의 온라인 구현 | `Server/ai-proxy/analytics.mjs`(Cloudflare Worker용, 미배포). 경로·인증·응답 형식을 그대로 옮기면 된다. 검사 `Server/ai-proxy/analytics.test.mjs` |
| 로컬 서버 | `Tools/PlayAnalytics/local-admin.mjs` (`--lan`), 기록 `Logs/PlayAnalyticsServer/events.jsonl`(Git 제외) |
| 게임 | `GameController.Analytics.cs` `AnalyticsServerBase`: 이 PC·사설 IP(http) 또는 `AiProfessor.ProxyEndpoint + "/analytics"`(온라인)만 허용. 전송 헤더 `X-AION-Key`. 공개 합계 조회 `GameController.PeerStats.cs` |
| 스냅숏 방식(참고) | 공개 합계를 JSON으로 뽑아 정적 `/stats`로 올리는 방식을 asdgg PC에서 시험했지만 **main에 없다**(실시간이 아니라 보류). 실시간 구현에는 필요 없다. `vercel.json`의 빌드 명령은 지금 main 그대로(`dashboard.html` → `dist/index.html`)에서 시작하면 된다 |

## 3. 설계
`Tools/PlayAnalytics/api/` 아래 Vercel Functions(웹 표준 `export default { fetch(request) {...} }`)로 로컬 서버와 **같은 경로**를 제공한다. 학생 페이지와 대시보드는 상대 경로(`api/public-stats`, `api/events`, `login`)를 쓰므로 코드 수정 없이 동작한다.

| 경로 | 함수 | 내용 |
|---|---|---|
| `POST /api/events` | `api/events.mjs` | `Content-Type: application/json`만, `X-AION-Key` = `ANALYTICS_INGEST_KEY`, 최대 500건, `validMetric` 통과분만 저장, 기록 ID로 중복 제거, `{added, duplicates, invalid}` 반환 |
| `GET /api/events` | 같은 파일 | 관리자 세션 필요, `{events, pcs, serverTime}` |
| `GET /api/public-stats` | `api/public-stats.mjs` | `publicStats(전체 기록)`. 로그인 없음, ID·PC 이름 없음 |
| `GET /stats` | 정적 `stats.html` (`publicPage()`로 빌드) | 학생 페이지 |
| `GET/POST /login`, `POST /logout` | `api/login.mjs` 등 + rewrite | `ANALYTICS_ADMIN_PASSWORD`, HMAC 서명 쿠키(12시간, HttpOnly·Secure·SameSite=Strict). `Server/ai-proxy/analytics.mjs`의 `sign`/`sessionValid` 그대로 사용 |
| `GET /` | 정적 `index.html`(`dashboard.html`) | 세션이 있으면 `api/events`로 실시간, 없으면 401 → `login`으로 이동(대시보드에 이미 구현). 로그인 없이 파일 선택 모드로 둘지는 4절 결정 |

저장소: Upstash Redis(Vercel Marketplace). 기록 ID → 기록 JSON을 해시 하나에 저장(`HSETNX`로 중복 제거), PC별 건수는 해시 필드나 별도 키. 공개 합계는 요청마다 전체를 읽어 계산(행사 규모면 충분). 규모가 커지면 학과별 카운터를 같이 올린다.

## 4. 정할 것 (구현 전에 사용자 확인)
1. `/`(첫 화면)를 로그인 관리자 화면으로 바꿀지, 지금처럼 파일 선택 대시보드로 둘지(관리자는 `/admin` 등 별도 주소).
2. 이 PC에 쌓인 기록(`events.jsonl`, 약 6건)을 Vercel로 한 번 옮길지.
3. 게임 "온라인" 버튼의 대상: `aion-ai-proxy` 대신(또는 추가로) Vercel 주소 허용.

## 5. 할 일
**코드(에이전트·개발자)**
- [ ] `Tools/PlayAnalytics/api/*.mjs` 작성. 공통 로직은 `analytics-core.mjs`, 인증은 `Server/ai-proxy/analytics.mjs`에서 재사용(필요하면 공용 모듈로 분리).
- [ ] 저장소 접근은 작은 어댑터(`add(pc, events)`, `list()`)로 감싸고, 검사에서는 메모리 저장소로 대체(`Server/ai-proxy/analytics.test.mjs`의 `memoryStore` 방식).
- [ ] `vercel.json`: 정적 빌드(`index.html`, `stats.html`) 유지, `/login`·`/logout` rewrite, 스냅숏 rewrite 제거.
- [ ] 게임: `IsAnalyticsOnline`에 Vercel 주소 허용, 서버 주소 기준을 `https://ai-on-aion-eea7.vercel.app`(경로 접두사 없음)로. 설정 화면 "온라인" 버튼·QR·"다른 체험자 통계" 버튼이 같은 주소를 쓰는지 확인.
- [ ] 검사: 전송 키 없음 401, 중복 0건 추가, 모의 기록 공개 제외, 로그인 전 관리자 데이터 401, 공개 합계에 ID 없음.
- [ ] 문서: `AGENTS.md` 4절 플레이 통계 줄, `PROGRESS.md`.

**Vercel 프로젝트 권한자(`aion-eea7`)가 직접**
- [ ] Marketplace에서 Upstash Redis 연결: 대시보드 Storage 또는 `vercel integration add upstash/upstash-kv`. 연결 후 Vercel이 넣어 주는 환경 변수 이름(예: `KV_REST_API_URL`·`KV_REST_API_TOKEN` 또는 `REDIS_URL`)을 개발자에게 알려 준다(값은 알리지 않는다).
- [ ] 환경 변수 추가(Production): `ANALYTICS_ADMIN_PASSWORD`(관리자 비밀번호), `ANALYTICS_INGEST_KEY`(게임 전송 키). 값은 채팅·Git에 올리지 않고 운영자에게 개인 메시지로만 전달.
- [ ] 배포는 기존과 같이 `Tools/PlayAnalytics`가 바뀐 main 푸시로 자동.

## 6. 완료 확인
1. 다른 Wi-Fi의 휴대폰에서 `https://ai-on-aion-eea7.vercel.app/stats`가 열린다.
2. 게임 PC(다른 Wi-Fi)에서 설정 → 시연 서버 설정 → "온라인" + 전송 키 → 맛보기 1회 → 10초 안에 `/stats` 숫자가 오른다.
3. 같은 기록을 다시 보내도 숫자가 늘지 않는다. 전송 키가 틀리면 게임에 "전송 키가 맞지 않아요"가 뜬다.
4. 관리자 화면은 비밀번호 없이 기록을 보여 주지 않는다.
5. `node --test Tools/PlayAnalytics/*.test.mjs Server/ai-proxy/analytics.test.mjs`, `Tests/*.ps1` 전부, `git diff --check` 통과.

## 7. 주의
- 공개 페이지는 합계만 보인다(기록 ID·PC 이름·점수별 건수 비공개, 20건 미만 평균 숨김). 이 규칙은 `publicStats`에 있으니 바꾸지 않는다.
- 기록은 동의한 익명 기록뿐이지만 외부 저장소에 쌓이므로 보관 기간을 정한다(행사 후 삭제 등).
- Vercel의 함수·저장소 무료 한도는 계정 화면에서 확인한다(행사 규모에서는 문제없을 것으로 예상, 미검증).
- 끝나면 이 문서를 지우고 결과를 `PROGRESS.md`에 남긴다.
