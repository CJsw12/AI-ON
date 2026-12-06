import { dashboard } from "./analytics-dashboard.mjs";

const DAY = 86400000;
const MAX_PAYLOAD = 20000;
const MAX_EVENTS = 24;
const MODES = new Set(["story", "taste", "practice"]);
const OUTCOMES = {
  play: new Set(["start", "resume", "complete", "abandon"]),
  chapter: new Set(["reached"]),
  game: new Set(["start", "success", "partial", "failed", "completed", "skip", "abandon"]),
  quiz: new Set(["right", "retryRight", "wrong", "retryWrong"]),
  round: new Set(["right", "wrong", "near"]),
  engagement: new Set(["open", "complete", "positive", "neutral", "negative"]),
  score: new Set(["record"]),
  heart: new Set(["summary"])
};
const EVENT_KEYS = new Set(["id", "day", "kind", "major", "mode", "item", "outcome", "seconds", "count", "value"]);
const HEADERS = {
  "Cache-Control": "no-store",
  "X-Content-Type-Options": "nosniff",
  "Referrer-Policy": "no-referrer"
};

export function todayKst(now = Date.now()) {
  return new Date(now + 9 * 3600000).toISOString().slice(0, 10);
}
function daysAgo(days) { return todayKst(Date.now() - days * DAY); }
function integer(value, min, max) { return Number.isInteger(value) && value >= min && value <= max; }

function validEvent(e) {
  if (!e || typeof e !== "object" || Object.keys(e).some(key => !EVENT_KEYS.has(key))) return false;
  if (!/^[a-f0-9]{32}$/.test(e.id) || !/^\d{4}-\d{2}-\d{2}$/.test(e.day) ||
      e.day < daysAgo(7) || e.day > todayKst()) return false;
  if (!Object.hasOwn(OUTCOMES, e.kind) || !OUTCOMES[e.kind].has(e.outcome) ||
      !integer(e.major, -1, 15) || typeof e.item !== "string" || e.item.length > 72 ||
      !integer(e.seconds, 0, 14400) || !integer(e.count, 0, 3600) || !integer(e.value, 0, 1080000))
    return false;
  if (e.kind === "heart") {
    return e.mode === "all" && e.major === -1 && e.item === "" && e.seconds === 0 &&
      e.count >= 5 && e.value >= 30 * e.count && e.value <= 230 * e.count;
  }
  if (!MODES.has(e.mode) || /[\u0000-\u001f\u007f]/.test(e.item)) return false;
  if (e.kind === "score") return e.seconds === 0 && e.count === 0 && e.value <= 1000 && e.item.length > 0;
  if (e.value !== 0) return false;
  return e.kind === "round" ? e.count > 0 && e.count <= 100 : e.count === 0;
}

function json(body, status = 200) { return Response.json(body, { status, headers: HEADERS }); }

async function limited(binding, request) {
  if (!binding) return false;
  const key = request.headers.get("CF-Connecting-IP") || "unknown";
  return !(await binding.limit({ key })).success;
}

async function authorized(request, env) {
  const header = request.headers.get("Authorization") || "";
  if (!header.startsWith("Basic ") || header.length > 512) return false;
  let supplied;
  try { supplied = Uint8Array.from(atob(header.slice(6)), c => c.charCodeAt(0)); } catch { return false; }
  const expected = new TextEncoder().encode(env.ANALYTICS_ADMIN_USER + ":" + env.ANALYTICS_ADMIN_PASSWORD);
  const [actual, wanted] = await Promise.all([
    crypto.subtle.digest("SHA-256", supplied), crypto.subtle.digest("SHA-256", expected)
  ]);
  const a = new Uint8Array(actual), b = new Uint8Array(wanted);
  let mismatch = 0;
  for (let i = 0; i < a.length; i++) mismatch |= a[i] ^ b[i];
  return mismatch === 0;
}

async function readBody(request) {
  if (!request.body || Number(request.headers.get("Content-Length")) > MAX_PAYLOAD) return null;
  const reader = request.body.getReader();
  const decoder = new TextDecoder();
  let length = 0, text = "";
  while (true) {
    const { value, done } = await reader.read();
    if (done) break;
    length += value.byteLength;
    if (length > MAX_PAYLOAD) { await reader.cancel(); return null; }
    text += decoder.decode(value, { stream: true });
  }
  return text + decoder.decode();
}

function filters(url) {
  const days = Number(url.searchParams.get("days"));
  const rawMajor = url.searchParams.get("major");
  const major = rawMajor === null || rawMajor === "" ? NaN : Number(rawMajor);
  const mode = url.searchParams.get("mode");
  return { days: [7, 30, 90].includes(days) ? days : 30,
    major: integer(major, 0, 15) ? major : -1, mode: MODES.has(mode) ? mode : "" };
}

export async function handleAnalytics(request, env, client) {
  const url = new URL(request.url);
  if (!env.ANALYTICS) return json({ error: "Analytics unavailable" }, 503);
  if (url.pathname === "/analytics/events") {
    if (request.method !== "POST") return json({ error: "POST required" }, 405);
    if (request.headers.get("X-AION-Client") !== client) return json({ error: "Unknown client" }, 403);
    if (await limited(env.ANALYTICS_UPLOAD_LIMITER, request)) return json({ error: "Try later" }, 429);
    if (!(request.headers.get("Content-Type") || "").startsWith("application/json"))
      return json({ error: "JSON required" }, 415);
    const text = await readBody(request);
    if (text === null) return json({ error: "Invalid body size" }, 413);
    let body;
    try { body = JSON.parse(text); } catch { return json({ error: "Invalid JSON" }, 400); }
    if (!Array.isArray(body?.events) || body.events.length < 1 || body.events.length > MAX_EVENTS)
      return json({ error: "Invalid event batch" }, 400);
    const accepted = body.events.filter(validEvent);
    if (accepted.length) {
      const sink = env.ANALYTICS.get(env.ANALYTICS.idFromName("play"));
      const saved = await sink.fetch(new Request("https://analytics.internal/events", {
        method: "POST", body: JSON.stringify(accepted)
      }));
      if (!saved.ok) return json({ error: "Could not save statistics" }, 503);
    }
    return json({ accepted: accepted.length, rejected: body.events.length - accepted.length });
  }

  if (request.method !== "GET") return json({ error: "GET required" }, 405);
  if (!env.ANALYTICS_ADMIN_USER || (env.ANALYTICS_ADMIN_PASSWORD || "").length < 16)
    return json({ error: "Admin access is not configured" }, 503);
  if (!(await authorized(request, env))) {
    if (await limited(env.ANALYTICS_LOGIN_LIMITER, request)) return json({ error: "Try later" }, 429);
    return new Response("관리자 로그인이 필요합니다.", {
      status: 401, headers: { ...HEADERS, "WWW-Authenticate": 'Basic realm="AI-ON Analytics", charset="UTF-8"' }
    });
  }
  const selected = filters(url);
  const sink = env.ANALYTICS.get(env.ANALYTICS.idFromName("play"));
  const query = new URLSearchParams(selected).toString();
  const data = await sink.fetch(new Request("https://analytics.internal/stats?" + query));
  if (!data.ok) return json({ error: "Could not read statistics" }, 503);
  return new Response(dashboard(await data.json(), selected), {
    headers: { ...HEADERS, "Content-Type": "text/html; charset=utf-8",
      "Content-Security-Policy": "default-src 'none'; style-src 'unsafe-inline'; form-action 'self'; base-uri 'none'; frame-ancestors 'none'" }
  });
}

export class AnalyticsStore {
  constructor(ctx) {
    this.storage = ctx.storage;
    this.sql = ctx.storage.sql;
    this.sql.exec("CREATE TABLE IF NOT EXISTS receipts (id TEXT PRIMARY KEY, day TEXT NOT NULL)");
    this.sql.exec("CREATE INDEX IF NOT EXISTS receipts_day ON receipts(day)");
    this.sql.exec("CREATE TABLE IF NOT EXISTS totals (" +
      "day TEXT NOT NULL, major INTEGER NOT NULL, mode TEXT NOT NULL, kind TEXT NOT NULL, item TEXT NOT NULL, outcome TEXT NOT NULL," +
      "n INTEGER NOT NULL, seconds INTEGER NOT NULL, samples INTEGER NOT NULL, value INTEGER NOT NULL," +
      "PRIMARY KEY (day, major, mode, kind, item, outcome))");
  }

  write(events) {
    const today = todayKst();
    this.storage.transactionSync(() => {
      if (this.lastCleanup !== today) {
        this.sql.exec("DELETE FROM receipts WHERE day < ?", daysAgo(7));
        this.sql.exec("DELETE FROM totals WHERE day < ?", daysAgo(365));
      }
      for (const e of events) {
        const unique = Array.from(this.sql.exec("INSERT OR IGNORE INTO receipts VALUES (?, ?) RETURNING id", e.id, e.day));
        if (!unique.length) continue;
        this.sql.exec("INSERT INTO totals VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?)" +
          " ON CONFLICT DO UPDATE SET n = n + excluded.n, seconds = seconds + excluded.seconds," +
          " samples = samples + excluded.samples, value = value + excluded.value",
          e.day, e.major, e.mode, e.kind, e.item, e.outcome, e.kind === "round" ? e.count : 1,
          e.seconds, e.kind === "heart" ? e.count : 0, e.value);
      }
    });
    this.lastCleanup = today;
  }

  read({ days, major, mode }) {
    const since = daysAgo(days - 1);
    const rows = Array.from(this.sql.exec(
      "SELECT major, mode, kind, item, outcome, SUM(n) AS n, SUM(seconds) AS seconds, SUM(value) AS value FROM totals" +
      " WHERE day >= ? AND kind <> 'heart' AND (? < 0 OR major = ?) AND (? = '' OR mode = ?)" +
      " GROUP BY major, mode, kind, item, outcome ORDER BY n DESC", since, major, major, mode, mode));
    const trend = Array.from(this.sql.exec(
      "SELECT day, SUM(n) AS n FROM totals WHERE day >= ? AND kind = 'play' AND outcome = 'start'" +
      " AND (? < 0 OR major = ?) AND (? = '' OR mode = ?) GROUP BY day ORDER BY day",
      since, major, major, mode, mode));
    const [heart] = Array.from(this.sql.exec(
      "SELECT COALESCE(SUM(n), 0) AS sessions, COALESCE(SUM(samples), 0) AS samples," +
      " COALESCE(SUM(value), 0) AS value FROM totals WHERE day >= ? AND kind = 'heart'", since));
    return { rows, trend, heart, since, today: todayKst() };
  }

  async fetch(request) {
    const url = new URL(request.url);
    if (request.method === "POST" && url.pathname === "/events") {
      this.write(await request.json());
      return json({ ok: true });
    }
    if (request.method === "GET" && url.pathname === "/stats") return json(this.read(filters(url)));
    return json({ error: "Not found" }, 404);
  }
}