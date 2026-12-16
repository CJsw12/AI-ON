import { serveVercel } from "../vercel-handler.mjs";
import { demoStats } from "../demo-stats.mjs";

export function GET(request) {
  const demoOnly = new URL(request.url).searchParams.get("demo") === "1";
  return serveVercel(request, "/stats", { pageOptions: { demoStats, demoOnly } });
}
