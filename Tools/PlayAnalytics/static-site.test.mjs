import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { copyFileSync, cpSync, mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";
import { test } from "node:test";
import { setImmediate } from "node:timers/promises";
import { fileURLToPath } from "node:url";
import { runInNewContext } from "node:vm";
import { publicPage, publicStats } from "./analytics-core.mjs";

const projectDir = dirname(fileURLToPath(import.meta.url));
const dashboard = readFileSync(join(projectDir, "dashboard.html"));
const connecting = "수집 서버에 연결하는 중이에요.";
const importNotice = "기록 파일을 선택하면 통계가 표시됩니다.";

test("Vercel 학생 페이지는 빈 집계에 시연 표시를 붙이고 새 실제 집계가 오면 전환한다", async () => {
  const { GET } = await import("./api/stats.mjs");
  const url = "https://example.test/stats";
  const actual = publicStats([{ major: 0, kind: "play", mode: "taste", outcome: "start" }]);
  for (const demoOnly of [false, true]) {
    const page = await (await GET(new Request(url + (demoOnly ? "?demo=1" : "")))).text();
    const elements = {};
    let poll, reads = 0;
    runInNewContext(page.match(/<script>([\s\S]*?)<\/script>/)[1], {
      document: { querySelector: key => elements[key] ??= {} },
      setInterval(fn) { poll = fn; },
      async fetch() { return Response.json(++reads === 1 ? publicStats([]) : actual); }
    });
    await setImmediate();
    assert.match(elements["#sum"].textContent, /시연용 예시 데이터.*107회/);
    if (demoOnly) {
      assert.equal(reads, 0);
    } else {
      await poll();
      assert.match(elements["#sum"].textContent, /지금까지 학과 체험 1회/);
    }
  }
});

test("공개 통계는 변경이 없으면 다시 그리지 않고 오류 후에는 새 응답을 받는다", async () => {
  const tags = [], elements = {};
  let release, poll, draws = 0;
  elements["#list"] = { set innerHTML(value) { draws++; } };
  runInNewContext(publicPage().match(/<script>([\s\S]*?)<\/script>/)[1], {
    document: { querySelector: key => elements[key] ??= {} },
    setInterval(fn) { poll = fn; },
    async fetch(url, { headers }) {
      tags.push(headers["If-None-Match"] || "");
      if (tags.length === 1) await new Promise(resolve => { release = resolve; });
      if (tags.length === 2) return new Response(null, { status: 304 });
      if (tags.length === 3) throw new Error("offline");
      if (tags.length === 4) return new Response("{", { headers: { ETag: '"bad"' } });
      return Response.json(publicStats([]), { headers: { ETag: 'W/"demo"' } });
    }
  });
  await poll();
  assert.equal(tags.length, 1);
  release();
  await setImmediate();
  const summary = elements["#sum"].textContent;
  await poll();
  assert.equal(draws, 1);
  await poll();
  assert.notEqual(elements["#sum"].textContent, summary);
  await poll();
  await poll();
  assert.deepEqual(tags, ["", 'W/"demo"', 'W/"demo"', "", ""]);
  assert.equal(draws, 2);
  assert.equal(elements["#sum"].textContent, summary);
});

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
  const requestOptions = [];
  const reportElement = { value: "" };
  const reportWrites = [];
  Object.defineProperty(reportElement, "innerHTML", {
    get() { return reportElement.value; },
    set(value) { reportElement.value = value; reportWrites.push(value); }
  });
  elements["#report"] = reportElement;
  runInNewContext(scripts[0][1], {
    location,
    document: { querySelector: selector => elements[selector] },
    fetch(url, options) {
      requests.push(url);
      requestOptions.push(options);
      return fetchEvents(url, options);
    },
    setInterval(callback, delay) {
      const id = Symbol();
      intervals.set(id, { callback, delay });
      return id;
    },
    clearInterval: id => intervals.delete(id),
  });
  await setImmediate();
  return { elements, intervals, location, requests, requestOptions, reportWrites };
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

test("304 관리자 폴링은 If-None-Match를 보내고 보고서를 다시 그리지 않는다", async () => {
  const responses = [
    new Response(JSON.stringify({ events: [], pcs: {}, serverTime: "2026-12-11T00:00:00.000Z" }),
      { headers: { ETag: '"revision-1"' } }),
    new Response(null, { status: 304, headers: { ETag: '"revision-1"' } })
  ];
  const page = await loadDashboard(async () => responses.shift());
  const renderCount = page.reportWrites.length;
  await [...page.intervals.values()][0].callback();
  await setImmediate();
  assert.equal(page.requestOptions[1].headers?.["If-None-Match"], '"revision-1"');
  assert.equal(page.reportWrites.length, renderCount);
  assert.doesNotMatch(page.elements["#live"].textContent, /연결할 수 없어요/);
});

test("실패 뒤에는 검증자를 비우고 다음 폴링을 전체 응답으로 복구한다", async () => {
  const responses = [
    new Response(JSON.stringify({ events: [], pcs: {}, serverTime: "2026-12-11T00:00:00.000Z" }), { headers: { ETag: 'W/"revision-1"' } }),
    new Response(null, { status: 503 }),
    new Response(JSON.stringify({ events: [], pcs: {}, serverTime: "2026-12-11T00:00:05.000Z" }), { headers: { ETag: 'W/"revision-1"' } })
  ];
  const page = await loadDashboard(async () => responses.shift());
  const poll = [...page.intervals.values()][0].callback;
  await poll();
  await poll();
  assert.equal(page.requestOptions[2].headers?.["If-None-Match"], undefined);
  assert.doesNotMatch(page.elements["#live"].textContent, /연결할 수 없어요/);
});

test("진행 중인 관리자 요청이 끝나기 전에는 다음 폴링을 겹치지 않는다", async () => {
  let calls = 0, finish;
  const page = await loadDashboard(() => {
    calls++;
    if (calls === 1) return Promise.resolve(new Response(JSON.stringify({ events: [], pcs: {}, serverTime: "2026-12-11T00:00:00.000Z" }),
      { headers: { ETag: 'W/"revision-1"' } }));
    return new Promise(resolve => { finish = resolve; });
  });
  const poll = [...page.intervals.values()][0].callback;
  const pending = poll();
  const overlap = poll();
  assert.equal(calls, 2);
  finish(new Response(JSON.stringify({ events: [], pcs: {}, serverTime: "2026-12-11T00:00:05.000Z" }),
    { headers: { ETag: 'W/"revision-1"' } }));
  await Promise.all([pending, overlap]);
});
