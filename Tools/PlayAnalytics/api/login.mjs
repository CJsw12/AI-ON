import { serveVercel } from "../vercel-handler.mjs";

export function GET(request) {
  return serveVercel(request, "/login");
}

export function POST(request) {
  return serveVercel(request, "/login");
}
