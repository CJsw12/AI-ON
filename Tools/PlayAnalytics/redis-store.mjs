const redisError = () => new Error("Redis request failed");

export function createRedisStore({ url, token, fetch = globalThis.fetch, key = "aion:analytics:events" }) {
  const base = url.replace(/\/+$/, "");
  const headers = { Authorization: "Bearer " + token, "Content-Type": "application/json" };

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
      return { added, duplicates: replies.length - added };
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
