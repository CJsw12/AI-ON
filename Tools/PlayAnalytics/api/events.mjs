import { serveVercel } from "../vercel-handler.mjs";

export function GET(request) {
  return serveVercel(request, "/api/events");
}

export function POST(request) {
  return serveVercel(request, "/api/events");
}
