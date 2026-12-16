// Cloudflare 릴레이(prefix "/analytics")와 Vercel(prefix "")에서 공통으로 쓰는 플레이 통계 경로.
// local-admin.mjs와 같은 경로라 게임·학생 페이지·관리자 페이지가 어느 서버에서나 동작한다. 저장소와 대시보드는 호출자가 제공한다.
//   POST <prefix>/api/events        게임이 익명 기록 전송, 헤더 X-AION-Key = ANALYTICS_INGEST_KEY
//   GET  <prefix>/api/public-stats  누구나 보는 합계(ID·PC 이름 없음, 20건 미만 평균 숨김)
//   GET  <prefix>/stats             학생 페이지 "다른 체험자들은?"
//   GET  <prefix>/api/events        전체 기록, 관리자 로그인(ANALYTICS_ADMIN_PASSWORD, HMAC 서명 쿠키 12시간)만
import { validMetric, publicStats, publicPage, loginPage, pcLabel } from "./analytics-core.mjs";

export const PREFIX = "/analytics";
const MAX_BODY = 1024 * 1024, MAX_EVENTS = 500, SESSION_SECONDS = 12 * 3600;
const BASE_HEADERS = { "Cache-Control": "no-store", "X-Content-Type-Options": "nosniff", "Referrer-Policy": "no-referrer" };
const html = (status, body, headers = {}) => new Response(body, { status, headers: { ...BASE_HEADERS, "Content-Type": "text/html; charset=utf-8", ...headers } });
const json = (status, body, headers = {}) => new Response(JSON.stringify(body), { status, headers: { ...BASE_HEADERS, "Content-Type": "application/json; charset=utf-8", ...headers } });
const notModified = etag => new Response(null, { status: 304, headers: { ...BASE_HEADERS, ETag: etag } });
const redirect = (location, headers = {}) => new Response(null, { status: 303, headers: { ...BASE_HEADERS, Location: location, ...headers } });
const storageUnavailable = () => json(503, { error: "storage unavailable" });
const matchesTag = (request, etag) => {
  const expected = etag.replace(/^W\//, "");
  return (request.headers.get("If-None-Match") || "").split(",").some(tag => {
    const candidate = tag.trim();
    return candidate === "*" || candidate.replace(/^W\//, "") === expected;
  });
};
async function currentTag(store, scope) {
  if (typeof store?.version !== "function") return "";
  try {
    const version = await store.version();
    if (version == null) return "";
    // 공개 응답에 전체 건수가 노출되지 않도록 경로별로 구분해 해시한다.
    const bytes = await digest(scope + ":" + version);
    return `W/"${Array.from(bytes, b => b.toString(16).padStart(2, "0")).join("")}"`;
  } catch { return ""; } // 버전을 알 수 없으면 이전처럼 전체 조회한다.
}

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

/** 지정한 경로 접두사 아래의 요청을 처리한다. 접두사 밖의 요청은 null을 반환한다.
 *  store: { add(pc, events) → { added, duplicates }, list() → [{ pc, event }] } */
export async function handleAnalytics(request, env, store, dashboard, now = Date.now(), options = {}) {
  const { prefix = PREFIX, path: overridePath, pageOptions, demoRows } = options;
  const pathname = overridePath ?? new URL(request.url).pathname;
  if (pathname !== prefix && !pathname.startsWith(prefix + "/")) return null;
  const path = pathname.slice(prefix.length);
  if (path === "") return redirect(prefix + "/");   // 페이지의 상대 경로를 위해 끝에 슬래시를 붙인다.
  const cookiePath = prefix || "/";
  const method = request.method;
  const demoRequested = new URL(request.url).searchParams.get("demo") === "1";
  const adminPassword = (env.ANALYTICS_ADMIN_PASSWORD || "").trim();
  const ingestKey = (env.ANALYTICS_INGEST_KEY || "").trim();

  if (method === "GET" && path === "/api/health") return json(200, { ok: true });
  if (method === "GET" && path === "/stats") return html(200, publicPage(pageOptions));
  if (method === "GET" && path === "/api/public-stats") {
    if (await limited(env.ANALYTICS_LIMITER, request)) return json(429, { error: "too many requests" });
    let rows;
    const etag = await currentTag(store, "public");
    if (etag && matchesTag(request, etag)) return notModified(etag);
    try {
      rows = await store.list();
    } catch { return storageUnavailable(); }
    return json(200, publicStats(rows.map(r => r.event)), etag ? { ETag: etag } : {});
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
    let result = { added: 0, duplicates: 0 };
    if (valid.length) {
      try { result = await store.add(pcLabel(body.pc), valid); } catch { return storageUnavailable(); }
    }
    const { added, duplicates } = result;
    return json(200, { added, duplicates, invalid: body.events.length - valid.length });
  }

  if (path === "/login" || path === "/logout" || path === "/" || path === "/dashboard.html" || path === "/api/events") {
    if (!adminPassword) return html(503, "<!doctype html><meta charset=utf-8><p>관리자 비밀번호(ANALYTICS_ADMIN_PASSWORD)가 아직 설정되지 않았어요.</p>");
    if (method === "GET" && path === "/login") return html(200, loginPage("", demoRequested));
    if (method === "POST" && path === "/login") {
      if (await limited(env.ANALYTICS_LOGIN_LIMITER, request)) return html(429, loginPage("잠시 뒤 다시 시도해 주세요.", demoRequested));
      const form = new URLSearchParams((await readText(request)) || "");
      if (!(await sameSecret(form.get("password") || "", adminPassword))) {
        await new Promise(resolve => setTimeout(resolve, 400));
        return html(401, loginPage("비밀번호가 맞지 않아요.", demoRequested));
      }
      const expires = String(Math.floor(now / 1000) + SESSION_SECONDS);
      const cookie = `aion_admin=${expires}.${await sign(expires, adminPassword)}; HttpOnly; Secure; SameSite=Strict; Path=${cookiePath}; Max-Age=${SESSION_SECONDS}`;
      return redirect(prefix + "/" + (demoRequested ? "?demo=1" : ""), { "Set-Cookie": cookie });
    }
    if (method === "POST" && path === "/logout") return redirect(prefix + "/login", { "Set-Cookie": `aion_admin=; Max-Age=0; Path=${cookiePath}; Secure; HttpOnly; SameSite=Strict` });
    const signedIn = await sessionValid(request, adminPassword, now);
    if (method === "GET" && path === "/api/events") {
      if (!signedIn) return json(401, { error: "login required" });
      let rows;
      const forcedDemo = !!demoRows && demoRequested;
      const etag = forcedDemo ? "" : await currentTag(store, "admin");
      if (etag && matchesTag(request, etag)) return notModified(etag);
      try {
        rows = forcedDemo ? [] : await store.list();
      } catch { return storageUnavailable(); }
      const demo = !!demoRows && rows.length === 0;
      if (demo) rows = demoRows(now);
      const pcs = {};
      for (const { pc } of rows) pcs[pc] = (pcs[pc] || 0) + 1;
      return json(200, { events: rows.map(r => r.event), pcs, serverTime: new Date(now).toISOString(), ...(demo ? { demo: true } : {}) }, etag ? { ETag: etag } : {});
    }
    if (method === "GET" && (path === "/" || path === "/dashboard.html")) {
      if (!signedIn) return redirect(prefix + "/login");
      return html(200, dashboard);
    }
  }
  return json(404, { error: "not found" });
}
