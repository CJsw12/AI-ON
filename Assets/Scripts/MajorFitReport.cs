using System;
using System.Collections.Generic;

[Serializable] public class FitQuizRecord { public string Prompt, Answer, Reason; public int Result; } // 0 실패, 1 재시도, 2 첫 정답
[Serializable] public class FitGameRecord { public string Kind, Title, Reason, Correction; public int Delta; public bool Dedicated, Skipped; }
[Serializable] public class FitRun { public List<FitQuizRecord> Quizzes = new List<FitQuizRecord>(); public List<FitGameRecord> Games = new List<FitGameRecord>(); public int InterestChoices; }
[Serializable] public class FitStudyItem { public string Kind, Title, Answer, Reason, Correction; }
[Serializable] public class MajorFitReport
{
    public string Major, Level, Style, StyleTip, Comment;
    public string[] Reasons, Study, Recommendations;
    public int LevelIndex, StyleIndex, Faculty, Professor;
    public int FactVersion, QuizTotal, QuizCorrect;
    public bool HasGameScore;
    public float GameResult;
    public FitStudyItem[] StudyDetails;
    public static int LevelFor(int affection, double gameScore)
    {
        int score = (int)Math.Round(6.0 * Math.Max(0, Math.Min(10, affection)) + 40.0 * gameScore, MidpointRounding.AwayFromZero);
        return score >= 70 ? 2 : score >= 40 ? 1 : 0;
    }
    public static double GameScore(FitRun run, out bool available)
    {
        bool dedicated = run.Games.Exists(g => g.Dedicated);
        int count = 0; double total = 0;
        foreach (var game in run.Games)
        {
            if (game.Skipped || (dedicated && !game.Dedicated)) continue;
            total += Math.Max(0, Math.Min(2, game.Delta)) / 2.0;
            count++;
        }
        available = count > 0;
        return available ? total / count : 0.5;
    }
    // 동점은 질문, 협업, 관심, 혼자 순서로 결정한다.
    public static int StyleFor(int q, int t, int i, int s) { int[] v = {q,t,i,s}; int best = 0; for (int j=1;j<4;j++) if (v[j] > v[best]) best=j; return best; }
    static void AddConsultation(List<string> lines, string text)
    {
        text = (text ?? "").Trim();
        while (text.Length > 70)
        {
            int cut = -1;
            for (int i=1; i<text.Length; i++)
            {
                if (text[i] != ' ' || ".!?".IndexOf(text[i-1]) < 0) continue;
                if (i <= 70) cut = i;
                else { if (cut < 0) cut = i; break; }
            }
            if (cut < 0) break;
            lines.Add(text.Substring(0, cut).Trim());
            text = text.Substring(cut).TrimStart();
        }
        if (text.Length > 0) lines.Add(text);
    }
    // 마지막 한마디의 첫 페이지를 반환해 전체 원문 음성을 한 번만 재생한다.
    public static string[] ConsultationLines(MajorFitReport report, out int commentStart)
    {
        bool strict = report.Professor == 0;
        var lines = new List<string>();
        AddConsultation(lines, strict ? "한 학기 동안 정말 수고 많으셨습니다." : "한 학기 동안 진짜 수고 많았어요!");
        string major = report.Major;
        AddConsultation(lines, report.LevelIndex == 2 ? (strict ? major + "와 궁합이 잘 맞습니다." : major + "랑 궁합 딱이에요!") : report.LevelIndex == 1 ? (strict ? major + "와는 가능성이 충분합니다. 조금만 더 알아보면 확실해질 겁니다." : major + "랑 가능성 충분해요! 조금만 더 알아봐요.") : (strict ? major + "도 좋지만, 다른 길도 열어 두면 좋겠습니다." : major + "도 좋지만, 다른 길도 같이 살펴봐요!"));
        bool hasGame = report.HasGameScore; double game = report.GameResult;
        int total = report.QuizTotal, correct = report.QuizCorrect;
        if (report.FactVersion == 0) ReadLegacyFacts(report, out hasGame, out game, out total, out correct);
        string evidence = "";
        if (hasGame) evidence = game >= .75 ? (strict ? "미니게임은 아주 훌륭했고, " : "미니게임 완전 잘했고, ") : game >= .4 ? (strict ? "미니게임은 무난하게 해냈고, " : "미니게임도 무난했고, ") : (strict ? "미니게임은 연습이 조금 더 필요해 보였고, " : "미니게임은 연습이 좀 더 필요해 보였고, ");
        if (total > 0) evidence += strict ? "전공 문제는 " + total + "개 중 " + correct + "개를 맞혔습니다." : "전공 문제는 " + total + "개 중 " + correct + "개 맞혔어요!";
        else if (hasGame) evidence = evidence.Substring(0, evidence.Length-2) + (strict ? "." : "!");
        AddConsultation(lines, evidence);
        string[][] consultTips = { new[]{"모르는 것은 오피스아워에서 바로 물어보십시오.","스터디나 동아리에서 함께 공부해 보십시오.","전공 탐색 과목을 찾아 들어 보십시오.","기초 과목 학습 계획을 직접 세워 보십시오."}, new[]{"모르면 오피스아워로 바로 와요!","스터디나 동아리 같이 해 봐요!","전공 탐색 과목 꼭 들어 봐요!","기초 과목 공부 계획 세워 봐요!"} };
        int style = Math.Max(0, Math.Min(3, report.StyleIndex));
        AddConsultation(lines, strict ? "공부하는 모습을 보니 " + report.Style + "이었습니다. " + consultTips[0][style] : "보니까 " + report.Style + "이에요! " + consultTips[1][style]);
        FitStudyItem[] details = report.StudyDetails ?? LegacyStudy(report);
        if (details.Length == 0)
        {
            MajorFitData data = MajorFitData.Find(report.Major);
            if (data != null)
            {
                string prep = data.Prep;
                if (strict && prep.EndsWith("세요.")) prep = prep.Substring(0, prep.Length-3) + "십시오.";
                AddConsultation(lines, strict ? "다 잘했으니 1학년 " + data.FirstYearCourses[0] + " 과목을 미리 살펴보십시오. " + prep : "다 잘했으니까 1학년 " + data.FirstYearCourses[0] + " 미리 구경해 봐요! " + prep);
            }
        }
        for (int i=0; i<details.Length && i<2; i++)
        {
            FitStudyItem item=details[i];
            if (item.Kind == "quiz")
            {
                string title=(item.Title ?? "").Trim();
                if (title.Length > 24) title = title.Substring(0,23) + "…";
                title = title.TrimEnd('?').TrimEnd();
                AddConsultation(lines, strict ? "'" + title + "' 문제, 정답은 " + item.Answer + "이었습니다." : "'" + title + "' 문제 기억나요? 정답은 " + item.Answer + "이었어요!");
                AddConsultation(lines, item.Reason);
            }
            else { AddConsultation(lines, "'" + item.Title + "'에서는 " + item.Reason); AddConsultation(lines, item.Correction); }
        }
        string a=report.Recommendations[0], b=report.Recommendations[1];
        AddConsultation(lines, report.LevelIndex == 2 ? (strict ? "비슷한 결로는 " + a + "와 " + b + "도 잘 맞을 겁니다." : a + ", " + b + "도 잘 맞을 것 같아요!") : (strict ? a + "나 " + b + "도 한번 살펴보십시오." : a + "나 " + b + "도 한번 구경해 봐요!"));
        commentStart = lines.Count;
        AddConsultation(lines, report.Comment);
        return lines.ToArray();
    }
    // 이전에 저장된 리포트는 요약에서 사실만 복원하며 문구 자체는 상담에 읽지 않는다.
    static void ReadLegacyFacts(MajorFitReport report, out bool hasGame, out double game, out int total, out int correct)
    {
        hasGame=false; game=0.5; total=correct=0;
        foreach (string reason in report.Reasons ?? new string[0])
        {
            if (reason.StartsWith("전공 미니게임")) { hasGame=true; game=reason.Contains("멋지게") ? 1 : reason.Contains("무난하게") ? 0.5 : 0; }
            var match=System.Text.RegularExpressions.Regex.Match(reason, @"전공 문제 (\d+)개 중 (\d+)개 정답");
            if (match.Success) { total=int.Parse(match.Groups[1].Value); correct=int.Parse(match.Groups[2].Value); }
        }
    }
    static FitStudyItem[] LegacyStudy(MajorFitReport report)
    {
        var result=new List<FitStudyItem>();
        foreach(string text in report.Study ?? new string[0])
        {
            if (text.StartsWith("기초 과목 예시:")) continue;
            string[] parts=text.Split(new[]{" · "},StringSplitOptions.None);
            if (parts.Length>=3 && parts[1].StartsWith("정답: ")) result.Add(new FitStudyItem { Kind="quiz", Title=parts[0], Answer=parts[1].Substring(4), Reason=string.Join(" · ", parts, 2, parts.Length-2) });
            else if(parts.Length>=2) result.Add(new FitStudyItem { Kind="game", Title=parts[0], Reason=string.Join(" · ", parts, 1, parts.Length-1) });
        }
        return result.ToArray();
    }
    static readonly string[] styles = {"질문형", "팀플형", "탐구형", "독학형"};
    static readonly string[] tips = {"모르는 것을 묻는 힘을 살려 오피스아워를 활용해 봐요.", "함께 배우는 힘을 살려 스터디나 동아리를 찾아봐요.", "궁금한 것을 살피는 힘을 살려 전공 탐색 과목을 찾아봐요.", "혼자 집중하는 힘을 살려 기초 과목 학습 계획을 세워 봐요."};
    static readonly string[] levels = {"다른 길도 열어 둬요", "조금 더 알아봐요", "잘 맞아요"};
    public static MajorFitReport Build(FitRun run, MajorFitData major, int affection, int q, int t, int i, int s, bool[] played, int professor)
    {
        bool gameAvailable;
        double gameScore = GameScore(run, out gameAvailable);
        int level = LevelFor(affection, gameScore), style = StyleFor(q,t,i,s), correct=0;
        foreach(var x in run.Quizzes) if(x.Result>0) correct++;
        var study = new List<string>(); var details = new List<FitStudyItem>();
        foreach(var x in run.Quizzes) if(x.Result==0) { study.Add(x.Prompt + " · 정답: " + x.Answer + " · " + x.Reason); details.Add(new FitStudyItem { Kind="quiz", Title=x.Prompt, Answer=x.Answer, Reason=x.Reason }); }
        foreach(var x in run.Games) if (!x.Skipped && x.Delta < 2 && !String.IsNullOrEmpty(x.Reason)) { study.Add(x.Title + " · " + x.Reason + " " + x.Correction); details.Add(new FitStudyItem { Kind="game", Title=x.Title, Reason=x.Reason, Correction=x.Correction }); }
        foreach(var x in run.Quizzes) if(x.Result==1) { study.Add(x.Prompt + " · 정답: " + x.Answer + " · " + x.Reason); details.Add(new FitStudyItem { Kind="quiz", Title=x.Prompt, Answer=x.Answer, Reason=x.Reason }); }
        if(study.Count==0) study.Add("기초 과목 예시: " + major.FirstYearCourses[0] + " · " + major.Prep);
        if(study.Count>3) study.RemoveRange(3, study.Count-3);
        if(details.Count>3) details.RemoveRange(3, details.Count-3);
        int[][] baseTraits = {new[]{2,0,1,0,0},new[]{0,0,2,1,0},new[]{2,1,0,0,0},new[]{1,1,0,0,0}};
        int[] traits = (int[])baseTraits[style].Clone();
        foreach(var g in run.Games) if(!g.Dedicated && !g.Skipped && g.Delta>0) { int[] v=MajorFitData.GameTraits(g.Kind); for(int j=0;j<5;j++) traits[j]+=v[j]*g.Delta; }
        var order = new List<int>(); for(int j=0;j<MajorFitData.All.Length;j++) if(MajorFitData.All[j].Name!=major.Name) order.Add(j);
        order.Sort((a,b) => { bool pa=played!=null && a<played.Length && played[a], pb=played!=null && b<played.Length && played[b]; if(pa!=pb) return pa?1:-1; int aa=0,bb=0; for(int k=0;k<5;k++){aa+=traits[k]*MajorFitData.All[a].Traits[k]; bb+=traits[k]*MajorFitData.All[b].Traits[k];} return aa==bb?a.CompareTo(b):bb.CompareTo(aa); });
        string affectionReason = affection>=7 ? "교수님의 마음을 많이 얻었어요." : affection>=4 ? "교수님과 조금씩 가까워졌어요." : "도전을 이어 왔어요. 교수님과는 아직 서로 알아가는 중이에요.";
        var reasons = new List<string> { affectionReason };
        if (gameAvailable) reasons.Add(gameScore >= 0.75 ? "전공 미니게임을 멋지게 해냈어요" : gameScore >= 0.4 ? "전공 미니게임을 무난하게 마쳤어요" : "전공 미니게임은 아직 연습이 더 필요해요");
        reasons.Add("전공 문제 " + run.Quizzes.Count + "개 중 " + correct + "개 정답");
        var report = new MajorFitReport { Major=major.Name, LevelIndex=level, StyleIndex=style, Level=levels[level], Style=styles[style], StyleTip=tips[style], Study=study.ToArray(), StudyDetails=details.ToArray(), FactVersion=1, QuizTotal=run.Quizzes.Count, QuizCorrect=correct, HasGameScore=gameAvailable, GameResult=(float)gameScore, Recommendations=new[]{MajorFitData.All[order[0]].Name,MajorFitData.All[order[1]].Name}, Reasons=reasons.ToArray(), };
        report.Comment = PickComment(level,style,professor,major.Name,null); return report;
    }
    static readonly string[][][][] CommentPool = {
        new[] {
            new[] {
                new[] { "질문하는 태도는 어디서든 통합니다. {학과} 말고 다른 학과도 살펴보십시오.", "좋은 질문은 좋은 진로를 찾게 합니다. 여러 학과를 비교해 보십시오." },
                new[] { "질문 잘하는 건 진짜 강점이에요! 다른 학과도 한번 구경해 봐요!", "그 질문력이면 어디서든 잘할 거예요. 여러 학과 둘러봐요!" },
            },
            new[] {
                new[] { "함께하는 힘은 소중합니다. 그 힘이 더 빛날 학과도 찾아보십시오.", "협업에 강한 학생입니다. {학과} 외의 길도 열어 두십시오." },
                new[] { "팀플 능력자인 건 확실해요! 그 능력이 빛날 학과도 찾아봐요!", "같이 하는 힘 최고예요. 다른 학과에서도 반짝일 거예요!" },
            },
            new[] {
                new[] { "호기심은 좋은 출발점입니다. 그 관심이 향하는 학과를 더 찾아보십시오.", "관심의 방향을 따라가 보십시오. {학과} 외의 학과도 좋습니다." },
                new[] { "궁금한 게 많은 건 좋은 신호예요! 마음이 끌리는 학과도 찾아봐요!", "호기심 만렙! 그 관심이 어디로 가는지 따라가 봐요!" },
            },
            new[] {
                new[] { "스스로 집중하는 힘은 어디서든 통합니다. 다른 학과도 비교해 보십시오.", "꾸준함이 강점입니다. 그 강점이 더 빛날 학과를 찾아보십시오." },
                new[] { "혼자서도 해내는 힘이 있어요! 다른 학과도 편하게 둘러봐요!", "꾸준한 게 최고 무기예요. 더 잘 맞는 학과도 찾아봐요!" },
            },
        },
        new[] {
            new[] {
                new[] { "좋은 질문을 할 줄 압니다. {학과}를 조금 더 알아보면 확신이 생길 겁니다.", "묻는 힘은 충분합니다. {학과}의 기초를 먼저 다져 보십시오." },
                new[] { "질문 센스 좋아요! {학과} 기초만 조금 더 챙기면 돼요!", "물어보는 용기 최고예요. {학과}, 조금만 더 알아봐요!" },
            },
            new[] {
                new[] { "함께하는 힘이 있습니다. {학과} 스터디부터 시작해 보십시오.", "협업 태도는 좋습니다. {학과}의 기초를 같이 공부할 사람을 찾아보십시오." },
                new[] { "같이 하면 더 잘하는 타입! {학과} 스터디 어때요?", "팀워크 좋아요! {학과} 친구들이랑 기초부터 같이 가요!" },
            },
            new[] {
                new[] { "관심은 분명합니다. {학과}가 무엇을 배우는지 더 살펴보십시오.", "호기심이 좋습니다. {학과}의 1학년 과목을 미리 들여다보십시오." },
                new[] { "궁금한 마음이 보여요! {학과} 과목 소개부터 구경해 봐요!", "관심 있는 거 다 보여요. {학과}, 조금 더 탐색해 볼까요?" },
            },
            new[] {
                new[] { "집중력은 충분합니다. {학과} 기초를 스스로 계획해 보십시오.", "혼자서도 해낼 힘이 있습니다. {학과}를 조금 더 알아보십시오." },
                new[] { "혼자서도 잘하잖아요! {학과} 기초 계획 하나 세워 봐요!", "차근차근 타입이네요. {학과}, 조금만 더 알아봐요!" },
            },
        },
        new[] {
            new[] {
                new[] { "질문을 망설이지 않는 학생은 {학과}에서 가장 빨리 성장합니다.", "그 질문들이 좋았습니다. {학과}에서 계속 물어봐 주십시오." },
                new[] { "궁금한 걸 바로 묻는 거, {학과}에 딱이에요!", "질문왕 등장! {학과}에서 그 질문 계속 들려줘요!" },
            },
            new[] {
                new[] { "함께 해내는 힘이 있습니다. {학과}의 팀 프로젝트에서 빛날 겁니다.", "동료와 배우는 태도가 훌륭합니다. {학과}에 잘 어울립니다." },
                new[] { "팀플 에이스네요! {학과} 프로젝트, 같이 하고 싶어요!", "같이 할 때 더 반짝이는 타입! {학과}랑 찰떡이에요!" },
            },
            new[] {
                new[] { "끝까지 파고드는 관심, {학과}가 바라는 자질입니다.", "그 호기심이면 {학과}의 깊은 공부도 즐길 수 있습니다." },
                new[] { "그 호기심, {학과}에서 마음껏 터뜨려 봐요!", "궁금한 거 끝까지 파는 모습, {학과} 체질이에요!" },
            },
            new[] {
                new[] { "혼자서도 꾸준한 집중력은 {학과}에서 큰 무기입니다.", "스스로 공부하는 힘이 있으니 {학과}가 잘 맞을 겁니다." },
                new[] { "혼자서도 척척! {학과} 공부도 자신 있게 가요!", "조용히 강한 타입이네요. {학과}에서 기대할게요!" },
            },
        },
    };
    public static string[] Comments(int level, int style, int professor)
    {
        return (string[])CommentPool[level][style][professor].Clone();
    }
    public static int ParseNumber(string text, int count)
    {
        if(String.IsNullOrWhiteSpace(text)) return -1; int found=-1;
        for(int i=0;i<text.Length;) { if(text[i]<'0'||text[i]>'9') { if(char.IsDigit(text[i])) return -1; i++; continue; } int value=0; while(i<text.Length && text[i]>='0'&&text[i]<='9') { if(value>10000) return -1; value=value*10+text[i++]-'0'; } if(value<1||value>count||found>=0) return -1; found=value-1; }
        return found;
    }
    public static string PickComment(int level,int style,int professor,string major,string reply) { var pool=Comments(level,style,professor); int n=ParseNumber(reply,pool.Length); if(n<0) n=(level+style+professor)%pool.Length; return pool[n].Replace("{학과}",major); }
}
