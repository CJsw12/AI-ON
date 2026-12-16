import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { test } from "node:test";
import { serveVercel } from "./vercel-handler.mjs";

const env = { ANALYTICS_ADMIN_PASSWORD: "fake-admin-password", ANALYTICS_INGEST_KEY: "fake-ingest-key" };
const now = Date.parse("2026-12-11T00:00:00Z");
const pc = "test-private-pc";

function memoryStore() {
  const rows = new Map();
  let revision = 0;
  let listCalls = 0;
  let versionCalls = 0;
  return {
    add(pc, events) {
      let added = 0;
      for (const event of events) {
        if (rows.has(event.id)) continue;
        rows.set(event.id, { pc, event });
        added++;
      }
      if (added) revision++;
      return { added, duplicates: events.length - added };
    },
    list() { listCalls++; return [...rows.values()]; },
    version() { versionCalls++; return `${revision}:${rows.size}`; },
    reset(events = []) {
      rows.clear();
      revision++;
      for (const event of events) rows.set(event.id, { pc, event });
    },
    get listCalls() { return listCalls; },
    get versionCalls() { return versionCalls; }
  };
}

const call = (path, init, options) => serveVercel(new Request("https://stats.example.test" + path, init), path,
  { env, now, ...options });
const event = (n, extra) => ({
  id: n.toString(16).padStart(32, "0"), day: "2026-12-11", kind: "play", major: 0, mode: "taste",
  item: "", outcome: "start", seconds: 0, count: 0, value: 0, ...extra
});
const upload = (store, events, key = env.ANALYTICS_INGEST_KEY, options) => call("/api/events", {
  method: "POST",
  headers: { "Content-Type": "application/json", ...(key ? { "X-AION-Key": key } : {}) },
  body: JSON.stringify({ pc, events })
}, { store, ...options });
const login = password => serveVercel(new Request("https://stats.example.test/api/login", {
  method: "POST", body: new URLSearchParams({ password })
}), "/login", { env, now });

test("관리자 시연 데이터는 로그인 뒤에만 제공되고 실제 저장소와 섞이지 않는다", async () => {
  const store = memoryStore();
  const demoRows = () => [{ pc: "DEMO-A", event: event(2, { source: "simulation" }) }];
  const read = (query, cookie) => serveVercel(new Request("https://stats.example.test/api/events" + query, {
    headers: cookie ? { Cookie: cookie } : {}
  }), "/api/events", { env, now, store, demoRows });
  assert.equal((await read("?demo=1")).status, 401);
  const cookie = (await login(env.ANALYTICS_ADMIN_PASSWORD)).headers.get("Set-Cookie").split(";")[0];
  assert.equal((await (await read("", cookie)).json()).demo, true);
  assert.equal(store.list().length, 0);
  store.add(pc, [event(1)]);
  assert.deepEqual((await (await read("", cookie)).json()).events, [event(1)]);
  assert.equal((await (await read("?demo=1", cookie)).json()).demo, true);
  assert.equal(store.list().length, 1);

  const signedIn = await serveVercel(new Request("https://stats.example.test/api/login?demo=1", { method: "POST",
    body: new URLSearchParams({ password: env.ANALYTICS_ADMIN_PASSWORD }) }), "/login", { env, now, store });
  assert.equal(signedIn.headers.get("Location"), "/?demo=1");
});

test("수집은 전송 키를 요구하고 같은 기록을 다시 받아도 한 번만 센다", async () => {
  const store = memoryStore();
  assert.equal((await upload(store, [event(1)], null)).status, 401);
  assert.equal((await upload(store, [event(1)], "wrong")).status, 401);
  const unconfigured = await upload(store, [event(1)], null, { env: {} });
  assert.equal(unconfigured.status, 503);
  assert.deepEqual(await unconfigured.json(), { error: "collector not configured" });
  assert.equal(store.list().length, 0);

  const first = await upload(store, [event(1)]);
  assert.equal(first.status, 200);
  assert.deepEqual(await first.json(), { added: 1, duplicates: 0, invalid: 0 });
  assert.deepEqual(await (await upload(store, [event(1)])).json(), { added: 0, duplicates: 1, invalid: 0 });
});

test("공개 합계에는 실제 체험만 집계하고 ID·PC 이름·20건 미만 평균을 공개하지 않는다", async () => {
  const store = memoryStore();
  const rating = { kind: "engagement", item: "tasteRating", outcome: "rate5" };
  await upload(store, [event(1), event(2, { source: "simulation" }), event(3, rating)]);
  const response = await call("/api/public-stats", {}, { store });
  assert.equal(response.status, 200);
  const body = await response.text();
  const stats = JSON.parse(body);
  assert.equal(stats.plays, 1);
  assert.equal(stats.departments[0].answers, 1);
  assert.equal(stats.departments[0].average, null);
  assert.equal(stats.departments[0].top, null);
  assert.equal(stats.minimum, 20);
  assert.ok(!body.includes(event(1).id));
  assert.ok(!body.includes(pc));
  assert.doesNotMatch(body, /"(?:id|pc|pcs)":/);
});

test("변경 없는 공개·관리자 폴링은 전체 목록 조회 없이 no-store 304를 반환한다", async () => {
  const store = memoryStore();
  await upload(store, [event(1)]);
  let limited = 0;
  const limiter = { limit: async () => { limited++; return { success: true }; } };
  const first = await call("/api/public-stats", {}, { store, env: { ...env, ANALYTICS_LIMITER: limiter } });
  const publicTag = first.headers.get("ETag");
  assert.equal(first.status, 200);
  assert.match(publicTag, /^W\/"[a-f0-9]{64}"$/);
  const before = store.listCalls;
  const unchanged = await call("/api/public-stats", { headers: { "If-None-Match": publicTag } },
    { store, env: { ...env, ANALYTICS_LIMITER: limiter } });
  assert.equal(unchanged.status, 304);
  assert.equal(await unchanged.text(), "");
  assert.equal(unchanged.headers.get("Cache-Control"), "no-store");
  assert.equal(store.listCalls, before);
  assert.equal(limited, 2);

  const versionChecks = store.versionCalls;
  assert.equal((await call("/api/events", { headers: { "If-None-Match": publicTag } }, { store })).status, 401);
  assert.equal(store.versionCalls, versionChecks);
  const cookie = (await login(env.ANALYTICS_ADMIN_PASSWORD)).headers.get("Set-Cookie").split(";")[0];
  const headers = { Cookie: cookie };
  const adminFirst = await call("/api/events", { headers }, { store });
  const adminTag = adminFirst.headers.get("ETag");
  assert.equal(adminFirst.status, 200);
  assert.ok(adminTag);
  assert.notEqual(adminTag, publicTag);
  const afterFirst = store.listCalls;
  const adminSame = await call("/api/events", { headers: { ...headers, "If-None-Match": adminTag } }, { store });
  assert.equal(adminSame.status, 304);
  assert.equal(adminSame.headers.get("Cache-Control"), "no-store");
  assert.equal(store.listCalls, afterFirst);
});

test("기록 추가나 같은 수의 기록 재설정은 이전 검증자를 무효화한다", async () => {
  const store = memoryStore();
  await upload(store, [event(1)]);
  const first = await call("/api/public-stats", {}, { store });
  const tag = first.headers.get("ETag");
  await upload(store, [event(2)]);
  const added = await call("/api/public-stats", { headers: { "If-None-Match": tag } }, { store });
  assert.equal(added.status, 200);
  const secondTag = added.headers.get("ETag");
  store.reset([event(3), event(4)]);
  const reset = await call("/api/public-stats", { headers: { "If-None-Match": secondTag } }, { store });
  assert.equal(reset.status, 200);
  assert.equal(store.listCalls, 3);
});

test("버전 API가 없는 기존 저장소는 첫 조회와 기존 전체 조회 동작을 유지한다", async () => {
  const store = { list: () => [{ pc, event: event(1) }] };
  const first = await call("/api/public-stats", {}, { store });
  const second = await call("/api/public-stats", { headers: { "If-None-Match": '"old"' } }, { store });
  assert.equal(first.status, 200);
  assert.equal(first.headers.has("ETag"), false);
  assert.equal(second.status, 200);
});

test("버전 확인에만 실패하면 저장소 전체 조회로 폴백하고 오류를 숨긴다", async () => {
  const store = memoryStore();
  await upload(store, [event(1)]);
  store.version = () => { throw new Error("fake-private-version-details"); };
  const response = await call("/api/public-stats", {}, { store });
  assert.equal(response.status, 200);
  assert.equal(response.headers.has("ETag"), false);
  assert.equal(store.listCalls, 1);
  assert.doesNotMatch(await response.text(), /fake-private-version-details/);
});

test("관리자 기록은 루트 범위의 서명 쿠키로만 읽을 수 있다", async () => {
  const store = memoryStore();
  await upload(store, [event(1)]);
  assert.equal((await call("/api/events", {}, { store })).status, 401);
  assert.equal((await call("/", {}, { store })).headers.get("Location"), "/login");

  const start = performance.now();
  assert.equal((await login("wrong")).status, 401);
  assert.ok(performance.now() - start >= 380);
  const signedIn = await login(env.ANALYTICS_ADMIN_PASSWORD);
  assert.equal(signedIn.status, 303);
  assert.equal(signedIn.headers.get("Location"), "/");
  const setCookie = signedIn.headers.get("Set-Cookie");
  for (const attribute of ["Path=/", "HttpOnly", "Secure", "SameSite=Strict"]) {
    assert.ok(setCookie.split("; ").includes(attribute));
  }
  const headers = { Cookie: setCookie.split(";")[0] };
  const records = await call("/api/events", { headers }, { store });
  assert.equal(records.status, 200);
  assert.deepEqual(await records.json(), { events: [event(1)], pcs: { [pc]: 1 }, serverTime: new Date(now).toISOString() });

  const signedOut = await serveVercel(new Request("https://stats.example.test/api/logout", { method: "POST", headers }),
    "/logout", { env });
  assert.equal(signedOut.status, 303);
  assert.equal(signedOut.headers.get("Location"), "/login");
  assert.match(signedOut.headers.get("Set-Cookie"), /^aion_admin=; Max-Age=0; Path=\/;/);
});

test("학생 페이지와 상태 확인은 저장소 없이 열린다", async () => {
  const page = await call("/stats", {}, { env: {} });
  assert.equal(page.status, 200);
  assert.match(page.headers.get("Content-Type"), /^text\/html/);
  assert.match(await page.text(), /fetch\("api\/public-stats"/);
  const health = await call("/api/health", {}, { env: {} });
  assert.equal(health.status, 200);
  assert.deepEqual(await health.json(), { ok: true });
});

test("저장소가 필요한 경로는 연결 설정이 없으면 503을 반환한다", async () => {
  for (const [method, path] of [["GET", "/api/events"], ["POST", "/api/events"], ["GET", "/api/public-stats"]]) {
    const response = await call(path, { method }, { env });
    assert.equal(response.status, 503);
    assert.deepEqual(await response.json(), { error: "storage not configured" });
  }
});

test("추가·조회 실패는 내부 오류를 숨기고 503을 반환한다", async () => {
  const unavailable = () => { throw new Error("fake-private-storage-details"); };
  const store = { add: unavailable, list: unavailable };
  const cookie = (await login(env.ANALYTICS_ADMIN_PASSWORD)).headers.get("Set-Cookie").split(";")[0];
  const responses = [
    await upload(store, [event(1)]),
    await call("/api/public-stats", {}, { store }),
    await call("/api/events", { headers: { Cookie: cookie } }, { store })
  ];
  for (const response of responses) {
    assert.equal(response.status, 503);
    assert.deepEqual(await response.json(), { error: "storage unavailable" });
  }
});

test("Vercel 진입점은 환경 변수 없이 로드되고 정해진 메서드와 경로를 연결한다", () => {
  const child = spawnSync(process.execPath, ["--input-type=module", "-e", `
    import assert from "node:assert/strict";
    const routes = {
      events: { GET: 503, POST: 503 }, "public-stats": { GET: 503 }, health: { GET: 200 },
      login: { GET: 200, POST: 303 }, logout: { POST: 303 }, stats: { GET: 200 }
    };
    for (const [name, methods] of Object.entries(routes)) {
      const handlers = await import("./api/" + name + ".mjs");
      process.env.ANALYTICS_ADMIN_PASSWORD = "fake-admin-password";
      assert.deepEqual(Object.keys(handlers).sort(), Object.keys(methods).sort());
      for (const [method, expected] of Object.entries(methods)) {
        assert.equal(typeof handlers[method], "function");
        const body = name === "login" && method === "POST" ? new URLSearchParams({ password: "fake-admin-password" }) : undefined;
        const response = await handlers[method](new Request("https://stats.example.test/rewritten", { method, body }));
        assert.equal(response.status, expected, method + " " + name);
      }
      delete process.env.ANALYTICS_ADMIN_PASSWORD;
    }
  `], { cwd: new URL(".", import.meta.url), env: {}, encoding: "utf8" });
  assert.ifError(child.error);
  assert.equal(child.status, 0, child.stderr);
});
