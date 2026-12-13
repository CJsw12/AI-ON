import assert from "node:assert/strict";
import { test } from "node:test";
import { createRedisStore, redisStoreFromEnv } from "./redis-store.mjs";

const url = "https://redis.example.test";
const token = "fake-redis-credential";

test("HSETNX 파이프라인은 새 ID만 추가하고 변경 버전을 올린다", async () => {
  const events = [{ id: "event-1" }, { id: "event-1" }, { id: "event-2" }];
  const rows = new Map();
  let revision = null;
  let calls = 0;
  const store = createRedisStore({ url: url + "/", token, fetch: async (requestUrl, init) => {
    calls++;
    assert.equal(init.method, "POST");
    const headers = new Headers(init.headers);
    assert.equal(headers.get("Authorization"), "Bearer " + token);
    assert.equal(headers.get("Content-Type"), "application/json");
    const commands = JSON.parse(init.body);
    if (commands[0] === "SET") {
      assert.equal(requestUrl, url);
      assert.equal(commands[1], "aion:analytics:events:revision");
      if (commands[3] === "NX" && revision !== null) return Response.json({ result: null });
      revision = commands[2];
      return Response.json({ result: "OK" });
    }
    assert.equal(requestUrl, url + "/pipeline");
    if (commands[0][0] === "HSETNX") {
      assert.deepEqual(commands.map(command => command.slice(0, 3)), [
        ["HSETNX", "aion:analytics:events", "event-1"],
        ["HSETNX", "aion:analytics:events", "event-1"],
        ["HSETNX", "aion:analytics:events", "event-2"]
      ]);
      const replies = [];
      for (const [i, command] of commands.entries()) {
        const row = JSON.parse(command[3]);
        assert.equal(row.at, new Date(row.at).toISOString());
        assert.deepEqual(row, { pc: "demo-pc", at: row.at, event: events[i] });
        const added = rows.has(command[2]) ? 0 : 1;
        if (added) rows.set(command[2], row);
        replies.push({ result: added });
      }
      return Response.json(replies);
    }
    assert.deepEqual(commands, [["HLEN", "aion:analytics:events"], ["GET", "aion:analytics:events:revision"]]);
    return Response.json([{ result: rows.size }, { result: revision }]);
  } });
  assert.deepEqual(await store.add("demo-pc", events), { added: 2, duplicates: 1 });
  const before = calls;
  const version = await store.version();
  assert.equal(calls - before, 1);
  assert.ok(version);
  assert.deepEqual(await store.add("demo-pc", events), { added: 0, duplicates: 3 });
  assert.equal(await store.version(), version);
  rows.clear();
  await store.add("demo-pc", events);
  assert.notEqual(await store.version(), version);
  rows.clear(); revision = null;
  rows.set("event-3", { pc: "demo-pc", event: { id: "event-3" } });
  rows.set("event-4", { pc: "demo-pc", event: { id: "event-4" } });
  const resetVersion = await store.version();
  assert.ok(resetVersion);
  assert.notEqual(resetVersion, version);
  assert.equal(await store.version(), resetVersion);
  rows.set("older-client", {});
  assert.notEqual(await store.version(), resetVersion);
});

test("버전 키 생성 경합은 캐시를 건너뛰고 버전 쓰기 오류는 기록 저장을 취소하지 않는다", async () => {
  let count = 0;
  let revision = null;
  const store = createRedisStore({ url, token, fetch: async (_, init) => {
    const commands = JSON.parse(init.body);
    if (commands[0][0] === "HLEN") return Response.json([{ result: count }, { result: revision }]);
    if (commands[0][0] === "HSETNX") {
      count++;
      return Response.json([{ result: 1 }]);
    }
    if (commands[3] === "NX") {
      revision = "4f696fe0-c605-4ee8-95d6-a92f2582d207";
      return Response.json({ result: null });
    }
    return new Response("", { status: 503 });
  } });
  assert.equal(await store.version(), null);
  const before = await store.version();
  assert.deepEqual(await store.add("pc", [{ id: "fresh" }]), { added: 1, duplicates: 0 });
  assert.notEqual(await store.version(), before);
});

test("HVALS 응답에서 정상 기록만 읽는다", async () => {
  const row = { pc: "demo-pc", event: { id: "event-1" } };
  const store = createRedisStore({ url, token, key: "custom-events", fetch: async (requestUrl, init) => {
    assert.equal(requestUrl, url);
    assert.equal(init.method, "POST");
    assert.deepEqual(JSON.parse(init.body), ["HVALS", "custom-events"]);
    return Response.json({ result: [JSON.stringify({ ...row, at: "2026-12-11T00:00:00.000Z" }), "{", "null"] });
  } });
  assert.deepEqual(await store.list(), [row]);
});

test("Redis HTTP·명령·전송 오류에 자격 증명을 포함하지 않는다", async () => {
  const failures = [
    [() => new Response(token, { status: 401 }), store => store.list()],
    [() => Response.json({ error: token }), store => store.list()],
    [() => Response.json([{ error: token }]), store => store.add("pc", [{ id: "event-1" }])],
    [() => { throw new Error(token); }, store => store.list()]
  ];
  for (const [fetch, operation] of failures) {
    await assert.rejects(operation(createRedisStore({ url, token, fetch })), error => {
      assert.ok(error instanceof Error);
      assert.ok(!error.message.includes(token));
      return true;
    });
  }
});

test("Redis 연결은 Vercel KV와 Upstash 환경 변수 이름을 모두 받는다", () => {
  const envNames = [
    ["KV_REST_API_URL", "KV_REST_API_TOKEN"],
    ["UPSTASH_REDIS_REST_URL", "UPSTASH_REDIS_REST_TOKEN"]
  ];
  for (const [urlKey, tokenKey] of envNames) {
    assert.equal(typeof redisStoreFromEnv({ [urlKey]: url, [tokenKey]: token }).list, "function");
    assert.equal(redisStoreFromEnv({ [urlKey]: url }), null);
    assert.equal(redisStoreFromEnv({ [tokenKey]: token }), null);
  }
  assert.equal(redisStoreFromEnv({}), null);
});
