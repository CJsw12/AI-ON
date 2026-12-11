// Checks for the online statistics routes: node --test Server/ai-proxy/analytics.test.mjs
// Runs handleAnalytics under Node with an in-memory store in place of the Durable Object.
import assert from "node:assert/strict";
import { test } from "node:test";
import { handleAnalytics } from "./analytics.mjs";

const env = { ANALYTICS_ADMIN_PASSWORD: "admin-test-pw", ANALYTICS_INGEST_KEY: "ingest-test-key" };
const DASHBOARD = "<!doctype html><title>AI-ON 운영 통계</title>";
function memoryStore() {
  const rows = new Map();
  return {
    rows,
    add(pc, events) { let added = 0; for (const e of events) if (!rows.has(e.id)) { rows.set(e.id, { pc, event: e }); added++; } return { added, duplicates: events.length - added }; },
    list() { return [...rows.values()]; }
  };
}
const call = (store, path, init = {}, e = env) => handleAnalytics(new Request("https://relay.example" + path, init), e, store, DASHBOARD);
const event = (n, extra) => ({ id: n.toString(16).padStart(32, "0"), day: "2026-12-07", kind: "play", major: 0, mode: "taste", item: "",
  outcome: "start", seconds: 0, count: 0, value: 0, ...extra });   // real play (no "source")
const upload = (store, events, key = env.ANALYTICS_INGEST_KEY) => call(store, "/analytics/api/events", { method: "POST",
  headers: { "Content-Type": "application/json", ...(key ? { "X-AION-Key": key } : {}) }, body: JSON.stringify({ pc: "A", events }) });

test("other paths are left to the AI relay", async () => {
  assert.equal(await call(memoryStore(), "/"), null);
  assert.equal(await call(memoryStore(), "/tts", { method: "POST" }), null);
  assert.equal((await call(memoryStore(), "/analytics")).headers.get("location"), "/analytics/");
});

test("uploads need the 전송 키, count each ID once and reject bad records", async () => {
  const store = memoryStore();
  assert.equal((await upload(store, [event(1)], null)).status, 401);
  assert.equal((await upload(store, [event(1)], "wrong")).status, 401);
  assert.equal((await call(store, "/analytics/api/events", { method: "POST", headers: { "X-AION-Key": env.ANALYTICS_INGEST_KEY }, body: "{}" })).status, 415);
  const first = await (await upload(store, [event(1), event(2), { ...event(3), name: "홍길동" }, { ...event(4), major: 99 }])).json();
  assert.deepEqual(first, { added: 2, duplicates: 0, invalid: 2 });
  assert.deepEqual(await (await upload(store, [event(1), event(2)])).json(), { added: 0, duplicates: 2, invalid: 0 });
  assert.equal(store.rows.size, 2);
  assert.equal((await upload(memoryStore(), [event(1)], "x")).status, 401);
  assert.equal((await call(memoryStore(), "/analytics/api/events", { method: "POST", headers: { "Content-Type": "application/json" }, body: "{}" }, {})).status, 503);
});

test("public totals and the student page need no sign-in and carry no IDs", async () => {
  const store = memoryStore();
  await upload(store, [event(1), event(2), event(3, { major: 2 }), event(4, { source: "simulation" }), event(5, { major: 8, source: "simulation" })]);
  const stats = await (await call(store, "/analytics/api/public-stats")).json();
  assert.equal(stats.plays, 3);
  assert.equal(store.rows.size, 5);                          // simulated records are stored (admin page) but not counted here
  assert.deepEqual(stats.colleges.map(c => c.plays), [2, 0, 1, 0]);
  assert.ok(!JSON.stringify(stats).includes(event(1).id));
  const page = await call(store, "/analytics/stats");
  assert.equal(page.status, 200);
  assert.match(await page.text(), /fetch\("api\/public-stats"/);   // relative, so it reads /analytics/api/public-stats
});

test("the admin page and records need a signed session", async () => {
  const store = memoryStore();
  await upload(store, [event(1)]);
  assert.equal((await call(store, "/analytics/api/events")).status, 401);
  assert.equal((await call(store, "/analytics/")).headers.get("location"), "/analytics/login");
  const login = password => call(store, "/analytics/login", { method: "POST", headers: { "Content-Type": "application/x-www-form-urlencoded" },
    body: new URLSearchParams({ password }) });
  assert.equal((await login("wrong")).status, 401);
  const ok = await login(env.ANALYTICS_ADMIN_PASSWORD);
  assert.equal(ok.status, 303);
  const setCookie = ok.headers.get("set-cookie");
  assert.match(setCookie, /HttpOnly; Secure; SameSite=Strict; Path=\/analytics/);
  const cookie = setCookie.split(";")[0];
  const page = await call(store, "/analytics/", { headers: { Cookie: cookie } });
  assert.equal(await page.text(), DASHBOARD);
  const data = await (await call(store, "/analytics/api/events", { headers: { Cookie: cookie } })).json();
  assert.equal(data.events.length, 1);
  assert.deepEqual(data.pcs, { A: 1 });
  // A forged or expired cookie, or one signed with another password, is refused.
  const [, value] = cookie.split("=");
  const [expires, mac] = value.split(".");
  assert.equal((await call(store, "/analytics/api/events", { headers: { Cookie: `aion_admin=${Number(expires) + 1}.${mac}` } })).status, 401);
  assert.equal((await call(store, "/analytics/api/events", { headers: { Cookie: cookie } }, { ...env, ANALYTICS_ADMIN_PASSWORD: "other" })).status, 401);
  const later = await handleAnalytics(new Request("https://relay.example/analytics/api/events", { headers: { Cookie: cookie } }), env, store, DASHBOARD,
    Date.now() + 13 * 3600 * 1000);
  assert.equal(later.status, 401);
});

test("without an admin password the admin routes stay closed", async () => {
  const response = await call(memoryStore(), "/analytics/login", {}, { ANALYTICS_INGEST_KEY: "k" });
  assert.equal(response.status, 503);
});

test("streaming body larger than 1 MiB without Content-Length is rejected early", async () => {
  const store = memoryStore();
  let chunksPulled = 0;
  const chunk = new Uint8Array(256 * 1024).fill(0x20);
  const stream = new ReadableStream({
    pull(controller) {
      chunksPulled++;
      if (chunksPulled > 10) { controller.close(); return; }
      controller.enqueue(chunk);
    }
  });
  const req = new Request("https://relay.example/analytics/api/events", {
    method: "POST",
    headers: { "Content-Type": "application/json", "X-AION-Key": env.ANALYTICS_INGEST_KEY },
    body: stream,
    duplex: "half"
  });
  const res = await handleAnalytics(req, env, store, DASHBOARD);
  assert.equal(res.status, 400);
  assert.ok(chunksPulled <= 6, "expected stream cancellation before pulling all chunks, got " + chunksPulled);
});
