import { serveVercel } from "../vercel-handler.mjs";
import { demoRows } from "../demo-stats.mjs";

export function GET(request) {
  return serveVercel(request, "/api/events", { demoRows });
}

export function POST(request) {
  return serveVercel(request, "/api/events");
}
