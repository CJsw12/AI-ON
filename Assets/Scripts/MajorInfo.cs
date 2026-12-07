using System.Collections.Generic;

// 학과 정보 카드(예비 신입생용): 주요 교과목, 관련 자격, 진출 직업, 도움이 되는 고교 과목, 맞는 사람.
// Keyed by Story.Name. Checked 2026-12-02 against 커리어넷 대학교 학과정보 (한국직업능력연구원; the 공공데이터포털
// "교육부_커리어넷_학과정보" set is marked 이용허락범위 제한 없음). Facts are summarised in our own words, not copied,
// and the card names the source. The site gives no year-by-year plan, so the card shows courses without years.
// Two game departments have no page of the same name: 스마트시스템공학과 uses 로봇공학과, 미디어커뮤니케이션학과 uses 신문방송학과.
public static class MajorInfo
{
    public sealed class Entry
    {
        public string Summary;          // one line: what the department studies
        public string Courses;          // 주요 교과목 as listed by the source
        public string Licenses;         // 관련 자격 as listed by the source
        public string Careers;          // 진출 직업·분야
        public string HighSchool;       // helpful high-school subjects (2022 개정 교육과정 names, as on the source)
        public string FitFor;           // who tends to enjoy it (summarised)
        public string Source;           // the official page this entry was checked against (shown as 출처)
        public string Url;              // source URL for the general curriculum information
        public string Search;           // what to search on the site if the QR can't be used
    }

    const string Career = "커리어넷 대학교 학과정보(한국직업능력연구원)";
    const string CollegeGuideUrl = "https://www.mjc.ac.kr/ibuilder.do?menu_idx=100";
    // 학과소개 tab of the department on www.mjc.ac.kr (facultyType codes read from each page's title, 2026-12-07).
    static string Intro(string facultyType) => "https://www.mjc.ac.kr/faculty/facultyIntro.do?facultyType=" + facultyType + "&facultyContent=01";
    const string AiSoftware = "AI·SW융합학부", SmartSystems = "스마트시스템공학부", BusinessHumanLife = "경영·휴먼라이프학부", ArtsHealth = "예술·건강학부";

    // Game departments that 명지전문대학 runs (same name or the same field under its own name), checked 2026-12-07 against
    // 학부/학과소개 (www.mjc.ac.kr menu_idx=100): the QR opens that department's 학과소개 page on www.mjc.ac.kr.
    // The rest (스마트시스템공학과, 심리학과, 건축학과, 미디어커뮤니케이션학과, 물리·화학·생명과학·수학) are not run there,
    // so their QR opens the 커리어넷 학과정보 page the card was written from (Entry.Url).
    static readonly Dictionary<string, (string Faculty, string Name, string Url)> CollegeDepartments = new Dictionary<string, (string, string, string)>
    {
        ["컴퓨터공학과"] = (AiSoftware, "컴퓨터공학과", Intro("A07")),
        ["기계공학과"] = (SmartSystems, "기계공학과", Intro("A02")),
        ["경영학과"] = (BusinessHumanLife, "경영학과", Intro("B01")),
        ["사회복지학과"] = (BusinessHumanLife, "사회복지과", Intro("B04")),
        ["체육학과"] = (ArtsHealth, "사회체육과", Intro("D06")),
        ["실용음악과"] = (ArtsHealth, "실용음악과", Intro("D05")),
        ["시각디자인학과"] = (ArtsHealth, "커뮤니케이션디자인과", Intro("D03")),
        ["연극영화과"] = (ArtsHealth, "연극영상학과", Intro("D07"))
    };

    public static (string Label, string Url) CollegeLink(string major)
    {
        if (major != null && CollegeDepartments.TryGetValue(major, out var department))
            return ("명지전문대학 " + department.Faculty + " · " + department.Name, department.Url);
        if (major != null && Entries.TryGetValue(major, out var entry))
            return ("커리어넷 학과정보 · " + entry.Search.Replace("커리어넷 ", ""), entry.Url);
        return ("명지전문대학 학부/학과소개", CollegeGuideUrl);
    }
    static string Page(int seq) => "https://www.career.go.kr/cloud/w/major/uView?seq=" + seq;

    static readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>
    {
        ["컴퓨터공학과"] = new Entry {
            Summary = "컴퓨터 시스템과 소프트웨어가 동작하는 원리를 배우고 프로그램을 설계·개발해요.",
            Courses = "운영체제, 소프트웨어 공학, 자료구조와 실험, 임베디드시스템, 데이터베이스",
            Licenses = "정보처리기사, 정보통신기사, 리눅스마스터, 네트워크관리사",
            Careers = "인공지능·빅데이터 전문가, 정보보호 전문가, 프로그래머, 모바일 앱 개발자, 클라우드·네트워크 엔지니어",
            HighSchool = "대수, 확률과 통계, 미적분Ⅰ, 물리학, 정보, 인공지능 기초, 데이터 과학",
            FitFor = "새 기술에 관심이 많고, 논리적으로 생각하며 프로그래밍을 꾸준히 익힐 수 있는 사람",
            Source = Career + " · 컴퓨터공학과", Url = Page(569), Search = "커리어넷 컴퓨터공학과" },
        ["스마트시스템공학과"] = new Entry {
            Summary = "센서·전자회로·제어·프로그래밍을 묶어 스스로 판단하고 움직이는 로봇과 장치를 만들어요.",
            Courses = "제어로봇공학, 공학설계, 전자회로, 센서공학, 프로그래밍 언어 개론 및 실습",
            Licenses = "로봇기구개발기사, 로봇하드웨어개발기사, 메카트로닉스기사, 전자기사",
            Careers = "로봇공학자·로봇연구원, 드론 전문가, 무인자동차 엔지니어, 의료기기 개발자, 전자계측제어 기술자",
            HighSchool = "대수, 미적분Ⅰ·Ⅱ, 기하, 정보, 로봇과 공학세계, 인공지능 기초, 창의 공학 설계",
            FitFor = "기계·로봇·AI를 좋아하고, 물리와 수학을 바탕으로 끈기 있게 실험하는 사람",
            Source = Career + " · 로봇공학과(같은 이름의 학과가 없어 가장 가까운 학과로 대조)", Url = Page(10116), Search = "커리어넷 로봇공학과" },
        ["경영학과"] = new Entry {
            Summary = "기업이 사람·돈·정보를 관리해 성과를 내는 방법(인사·마케팅·재무 등)을 배워요.",
            Courses = "인사관리, 마케팅관리, 기업윤리, 재무관리, 경영과학",
            Licenses = "공인회계사, 세무사, 경영지도사, 공인노무사, 물류관리사",
            Careers = "경영컨설턴트, 회계사·세무사, 증권분석가·펀드매니저, 시장조사 전문가, 무역 전문가",
            HighSchool = "확률과 통계, 경제, 경제 수학, 사회와 문화, 금융과 경제생활, 데이터 과학",
            FitFor = "팀으로 목표를 세워 성과를 내는 걸 좋아하고, 유연하고 사교적인 사람",
            Source = Career + " · 경영학과", Url = Page(23), Search = "커리어넷 경영학과" },
        ["체육학과"] = new Entry {
            Summary = "운동하는 몸의 원리와 스포츠를 지도·관리하는 방법을 과학적으로 배워요.",
            Courses = "운동생리학, 운동역학, 운동영양학, 체육원리, 사회체육론, 스포츠심리학",
            Licenses = "경기지도자, 생활스포츠지도사, 스포츠경영관리사",
            Careers = "감독·코치, 체육교사, 스포츠 강사, 운동처방사, 스포츠 관리자, 프로스포츠 구단",
            HighSchool = "생명과학, 물리학, 세포와 물질대사, 역학과 에너지, 사회와 문화, 실용 통계",
            FitFor = "운동을 좋아하고, 꾸준한 훈련을 견딜 체력과 끈기가 있는 사람",
            Source = Career + " · 체육학과", Url = Page(552), Search = "커리어넷 체육학과" },
        ["물리학과"] = new Entry {
            Summary = "힘·에너지·빛·물질의 기본 법칙을 수학과 실험으로 탐구해요.",
            Courses = "역학, 양자역학, 열물리학, 양자광학, 입자물리학",
            Licenses = "원자력기사, 방사선비파괴검사기사, 변리사",
            Careers = "반도체·광학·정보통신·원자력 기업 연구원, 정부 연구기관 연구원, 인공위성 개발원, 교수",
            HighSchool = "물리학, 화학, 미적분Ⅰ·Ⅱ, 기하, 역학과 에너지, 전자기와 양자",
            FitFor = "자연 현상에 호기심이 많고, 수리력과 논리력으로 한 분야를 깊이 파고드는 사람",
            Source = Career + " · 물리학과", Url = Page(177), Search = "커리어넷 물리학과" },
        ["화학과"] = new Entry {
            Summary = "물질의 구조와 성질, 물질이 반응해 바뀌는 원리를 실험으로 배워요.",
            Courses = "무기화학, 물리화학, 분석화학, 유기화학, 환경화학",
            Licenses = "화공기사, 대기환경기사, 수질환경기사, 화약류관리기사",
            Careers = "석유화학·화장품·반도체 기업 연구원, 화학 연구소 연구원, 재료공학 기술자",
            HighSchool = "화학, 물리학, 생명과학, 물질과 에너지, 화학 반응의 세계",
            FitFor = "화학 변화의 원리가 궁금하고, 끈기 있게 분석하는 사람",
            Source = Career + " · 화학과", Url = Page(649), Search = "커리어넷 화학과" },
        ["생명과학과"] = new Entry {
            Summary = "세포·유전부터 생태까지 생명 현상의 원리를 관찰과 실험으로 연구해요.",
            Courses = "세포생물학, 유전학, 일반생태학 및 실험, 식물분류학 및 실험, 동물형태학 및 실험",
            Licenses = "생물공학기사, 생물분류기사, 임상병리기사, 식품기사",
            Careers = "바이오의약품 연구원, 생명과학 시험원, 생명정보학자, 생물학 연구원",
            HighSchool = "생명과학, 화학, 세포와 물질대사, 생물의 유전",
            FitFor = "생명 현상에 관심이 많고, 같은 실험을 반복하며 꼼꼼히 분석하는 인내심이 있는 사람",
            Source = Career + " · 생명과학과", Url = Page(261), Search = "커리어넷 생명과학과" },
        ["심리학과"] = new Entry {
            Summary = "사람의 마음과 행동을 실험·조사 같은 과학적 방법으로 연구해요.",
            Courses = "사회심리, 생리심리, 성격심리, 인지심리, 심리조사법",
            Licenses = "임상심리사, 정신건강임상심리사, 청소년상담사, 직업상담사, 전문상담교사",
            Careers = "임상심리사, 심리치료사, 연구원, 언론인, 카피라이터, 작가",
            HighSchool = "확률과 통계, 생명과학, 사회와 문화, 인간과 심리, 윤리와 사상",
            FitFor = "사람의 마음과 관계에 관심이 깊고, 실험과 조사를 다룰 논리력이 있는 사람",
            Source = Career + " · 심리학과", Url = Page(330), Search = "커리어넷 심리학과" },
        ["실용음악과"] = new Entry {
            Summary = "대중음악의 이론과 연주·작곡·편곡을 배우고 합주로 작품을 완성해요.",
            Courses = "기초 실용음악이론, 앙상블, 가요작사법, 가요작곡법, 고급편곡법, 컴퓨터음악",
            Licenses = "(공식 자료에 지정된 관련 자격 없음)",
            Careers = "가수, 연주자, 편곡가, 음악교사 · 음반 제작사, 기획사, 공연장, 방송사",
            HighSchool = "음악 이론, 음악 연주와 창작, 시창·청음, 합창·합주, 음악과 미디어",
            FitFor = "대중음악에 관심이 많고, 이론과 실기 연습을 성실하게 이어 갈 수 있는 사람",
            Source = Career + " · 실용음악학과", Url = Page(329), Search = "커리어넷 실용음악학과" },
        ["기계공학과"] = new Entry {
            Summary = "기계를 설계하고 만들기 위해 힘·열·유체·재료의 원리를 배워요.",
            Courses = "기계공작법, 기계공학실험, 열역학, 재료역학, 유체역학",
            Licenses = "일반기계기사, 기계설계기사, 메카트로닉스기사, 공조냉동기계기사",
            Careers = "기계공학 기술자, 로봇공학자, 자동차·항공우주 엔지니어, 의료기기 개발자, 기계직 공무원",
            HighSchool = "대수, 미적분Ⅰ·Ⅱ, 기하, 물리학, 역학과 에너지, 로봇과 공학세계",
            FitFor = "기계 장치에 흥미가 있고, 수학·물리에 강하며 도면을 입체로 떠올릴 수 있는 사람",
            Source = Career + " · 기계공학과", Url = Page(86), Search = "커리어넷 기계공학과" },
        ["건축학과"] = new Entry {
            Summary = "사람이 머물 공간을 설계하고, 건축이 사회·문화와 어떻게 이어지는지 배워요.",
            Courses = "건축과 사회, 건축미학, 건축설계, 건축시공학, 건축조경",
            Licenses = "건축사, 건축기사",
            Careers = "건축사, 건축공학·구조·시공 기술자, 인테리어 디자이너, 리모델링 컨설턴트, 건축직 공무원",
            HighSchool = "대수, 미적분, 기하, 물리학, 사회와 문화, 도시의 미래 탐구, 창의 공학 설계",
            FitFor = "공간 감각과 미적 감각이 있고, 사회·예술 전반에 관심이 넓은 사람",
            Source = Career + " · 건축학과", Url = Page(20), Search = "커리어넷 건축학과" },
        ["수학과"] = new Entry {
            Summary = "수와 구조의 성질을 논리적으로 증명하고, 수학을 다른 분야에 응용해요.",
            Courses = "해석학, 대수학, 기하학, 수치해석, 수학사",
            Licenses = "보험계리사, 손해사정사, 사회조사분석사",
            Careers = "수학교사, 금융자산운용가, 보험 관리자, 연구원 · 보험사, 증권사, 은행, ICT 기업",
            HighSchool = "대수, 미적분Ⅰ·Ⅱ, 확률과 통계, 기하, 인공지능 수학",
            FitFor = "답보다 증명 과정을 즐기고, 논리력·분석력이 있는 사람",
            Source = Career + " · 수학과", Url = Page(298), Search = "커리어넷 수학과" },
        ["사회복지학과"] = new Entry {
            Summary = "어려움을 겪는 사람과 지역사회를 돕는 복지 제도와 실천 방법을 배워요.",
            Courses = "사회복지개론, 사회복지정책론, 사회복지법제, 지역사회복지론, 자원봉사론",
            Licenses = "사회복지사, 청소년상담사, 직업상담사",
            Careers = "사회복지사, 상담 전문가, 복지행정가 · 지방자치단체, 국민건강보험공단, 사회적 기업",
            HighSchool = "사회와 문화, 현대사회와 윤리, 법과 사회, 인간과 심리, 사회문제 탐구",
            FitFor = "다른 사람에게 관심이 많고 돕는 일을 좋아하며, 사회문제를 넓게 보는 사람",
            Source = Career + " · 사회복지학과", Url = Page(240), Search = "커리어넷 사회복지학과" },
        ["미디어커뮤니케이션학과"] = new Entry {
            Summary = "신문·방송·인터넷 미디어로 정보를 취재하고 전달하는 방법과 그 영향을 배워요.",
            Courses = "매스컴원론, 취재보도론, 언론윤리, 방송저널리즘, 언론법",
            Licenses = "사회조사분석사, 방송통신기사, 멀티미디어콘텐츠제작전문가",
            Careers = "신문·방송 기자, 아나운서, PD, 방송작가, 광고·홍보 전문가, 영상 콘텐츠 제작자",
            HighSchool = "문학, 독서와 작문, 화법과 언어, 사회와 문화, 정치, 인간과 심리",
            FitFor = "사회 흐름에 관심이 많고, 글쓰기와 영상 표현을 즐기는 사람",
            Source = Career + " · 신문방송학과(같은 이름의 학과가 없어 가장 가까운 학과로 대조)", Url = Page(322), Search = "커리어넷 신문방송학과" },
        ["시각디자인학과"] = new Entry {
            Summary = "글자·이미지·색으로 정보와 메시지를 시각적으로 전달하는 방법을 배워요.",
            Courses = "기초조형, 디자인 드로잉, 시각디자인, 타이포그래피, 컴퓨터 표현기법",
            Licenses = "시각디자인산업기사, 컴퓨터그래픽스운용기사, 웹디자인기능사, 컬러리스트기사",
            Careers = "광고·편집·웹 디자이너, 모바일 인터페이스 디자이너, 영상 디자이너, 게임 그래픽 디자이너",
            HighSchool = "미술, 미술 창작, 미술 감상과 비평, 미술과 매체, 정보",
            FitFor = "상상력과 감성이 풍부하고, 생각을 이미지로 만들어 표현하는 걸 즐기는 사람",
            Source = Career + " · 시각디자인학과", Url = Page(309), Search = "커리어넷 시각디자인학과" },
        ["연극영화과"] = new Entry {
            Summary = "연기·희곡·무대·영화를 이론과 실습으로 배우고 공연과 영상 작품을 만들어요.",
            Courses = "즉흥연기, 희곡분석, 무대미술의 이해, 뮤지컬양식론, 영화사, 영화작가론",
            Licenses = "방송영상기사, 멀티미디어콘텐츠제작전문가",
            Careers = "연극·영화·뮤지컬 배우, 성우, CF 감독 · 영화·공연 제작사, 연예기획사, 방송국, 극단",
            HighSchool = "연극, 연기, 연극과 몸, 연극과 말, 무대 미술과 기술, 문학과 영상",
            FitFor = "종합예술에 폭넓게 관심이 있고, 긴 실습을 견디며 팀과 협업할 수 있는 사람",
            Source = Career + " · 연극영화학과", Url = Page(352), Search = "커리어넷 연극영화학과" },
    };

    public static bool TryGet(string department, out Entry entry) => Entries.TryGetValue(department, out entry);
}
