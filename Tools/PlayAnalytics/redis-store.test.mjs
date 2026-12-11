import assert from "node:assert/strict";
import { test } from "node:test";
import { createRedisStore, redisStoreFromEnv } from "./redis-store.mjs";

const url = "https://redis.example.test";
const token = "fake-redis-credential";

test("HSETNX 파이프라인이 같은 배치의 중복 ID를 한 번만 추가한다", async () => {
  const events = [{ id: "event-1" }, { id: "event-1" }, { id: "event-2" }];
  const store = createRedisStore({ url: url + "/", token, fetch: async (requestUrl, init) => {
    assert.equal(requestUrl, url + "/pipeline");
    assert.equal(init.method, "POST");
    const headers = new Headers(init.headers);
    assert.equal(headers.get("Authorization"), "Bearer " + token);
    assert.equal(headers.get("Content-Type"), "application/json");
    const commands = JSON.parse(init.body);
    assert.deepEqual(commands.map(command => command.slice(0, 3)), [
      ["HSETNX", "aion:analytics:events", "event-1"],
      ["HSETNX", "aion:analytics:events", "event-1"],
      ["HSETNX", "aion:analytics:events", "event-2"]
    ]);
    for (const [i, command] of commands.entries()) {
      const row = JSON.parse(command[3]);
      assert.equal(row.at, new Date(row.at).toISOString());
      assert.deepEqual(row, { pc: "demo-pc", at: row.at, event: events[i] });
    }
    return Response.json([{ result: 1 }, { result: 0 }, { result: 1 }]);
  } });
  assert.deepEqual(await store.add("demo-pc", events), { added: 2, duplicates: 1 });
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
