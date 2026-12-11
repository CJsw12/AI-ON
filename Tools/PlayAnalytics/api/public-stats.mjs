import { serveVercel } from "../vercel-handler.mjs";

export function GET(request) {
  return serveVercel(request, "/api/public-stats");
}
