import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { test } from "node:test";
import { serveVercel } from "./vercel-handler.mjs";

const env = { ANALYTICS_ADMIN_PASSWORD: "fake-admin-password", ANALYTICS_INGEST_KEY: "fake-ingest-key" };
const now = Date.parse("2026-12-11T00:00:00Z");
const pc = "test-private-pc";

function memoryStore() {
  const rows = new Map();
  return {
    add(pc, events) {
      let added = 0;
      for (const event of events) {
        if (rows.has(event.id)) continue;
        rows.set(event.id, { pc, event });
        added++;
      }
      return { added, duplicates: events.length - added };
    },
    list() { return [...rows.values()]; }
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
