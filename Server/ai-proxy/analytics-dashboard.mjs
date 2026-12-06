const MAJORS = ["컴퓨터공학과", "스마트시스템공학과", "경영학과", "체육학과", "물리학과", "화학과", "생명과학과", "심리학과",
  "실용음악과", "기계공학과", "건축학과", "수학과", "사회복지학과", "미디어커뮤니케이션학과", "시각디자인학과", "연극영화과"];
const MODES = { story: "스토리", taste: "학과 맛보기", practice: "미니게임 연습" };
const FEATURES = { interests: "전공 관심도 체크", majorInfo: "학과 정보", compare: "학과 비교", map: "학과 체험 지도", fit: "학과 궁합 리포트", tasteInterest: "맛보기 적합도 소감" };
const escape = text => String(text).replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[c]);
const number = count => Number(count ?? 0).toLocaleString("ko-KR");
const ratio = (n, d) => d ? (100 * n / d).toFixed(1) + "%" : "—";
const duration = (n, d) => d ? Math.round(n / d) + "초" : "—";
const majorName = id => MAJORS[id] || "공통";
const rowsOf = (rows, kind) => rows.filter(row => row.kind === kind);
const sum = (rows, outcome, field = "n") => rows.reduce((total, row) => total + (row.outcome === outcome ? row[field] : 0), 0);
const option = (value, label, selected) => '<option value="' + value + '"' + (value === selected ? " selected" : "") + ">" + escape(label) + "</option>";
const stat = (label, value, note) => '<article class="stat"><h2>' + escape(label) + "</h2><strong>" + escape(value) + "</strong><p>" + escape(note) + "</p></article>";
function groups(rows, key) {
  const result = new Map();
  for (const row of rows) {
    const id = key(row);
    if (!result.has(id)) result.set(id, []);
    result.get(id).push(row);
  }
  return [...result.values()];
}
function table(title, headers, rows) {
  if (!rows.length) return "<section><h2>" + title + '</h2><p class="empty">선택한 범위에 집계된 기록이 없습니다.</p></section>';
  const columns = headers.map(h => '<th scope="col">' + escape(h) + "</th>").join("");
  const body = rows.map(row => "<tr><th scope=\"row\">" + escape(row[0]) + "</th>" +
    row.slice(1).map(cell => "<td>" + escape(cell) + "</td>").join("") + "</tr>").join("");
  return "<section><h2>" + title + '</h2><div class="table-wrap"><table><thead><tr>' + columns + "</tr></thead><tbody>" + body + "</tbody></table></div></section>";
}
const styles =
  "*{box-sizing:border-box}body{margin:0;background:#f5f5fa;color:#201c30;font:15px/1.55 system-ui,'Malgun Gothic',sans-serif}" +
  "header{background:#211b31;color:white;padding:38px max(6vw,24px) 44px}header p{color:#d6cde6;margin:8px 0 0}h1{margin:0;font-size:clamp(28px,4vw,43px);letter-spacing:-.04em}main{max-width:1320px;margin:auto;padding:24px clamp(18px,4vw,48px) 54px}" +
  "form,.stat,section{background:white;border:1px solid #e7e3ef;border-radius:16px}form{display:flex;flex-wrap:wrap;gap:14px;align-items:end;padding:16px 20px;margin-bottom:18px}label{display:grid;gap:4px;font-weight:650;color:#4b415f}select,button{font:inherit;padding:8px 12px;border-radius:8px;border:1px solid #ccc4da;background:white;color:#201c30}button{background:#573a94;color:white;border-color:#573a94;cursor:pointer}button:focus-visible,select:focus-visible{outline:3px solid #8659d0;outline-offset:3px}" +
  ".stats{display:grid;grid-template-columns:repeat(auto-fit,minmax(176px,1fr));gap:12px;margin-bottom:20px}.stat{padding:17px}.stat h2{font-size:14px;margin:0;color:#584f68}.stat strong{display:block;margin:5px 0;font-size:28px;letter-spacing:-.04em}.stat p,.empty,.note{color:#5f576e;margin:0;font-size:13px}" +
  "section{margin:14px 0;padding:18px 20px}section h2{font-size:19px;margin:0 0 12px}.table-wrap{overflow-x:auto}table{width:100%;border-collapse:collapse;font-variant-numeric:tabular-nums}th,td{text-align:right;padding:9px 10px;border-bottom:1px solid #eeeaf3;white-space:nowrap}th:first-child{text-align:left}thead{background:#f5f1fc;color:#453559}tbody th{font-weight:600}td{color:#302843}" +
  ".trend{display:grid;grid-template-columns:repeat(auto-fit,minmax(68px,1fr));gap:7px}.day{border-bottom:1px solid #ece6f4;padding:4px 3px}.day span{display:block;font-size:12px;color:#5d516c}meter{width:100%;height:12px;accent-color:#7355ad}.note{margin-top:13px}@media(max-width:640px){header{padding-top:24px}section{padding:14px 12px}th,td{padding:7px}}";

export function dashboard({ rows, trend, heart, since, today }, selected) {
  const plays = rowsOf(rows, "play"), games = rowsOf(rows, "game"), quizzes = rowsOf(rows, "quiz");
  const starts = sum(plays, "start"), completions = sum(plays, "complete");
  const gradedGames = ["success", "partial", "failed"].reduce((n, key) => n + sum(games, key), 0);
  const answers = quizzes.reduce((n, q) => n + q.n, 0);
  const wrongFirst = sum(quizzes, "retryRight") + sum(quizzes, "wrong") + sum(quizzes, "retryWrong");
  const dailyMax = Math.max(1, ...trend.map(row => row.n));
  const daily = trend.map(row => '<div class="day"><span>' + escape(row.day.slice(5)) +
    '</span><meter min="0" max="' + dailyMax + '" value="' + row.n + '">' + row.n +
    "</meter><strong>" + number(row.n) + "</strong></div>").join("");
  const rankings = groups(plays.filter(row => row.major >= 0), row => row.major)
    .sort((a, b) => sum(b, "start") - sum(a, "start")).map(list => [
      majorName(list[0].major), number(sum(list, "start")), number(sum(list.filter(r => r.mode === "story"), "start")),
      number(sum(list.filter(r => r.mode === "taste"), "start")), number(sum(list.filter(r => r.mode === "practice"), "start")),
      number(sum(list, "complete")), number(sum(list, "abandon")), ratio(sum(list, "complete"), sum(list, "complete") + sum(list, "abandon")), duration(sum(list, "complete", "seconds"), sum(list, "complete"))
    ]);
  const results = groups(games, row => row.item + "|" + row.major).map(list => {
    const passed = sum(list, "success"), partial = sum(list, "partial"), failed = sum(list, "failed");
    const graded = passed + partial + failed, started = sum(list, "start");
    const scoreOnly = sum(list, "completed");
    const seconds = sum(list, "success", "seconds") + sum(list, "partial", "seconds") + sum(list, "failed", "seconds") + sum(list, "completed", "seconds");
    return [list[0].item + " · " + majorName(list[0].major), number(started), number(passed), number(partial), number(failed),
      ratio(failed, graded), number(scoreOnly), number(sum(list, "skip")), number(sum(list, "abandon")), duration(seconds, graded + scoreOnly)];
  });
  const questions = groups(quizzes, row => row.major + "|" + row.mode + "|" + row.item).map(list => {
    const right = sum(list, "right"), retryRight = sum(list, "retryRight"), retryWrong = sum(list, "retryWrong");
    const wrong = sum(list, "wrong"), count = right + retryRight + retryWrong + wrong;
    return [majorName(list[0].major) + " · " + (MODES[list[0].mode] || "") + " · " + list[0].item, number(count),
      number(right), ratio(count - right, count), number(retryRight + retryWrong), ratio(retryRight, retryRight + retryWrong),
      ratio(wrong + retryWrong, count)];
  });
  const checkpoints = groups(rowsOf(rows, "chapter"), row => row.major + "|" + row.item)
    .sort((a, b) => a[0].major - b[0].major || Number(a[0].item) - Number(b[0].item))
    .map(list => [majorName(list[0].major) + " · " + list[0].item + "장", number(sum(list, "reached"))]);
  const features = groups(rowsOf(rows, "engagement"), row => row.item).map(list => [
    FEATURES[list[0].item] || list[0].item, number(sum(list, "open")), number(sum(list, "complete")),
    number(sum(list, "positive")), number(sum(list, "neutral")), number(sum(list, "negative"))
  ]);
  const rounds = groups(rowsOf(rows, "round"), row => row.item).map(list => {
    const right = sum(list, "right"), wrong = sum(list, "wrong"), near = sum(list, "near");
    return [list[0].item, number(right), number(near), number(wrong), ratio(wrong, right + near + wrong)];
  });
  const scores = groups(rowsOf(rows, "score"), row => row.item).map(list => [list[0].item,
    number(sum(list, "record")), number(sum(list, "record", "value")),
    (sum(list, "record", "value") / sum(list, "record")).toFixed(1)]);
  const modeOptions = ['<option value="">전체 모드</option>'].concat(
    Object.entries(MODES).map(([value, label]) => option(value, label, selected.mode))).join("");
  const majorOptions = [option("", "전체 학과", selected.major === -1 ? "" : selected.major)].concat(
    MAJORS.map((name, i) => option(i, name, selected.major))).join("");
  const dayOptions = [7, 30, 90].map(n => option(n, "최근 " + n + "일", selected.days)).join("");
  const heartValue = heart.sessions >= 5 && heart.samples ? (heart.value / heart.samples).toFixed(1) + " bpm" : "—";
  return '<!doctype html><html lang="ko"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">' +
    "<title>AI-ON 운영 통계</title><style>" + styles + "</style><header><h1>AI-ON 운영 통계</h1><p>" +
    escape(since) + " ~ " + escape(today) + ' · 한국 시간</p></header><main><form method="get" action="/admin">' +
    '<label>기간<select name="days">' + dayOptions + '</select></label><label>학과<select name="major">' + majorOptions +
    '</select></label><label>모드<select name="mode">' + modeOptions + '</select></label><button type="submit">조회</button></form><div class="stats">' +
    stat("플레이 시작", number(starts), "새로 시작한 횟수") +
    stat("플레이 완료", number(completions), "이 기간에 완료한 횟수") +
    stat("미니게임 실패율", ratio(sum(games, "failed"), gradedGames), "판정 " + number(gradedGames) + "회") +
    stat("퀴즈 첫 답 오답률", ratio(wrongFirst, answers), "응답 " + number(answers) + "문항") +
    stat("평균 심박수", heartValue, heart.sessions >= 5 ? "기간 전체 · 실측 " + number(heart.samples) + "회" : "기간 전체 · 집계 기준 미달") +
    '</div><section><h2>날짜별 플레이 시작</h2>' + (daily ? '<div class="trend">' + daily + "</div>" : '<p class="empty">이 기간에 기록된 시작이 없습니다.</p>') +
    "</section>" +
    table("학과별 플레이", ["학과", "전체 시작", "스토리", "맛보기", "연습", "완료", "중단", "완료율", "평균 완료 시간"], rankings) +
    table("미니게임 판정", ["게임", "시작", "성공", "부분 성공", "실패", "실패율", "점수형 완료", "스킵", "중단", "평균 시간"], results) +
    table("퀴즈 오답과 재시도", ["문항", "응답", "첫 답 정답", "첫 답 오답률", "재시도", "재시도 정답률", "최종 오답률"], questions) +
    table("게임별 점수·동작", ["측정 항목", "기록 수", "합계", "평균"], scores) +
    table("세부 라운드", ["게임", "정답", "아깝게 인정", "오답", "오답률"], rounds) +
    table("스토리 진행", ["학과·챕터", "도달 횟수"], checkpoints) +
    table("학과 탐색 기능", ["기능", "열기", "완료", "긍정 소감", "유보 소감", "부정 소감"], features) +
    '<p class="note">미니게임 실패율은 판정을 마친 판 기준입니다. 심박은 실측을 공유한 플레이 요약 5건 이상에서 표시합니다.</p></main></html>';
}