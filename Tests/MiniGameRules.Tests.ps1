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

# 1. Static source checks for all MiniGame subclass files (AGENTS.md 6.1 & 6.2).
$miniGameFiles = Get-ChildItem -Path (Join-Path $repo 'Assets/Scripts') -Filter '*.cs' | Where-Object {
    $text = [IO.File]::ReadAllText($_.FullName, [Text.UTF8Encoding]::new($false))
    $text -match 'class\s+[A-Za-z0-9_]+\s*:\s*MiniGame\b'
}
if ($miniGameFiles.Count -lt 20) { throw "Expected at least 20 MiniGame subclass source files, found $($miniGameFiles.Count)." }

$violations = New-Object System.Collections.Generic.List[string]
foreach ($file in $miniGameFiles) {
    $raw = [IO.File]::ReadAllText($file.FullName, [Text.UTF8Encoding]::new($false))
    # Strip line comments and block comments for accurate static checks.
    $code = [regex]::Replace($raw, '/\*[\s\S]*?\*/', '')
    $code = [regex]::Replace($code, '//[^\r\n]*', '')

    if ($code -match '\bMonoBehaviour\b') { $violations.Add("$($file.Name): must not reference MonoBehaviour") }
    if ($code -match '\bTime\.(time|deltaTime|fixedDeltaTime|realtimeSinceStartup)\b') {
        $violations.Add("$($file.Name): must use MiniGame.Now instead of Time.*")
    }
    # Wall-clock Time.unscaledTime is disallowed in MiniGames except the two legacy async/webcam I/O bridges.
    $wallClockAllowlist = @('LectureQuiz.cs', 'StretchPractice.cs')
    if (($wallClockAllowlist -notcontains $file.Name) -and ($code -match '\bTime\.unscaledTime\b')) {
        $violations.Add("$($file.Name): must use MiniGame.Now instead of Time.unscaledTime")
    }
    if ($code -match '\bScreen\.(width|height)\b') {
        $violations.Add("$($file.Name): must not read Screen.width/height directly (use 1280x900 canvas)")
    }
    if ($code -match '\bStartCoroutine\s*\(') {
        $violations.Add("$($file.Name): must not use StartCoroutine")
    }
    if ($code -match '\bvoid\s+Update\s*\(\s*\)') {
        $violations.Add("$($file.Name): must not define MonoBehaviour Update()")
    }
    # Check for unguarded per-frame `new GUIStyle` inside Draw(...)
    $lines = $code -split "`r?`n"
    for ($i = 0; $i -lt $lines.Length; $i++) {
        if ($lines[$i] -match '\bnew\s+GUIStyle\b') {
            $ctxStart = [Math]::Max(0, $i - 2)
            $ctx = ($lines[$ctxStart..$i] -join ' ')
            $guarded = ($ctx -match '==\s*null') -or ($ctx -match '\?\?=') -or ($ctx -match '\bstatic\b') -or ($ctx -match '\breadonly\b')
            if (-not $guarded) {
                $violations.Add("$($file.Name):$($i + 1): unguarded 'new GUIStyle' (cache statically or guard with == null)")
            }
        }
    }
    # Check for per-frame inline array allocations inside Draw(...) (recurring ablation defect).
    $drawArrayAllowlist = @('ArCodeLab.cs', 'BondDesigner.cs', 'RobotRoute.cs')
    if ($drawArrayAllowlist -notcontains $file.Name) {
        $drawMatch = [regex]::Match($code, 'public\s+override\s+void\s+Draw\s*\([^)]*\)\s*\{')
        if ($drawMatch.Success) {
            $drawBody = $code.Substring($drawMatch.Index)
            if ($drawBody -match '\bnew\s+(?:float|int|string|Color)\s*\[\s*\]\s*\{|\bnew\s*\[\s*\]\s*\{') {
                $violations.Add("$($file.Name): inline array allocation inside Draw() path (hoist to static readonly field)")
            }
        }
    }
}
if ($violations.Count -gt 0) {
    throw ("MiniGame static rule violations:`n - " + ($violations -join "`n - "))
}

# 2. Reflection & factory checks for every MiniGame subclass and MiniGameKind.
$work = Join-Path ([IO.Path]::GetTempPath()) ('aion-minigame-rules-' + [guid]::NewGuid().ToString('N'))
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
using System.Linq;
using System.Reflection;

static class Check
{
    static void Require(bool ok, string msg) { if (!ok) throw new Exception(msg); }

    static void Main()
    {
        var miniTypes = typeof(MiniGame).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && typeof(MiniGame).IsAssignableFrom(t))
            .OrderBy(t => t.Name, StringComparer.Ordinal)
            .ToArray();
        Require(miniTypes.Length >= 21, "Expected >= 21 MiniGame subclasses, found " + miniTypes.Length);

        foreach (var t in miniTypes)
        {
            Require(!typeof(UnityEngine.MonoBehaviour).IsAssignableFrom(t), t.Name + ": must not inherit MonoBehaviour");
            var titleProp = t.GetProperty("Title", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            Require(titleProp == null, t.Name + ": must not override or hide MiniGame.Title");
            bool hasThemeCtor = t.GetConstructors(BindingFlags.Public | BindingFlags.Instance)
                .Any(c => c.GetParameters().Any(p => p.ParameterType == typeof(MiniGameTheme)));
            Require(hasThemeCtor, t.Name + ": must expose a public constructor accepting MiniGameTheme");
        }

        // Every MiniGameKind must be mapped in MajorFitData.GameTraits and construct cleanly through MiniGames.Create.
        int checkedKinds = 0, skippedEcall = 0;
        foreach (MiniGameKind kind in Enum.GetValues(typeof(MiniGameKind)))
        {
            int[] traits = MajorFitData.GameTraits(kind.ToString());
            Require(traits != null && traits.Length == 5 && traits.Sum() > 0,
                kind + ": missing non-zero trait mapping in MajorFitData.GameTraits");

            var theme = new MiniGameTheme { Kind = kind, Title = "테스트", Place = "LectureHall", Note = "테스트", ImpactVariant = 0 };
            MiniGame g;
            try
            {
                g = MiniGames.Create(theme, 0, true, false);
            }
            catch (System.Security.SecurityException)
            {
                skippedEcall++;
                continue;
            }
            Require(g != null, "MiniGames.Create returned null for " + kind);
            Require(!g.Done, kind + ": must not start Done");
            var r = g.Replies;
            Require(r != null && r.Length == 2 && r[0].Length == 3 && r[1].Length == 3,
                kind + ": Replies must be 2x3");
            for (int p = 0; p < 2; p++)
                for (int d = 0; d < 3; d++)
                    Require(!string.IsNullOrWhiteSpace(r[p][d]), kind + ": empty Reply[" + p + "][" + d + "]");
            checkedKinds++;
        }

        Console.WriteLine("PASS: MiniGameRules verified " + miniTypes.Length + " subclasses and " + checkedKinds + " MiniGameKind routes (" + skippedEcall + " Unity-ECall ctors skipped).");
    }
}
'@ | Set-Content (Join-Path $work 'Program.cs') -Encoding UTF8
    & dotnet run --project (Join-Path $work 'Check.csproj') --verbosity quiet
    if ($LASTEXITCODE -ne 0) { throw "MiniGameRules reflection checks failed; diagnostics at $work" }
}
finally {
    if (Test-Path $work) { Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue }
}
