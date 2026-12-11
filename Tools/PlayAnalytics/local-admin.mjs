// Local prototype of the play-statistics collector and admin page (docs/plans/Local-Admin-Dashboard-Handoff.md).
// Games (Unity or mock-client.mjs) POST events to /api/events; an operator signs in and sees the merged totals,
// refreshed automatically. Validation, public totals and pages come from analytics-core.mjs, shared with the online
// collector in Server/ai-proxy; the admin page is dashboard.html itself.
//
//   node Tools/PlayAnalytics/local-admin.mjs [--port 8790] [--data Logs/PlayAnalyticsServer] [--lan [--admin-from-lan]]
//   Admin password: environment variable AION_ADMIN_PASSWORD, or a random one printed once on start.
//
// Default: this PC only (binds 127.0.0.1, Host 127.0.0.1/localhost). Records stay under Logs/ (git-ignored).
// --lan (같은 공유기 모드): binds all interfaces but answers only private (same-router) addresses; games must send the
// venue key (AION_INGEST_KEY or a random one printed on start) in X-AION-Key; the student page /stats and public
// totals are open on the LAN; the admin page stays on this PC unless --admin-from-lan (plain HTTP on a shared network).
import { createServer } from "node:http";
import { networkInterfaces } from "node:os";
import { readFileSync, mkdirSync, appendFileSync, existsSync } from "node:fs";
import { randomBytes, timingSafeEqual, createHash } from "node:crypto";
import { join, dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { runInNewContext } from "node:vm";
import { validMetric, publicStats, publicPage, loginPage, pcLabel, MAJORS, PUBLIC_MINIMUM } from "./analytics-core.mjs";
export { publicStats, PUBLIC_MINIMUM };

const here = dirname(fileURLToPath(import.meta.url));
const DASHBOARD = join(here, "dashboard.html");
const MAX_BODY = 1024 * 1024, MAX_EVENTS = 500;

/** The dashboard.html script (aggregation and rendering), for tests: the same way merge.test.mjs loads it. */
export function loadDashboardScript() {
  const html = readFileSync(DASHBOARD, "utf8");
  const script = html.match(/<script>([\s\S]+)<\/script>/)[1];
  return runInNewContext(script + "\n({ validMetric, mergeMetrics, aggregateMetrics, renderReport, MAJORS });", {});
}


// ---- Same-router (LAN) rules ----
const plainIp = ip => String(ip || "").replace(/^::ffff:/, "");
export function isLoopback(ip) { ip = plainIp(ip); return ip === "::1" || /^127\./.test(ip); }
/** Loopback, private IPv4 (10/8, 172.16/12, 192.168/16), link-local, or IPv6 unique-local: what a home or venue router hands out. */
export function isPrivateAddress(ip) {
  ip = plainIp(ip);
  if (isLoopback(ip) || /^10\./.test(ip) || /^192\.168\./.test(ip) || /^169\.254\./.test(ip)) return true;
  const m = /^172\.(\d+)\./.exec(ip);
  if (m && Number(m[1]) >= 16 && Number(m[1]) <= 31) return true;
  return /^f[cd][0-9a-f]{2}:/i.test(ip) || /^fe80:/i.test(ip);
}
/** Host header: the names this server answers to. Host names other than localhost are refused (DNS rebinding). */
export function hostAllowed(hostHeader, lan) {
  const host = String(hostHeader || "").replace(/:\d+$/, "").replace(/^\[|\]$/g, "");
  if (host === "localhost" || host === "127.0.0.1") return true;
  return lan && /^[0-9.]+$/.test(host) && isPrivateAddress(host);
}
export function lanAddresses() {
  const result = [];
  for (const list of Object.values(networkInterfaces()))
    for (const a of list || []) if (a.family === "IPv4" && !a.internal && isPrivateAddress(a.address)) result.push(a.address);
  return result;
}

const sha = text => createHash("sha256").update(String(text)).digest();
const sameSecret = (a, b) => timingSafeEqual(sha(a), sha(b));


export function startServer({ port = 8790, dataDir, password, log = console.log, lan = false, bindHost, ingestKey, adminFromLan = false, writeStore = (path, text) => appendFileSync(path, text, "utf8") } = {}) {
  // The venue key is required in LAN mode only; on this PC alone the loopback binding is the boundary.
  const venueKey = lan ? (ingestKey || process.env.AION_INGEST_KEY || randomBytes(6).toString("hex")) : null;
  const hits = new Map();   // ip -> { start, count }: a simple per-minute limit for the open (non-admin) routes
  const tooMany = ip => {
    const now = Date.now(), entry = hits.get(ip);
    if (!entry || now - entry.start > 60000) { hits.set(ip, { start: now, count: 1 }); return false; }
    return ++entry.count > 240;
  };
  const dir = resolve(dataDir ?? join(here, "../../Logs/PlayAnalyticsServer"));
  mkdirSync(dir, { recursive: true });
  const store = join(dir, "events.jsonl");
  const adminPassword = password || process.env.AION_ADMIN_PASSWORD || randomBytes(9).toString("base64url");
  const sessions = new Set();
  const events = new Map();            // id -> { pc, event }
  let cachedPublicStats = null;

  // Reload what was already received: restarting the server must not count anything twice.
  if (existsSync(store)) {
    for (const line of readFileSync(store, "utf8").split(/\r?\n/)) {
      if (!line.trim()) continue;
      try {
        const record = JSON.parse(line);
        if (record && validMetric(record.event) && !events.has(record.event.id)) events.set(record.event.id, { pc: pcLabel(record.pc), event: record.event });
      } catch { /* a damaged line from an interrupted write is skipped */ }
    }
  }

  const send = (res, status, body, headers = {}) => {
    const text = typeof body === "string" ? body : JSON.stringify(body);
    res.writeHead(status, { "Content-Type": typeof body === "string" ? "text/html; charset=utf-8" : "application/json; charset=utf-8",
      "Cache-Control": "no-store", "X-Content-Type-Options": "nosniff", "Referrer-Policy": "no-referrer",
      // Low traffic: no kept-alive sockets, so a restart on the same port leaves nothing half-open behind.
      Connection: "close", ...headers });
    res.end(text);
  };
  const sessionOf = req => {
    const match = /(?:^|;\s*)aion_admin=([A-Za-z0-9_-]{20,})/.exec(req.headers.cookie || "");
    return match && sessions.has(match[1]) ? match[1] : null;
  };
  const readBody = req => new Promise((ok, fail) => {
    let size = 0; const chunks = [];
    req.on("data", chunk => { size += chunk.length; if (size > MAX_BODY) { fail(new Error("too large")); req.destroy(); } else chunks.push(chunk); });
    req.on("end", () => ok(Buffer.concat(chunks).toString("utf8")));
    req.on("error", fail);
  });


  const server = createServer(async (req, res) => {
    try {
      // Callers: this PC, or (LAN mode) the same router only. Host names are refused, which blocks DNS rebinding.
      const remote = req.socket.remoteAddress;
      if (!(lan ? isPrivateAddress(remote) : isLoopback(remote))) return send(res, 403, { error: "same network only" });
      if (!hostAllowed(req.headers.host, lan)) return send(res, 421, { error: lan ? "use the IP address" : "local only" });
      const url = new URL(req.url, "http://127.0.0.1");
      const adminRoute = url.pathname === "/" || url.pathname === "/dashboard.html" || url.pathname === "/login" || url.pathname === "/logout" ||
        (url.pathname === "/api/events" && req.method === "GET");
      if (adminRoute && !isLoopback(remote) && !adminFromLan)
        return send(res, 403, "<!doctype html><meta charset=utf-8><p>관리자 페이지는 서버 PC에서만 열 수 있어요. 학생용 통계는 <a href=\"/stats\">/stats</a>에서 볼 수 있어요.</p>");
      if (!adminRoute && !isLoopback(remote) && tooMany(plainIp(remote))) return send(res, 429, { error: "too many requests" });

      if (req.method === "GET" && url.pathname === "/api/health") return send(res, 200, { ok: true, events: events.size });
      // Public, no sign-in: totals only (see publicStats), for students and the game.
      if (req.method === "GET" && url.pathname === "/api/public-stats") {
        if (!cachedPublicStats) cachedPublicStats = publicStats([...events.values()].map(r => r.event), [...MAJORS]);
        return send(res, 200, cachedPublicStats);
      }
      if (req.method === "GET" && url.pathname === "/stats") return send(res, 200, publicPage());

      if (req.method === "POST" && url.pathname === "/api/events") {
        // JSON only: a browser page elsewhere cannot send this without a preflight, which is never answered.
        if (!(req.headers["content-type"] || "").startsWith("application/json")) return send(res, 415, { error: "application/json required" });
        if (venueKey && !sameSecret(req.headers["x-aion-key"] || "", venueKey)) return send(res, 401, { error: "venue key required" });
        let body;
        try { body = JSON.parse(await readBody(req)); } catch { return send(res, 400, { error: "invalid body" }); }
        if (!body || !Array.isArray(body.events) || body.events.length > MAX_EVENTS) return send(res, 400, { error: "events[] (max " + MAX_EVENTS + ") required" });
        const pc = pcLabel(body.pc);
        const result = { added: 0, duplicates: 0, invalid: 0 };
        const lines = [];
        const batchSeen = new Set();
        const accepted = [];
        for (const event of body.events) {
          if (!validMetric(event)) { result.invalid++; continue; }
          if (events.has(event.id) || batchSeen.has(event.id)) { result.duplicates++; continue; }
          batchSeen.add(event.id);
          accepted.push({ id: event.id, record: { pc, event } });
          lines.push(JSON.stringify({ pc, at: new Date().toISOString(), event }));
          result.added++;
        }
        if (lines.length) writeStore(store, "\n" + lines.join("\n") + "\n");
        for (const item of accepted) events.set(item.id, item.record);
        if (accepted.length) cachedPublicStats = null;
        if (result.added) log(`[수집] ${pc}: 추가 ${result.added} · 중복 ${result.duplicates} · 거부 ${result.invalid} (전체 ${events.size}건)`);
        return send(res, 200, result);
      }

      if (req.method === "POST" && url.pathname === "/login") {
        const form = new URLSearchParams(await readBody(req));
        if (!sameSecret(form.get("password") || "", adminPassword)) {
          await new Promise(r => setTimeout(r, 400));   // slows guessing
          return send(res, 401, loginPage("비밀번호가 맞지 않아요."));
        }
        const token = randomBytes(24).toString("base64url");
        sessions.add(token);
        return send(res, 303, "", { Location: "/", "Set-Cookie": `aion_admin=${token}; HttpOnly; SameSite=Strict; Path=/` });
      }
      if (req.method === "POST" && url.pathname === "/logout") {
        const token = sessionOf(req); if (token) sessions.delete(token);
        return send(res, 303, "", { Location: "/login", "Set-Cookie": "aion_admin=; Max-Age=0; Path=/" });
      }
      if (req.method === "GET" && url.pathname === "/login") return send(res, 200, loginPage(""));

      // Everything below needs a signed-in admin: the page and the data alike.
      const signedIn = sessionOf(req) !== null;
      if (req.method === "GET" && url.pathname === "/api/events") {
        if (!signedIn) return send(res, 401, { error: "login required" });
        const pcs = {};
        for (const { pc } of events.values()) pcs[pc] = (pcs[pc] || 0) + 1;
        return send(res, 200, { events: [...events.values()].map(r => r.event), pcs, serverTime: new Date().toISOString() });
      }
      if (req.method === "GET" && (url.pathname === "/" || url.pathname === "/dashboard.html")) {
        if (!signedIn) return send(res, 303, "", { Location: "/login" });
        return send(res, 200, readFileSync(DASHBOARD, "utf8"));
      }
      return send(res, 404, { error: "not found" });
    } catch (error) {
      return send(res, 500, { error: "server error" });
    }
  });

  return new Promise(ok => server.listen(port, bindHost ?? (lan ? "0.0.0.0" : "127.0.0.1"), () => {
    const address = `http://127.0.0.1:${server.address().port}`;
    // Kept-alive connections would hold close() open; drop them so a restart (or a test) finishes promptly.
    ok({ server, address, password: adminPassword, events, venueKey,
      lanUrls: lan ? lanAddresses().map(ip => `http://${ip}:${server.address().port}`) : [],
      close: () => new Promise(done => { server.close(done); server.closeAllConnections(); }) });
  }));
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const arg = name => { const i = process.argv.indexOf(name); return i > 0 ? process.argv[i + 1] : undefined; };
  const lan = process.argv.includes("--lan");
  const { address, password, events, venueKey, lanUrls } = await startServer({ port: Number(arg("--port") ?? 8790), dataDir: arg("--data"),
    lan, adminFromLan: process.argv.includes("--admin-from-lan") });
  console.log(`AI-ON 운영 통계 서버 (${lan ? "같은 공유기 모드" : "이 PC 전용"}): 저장된 기록 ${events.size}건`);
  console.log(`관리자 페이지(이 PC): ${address}/`);
  console.log(process.env.AION_ADMIN_PASSWORD ? "관리자 비밀번호: 환경 변수 AION_ADMIN_PASSWORD" : `이번 실행의 관리자 비밀번호: ${password}`);
  if (lan) {
    if (!lanUrls.length) console.log("공유기 주소(사설 IPv4)를 찾지 못했어요. Wi-Fi·랜선 연결을 확인해 주세요.");
    for (const url of lanUrls) console.log(`게임 설정의 서버 주소: ${url.replace("http://", "")}  ·  학생 휴대폰 통계 페이지: ${url}/stats`);
    console.log(process.env.AION_INGEST_KEY ? "행사 전송 키: 환경 변수 AION_INGEST_KEY" : `이번 실행의 행사 전송 키(게임 설정에 입력): ${venueKey}`);
    console.log("다른 기기가 접속하려면 이 PC 방화벽에서 TCP " + (arg("--port") ?? 8790) + " 인바운드(개인 네트워크)를 허용해야 해요.");
  }
  console.log("끄려면 Ctrl+C");
}
