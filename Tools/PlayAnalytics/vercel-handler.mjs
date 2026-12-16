import { handleAnalytics } from "./analytics-server.mjs";
import { redisStoreFromEnv } from "./redis-store.mjs";

export function serveVercel(request, path, { env = process.env, store = redisStoreFromEnv(env), now, pageOptions, demoRows } = {}) {
  const method = request.method;
  const needsStore = (path === "/api/events" && (method === "GET" || method === "POST")) ||
    (path === "/api/public-stats" && method === "GET");
  const forcedDemo = method === "GET" && demoRows && new URL(request.url).searchParams.get("demo") === "1";
  if (needsStore && store === null && !forcedDemo) {
    return Response.json({ error: "storage not configured" }, { status: 503, headers: { "Cache-Control": "no-store" } });
  }
  return handleAnalytics(request, env, store, "", now, { prefix: "", path, pageOptions, demoRows });
}
