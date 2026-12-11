// Online play statistics under /analytics on the AI-ON relay (the same routes as Tools/PlayAnalytics/local-admin.mjs,
// so the game, the student page and the admin page work against either):
//   POST /analytics/api/events        games send anonymous records; header X-AION-Key = secret ANALYTICS_INGEST_KEY
//   GET  /analytics/api/public-stats  totals anyone may see (no IDs; averages hidden below 20 answers)
//   GET  /analytics/stats             the student page "다른 체험자들은?"
//   GET  /analytics/                  the admin page (dashboard.html), after signing in at /analytics/login
//   GET  /analytics/api/events        all records, admin only
// Admin password: secret ANALYTICS_ADMIN_PASSWORD. The session cookie is signed with it (HMAC), lasts 12 hours, and is
// scoped to /analytics. Records live in the AnalyticsRelay Durable Object (SQLite), one row per record ID.
// Validation, totals and pages come from Tools/PlayAnalytics/analytics-core.mjs. This file has no Worker-only imports,
// so it also runs under Node for the tests (the dashboard HTML and the record store are passed in).
import { validMetric, publicStats, publicPage, loginPage, pcLabel } from "../../Tools/PlayAnalytics/analytics-core.mjs";

export const PREFIX = "/analytics";
const MAX_BODY = 1024 * 1024, MAX_EVENTS = 500, SESSION_SECONDS = 12 * 3600;
const BASE_HEADERS = { "Cache-Control": "no-store", "X-Content-Type-Options": "nosniff", "Referrer-Policy": "no-referrer" };
const html = (status, body, headers = {}) => new Response(body, { status, headers: { ...BASE_HEADERS, "Content-Type": "text/html; charset=utf-8", ...headers } });
const json = (status, body) => new Response(JSON.stringify(body), { status, headers: { ...BASE_HEADERS, "Content-Type": "application/json; charset=utf-8" } });
const redirect = (location, headers = {}) => new Response(null, { status: 303, headers: { ...BASE_HEADERS, Location: location, ...headers } });

const encoder = new TextEncoder();
async function digest(text) { return new Uint8Array(await crypto.subtle.digest("SHA-256", encoder.encode(String(text)))); }
/** Constant-time comparison of two secrets (both hashed first, so their lengths do not leak). */
async function sameSecret(a, b) {
  const [x, y] = await Promise.all([digest(a), digest(b)]);
  let diff = 0;
  for (let i = 0; i < x.length; i++) diff |= x[i] ^ y[i];
  return diff === 0;
}
async function sign(text, secret) {
  const key = await crypto.subtle.importKey("raw", encoder.encode("aion-admin|" + secret), { name: "HMAC", hash: "SHA-256" }, false, ["sign"]);
  const mac = new Uint8Array(await crypto.subtle.sign("HMAC", key, encoder.encode(text)));
  return btoa(String.fromCharCode(...mac)).replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/, "");
}
async function sessionValid(request, secret, now) {
  const match = /(?:^|;\s*)aion_admin=(\d{10})\.([A-Za-z0-9_-]{20,})/.exec(request.headers.get("Cookie") || "");
  if (!match || Number(match[1]) < now / 1000) return false;
  return sameSecret(match[2], await sign(match[1], secret));
}
async function limited(binding, request) {
  if (!binding) return false;
  const { success } = await binding.limit({ key: request.headers.get("CF-Connecting-IP") || "unknown" });
  return !success;
}
async function readText(request) {
  const len = Number(request.headers.get("Content-Length"));
  if (Number.isFinite(len) && len > MAX_BODY) return null;
  if (!request.body) {
    const text = await request.text();
    return encoder.encode(text).byteLength > MAX_BODY ? null : text;
  }
  const reader = request.body.getReader();
  const decoder = new TextDecoder();
  let total = 0;
  let text = "";
  try {
    while (true) {
      const { done, value } = await reader.read();
      if (done) break;
      total += value.byteLength;
      if (total > MAX_BODY) {
        await reader.cancel().catch(() => {});
        return null;
      }
      text += decoder.decode(value, { stream: true });
    }
    text += decoder.decode();
    return text;
  } finally {
    reader.releaseLock();
  }
}

/** Handles a request under /analytics, or returns null for any other path.
 *  store: { add(pc, events) → { added, duplicates }, list() → [{ pc, event }] }   dashboard: the dashboard.html text */
export async function handleAnalytics(request, env, store, dashboard, now = Date.now()) {
  const url = new URL(request.url);
  if (url.pathname !== PREFIX && !url.pathname.startsWith(PREFIX + "/")) return null;
  const path = url.pathname.slice(PREFIX.length) || "";
  if (path === "") return redirect(PREFIX + "/");   // relative links in the pages need the trailing slash
  const method = request.method;
  const adminPassword = (env.ANALYTICS_ADMIN_PASSWORD || "").trim();
  const ingestKey = (env.ANALYTICS_INGEST_KEY || "").trim();

  if (method === "GET" && path === "/api/health") return json(200, { ok: true });
  if (method === "GET" && path === "/stats") return html(200, publicPage());
  if (method === "GET" && path === "/api/public-stats") {
    if (await limited(env.ANALYTICS_LIMITER, request)) return json(429, { error: "too many requests" });
    return json(200, publicStats((await store.list()).map(r => r.event)));
  }

  if (method === "POST" && path === "/api/events") {
    if (!ingestKey) return json(503, { error: "collector not configured" });
    // JSON only: a page on another site cannot send this without a preflight, which is never answered.
    if (!(request.headers.get("Content-Type") || "").startsWith("application/json")) return json(415, { error: "application/json required" });
    if (!(await sameSecret(request.headers.get("X-AION-Key") || "", ingestKey))) return json(401, { error: "venue key required" });
    if (await limited(env.ANALYTICS_LIMITER, request)) return json(429, { error: "too many requests" });
    let body;
    try { body = JSON.parse(await readText(request)); } catch { return json(400, { error: "invalid body" }); }
    if (!body || !Array.isArray(body.events) || body.events.length > MAX_EVENTS) return json(400, { error: "events[] (max " + MAX_EVENTS + ") required" });
    const valid = body.events.filter(validMetric);
    const { added, duplicates } = valid.length ? await store.add(pcLabel(body.pc), valid) : { added: 0, duplicates: 0 };
    return json(200, { added, duplicates, invalid: body.events.length - valid.length });
  }

  if (path === "/login" || path === "/logout" || path === "/" || path === "/dashboard.html" || path === "/api/events") {
    if (!adminPassword) return html(503, "<!doctype html><meta charset=utf-8><p>관리자 비밀번호(ANALYTICS_ADMIN_PASSWORD)가 아직 설정되지 않았어요.</p>");
    if (method === "GET" && path === "/login") return html(200, loginPage(""));
    if (method === "POST" && path === "/login") {
      if (await limited(env.ANALYTICS_LOGIN_LIMITER, request)) return html(429, loginPage("잠시 뒤 다시 시도해 주세요."));
      const form = new URLSearchParams((await readText(request)) || "");
      if (!(await sameSecret(form.get("password") || "", adminPassword))) return html(401, loginPage("비밀번호가 맞지 않아요."));
      const expires = String(Math.floor(now / 1000) + SESSION_SECONDS);
      const cookie = `aion_admin=${expires}.${await sign(expires, adminPassword)}; HttpOnly; Secure; SameSite=Strict; Path=${PREFIX}; Max-Age=${SESSION_SECONDS}`;
      return redirect(PREFIX + "/", { "Set-Cookie": cookie });
    }
    if (method === "POST" && path === "/logout") return redirect(PREFIX + "/login", { "Set-Cookie": `aion_admin=; Max-Age=0; Path=${PREFIX}; Secure; HttpOnly; SameSite=Strict` });
    const signedIn = await sessionValid(request, adminPassword, now);
    if (method === "GET" && path === "/api/events") {
      if (!signedIn) return json(401, { error: "login required" });
      const rows = await store.list(), pcs = {};
      for (const { pc } of rows) pcs[pc] = (pcs[pc] || 0) + 1;
      return json(200, { events: rows.map(r => r.event), pcs, serverTime: new Date(now).toISOString() });
    }
    if (method === "GET" && (path === "/" || path === "/dashboard.html")) {
      if (!signedIn) return redirect(PREFIX + "/login");
      return html(200, dashboard);
    }
  }
  return json(404, { error: "not found" });
}
