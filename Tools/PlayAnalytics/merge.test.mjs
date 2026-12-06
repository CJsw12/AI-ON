import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { runInNewContext } from "node:vm";
import { test } from "node:test";

const html = readFileSync(new URL("dashboard.html", import.meta.url), "utf8");
const script = html.match(/<script>([\s\S]+)<\/script>/)[1];
const { mergeMetrics, aggregateMetrics, renderReport } = runInNewContext(script + "\n({ mergeMetrics, aggregateMetrics, renderReport });", {});
const day = "2026-12-06";
const game = { id: "d79d3d9596104bbbacc9ef723481f718", day, kind: "game", major: 0,
  mode: "story", item: "회로 실습", outcome: "failed", seconds: 19, count: 0, value: 0 };
const heart = { ...game, id: "89347853706f40799874a2d5431a417f", kind: "heart", major: -1,
  mode: "all", item: "", outcome: "summary", seconds: 0, count: 10, value: 820 };
const line = event => JSON.stringify(event);

test("merging PC files deduplicates rows and preserves valid rows after a damaged line", () => {
  const metrics = new Map();
  const first = mergeMetrics([line(game), "{truncated", line(heart)].join("\n"), metrics);
  assert.equal(first.added, 2);
  assert.equal(first.invalid, 1);
  const second = mergeMetrics([line(game), line({ ...game, name: "personal data" })].join("\n"), metrics);
  assert.equal(second.duplicates, 1);
  assert.equal(second.invalid, 1);
  const report = aggregateMetrics(metrics, { days: 0, major: 0, mode: "story" }, day);
  assert.equal(report.rows.find(row => row.kind === "game").n, 1);
  assert.equal(report.heart.sessions, 1);
  assert.equal(report.heart.samples, 10);
  assert.equal(report.heart.value, 820);
});

test("simulated heart readings stay separate from measured readings", () => {
  const metrics = new Map();
  for (let i = 0; i < 5; i++) {
    const actual = { ...heart, id: (i + 1).toString(16).padStart(32, "0") };
    const simulated = { ...heart, id: (i + 6).toString(16).padStart(32, "0"), source: "simulation", value: 910 };
    const imported = mergeMetrics(line(actual) + "\n" + line(simulated), metrics);
    assert.equal(imported.added, 2);
  }
  const report = aggregateMetrics(metrics, { days: 0, major: -1, mode: "" }, day);
  assert.equal(report.heart.sessions, 5);
  assert.equal(report.heart.value / report.heart.samples, 82);
  assert.equal(report.simulatedHeart.sessions, 5);
  assert.equal(report.simulatedHeart.value / report.simulatedHeart.samples, 91);
  assert.match(renderReport(report), /평균 심박수<\/h2><strong>82\.0 bpm/);
  assert.match(renderReport(report), /모의 평균 심박수<\/h2><strong>91\.0 bpm/);
});
