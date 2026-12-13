$ErrorActionPreference = 'Stop'
# 실제 대사 기록 코드를 실행하고 Unity의 텍스트 측정과 그리기만 대체한다.
$source = Get-Content (Join-Path $PSScriptRoot '../Assets/Scripts/GameMenus.cs') -Encoding UTF8 -Raw
$start = $source.IndexOf('    // ---- Backlog')
$methods = $source.Substring($start, $source.IndexOf('    // ---- Minigame practice') - $start)
$probe = @'
using System;
using System.Collections.Generic;
public class BacklogProbe {
    class Rect {
        public float x, y, width, height, xMax;
        public Rect(float a,float b,float c,float d) { x=a; y=b; width=c; height=d; xMax=x+width; }
    }
    enum GUIStyle { none }
    enum TextAnchor { MiddleCenter, UpperLeft }
    enum FontStyle { Bold }
    class GUI {
        public static Rect BeginScrollView(Rect view, Rect scroll, params object[] rest) { return scroll; }
        public static void EndScrollView() {}
    }
    class Mathf {
        public static float Max(float a,float b) { return Math.Max(a,b); }
        public static float Clamp(float a,float b,float c) { return Math.Min(c,Math.Max(a,b)); }
    }
    class NovelUI {
        public const int Soft=0, Plum=0, Berry=0, Blush=0, Pink=0;
        public static int Calls;
        public static string Last;
        public static void Fill(params object[] args) {}
        public static void Pill(params object[] args) {}
        public static void Label(Rect r,string text,params object[] args) { Last=text; }
        public static float Height(string s,int font,int size,float w) { Calls++; return s.Length > 10 ? 48 : 24; }
    }
    int SpeakerTag(string s) { return 0; }
    int SpeakerInk(string s) { return 0; }
    bool Panel(params object[] args) { return true; }
    Rect backlogScroll = new Rect(0,0,0,0);
    List<string[]> backlog = new List<string[]>();

    void Draw(int calls, string last, float y) {
        NovelUI.Calls=0;
        NovelUI.Last=null;
        Backlog();
        if (NovelUI.Last!=last || backlogScroll.y!=y || NovelUI.Calls!=calls)
            throw new Exception("마지막 줄 / 스크롤 / 높이 측정 횟수 = "+NovelUI.Last+" / "+backlogScroll.y+" / "+NovelUI.Calls);
    }
    public void Check() {
        for(int i=0;i<300;i++) AddToBacklog(i.ToString(),"교수",i.ToString());
        Draw(300,"6",0);
        Draw(0,"6",0);
        backlogScroll.y=float.MaxValue;
        Draw(0,"299",28140);
        AddToBacklog("42","교수","길이가 긴 대사로 바꾸기",true);
        backlogScroll.y=float.MaxValue;
        Draw(300,"길이가 긴 대사로 바꾸기",28164);
        AddToBacklog("300","나레이션","추가");
        if(backlog.Count!=300 || backlog[0][0]!="1") throw new Exception("최대 300개 유지");
        Draw(300,"추가",28122);
        AddToBacklog("300","교수","무시");
        Draw(0,"추가",28122);
        backlog.Clear();
        AddToBacklog("42","나레이션","다시 시작");
        Draw(1,"다시 시작",0);
    }
'@
Add-Type -TypeDefinition ($probe + $methods + '}')
[BacklogProbe]::new().Check()
Write-Host '대사 기록 표시와 높이 계산 검증 통과'
