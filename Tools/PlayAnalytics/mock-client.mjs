// Mock exhibition PC for the local admin prototype: makes simulated play events (source "simulation") the way the
// game does, keeps them in its own local file first, then sends whatever the server has not acknowledged yet.
// If the server is down the events stay local and go out on the next run with the same IDs.
//
//   node Tools/PlayAnalytics/mock-client.mjs --pc A --count 3            3 new 컴퓨터공학과 starts, then send
//   node Tools/PlayAnalytics/mock-client.mjs --pc A --count 0            send only what is still waiting
//   node Tools/PlayAnalytics/mock-client.mjs --pc A --count 0 --resend   send everything again (duplicate check)
//   options: --major 0 (department index)  --mode taste|story|practice  --port 8790  --data <dir>
//            --host 192.168.0.10 --key <행사 전송 키>   (a server started with --lan)
import { readFileSync, writeFileSync, mkdirSync, existsSync } from "node:fs";
import { randomBytes } from "node:crypto";
import { join, dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const here = dirname(fileURLToPath(import.meta.url));
const kstDay = () => new Date(Date.now() + 9 * 3600000).toISOString().slice(0, 10);

export async function runMockClient({ pc, count = 0, major = 0, mode = "taste", port = 8790, resend = false, dataDir, host = "127.0.0.1", key } = {}) {
  if (!/^[A-Za-z0-9_-]{1,24}$/.test(pc || "")) throw new Error("--pc <A|B|...> required");
  const dir = resolve(dataDir ?? join(here, "../../Logs/PlayAnalyticsServer"));
  mkdirSync(dir, { recursive: true });
  const file = join(dir, `mock-${pc}.json`);
  const state = existsSync(file) ? JSON.parse(readFileSync(file, "utf8")) : { events: [], sent: [] };

  for (let i = 0; i < count; i++)
    state.events.push({ id: randomBytes(16).toString("hex"), day: kstDay(), kind: "play", major, mode, item: "",
      outcome: "start", seconds: 0, count: 0, value: 0, source: "simulation" });
  writeFileSync(file, JSON.stringify(state, null, 1));   // stored locally before any network attempt

  const sent = new Set(state.sent);
  const outbox = resend ? state.events : state.events.filter(e => !sent.has(e.id));
  if (!outbox.length) return { pc, stored: state.events.length, waiting: 0, result: null };
  try {
    const headers = { "Content-Type": "application/json" };
    if (key) headers["X-AION-Key"] = key;          // venue key, required by a server in --lan mode
    const response = await fetch(`http://${host}:${port}/api/events`, {
      method: "POST", headers, body: JSON.stringify({ pc, events: outbox }),
      signal: AbortSignal.timeout(4000),
    });
    if (!response.ok) throw new Error("HTTP " + response.status);
    const result = await response.json();
    for (const e of outbox) sent.add(e.id);
    state.sent = [...sent];
    writeFileSync(file, JSON.stringify(state, null, 1));
    return { pc, stored: state.events.length, waiting: 0, result };
  } catch (error) {
    return { pc, stored: state.events.length, waiting: outbox.length, result: null, error: String(error.message || error) };
  }
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const arg = (name, fallback) => { const i = process.argv.indexOf(name); return i > 0 ? process.argv[i + 1] : fallback; };
  const r = await runMockClient({ pc: arg("--pc"), count: Number(arg("--count", "3")), major: Number(arg("--major", "0")),
    mode: arg("--mode", "taste"), port: Number(arg("--port", "8790")), resend: process.argv.includes("--resend"), dataDir: arg("--data"),
    host: arg("--host", "127.0.0.1"), key: arg("--key") });
  if (r.result) console.log(`PC ${r.pc}: 전송 완료 · 추가 ${r.result.added} · 중복 ${r.result.duplicates} · 거부 ${r.result.invalid} (로컬 보관 ${r.stored}건)`);
  else if (r.waiting) console.log(`PC ${r.pc}: 서버에 연결하지 못해 ${r.waiting}건을 로컬에 보관했어요 (${r.error}). 서버를 켠 뒤 --count 0으로 다시 실행하세요.`);
  else console.log(`PC ${r.pc}: 보낼 기록이 없어요 (로컬 보관 ${r.stored}건).`);
}
