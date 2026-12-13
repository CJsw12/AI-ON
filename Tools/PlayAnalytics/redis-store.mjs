import { randomUUID } from "node:crypto";

const redisError = () => new Error("Redis request failed");

export function createRedisStore({ url, token, fetch = globalThis.fetch, key = "aion:analytics:events" }) {
  const base = url.replace(/\/+$/, "");
  const headers = { Authorization: "Bearer " + token, "Content-Type": "application/json" };
  const revisionKey = key + ":revision";

  async function post(path, command) {
    try {
      const response = await fetch(base + path, { method: "POST", headers, body: JSON.stringify(command) });
      if (response.ok) return await response.json();
    } catch { /* 전송 오류와 응답 본문은 호출자에게 노출하지 않는다. */ }
    throw redisError();
  }

  return {
    async add(pc, events) {
      if (events.length === 0) return { added: 0, duplicates: 0 };
      const at = new Date().toISOString();
      const commands = events.map(event => ["HSETNX", key, event.id, JSON.stringify({ pc, at, event })]);
      const replies = await post("/pipeline", commands);
      if (!Array.isArray(replies) || replies.length !== commands.length) throw redisError();
      let added = 0;
      for (const reply of replies) {
        if (!reply || Object.hasOwn(reply, "error") || (reply.result !== 0 && reply.result !== 1)) throw redisError();
        added += reply.result;
      }
      if (added > 0) {
        // 같은 건수로 다시 채운 경우도 구별한다. 버전 저장 실패 시에도 새 ID는 HLEN에 반영된다.
        try { await post("", ["SET", revisionKey, randomUUID()]); }
        catch { /* 이미 저장된 기록을 다시 전송하지 않는다. */ }
      }
      return { added, duplicates: replies.length - added };
    },

    async version() {
      const replies = await post("/pipeline", [["HLEN", key], ["GET", revisionKey]]);
      if (!Array.isArray(replies) || replies.length !== 2 || replies.some(r => !r || Object.hasOwn(r, "error")))
        throw redisError();
      const count = replies[0].result;
      let revision = replies[1].result;
      if (!Number.isSafeInteger(count) || count < 0) throw redisError();
      if (revision === null) {
        // 기존 저장소의 첫 조회만 초기화한다. 다른 요청이 앞서면 이번에는 전체 응답을 보낸다.
        revision = randomUUID();
        const init = await post("", ["SET", revisionKey, revision, "NX"]);
        if (init?.result !== "OK") return null;
      }
      if (typeof revision !== "string" || !/^[a-f0-9-]{36}$/i.test(revision)) throw redisError();
      return `${revision}:${count}`;
    },

    async list() {
      const reply = await post("", ["HVALS", key]);
      if (!reply || Object.hasOwn(reply, "error") || !Array.isArray(reply.result)) throw redisError();
      const rows = [];
      for (const value of reply.result) {
        let row;
        try { row = JSON.parse(value); } catch { continue; }
        if (typeof row?.pc === "string" && row.event && typeof row.event === "object") {
          rows.push({ pc: row.pc, event: row.event });
        }
      }
      return rows;
    }
  };
}

export function redisStoreFromEnv(env) {
  const url = env.KV_REST_API_URL || env.UPSTASH_REDIS_REST_URL;
  const token = env.KV_REST_API_TOKEN || env.UPSTASH_REDIS_REST_TOKEN;
  return url && token ? createRedisStore({ url, token }) : null;
}
