import assert from "node:assert/strict";
import { test } from "node:test";
import { DatabaseSync } from "node:sqlite";
import { AnalyticsStore, handleAnalytics, todayKst } from "./analytics.mjs";

const day = todayKst();
const game = { id: "d79d3d9596104bbbacc9ef723481f718", day, kind: "game", major: 0,
  mode: "story", item: "회로 실습", outcome: "failed", seconds: 19, count: 0, value: 0 };
const heart = { ...game, id: "89347853706f40799874a2d5431a417f", kind: "heart", major: -1,
  mode: "all", item: "", outcome: "summary", seconds: 0, count: 10, value: 820 };

function store() {
  const sqlite = new DatabaseSync(":memory:");
  const sql = { exec(query, ...values) {
    const statement = sqlite.prepare(query);
    if (!statement.columns().length) { statement.run(...values); return []; }
    return statement.all(...values);
  } };
  return new AnalyticsStore({ storage: { sql, transactionSync(fn) {
    sqlite.exec("BEGIN");
    try { const result = fn(); sqlite.exec("COMMIT"); return result; }
    catch (e) { sqlite.exec("ROLLBACK"); throw e; }
  } } });
}
const upload = (events, headers = {}) => new Request("https://example.com/analytics/events", {
  method: "POST", headers: { "Content-Type": "application/json", "X-AION-Client": "game", ...headers },
  body: JSON.stringify({ events })
});
const admin = (credentials, query = "") => new Request("https://example.com/admin" + query, {
  headers: credentials ? { Authorization: "Basic " + btoa(credentials) } : {}
});

test("analytics deduplicates retries, rejects personal fields, and keeps heart data aggregated", async () => {
  const db = store();
  const env = { ANALYTICS: { idFromName: () => "db", get: () => ({ fetch: (request) => db.fetch(
    typeof request === "string" ? new Request(request) : request) }) },
    ANALYTICS_ADMIN_USER: "operator", ANALYTICS_ADMIN_PASSWORD: "a-strong-private-password" };
  assert.equal((await handleAnalytics(admin(), env, "game")).status, 401);
  assert.equal((await handleAnalytics(upload([game], { "X-AION-Client": "unknown" }), env, "game")).status, 403);
  assert.deepEqual(await (await handleAnalytics(upload([game, game, heart, { ...game, name: "test" }]), env, "game")).json(),
    { accepted: 3, rejected: 1 });
  const sample = db.read({ days: 7, major: 0, mode: "story" });
  assert.equal(sample.rows.find(row => row.kind === "game").n, 1);
  assert.equal(sample.heart.sessions, 1);
  assert.equal(sample.heart.samples, 10);
  assert.equal(sample.heart.value, 820);
  const result = await handleAnalytics(admin("operator:a-strong-private-password", "?days=7"), env, "game");
  assert.equal(result.status, 200);
  assert.match(await result.text(), /회로 실습/);
});
