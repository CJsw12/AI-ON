param([string]$UnityManagedPath)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if (-not $UnityManagedPath) {
    $version = (Get-Content (Join-Path $repo 'ProjectSettings/ProjectVersion.txt') -Encoding UTF8)[0].Split(' ')[1]
    $UnityManagedPath = Join-Path $env:ProgramFiles "Unity/Hub/Editor/$version/Editor/Data/Managed/UnityEngine"
}
if (-not (Test-Path (Join-Path $UnityManagedPath 'UnityEngine.CoreModule.dll'))) {
    throw 'Pass -UnityManagedPath with the installed Editor Managed/UnityEngine directory.'
}
$sdk = & dotnet --version
if ($LASTEXITCODE -ne 0) { throw 'An installed .NET SDK is required.' }
$target = 'net' + ($sdk.Trim().Split('.')[0]) + '.0'

$work = Join-Path ([IO.Path]::GetTempPath()) ('aion-story-invariants-' + [guid]::NewGuid().ToString('N'))
try {
    New-Item -ItemType Directory -Path $work | Out-Null
    $source = [Security.SecurityElement]::Escape((Join-Path $repo 'Assets/Scripts/**/*.cs'))
    $managed = [Security.SecurityElement]::Escape((Join-Path $UnityManagedPath '*.dll'))
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>$target</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><EnableNETAnalyzers>false</EnableNETAnalyzers></PropertyGroup>
  <ItemGroup>
    <Compile Include="Program.cs"/>
    <Compile Include="$source"/>
    <Compile Remove="$repo\Assets\Scripts\GameController*.cs"/>
    <Compile Remove="$repo\Assets\Scripts\GameMenus.cs"/>
    <Compile Remove="$repo\Assets\Scripts\GameEffects.cs"/>
    <Compile Remove="$repo\Assets\Scripts\GameAiMode.cs"/>
    <Compile Remove="$repo\Assets\Scripts\VTubeStudioUsbApiBridge.cs"/>
    <Compile Remove="$repo\Assets\Scripts\IPhoneGazeUdpReceiver.cs"/>
    <Reference Include="$managed"/>
  </ItemGroup>
</Project>
"@ | Set-Content (Join-Path $work 'Check.csproj') -Encoding UTF8
    '<configuration><packageSources><clear /></packageSources></configuration>' | Set-Content (Join-Path $work 'NuGet.Config') -Encoding UTF8
    @'
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

static class Check
{
    static readonly string[] CanonicalFirst16 = {
        "컴퓨터공학과", "스마트시스템공학과", "경영학과", "체육학과",
        "물리학과", "화학과", "생명과학과", "심리학과",
        "실용음악과", "기계공학과", "건축학과", "수학과",
        "사회복지학과", "미디어커뮤니케이션학과", "시각디자인학과", "연극영화과"
    };

    static void Require(bool ok, string msg) { if (!ok) throw new Exception(msg); }

    static void Main(string[] args)
    {
        // 표정 키는 눈동자 좌표 조회에 그대로 사용하고, 파일과 구도가 같을 때만 텍스처를 공유한다.
        foreach (string key in PortraitFaces.Face.Keys)
        {
            string neutral = Regex.Replace(key, "(Happy|Frown)Transparent$", "Transparent");
            if (key == neutral || !PortraitFaces.Face.ContainsKey(neutral)) continue;
            string file = System.IO.Path.Combine(args[0], key + ".png");
            string original = System.IO.Path.Combine(args[0], neutral + ".png");
            bool same = PortraitFaces.Face[key].Equals(PortraitFaces.Face[neutral])
                && System.IO.File.ReadAllBytes(file).AsSpan().SequenceEqual(System.IO.File.ReadAllBytes(original));
            Require(Professor.TexturePath(key) == (same ? neutral : key), "교수 이미지 공유 확인 필요 " + key);
        }
        Require(Professor.TexturePath("IconBook") == "IconBook", "일반 리소스의 경로 변경");
        var all = Stories.All;
        Require(all.Length >= CanonicalFirst16.Length, "Stories.All shrank below 16 faculties");
        for (int i = 0; i < CanonicalFirst16.Length; i++)
            Require(all[i].Name == CanonicalFirst16[i],
                "Stories.All[" + i + "] must stay '" + CanonicalFirst16[i] + "' (append-only for save/book compatibility), got '" + all[i].Name + "'");

        var seenProfs = new HashSet<string>();
        foreach (var s in all)
        {
            string ctx = s.Name;
            Require(s.Professors != null && s.Professors.Length == 2, ctx + ": must have 2 professors");
            foreach (var p in s.Professors)
                Require(seenProfs.Add(p.Name), ctx + ": duplicate professor name '" + p.Name + "'");

            Require(s.Slots != null && s.Slots.Length == 12, ctx + ": must have exactly 12 slots");
            int choices = 0, quizzes = 0, games = 0, negativeOptions = 0;
            var statCounts = new Dictionary<char, int> { { 'q', 0 }, { 't', 0 }, { 'i', 0 }, { 's', 0 } };

            for (int i = 0; i < s.Slots.Length; i++)
            {
                var slot = s.Slots[i];
                if (slot.Game != null)
                {
                    games++;
                    if (slot.Game.Kind == MiniGameKind.Cards && slot.Game.Pairs != null)
                        Require(slot.Game.Pairs.GetLength(0) == 6 && slot.Game.Pairs.GetLength(1) == 2,
                            ctx + " slot " + i + ": CardMatch Pairs must be 6x2");
                    if (statCounts.ContainsKey(slot.Stat)) statCounts[slot.Stat]++;
                }
                else if (slot.Major != null || slot.Minor != null)
                {
                    quizzes++;
                    Require(slot.Major != null && slot.Minor != null, ctx + " slot " + i + ": quiz slot needs both Major and Minor");
                    Require(slot.Major.Accepted != null && slot.Major.Accepted.Length > 0, ctx + " slot " + i + ": Major.Accepted empty");
                    foreach (string acc in slot.Major.Accepted)
                    {
                        Require(!string.IsNullOrEmpty(acc), ctx + " slot " + i + ": empty Accepted entry");
                        Require(acc == acc.ToLowerInvariant(), ctx + " slot " + i + ": Accepted '" + acc + "' must be lowercase");
                        Require(!Regex.IsMatch(acc, @"\s"), ctx + " slot " + i + ": Accepted '" + acc + "' must have no whitespace");
                    }
                    Require(slot.Minor.Options != null && slot.Minor.Options.Length >= 2, ctx + " slot " + i + ": Minor.Options < 2");
                    Require(slot.Minor.Answer >= 0 && slot.Minor.Answer < slot.Minor.Options.Length, ctx + " slot " + i + ": Minor.Answer out of range");
                    if (statCounts.ContainsKey(slot.Stat)) statCounts[slot.Stat]++;
                }
                else if (slot.Options != null)
                {
                    choices++;
                    Require(slot.Options.Length >= 2 && slot.Options.Length <= 3, ctx + " slot " + i + ": 2..3 options");
                    Require(slot.Scores != null && slot.Scores.Length == 2, ctx + " slot " + i + ": 2 professor score rows");
                    Require(slot.Stats != null && slot.Stats.Length == slot.Options.Length, ctx + " slot " + i + ": Stats length mismatch");
                    Require(slot.Replies != null && slot.Replies.Length == 2, ctx + " slot " + i + ": 2 professor reply rows");
                    for (int p = 0; p < 2; p++)
                    {
                        Require(slot.Scores[p].Length == slot.Options.Length, ctx + " slot " + i + ": Scores length mismatch");
                        Require(slot.Replies[p].Length == slot.Options.Length, ctx + " slot " + i + ": Replies length mismatch");
                        foreach (int sc in slot.Scores[p])
                        {
                            Require(sc >= -2 && sc <= 2, ctx + " slot " + i + ": score " + sc + " out of [-2, 2]");
                            if (sc < 0) negativeOptions++;
                        }
                    }
                    foreach (char st in slot.Stats)
                        if (statCounts.ContainsKey(st)) statCounts[st]++;
                }
                else
                {
                    throw new Exception(ctx + " slot " + i + ": empty slot");
                }
            }

            bool hasLecture = s.Slots.Any(x => x.Game != null && x.Game.Kind == MiniGameKind.Lecture);
            Require(choices == 6, ctx + ": expected 6 choice slots, got " + choices);
            if (hasLecture)
            {
                Require(quizzes == 2 && games == 4, ctx + ": Lecture faculty must have 2 quiz + 4 minigame slots, got " + quizzes + "/" + games);
            }
            else
            {
                Require(quizzes == 3 && games == 3, ctx + ": expected 3 quiz + 3 minigame slots, got " + quizzes + "/" + games);
            }
            Require(negativeOptions >= 2, ctx + ": expected >= 2 negative score entries");
            foreach (var kv in statCounts)
                Require(kv.Value >= 3, ctx + ": stat '" + kv.Key + "' appears only " + kv.Value + " times (need >= 3)");

            // Endings: 8 names, 8 texts each with exactly one '교수님:' line, 2x8 EndingLines.
            Require(s.EndingNames != null && s.EndingNames.Length == 8, ctx + ": 8 EndingNames");
            Require(s.EndingText != null && s.EndingText.Length == 8, ctx + ": 8 EndingText");
            Require(s.EndingLines != null && s.EndingLines.Length == 2 && s.EndingLines[0].Length == 8 && s.EndingLines[1].Length == 8,
                ctx + ": 2x8 EndingLines");
            for (int e = 0; e < 8; e++)
            {
                int profLines = Regex.Matches(s.EndingText[e] ?? "", @"(?m)^교수님:").Count;
                Require(profLines == 1, ctx + " ending " + e + ": expected exactly 1 '교수님:' line, found " + profLines);
            }

            // ExperiencedDialogue must match Dialogue chapter line counts when provided.
            if (s.ExperiencedDialogue != null)
            {
                Require(s.ExperiencedDialogue.Length == s.Dialogue.Length, ctx + ": ExperiencedDialogue chapter count mismatch");
                for (int c = 0; c < s.Dialogue.Length; c++)
                    Require(s.ExperiencedDialogue[c].Length == s.Dialogue[c].Length,
                        ctx + " ch" + c + ": ExperiencedDialogue line count mismatch");
            }
        }

        Console.WriteLine("PASS: StoryInvariants verified " + all.Length + " faculties (append-only order, 12 slots, stats, quiz Accepted, 8 endings, experienced parity).");
    }
}
'@ | Set-Content (Join-Path $work 'Program.cs') -Encoding UTF8
    & dotnet run --project (Join-Path $work 'Check.csproj') --verbosity quiet -- (Join-Path $repo 'Assets/Resources')
    if ($LASTEXITCODE -ne 0) { throw "StoryInvariants checks failed; diagnostics at $work" }
}
finally {
    if (Test-Path $work) { Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue }
}
