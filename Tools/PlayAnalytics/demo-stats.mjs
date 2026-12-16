import { publicStats } from "./analytics-core.mjs";

// 시연 화면 전용 합계. 운영 수집 API와 저장소에 넣지 않는다.
const startsByMajor = [[0, 30], [5, 26], [2, 24], [8, 12], [14, 8], [9, 7]];
const ratings = [5, 4, 5, 4, 3, 5, 4, 2, 5, 4, 3, 5, 4];
const events = [];
for (const [major, starts] of startsByMajor) {
  for (let i = 0; i < starts; i++) {
    events.push({ major, kind: "play", mode: "taste", outcome: "start" });
    if (i % 9 !== 0) {
      events.push({ major, kind: "engagement", item: "tasteRating", outcome: "rate" + ratings[(i + major) % ratings.length] });
    }
  }
}
export const demoStats = publicStats(events);
