import { serveVercel } from "../vercel-handler.mjs";

export function POST(request) {
  return serveVercel(request, "/logout");
}
