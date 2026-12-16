import { publicStats } from "./analytics-core.mjs";

// 시연 화면 전용 합계. 운영 수집 API와 저장소에 넣지 않는다.
const startsByMajor = [[0, 30], [5, 26], [2, 24], [8, 12], [14, 8], [9, 7]];
const ratings = [5, 4, 5, 4, 3, 5, 4, 2, 5, 4, 3, 5, 4];
const games = new Map([[0, "반복문 버그 사냥"], [5, "지시약 판별"], [2, "가격 정하기"], [8, "믹싱 콘솔"], [14, "색채 카드"], [9, "드릴 타이밍"]]);
export function demoRows(now = Date.now()) {
  const rows = [];
  for (const [major, starts] of startsByMajor) {
    for (let i = 0; i < starts; i++) {
      const day = new Date(now + 9 * 3600000 - ((i + major) % 6) * 86400000).toISOString().slice(0, 10);
      const pc = ["DEMO-A", "DEMO-B", "DEMO-C"][i % 3];
      const record = (kind, item, outcome, seconds = 0) => {
        const id = "de" + rows.length.toString(16).padStart(30, "0");
        rows.push({ pc, event: { id, day, kind, major, mode: "taste", item, outcome, seconds, count: 0, value: 0, source: "simulation" } });
      };
      const abandoned = i % 9 === 0;
      const game = games.get(major);
      record("play", "", "start");
      record("game", game, "start");
      record("game", game, abandoned ? "abandon" : i % 7 === 0 ? "failed" : i % 5 === 0 ? "partial" : "success", 15 + i % 22);
      if (abandoned) {
        record("play", "", "abandon", 22 + i);
        continue;
      }
      record("quiz", game + " 확인 문제", i % 6 === 0 ? "wrong" : "right", 6 + i % 15);
      record("play", "", "complete", 78 + i * 3);
      record("engagement", "tasteRating", "rate" + ratings[(i + major) % ratings.length]);
    }
  }
  return rows;
}
export const demoStats = publicStats(demoRows().map(({ event: { source, ...event } }) => event));
