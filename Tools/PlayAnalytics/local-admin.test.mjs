// Checks for the local admin prototype: node --test Tools/PlayAnalytics/local-admin.test.mjs
// Uses a temporary data folder, port 0 (any free port) and simulated events only.
import assert from "node:assert/strict";
import { test } from "node:test";
import { appendFileSync, mkdtempSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { request } from "node:http";
import { startServer, loadDashboardScript, isPrivateAddress, hostAllowed } from "./local-admin.mjs";
import { runMockClient } from "./mock-client.mjs";
import { validMetric as coreValid, MAJORS as coreMajors } from "./analytics-core.mjs";

const PASSWORD = "test-only-" + Math.random().toString(36).slice(2);
const quiet = () => {};

async function login(address, password = PASSWORD) {
  const response = await fetch(address + "/login", { method: "POST", redirect: "manual",
    headers: { "Content-Type": "application/x-www-form-urlencoded" }, body: new URLSearchParams({ password }) });
  return { status: response.status, cookie: (response.headers.get("set-cookie") || "").split(";")[0] };
}
async function computerStarts(address, cookie) {
  const response = await fetch(address + "/api/events", { headers: { Cookie: cookie } });
  assert.equal(response.status, 200);
  const data = await response.json();
  const { aggregateMetrics } = loadDashboardScript();
  const report = aggregateMetrics(new Map(data.events.map(e => [e.id, e])), { days: 0, major: 0, mode: "" });
  return { starts: report.rows.filter(r => r.kind === "play" && r.outcome === "start").reduce((n, r) => n + r.n, 0), pcs: data.pcs };
}

test("A sends 3 and B sends 2 computer-engineering starts: 5, kept through resends and a restart", async () => {
  const dir = mkdtempSync(join(tmpdir(), "aion-admin-"));
  try {
    let srv = await startServer({ port: 0, dataDir: dir, password: PASSWORD, log: quiet });
    const port = Number(new URL(srv.address).port);
    const a = await runMockClient({ pc: "A", count: 3, port, dataDir: dir });
    const b = await runMockClient({ pc: "B", count: 2, port, dataDir: dir });
    assert.equal(a.result.added, 3);
    assert.equal(b.result.added, 2);
    const { cookie } = await login(srv.address);
    assert.deepEqual(await computerStarts(srv.address, cookie), { starts: 5, pcs: { A: 3, B: 2 } });

    // Same IDs again: nothing is counted twice.
    const again = await runMockClient({ pc: "A", count: 0, port, dataDir: dir, resend: true });
    assert.equal(again.result.added, 0);
    assert.equal(again.result.duplicates, 3);
    assert.equal((await computerStarts(srv.address, cookie)).starts, 5);

    // Restart on the same data folder (sessions are per run, so sign in again).
    await srv.close();
    srv = await startServer({ port, dataDir: dir, password: PASSWORD, log: quiet });
    const relogin = await login(srv.address);
    assert.equal((await computerStarts(srv.address, relogin.cookie)).starts, 5);
    await srv.close();
  } finally { rmSync(dir, { recursive: true, force: true }); }
});

test("the collector rejects invalid or personal records and non-JSON posts", async () => {
  const dir = mkdtempSync(join(tmpdir(), "aion-admin-"));
  const srv = await startServer({ port: 0, dataDir: dir, password: PASSWORD, log: quiet });
  try {
    const good = { id: "a".repeat(32), day: "2026-12-07", kind: "play", major: 0, mode: "taste", item: "", outcome: "start",
      seconds: 0, count: 0, value: 0, source: "simulation" };
    const post = body => fetch(srv.address + "/api/events", { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) });
    const result = await (await post({ pc: "A", events: [good, { ...good, id: "b".repeat(32), name: "홍길동" }, { ...good, id: "c".repeat(32), major: 99 }, "junk"] })).json();
    assert.deepEqual(result, { added: 1, duplicates: 0, invalid: 3 });
    assert.equal((await post({ pc: "A" })).status, 400);
    const form = await fetch(srv.address + "/api/events", { method: "POST", headers: { "Content-Type": "text/plain" }, body: JSON.stringify({ events: [good] }) });
    assert.equal(form.status, 415);
    // fetch() cannot change Host, so a raw request stands in for a page reached under another host name.
    const foreignStatus = await new Promise((ok, fail) => {
      const url = new URL(srv.address);
      request({ host: "127.0.0.1", port: url.port, path: "/api/health", headers: { Host: "evil.example" } },
        res => { res.resume(); ok(res.statusCode); }).on("error", fail).end();
    });
    assert.equal(foreignStatus, 421);
  } finally { await srv.close(); rmSync(dir, { recursive: true, force: true }); }
});

test("the admin page and the data need a signed-in admin", async () => {
  const dir = mkdtempSync(join(tmpdir(), "aion-admin-"));
  const srv = await startServer({ port: 0, dataDir: dir, password: PASSWORD, log: quiet });
  try {
    assert.equal((await fetch(srv.address + "/api/events")).status, 401);
    const page = await fetch(srv.address + "/", { redirect: "manual" });
    assert.equal(page.status, 303);
    assert.equal(page.headers.get("location"), "/login");
    const wrong = await login(srv.address, "wrong-password");
    assert.equal(wrong.status, 401);
    assert.equal(wrong.cookie, "");
    const right = await login(srv.address);
    assert.equal(right.status, 303);
    const dashboard = await fetch(srv.address + "/", { headers: { Cookie: right.cookie } });
    assert.equal(dashboard.status, 200);
    assert.match(await dashboard.text(), /AI-ON 운영 통계/);
    assert.equal((await fetch(srv.address + "/api/events", { headers: { Cookie: "aion_admin=" + "x".repeat(32) } })).status, 401);
  } finally { await srv.close(); rmSync(dir, { recursive: true, force: true }); }
});

test("while the server is down the client keeps events locally and sends them, same IDs, after reconnecting", async () => {
  const dir = mkdtempSync(join(tmpdir(), "aion-admin-"));
  try {
    const probe = await startServer({ port: 0, dataDir: dir, password: PASSWORD, log: quiet });
    const port = Number(new URL(probe.address).port);
    await probe.close();                                   // server off
    const offline = await runMockClient({ pc: "A", count: 2, port, dataDir: dir });
    assert.equal(offline.result, null);
    assert.equal(offline.waiting, 2);
    const srv = await startServer({ port, dataDir: dir, password: PASSWORD, log: quiet });   // back on
    const flushed = await runMockClient({ pc: "A", count: 0, port, dataDir: dir });
    assert.equal(flushed.result.added, 2);
    const nothingLeft = await runMockClient({ pc: "A", count: 0, port, dataDir: dir });
    assert.equal(nothingLeft.waiting, 0);
    assert.equal(nothingLeft.result, null);
    await srv.close();
  } finally { rmSync(dir, { recursive: true, force: true }); }
});

test("public stats need no sign-in, carry totals only, and hide the 1~5 average below 20 answers", async () => {
  const dir = mkdtempSync(join(tmpdir(), "aion-admin-"));
  const srv = await startServer({ port: 0, dataDir: dir, password: PASSWORD, log: quiet });
  try {
    const event = (n, extra) => ({ id: n.toString(16).padStart(32, "0"), day: "2026-12-07", major: 0, mode: "taste", item: "",
      seconds: 0, count: 0, value: 0, ...extra });   // real play: no "source"
    const events = [];
    for (let i = 1; i <= 3; i++) events.push(event(i, { kind: "play", outcome: "start" }));
    events.push(event(4, { kind: "play", outcome: "start", mode: "story" }));
    // Simulated records (mock PCs, tests) never reach the public totals.
    for (let i = 0; i < 5; i++) events.push(event(900 + i, { kind: "play", outcome: "start", source: "simulation" }));
    for (let i = 0; i < 25; i++) events.push(event(950 + i, { major: 1, kind: "engagement", item: "tasteRating", outcome: "rate5", source: "simulation" }));
    // 19 answers: 5점 ×6, 4점 ×6, 3점 ×4, 2점 ×2, 1점 ×1 (older 3-choice records are ignored)
    const scores = [5, 5, 5, 5, 5, 5, 4, 4, 4, 4, 4, 4, 3, 3, 3, 3, 2, 2, 1];
    scores.forEach((s, i) => events.push(event(100 + i, { kind: "engagement", item: "tasteRating", outcome: "rate" + s })));
    events.push(event(300, { kind: "engagement", item: "tasteInterest", outcome: "positive" }));
    const post = list => fetch(srv.address + "/api/events", { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ pc: "A", events: list }) });
    await post(events);
    let stats = await (await fetch(srv.address + "/api/public-stats")).json();
    const cs = () => stats.departments[0];
    assert.equal(cs().name, "컴퓨터공학과");
    assert.equal(cs().plays, 4);
    assert.equal(cs().tastes, 3);
    assert.equal(cs().answers, 19);
    assert.equal(cs().average, null);                       // 19 answers: still hidden
    assert.equal(cs().top, null);
    assert.deepEqual(stats.interest, []);                   // no department is public yet
    assert.equal(stats.departments[1].answers, 0);         // 25 simulated 5점 answers are left out
    assert.deepEqual(stats.colleges.map(c => [c.name, c.plays, c.share]),
      [["공학부", 4, 100], ["자연과학부", 0, 0], ["인문사회학부", 0, 0], ["예체능학부", 0, 0]]);
    assert.ok(!JSON.stringify(stats).includes(events[0].id)); // no record IDs leave the server
    await post([event(200, { kind: "engagement", item: "tasteRating", outcome: "rate5" })]);
    stats = await (await fetch(srv.address + "/api/public-stats")).json();
    assert.equal(cs().answers, 20);
    assert.equal(cs().average, 3.8);                        // 76 / 20
    assert.equal(cs().top, 65);                             // 13 of 20 gave 4~5
    assert.deepEqual(stats.interest, [{ name: "컴퓨터공학과", average: 3.8, top: 65, answers: 20 }]);
    // A 경영학과 start and 20 answers averaging 4.5: 4 of 5 plays stay 공학부, and 경영학과 leads the interest list.
    const more = [event(400, { major: 2, kind: "play", outcome: "start" })];
    for (let i = 0; i < 20; i++) more.push(event(500 + i, { major: 2, kind: "engagement", item: "tasteRating", outcome: i % 2 ? "rate5" : "rate4" }));
    await post(more);
    stats = await (await fetch(srv.address + "/api/public-stats")).json();
    assert.deepEqual(stats.colleges.map(c => c.share), [80, 0, 20, 0]);
    assert.deepEqual(stats.interest.map(d => [d.name, d.average]), [["경영학과", 4.5], ["컴퓨터공학과", 3.8]]);
    const page = await fetch(srv.address + "/stats");
    assert.equal(page.status, 200);
    assert.match(await page.text(), /다른 체험자들은/);
  } finally { await srv.close(); rmSync(dir, { recursive: true, force: true }); }
});

test("same-router mode: private addresses only, IP hosts only, and games need the venue key", async () => {
  assert.ok(isPrivateAddress("192.168.0.12") && isPrivateAddress("10.1.2.3") && isPrivateAddress("172.20.0.5") && isPrivateAddress("::ffff:192.168.1.9"));
  assert.ok(!isPrivateAddress("8.8.8.8") && !isPrivateAddress("172.32.0.1") && !isPrivateAddress("203.0.113.5"));
  assert.ok(hostAllowed("192.168.0.10:8790", true) && hostAllowed("localhost:8790", true));
  assert.ok(!hostAllowed("192.168.0.10:8790", false) && !hostAllowed("evil.example", true) && !hostAllowed("8.8.8.8", true));

  const dir = mkdtempSync(join(tmpdir(), "aion-admin-"));
  // Bound to loopback for the test; the LAN rules are the same.
  const srv = await startServer({ port: 0, dataDir: dir, password: PASSWORD, log: quiet, lan: true, bindHost: "127.0.0.1", ingestKey: "venue-key-1" });
  try {
    const port = Number(new URL(srv.address).port);
    const withoutKey = await runMockClient({ pc: "A", count: 1, port, dataDir: dir });
    assert.equal(withoutKey.result, null);
    assert.match(withoutKey.error, /401/);
    const withKey = await runMockClient({ pc: "A", count: 0, port, dataDir: dir, key: "venue-key-1" });
    assert.equal(withKey.result.added, 1);
    const status = host => new Promise((ok, fail) => request({ host: "127.0.0.1", port, path: "/api/public-stats", headers: { Host: host } },
      res => { res.resume(); ok(res.statusCode); }).on("error", fail).end());
    assert.equal(await status("192.168.0.10:" + port), 200);   // a phone using the PC's LAN address
    assert.equal(await status("evil.example"), 421);
    assert.equal(await status("8.8.8.8"), 421);
  } finally { await srv.close(); rmSync(dir, { recursive: true, force: true }); }
});

test("analytics-core.mjs and dashboard.html validate records the same way", () => {
  const dashboard = loadDashboardScript();
  const base = { id: "a".repeat(32), day: "2026-12-07", kind: "play", major: 0, mode: "taste", item: "", outcome: "start", seconds: 0, count: 0, value: 0 };
  const samples = [base, { ...base, source: "simulation" }, { ...base, source: "real" }, { ...base, name: "x" }, { ...base, id: "A".repeat(32) },
    { ...base, day: "2026-02-30" }, { ...base, major: -1 }, { ...base, major: 16 }, { ...base, mode: "all" }, { ...base, outcome: "rate3" },
    { ...base, kind: "engagement", item: "tasteRating", outcome: "rate5" }, { ...base, kind: "engagement", outcome: "rate6" },
    { ...base, kind: "score", outcome: "record", value: 1000 }, { ...base, kind: "score", outcome: "record", value: 1001 },
    { ...base, kind: "round", outcome: "near", count: 3 }, { ...base, kind: "round", outcome: "near", count: 0 },
    { ...base, kind: "heart", outcome: "summary", mode: "all", major: -1, count: 5, value: 400 }, { ...base, item: "a\u0001" },
    { ...base, kind: 123 }, { ...base, kind: ["play"] }, { ...base, mode: 0 }, { ...base, outcome: null },
    { ...base, item: "x".repeat(73) }, { ...base, seconds: 14401 }, null, "junk"];
  for (const sample of samples) assert.equal(coreValid(sample), dashboard.validMetric(sample), JSON.stringify(sample));
  assert.deepEqual([...dashboard.MAJORS], coreMajors);
});

test("the dashboard reports the per-department 1~5 taste rating with the completion-rate rule", () => {
  const { mergeMetrics, aggregateMetrics, renderReport } = loadDashboardScript();
  const metrics = new Map();
  const base = { day: "2026-12-07", kind: "engagement", major: 0, mode: "taste", item: "tasteRating", seconds: 0, count: 0, value: 0 };
  const lines = ["rate5", "rate4", "rate3", "rate1"].map((outcome, i) => JSON.stringify({ ...base, id: (i + 1).toString(16).padStart(32, "0"), outcome }));
  assert.equal(mergeMetrics(lines.join("\n"), metrics).added, 4);
  const html = renderReport(aggregateMetrics(metrics, { days: 0, major: -1, mode: "" }, "2026-12-07"));
  assert.match(html, /학과별 맛보기 관심도 \(1~5점/);
  // 응답 4 · 평균 3.25 · 4~5점 50% · 1~2점 25% · 1점 1 · 2점 0 · 3점 1 · 4점 1 · 5점 1
  assert.match(html, /<th scope="row">컴퓨터공학과<\/th><td>4<\/td><td>3\.25<\/td><td>50\.0%<\/td><td>25\.0%<\/td><td>1<\/td><td>0<\/td><td>1<\/td><td>1<\/td><td>1<\/td>/);
  assert.match(html, /완료율 = 완료 ÷ \(완료 \+ 중단\)/);
});

test("storage failure does not poison in-memory deduplication before a retry succeeds", async () => {
  const dir = mkdtempSync(join(tmpdir(), "aion-admin-"));
  let failWrites = true;
  let srv = await startServer({
    port: 0,
    dataDir: dir,
    password: PASSWORD,
    log: quiet,
    writeStore: (path, text) => {
      if (failWrites) throw new Error("disk full");
      appendFileSync(path, text, "utf8");
    }
  });
  try {
    const sample = { id: "f".repeat(32), day: "2026-12-07", kind: "play", major: 0, mode: "taste", item: "", outcome: "start", seconds: 0, count: 0, value: 0 };
    const failed = await fetch(srv.address + "/api/events", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ pc: "A", events: [sample, sample] })
    });
    assert.equal(failed.status, 500);
    assert.equal(srv.events.size, 0);

    failWrites = false;
    const retry = await fetch(srv.address + "/api/events", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ pc: "A", events: [sample, sample] })
    });
    assert.equal(retry.status, 200);
    assert.deepEqual(await retry.json(), { added: 1, duplicates: 1, invalid: 0 });
    assert.equal(srv.events.size, 1);

    await srv.close();
    srv = await startServer({ port: 0, dataDir: dir, password: PASSWORD, log: quiet });
    assert.equal(srv.events.size, 1);
  } finally {
    await srv.close();
    rmSync(dir, { recursive: true, force: true });
  }
});
