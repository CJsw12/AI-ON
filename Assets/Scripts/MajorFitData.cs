using System;
using System.Collections.Generic;

// 과목·준비 팁·태그의 출처와 추정 여부는 각 항목 주석에 기록한다.
public sealed class MajorFitData
{
    public string Name;
    public string[] FirstYearCourses;
    public string Prep;
    public int[] Traits;
    static MajorFitData D(string name, string courses, string prep, params int[] traits)
    { return new MajorFitData { Name = name, FirstYearCourses = courses.Split(','), Prep = prep, Traits = traits }; }
    // 국내 대학 교육과정 웹 조사(2026-11-29, 에이전트), 추정 표시 항목 있음
    public static readonly MajorFitData[] All = {

        // 출처: 확인 인천대·명지대
        D("컴퓨터공학과", "C프로그래밍,컴퓨터공학개론,이산수학", "파이썬이나 C로 간단한 프로그램을 직접 짜 보세요.",2,2,1,0,0),
        // 출처: 추정 상명대 스마트정보통신공학 참고
        D("스마트시스템공학과", "C프로그래밍,회로이론,미분적분학", "아두이노로 LED·센서를 다뤄 보고 물리 전기 단원을 복습하세요.",1,2,1,0,0),
        // 출처: 확인 동서대 외
        D("경영학과", "경영학원론,회계원리,경제학원론", "경제 뉴스를 매일 읽고 확률과 통계를 복습해 두세요.",1,0,2,1,0),
        // 출처: 확인 군산대·전북대
        D("체육학과", "체육원리,수영,육상경기", "꾸준히 운동해 체력을 기르고 수영 기초를 익혀 두세요.",1,0,1,1,2),
        // 출처: 확인 고려대
        D("물리학과", "일반물리학및연습,일반물리학실험,미적분학및연습", "물리학Ⅰ·Ⅱ 역학과 미적분을 함께 풀어 보세요.",2,1,0,0,0),
        // 출처: 확인 상명대·순천향대
        D("화학과", "일반화학및실험1,미분적분학,일반물리학", "화학Ⅰ·Ⅱ 개념과 몰 계산을 다시 정리해 보세요.",2,1,0,0,1),
        // 출처: 확인 전북대·상명대
        D("생명과학과", "일반생물학및실험,일반화학및실험,미분적분학", "생명과학Ⅰ·Ⅱ와 화학Ⅰ을 복습하고 실험 보고서를 써 보세요.",2,1,1,0,0),
        // 출처: 일부 추정 아주대·영남대
        D("심리학과", "심리학개론,심리통계1,발달심리학", "확률과 통계를 복습하고 심리학 입문서를 한 권 읽어 보세요.",2,0,2,1,0),
        // 출처: 일부 추정 가톨릭관동대·명지대
        D("실용음악과", "시창청음1,전공실기1,실용음악화성학", "청음(계이름 받아쓰기)과 코드 이름 읽기를 연습하세요.",0,1,1,2,1),
        // 출처: 확인 조선대·명지대(미분적분학 1학년 배치 추정)
        D("기계공학과", "일반물리학및실험1,미분적분학,공학입문설계", "수학Ⅱ 미분·적분과 물리학Ⅰ 역학을 다시 풀어 보세요.",2,2,0,0,1),
        // 출처: 확인 서울시립대·한경국립대
        D("건축학과", "기초설계1,기초제도,건축과컴퓨터", "관심 건물을 찾아가 스케치하고 평면도를 따라 그려 보세요.",1,2,1,2,0),
        // 출처: 확인 명지대
        D("수학과", "미분적분학,선형대수학,집합론", "증명을 스스로 써 보며 집합·명제 단원을 다지세요.",2,0,1,0,0),
        // 출처: 확인 동서대·삼육대
        D("사회복지학과", "사회복지학개론,인간행동과사회환경,심리학의이해", "지역 복지관 봉사로 현장을 겪어 보고 사회문화를 복습하세요.",1,0,2,1,0),
        // 출처: 일부 추정 명지대 디지털미디어학부
        D("미디어커뮤니케이션학과", "미디어의이해,커뮤니케이션이론,미디어와사회", "관심 이슈로 짧은 기사나 영상을 직접 만들어 보세요.",1,1,2,2,0),
        // 출처: 확인 건국대·한성대
        D("시각디자인학과", "컨셉드로잉1,시각기초디자인1,타이포그래피", "매일 10분 드로잉하고 좋아하는 포스터 글꼴을 따라 그려 보세요.",0,2,1,2,0),
        // 출처: 확인 동서대·명지대
        D("연극영화과", "기초연기1,호흡과발성1,영상기초워크샵1", "희곡·영화를 보고 감상문을 쓰고 대사를 소리 내 읽어 보세요.",0,1,2,2,1)
    };
    public static MajorFitData Find(string name) { foreach (var d in All) if (d.Name == name) return d; return null; }
    // MiniGameKind 이름을 사용해 순수 로직을 Unity 및 미니게임 구현과 분리한다.
    public static int[] GameTraits(string kind)
    {
        switch (kind) {
        case "Cards": case "BugHunt": case "PriceTag": case "Cashier": case "Molecule": case "Indicator": case "Microscope": case "BasePair": case "Stroop": case "Observation": case "Lecture": return new[]{2,0,0,0,0};
        case "Timing": case "Rhythm": case "Tray": case "ImpactLab": return new[]{0,1,0,0,2};
        case "Coffee": case "Route": case "CircuitProbe": return new[]{1,2,0,0,0};
        case "Chord": case "Mixer": return new[]{0,1,0,2,0};
        default: return new int[5];
        }
    }
}
