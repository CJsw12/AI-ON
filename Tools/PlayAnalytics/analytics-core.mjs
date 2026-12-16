// Shared by the local collector (local-admin.mjs, Node) and the online one (Server/ai-proxy, Cloudflare Worker):
// record validation, the public totals, and the student / sign-in pages. No Node or Worker APIs here.
// validMetric mirrors the copy inside dashboard.html (which must stay a single offline file); local-admin.test.mjs
// checks that the two agree on the same samples.
//
// Pages use relative links ("api/public-stats", "login"), so they work at the site root (local, http://127.0.0.1:8790/)
// and under a prefix (online, https://…workers.dev/analytics/).

export const MAJORS = ["컴퓨터공학과", "스마트시스템공학과", "경영학과", "체육학과", "물리학과", "화학과", "생명과학과", "심리학과",
  "실용음악과", "기계공학과", "건축학과", "수학과", "사회복지학과", "미디어커뮤니케이션학과", "시각디자인학과", "연극영화과"];
const MODES = { story: 1, taste: 1, practice: 1 };
const COUNTS = {
  play: ["start", "resume", "complete", "abandon"],
  chapter: ["reached"],
  game: ["start", "success", "partial", "failed", "completed", "skip", "abandon"],
  quiz: ["right", "retryRight", "wrong", "retryWrong"],
  round: ["right", "wrong", "near"],
  engagement: ["open", "complete", "positive", "neutral", "negative", "rate1", "rate2", "rate3", "rate4", "rate5"],
  score: ["record"],
  heart: ["summary"]
};
const EVENT_FIELDS = new Set(["id", "day", "kind", "major", "mode", "item", "outcome", "seconds", "count", "value", "source"]);
const integer = (n, min, max) => Number.isInteger(n) && n >= min && n <= max;

/** One anonymous play record, exactly as the game writes it (no names, no free text beyond a short item label). */
export function validMetric(e) {
  if (!e || typeof e !== "object" || Object.keys(e).some(key => !EVENT_FIELDS.has(key))) return false;
  if (e.source !== undefined && e.source !== "simulation") return false;
  if (typeof e.id !== "string" || !/^[a-f0-9]{32}$/.test(e.id) || !/^\d{4}-\d{2}-\d{2}$/.test(e.day)) return false;
  const date = new Date(e.day + "T00:00:00Z");
  if (!Number.isFinite(date.valueOf()) || date.toISOString().slice(0, 10) !== e.day) return false;
  if (typeof e.kind !== "string" || typeof e.outcome !== "string" || typeof e.mode !== "string") return false;
  if (!Object.hasOwn(COUNTS, e.kind) || !COUNTS[e.kind].includes(e.outcome) || !integer(e.major, -1, MAJORS.length - 1) ||
      typeof e.item !== "string" || e.item.length > 72 || /[\u0000-\u001f\u007f]/.test(e.item) ||
      !integer(e.seconds, 0, 14400) || !integer(e.count, 0, 3600) || !integer(e.value, 0, 828000)) return false;
  if (e.kind === "heart") return e.mode === "all" && e.major === -1 && e.item === "" && e.seconds === 0 &&
    e.count >= 5 && e.value >= 30 * e.count && e.value <= 230 * e.count;
  if (!Object.hasOwn(MODES, e.mode)) return false;
  if (e.kind === "score") return e.seconds === 0 && e.count === 0 && e.value <= 1000;
  if (e.value !== 0) return false;
  return e.kind === "round" ? integer(e.count, 1, 100) : e.count === 0;
}

export const pcLabel = value => typeof value === "string" && /^[A-Za-z0-9가-힣_-]{1,24}$/.test(value) ? value : "unknown";

// The game's 학부 tabs (Stories.Colleges) and their departments (each story's College).
const COLLEGES = [
  ["공학부", ["컴퓨터공학과", "스마트시스템공학과", "기계공학과", "건축학과"]],
  ["자연과학부", ["물리학과", "화학과", "생명과학과", "수학과"]],
  ["인문사회학부", ["경영학과", "심리학과", "사회복지학과", "미디어커뮤니케이션학과"]],
  ["예체능학부", ["체육학과", "실용음악과", "시각디자인학과", "연극영화과"]]
];

/** Totals anyone may see (students, the game): per department, play starts (all modes and 맛보기 only) and the
 *  1~5 맛보기 관심도 ("더 알아보고 싶어졌나요?"), real play only (simulated records are skipped). No IDs, no rows, no per-score counts. The average and the 4~5점 share
 *  are withheld below `minimum` answers, so a handful of answers cannot be traced to a person. */
export const PUBLIC_MINIMUM = 20;
export function publicStats(events, majors = MAJORS) {
  const departments = majors.map((name, major) => ({ major, name, plays: 0, tastes: 0, answers: 0, average: null, top: null }));
  const sums = majors.map(() => ({ total: 0, top: 0 }));
  for (const event of events) {
    const d = departments[event.major];
    // Mock PCs and test uploads (source "simulation") stay out of what students see; the admin page still shows them.
    if (!d || event.source === "simulation") continue;
    if (event.kind === "play" && event.outcome === "start") { d.plays++; if (event.mode === "taste") d.tastes++; }
    const score = event.kind === "engagement" && event.item === "tasteRating" ? Number(/^rate([1-5])$/.exec(event.outcome)?.[1]) : 0;
    if (score) { d.answers++; sums[event.major].total += score; if (score >= 4) sums[event.major].top++; }
  }
  departments.forEach((d, i) => {
    if (d.answers < PUBLIC_MINIMUM) return;
    d.average = Math.round(10 * sums[i].total / d.answers) / 10;
    d.top = Math.round(100 * sums[i].top / d.answers);
  });
  const plays = departments.reduce((n, d) => n + d.plays, 0);
  // 학부별 체험 분포: the same play starts summed per faculty (the game's 4 학부 tabs).
  const colleges = COLLEGES.map(([name, members]) => {
    const n = departments.filter(d => members.includes(d.name)).reduce((sum, d) => sum + d.plays, 0);
    return { name, plays: n, share: plays ? Math.round(100 * n / plays) : 0 };
  });
  // 맛보기 뒤 더 알아보고 싶어진 학과: only departments whose average is already public (≥ minimum answers).
  const interest = departments.filter(d => d.average !== null)
    .sort((a, b) => b.average - a.average || b.top - a.top || b.answers - a.answers).slice(0, 3)
    .map(d => ({ name: d.name, average: d.average, top: d.top, answers: d.answers }));
  return { departments, colleges, interest, minimum: PUBLIC_MINIMUM, plays };
}

const esc = text => String(text).replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[c]);

/** The student page "다른 체험자들은?" (served at /stats). It reads api/public-stats next to itself every 10 s. */
export const publicPage = ({ demoStats = null, demoOnly = false } = {}) => `<!doctype html><html lang="ko"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; connect-src 'self'; base-uri 'none'">
<title>다른 체험자들은?</title><style>*{box-sizing:border-box}body{margin:0;background:#fff7fa;color:#3d1f33;font:16px/1.5 system-ui,'Malgun Gothic',sans-serif}
header{background:#e0457b;color:white;padding:26px max(5vw,18px)}h1{margin:0;font-size:clamp(24px,5vw,34px)}header p{margin:6px 0 0;color:#ffe3ec}
main{max-width:860px;margin:auto;padding:18px}.row{background:white;border:1px solid #ffd3e1;border-radius:14px;padding:12px 16px;margin:10px 0}
.name{font-weight:700}.bars{display:grid;grid-template-columns:118px 1fr 136px;gap:6px 10px;align-items:center;margin-top:6px;font-size:14px}
.bar{height:12px;border-radius:6px;background:#ffe3ec;overflow:hidden}.bar i{display:block;height:100%;background:#ff8fb1}.bar.like i{background:#8fdcc0}
.muted{color:#8a6a7d;font-size:13px}h2{font-size:19px;margin:14px 0 4px}.card{background:white;border:1px solid #ffd3e1;border-radius:14px;padding:12px 16px;margin:10px 0}.bar.college i{background:#8ec9ff}ol{margin:6px 0 0;padding-left:22px}ol li{margin:4px 0}</style><header><h1>다른 체험자들은 어떤 학과를 체험했을까요?</h1>
<p id="sum">불러오는 중이에요.</p></header><main><h2>학부별 체험 분포</h2><div class="card bars" id="colleges"></div><h2>맛보기 뒤 더 알아보고 싶어진 학과</h2><div class="card" id="interest"></div><h2>학과별 기록</h2><div id="list"></div></main><main><p class="muted">체험 횟수는 기록 횟수예요(한 사람이 여러 번 체험하면 각각 셉니다). '더 알아보고 싶어요'는 맛보기 뒤 "방금 체험한 학과, 더 알아보고 싶어졌나요?"에 1~5점으로 답한 평균이며, 응답이 ${PUBLIC_MINIMUM}건 모이면 보여 줘요. 시험용 모의 기록은 빼고 셉니다. 개인 기록은 공개하지 않아요.</p></main>
<script>
const list = document.querySelector("#list"), sum = document.querySelector("#sum"), colleges = document.querySelector("#colleges"), interest = document.querySelector("#interest");
const esc = t => String(t).replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[c]);
const demoStats = ${JSON.stringify(demoStats).replace(/</g, "\\u003c")};
let etag = "";
let loading = false;
function render(data, demo) {
    const most = Math.max(1, ...data.departments.map(d => d.plays));
    const count = data.plays.toLocaleString("ko-KR");
    sum.textContent = demo ? "시연용 예시 데이터 · 학과 체험 " + count + "회" : "지금까지 학과 체험 " + count + "회 · 10초마다 갱신";
    colleges.innerHTML = data.colleges.map(c => '<span>' + esc(c.name) + '</span><div class="bar college"><i style="width:' + c.share + '%"></i></div><span>' +
      c.share + '% (' + c.plays + '회)</span>').join("");
    interest.innerHTML = data.interest.length
      ? '<ol>' + data.interest.map(d => '<li><b>' + esc(d.name) + '</b> · 평균 ' + d.average.toFixed(1) + '점 · 4~5점 ' + d.top + '% (응답 ' + d.answers + '건)</li>').join("") + '</ol>'
      : '<p class="muted">응답이 ' + data.minimum + '건 이상 모인 학과가 생기면 평균이 높은 순서로 보여 줘요.</p>';
    list.innerHTML = data.departments.map(d => '<div class="row"><div class="name">' + esc(d.name) + '</div><div class="bars">' +
      '<span>체험 횟수</span><div class="bar"><i style="width:' + (100 * d.plays / most).toFixed(1) + '%"></i></div><span>' + d.plays + '회</span>' +
      '<span>더 알아보고 싶어요</span><div class="bar like"><i style="width:' + (d.average === null ? 0 : (100 * d.average / 5).toFixed(1)) + '%"></i></div><span>' +
      (d.average === null ? '모으는 중 (' + d.answers + '건)' : d.average.toFixed(1) + '점 · 4~5점 ' + d.top + '%') + '</span></div></div>').join("");
}
async function load() {
  if (loading) return;
  loading = true;
  try {
    const response = await fetch("api/public-stats", { cache: "no-store", headers: etag ? { "If-None-Match": etag } : {} });
    if (response.status === 304) return;
    if (!response.ok) throw new Error(String(response.status));
    const data = await response.json();
    const showDemo = !!demoStats && data.plays === 0 && data.departments.every(dept => dept.answers === 0);
    render(showDemo ? demoStats : data, showDemo);
    etag = response.headers.get("ETag") || "";
  } catch {
    etag = "";
    sum.textContent = "통계를 불러오지 못했어요. 잠시 뒤 다시 시도해요.";
  } finally { loading = false; }
}
if (${demoOnly} && demoStats) render(demoStats, true);
else { load(); setInterval(load, 10000); }
</script></html>`;

/** The admin sign-in page; it posts to "login" next to itself. */
export const loginPage = (message, demo = false) => `<!doctype html><html lang="ko"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>AI-ON 운영 통계 로그인</title><style>body{margin:0;min-height:100vh;display:grid;place-items:center;background:#f5f5fa;font:16px system-ui,'Malgun Gothic',sans-serif;color:#201c30}
form{background:white;border:1px solid #e7e3ef;border-radius:16px;padding:28px;display:grid;gap:12px;width:min(360px,90vw)}h1{margin:0;font-size:24px}
input,button{font:inherit;padding:10px 12px;border-radius:8px;border:1px solid #ccc4da}button{background:#573a94;color:white;border-color:#573a94;cursor:pointer}p{margin:0;color:#b3261e}</style>
<form method="post" action="login${demo ? "?demo=1" : ""}"><h1>AI-ON 운영 통계</h1><label>관리자 비밀번호<br><input name="password" type="password" autocomplete="current-password" required autofocus></label>
<button>로그인</button>${message ? `<p role="alert">${esc(message)}</p>` : ""}</form></html>`;
