import { PREFIX, handleAnalytics as handleSharedAnalytics } from "../../Tools/PlayAnalytics/analytics-server.mjs";

export { PREFIX };

export function handleAnalytics(request, env, store, dashboard, now = Date.now()) {
  return handleSharedAnalytics(request, env, store, dashboard, now);
}
