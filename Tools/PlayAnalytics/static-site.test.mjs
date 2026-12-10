import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { copyFileSync, cpSync, mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";
import { test } from "node:test";
import { setImmediate } from "node:timers/promises";
import { fileURLToPath } from "node:url";
import { runInNewContext } from "node:vm";

const projectDir = dirname(fileURLToPath(import.meta.url));
const dashboard = readFileSync(join(projectDir, "dashboard.html"));
const connecting = "수집 서버에 연결하는 중이에요.";
const importNotice = "기록 파일을 선택하면 통계가 표시됩니다.";

test("Vercel 빌드 결과에는 대시보드 원본과 같은 index.html만 들어간다", t => {
  const config = JSON.parse(readFileSync(join(projectDir, "vercel.json"), "utf8"));
  const dir = mkdtempSync(join(tmpdir(), "aion-static-"));
  t.after(() => rmSync(dir, { recursive: true, force: true }));
  cpSync(projectDir, dir, {
    recursive: true,
    filter: source => source !== join(projectDir, "dist"),
  });

  const build = spawnSync("sh", ["-c", config.buildCommand], { cwd: dir, encoding: "utf8" });
  if (process.platform === "win32" && build.error?.code === "ENOENT") {
    const command = /^mkdir -p ([\w-]+) && cp ([\w-]+\.html) ([\w-]+\/[\w-]+\.html)$/.exec(config.buildCommand);
    assert.ok(command, "sh 없이 실행할 수 있는 mkdir 및 cp 명령이어야 한다");
    const [, outputDir, source, destination] = command;
    mkdirSync(join(dir, outputDir), { recursive: true });
    copyFileSync(join(dir, source), join(dir, destination));
    t.diagnostic("Windows에서 sh를 찾지 못해 mkdir과 cp 인수를 Node 파일 API로 실행했다.");
  } else {
    assert.ifError(build.error);
    assert.equal(build.status, 0, build.stderr);
    t.diagnostic("sh로 Vercel 빌드 명령을 실행했다.");
  }

  const outputDir = join(dir, config.outputDirectory);
  assert.deepEqual(readdirSync(outputDir), ["index.html"]);
  assert.deepEqual(readFileSync(join(outputDir, "index.html")), dashboard);
});

async function loadDashboard(fetchEvents) {
  const scripts = [...dashboard.toString("utf8").matchAll(/<script>([\s\S]*?)<\/script>/g)];
  assert.equal(scripts.length, 1);
  const elements = Object.fromEntries(
    ["files", "notice", "filters", "range", "report", "simulation", "clear", "live", "livebox"]
      .map(id => ["#" + id, { addEventListener() {} }]),
  );
  elements["#filters"].elements = { days: { value: "0" }, major: { value: "-1" }, mode: { value: "" } };
  elements["#livebox"].hidden = true;
  elements["#live"].textContent = connecting;
  elements["#notice"].textContent = importNotice;
  const location = { protocol: "https:", href: "https://example.test/" };
  const intervals = new Map();
  const requests = [];
  runInNewContext(scripts[0][1], {
    location,
    document: { querySelector: selector => elements[selector] },
    fetch(url) {
      requests.push(url);
      return fetchEvents();
    },
    setInterval(callback, delay) {
      const id = Symbol();
      intervals.set(id, { callback, delay });
      return id;
    },
    clearInterval: id => intervals.delete(id),
  });
  await setImmediate();
  return { elements, intervals, location, requests };
}

test("404 응답은 라이브 영역을 숨기고 폴링을 중단하며 파일 선택 안내를 표시한다", async () => {
  const { elements, intervals, location, requests } = await loadDashboard(async () => new Response(null, { status: 404 }));
  assert.deepEqual(requests, ["api/events"]);
  assert.equal(elements["#livebox"].hidden, true);
  assert.equal(intervals.size, 0);
  assert.equal(elements["#range"].textContent, "각 PC의 기록 파일을 선택해 집계하세요.");
  assert.equal(elements["#notice"].textContent, importNotice);
  assert.doesNotMatch(elements["#live"].textContent, /수집 서버에 연결할 수 없어요/);
  assert.equal(location.href, "https://example.test/");
});

test("401 응답은 로그인으로 이동한다", async () => {
  const { location } = await loadDashboard(async () => new Response(null, { status: 401 }));
  assert.equal(location.href, "login");
});

test("다른 HTTP 오류와 네트워크 오류는 오류를 표시하고 폴링을 유지한다", async () => {
  const serviceUnavailable = async () => new Response(null, { status: 503 });
  const networkError = async () => { throw new TypeError("network error"); };
  for (const fetchEvents of [serviceUnavailable, networkError]) {
    const { elements, intervals } = await loadDashboard(fetchEvents);
    assert.equal(elements["#livebox"].hidden, false);
    assert.match(elements["#live"].textContent, /수집 서버에 연결할 수 없어요/);
    assert.deepEqual([...intervals.values()].map(timer => timer.delay), [5000]);
  }
});
