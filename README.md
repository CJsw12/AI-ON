<div align="center">

<img src="Assets/Branding/CampusHeartIcon.png" alt="AI-ON 두근두근 캠퍼스" width="128" />

# AI-ON · 두근두근 캠퍼스

**16개 학과 · 32명의 교수님과 함께하는 AI · 멀티모달 대학 전공 체험 비주얼 노벨**

[![Unity](https://img.shields.io/badge/Unity-6000.3.23f1-000000?logo=unity&logoColor=white)](https://unity.com/)
[![Faculties](https://img.shields.io/badge/%ED%95%99%EA%B3%BC%20%C2%B7%20%EA%B5%90%EC%88%98-16%EA%B0%9C%20%ED%95%99%EA%B3%BC%20%C2%B7%2032%EB%AA%85-ff8fb1)](#16개-학과-및-교수님)
[![CI](https://github.com/CJsw12/AI-ON/actions/workflows/ci.yml/badge.svg)](https://github.com/CJsw12/AI-ON/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/CJsw12/AI-ON?color=8ec9ff)](https://github.com/CJsw12/AI-ON/releases)
[![License](https://img.shields.io/github/license/CJsw12/AI-ON?color=8fdcc0)](LICENSE)

<p>
  <a href="https://github.com/CJsw12/AI-ON/releases/download/v0.5.0-windows-build/DugeunCampus_20261213_Windows.zip">
    <img src="https://img.shields.io/badge/Windows_%EC%8B%A4%ED%96%89_%ED%8C%8C%EC%9D%BC_%EB%8B%A4%EC%9A%B4%EB%A1%9C%EB%93%9C-v0.5.0_%C2%B7_373MB-e0457b?style=for-the-badge&logo=windows&logoColor=white" alt="Windows 실행 파일 다운로드 (v0.5.0)" />
  </a>
  <a href="https://github.com/CJsw12/AI-ON/releases/latest">
    <img src="https://img.shields.io/badge/%EB%A6%B4%EB%A6%AC%EC%A6%88_%EC%95%88%EB%82%B4-Releases-555555?style=for-the-badge&logo=github&logoColor=white" alt="최신 릴리즈 안내" />
  </a>
</p>
<p><sub>Unity 설치 불필요 · Windows 10/11 (64-bit) · 압축 해제 후 <code>DugeunCampus_20261213/DugeunCampus.exe</code> 실행</sub></p>

<p>
  <a href="#실행-화면">📸 실행 화면</a> ·
  <a href="#주요-기능">✨ 주요 기능</a> ·
  <a href="#시스템-아키텍처">🏗️ 시스템 아키텍처</a> ·
  <a href="#핵심-코드-바로가기">🧭 핵심 코드</a> ·
  <a href="#빠른-시작">🚀 빠른 시작</a> ·
  <a href="#16개-학과-및-교수님">🏫 16개 학과</a> ·
  <a href="#팀원-및-개발자-가이드">👥 팀원 가이드</a> ·
  <a href="https://ai-on-aion-eea7.vercel.app">📊 통계 대시보드</a>
</p>

</div>

---

**AI-ON · 두근두근 캠퍼스**는 대학교 첫 학기 신입생이 되어 4개 학부 16개 학과 중 하나를 고르고, 성격이 다른 두 교수님(엄격한 원칙파 / 유쾌한 소통파)과 입학 OT부터 팀 프로젝트 마무리까지 6개 챕터를 함께하는 **진로 탐색 · 연애 시뮬레이션 비주얼 노벨**입니다.

AI 자유 대화와 음성(TTS/STT), 웹캠 기반 시선 추적·한국수어 지문자·자세 스트레칭, Wear OS 실시간 심박 연동, 전공 관심도 체크·학과 비교·궁합 리포트까지 하나의 Unity 1280×900 캔버스에서 체험할 수 있습니다.

> [!NOTE]
> AI·네트워크·웹캠·워치 같은 외부 장치가 없어도 오프라인 및 마우스 모드로 모든 핵심 스토리와 미니게임을 정상 플레이할 수 있습니다.

---

<a id="실행-화면"></a>
## 📸 실행 화면

| 타이틀 & 4개 학부 16개 학과 선택 | AI 자유 답변 & 교수 반응 (호감도 반영) |
| :---: | :---: |
| <img src="docs/images/screen-title.jpg" alt="타이틀 및 학과 선택 화면" width="100%" /> | <img src="docs/images/screen-ai-dialogue.jpg" alt="AI 자유 답변 및 교수 반응" width="100%" /> |
| **전공 미니게임 & 색약 보정 접근성 (4모드)** | **학과 정보 · 공식 대학 QR & 실시간 심박 HUD** |
| <img src="docs/images/screen-accessibility.jpg" alt="전공 미니게임 및 색약 보정 설정" width="100%" /> | <img src="docs/images/screen-major-info-qr.jpg" alt="학과 정보, 공식 QR 및 실시간 심박 HUD" width="100%" /> |
| **엔딩 뒤 학과 궁합 리포트 & 결과지 QR** | **체험자 플레이 통계 공개 대시보드** |
| <img src="docs/images/screen-fit-report.jpg" alt="학과 궁합 리포트" width="100%" /> | <img src="docs/images/screen-analytics.jpg" alt="체험자 플레이 통계 대시보드" width="100%" /> |

---

<a id="주요-기능"></a>
## ✨ 주요 기능

### 🎓 진로 · 전공 탐색
- **16개 학과 6챕터 스토리**: 공학·자연과학·인문사회·예체능 4개 학부의 학과별 전공 이야기를 경험자(전공자) / 입문자(비전공자) 난이도 분기로 플레이합니다.
- **전공 관심도 체크 & 맛보기**: 6문항 선택형 관심도 체크로 어울리는 학과 2곳을 추천받고, 본편에 앞서 학과 맛보기 · 두 학과 비교 · 학과 체험 지도로 빠르게 탐색할 수 있습니다.
- **엔딩 뒤 학과 궁합 리포트 & 공식 QR**: 플레이 데이터를 바탕으로 교수님이 전하는 맞춤 상담과 추천 학과 리포트를 확인하고, 명지전문대학 · 커리어넷 공식 학과 안내 QR로 바로 연결됩니다.

### 🤖 AI 대화 & 32명 풀 보이스
- **32명 교수 전용 초상화 & 풀 보이스**: 모든 교수님 전용 초상화(표정 변화 · 눈 애니메이션)와 음성(심한뫼 교수 + 31명 Azure 한국어 음성)을 지원합니다.
- **AI 자유 답변 & 실시간 TTS**: AI 모드에서 선택지 대신 직접 문장으로 답하면 교수님 성격에 맞춰 반응하고 실시간 TTS로 읽어 줍니다(실패 시 오프라인 fallback 유지).
- **로컬 음성 입력 & 진로 상담**: 로컬 Whisper(`faster-whisper`) 한국어 받아쓰기로 말해서 답할 수 있으며, 내 체험 기록을 바탕으로 한 AI 진로 상담도 제공합니다.

### 📷 멀티모달 & 공통 교양 체험
- **웹캠 / iPhone 시선 추적**: 눈빛 피하기 · 눈빛 맞추기 게임에서 선택 교수님의 눈 이미지와 시선 포인터를 활용한 인터랙션을 즐길 수 있습니다(마우스 모드 지원).
- **공통 교양 2종(수어 · 스트레칭)**: 모든 학과 스토리 2장 뒤 **한국수어 지문자** 체험(국립국어원 예시 영상과 내 손 골격 비교), 4장 뒤 **웹캠 자세 추적 스트레칭** 교양 수업을 거칩니다.
- **Galaxy Watch4 실시간 심박 연동 & AR 실습**: Wear OS 앱에서 UDP `11126`으로 심박을 전송해 우하단 실시간 심박 HUD와 심박 속마음 대사를 확인할 수 있으며, 컴퓨터공학과에서는 AR 코드 실행 실험실도 지원합니다.

### ♿ 편의성 · 접근성 · 플레이 통계
- **비주얼 노벨 편의 기능**: 저장 슬롯 5개, 엔딩 도감, 대사 기록, 읽은 대사 스킵, 학과별 미니게임 연습 모드를 제공합니다.
- **색약 보조 팔레트 4모드**: 기본 / 적색약 / 녹색약 / 청황색각 보조 팔레트와 색 이름 표시 토글을 지원합니다.
- **오프라인 · 시연 · 온라인 플레이 통계**: 월별 JSONL 기록과 로컬 시연 서버, 온라인 집계를 지원하며 [정적 통계 대시보드](https://ai-on-aion-eea7.vercel.app)에서 기록 파일을 분석할 수 있습니다.

---

<a id="플레이-흐름"></a>
## 🗺️ 플레이 흐름

```mermaid
flowchart LR
    T["타이틀"] --> M["관심도 체크 / 학과 맛보기 / 학과 비교"]
    T --> D["학과 · 난이도 · 교수 선택"]
    M --> D
    D --> C["챕터 1~6 (선택지 · 전공 퀴즈 · 미니게임)"]
    C --> G["공통 교양 (2장 뒤 수어 · 4장 뒤 스트레칭)"]
    G --> C
    C --> E["엔딩 & 학과 궁합 리포트 · 공식 학과 QR"]
```

- **챕터 구성**: 각 학과는 **6개 챕터 × 선택 자리 2개 = 12개 슬롯**으로 이루어집니다. 일반적으로 일반 선택지 6개 · 전공 퀴즈 3개 · 미니게임 3개로 구성되며, 일부 학과(예: 컴퓨터공학과)는 전공 강의 등 특화 슬롯을 포함합니다.
- **난이도 분기**: 경험자(전공자)는 단답형/심화 문제를 풀고, 입문자(비전공자)는 객관식과 친절한 안내 카드로 부담 없이 체험합니다.
- **엔딩 도감**: 교수님마다 **8개의 엔딩**이 준비되어 있습니다. 숨겨진 엔딩을 포함한 구체적 해금 조건은 스포일러 방지를 위해 공개하지 않습니다. 🤫

---

<a id="시스템-아키텍처"></a>
## 🏗️ 시스템 아키텍처

```mermaid
flowchart TB
    subgraph Client["Unity 6000.3.23f1 클라이언트 (1280x900 IMGUI)"]
        UI["스토리 · 미니게임 엔진 (GameController · Story · MiniGames)"]
        RULE["공정 채점 · 결정론적 Fallback (C# 규칙 엔진)"]
        REPORT["접근성 · 궁합 리포트 · 공식 QR (ColorVisionPalette · MajorFitReport)"]
    end

    subgraph AI["AI 대화 · 음성 파이프라인"]
        STT["로컬 Whisper STT (Tools/StorySpeech, CPU int8)"]
        PROXY["Cloudflare Worker 중계 (Server/ai-proxy/worker.js)"]
        TTS["32명 보이스 · 실시간 TTS (Azure Speech + 캐시)"]
    end

    subgraph Sensor["멀티모달 비전 · 웨어러블"]
        SIGN["MediaPipe 수어 21관절 (SignRuleClassifier + 57차원 k-NN)"]
        POSE["MediaPipe Pose 14관절 (StretchPractice)"]
        GAZE["웹캠 · iPhone 시선 추적 (GazeMapper)"]
        WATCH["Galaxy Watch4 Wear OS (UDP 11126 심박 · IMU)"]
    end

    subgraph Analytics["입학홍보 · 플레이 통계"]
        QR["명지전문대학 · 커리어넷 공식 안내"]
        DASH["로컬 시연 서버 (local-admin.mjs) · Vercel 대시보드"]
    end

    STT -->|"로컬 받아쓰기"| UI
    UI <-->|"자유 답변 · 진로 상담"| PROXY
    PROXY -->|"실시간 음성 합성"| TTS
    TTS -->|"음성 재생"| UI
    UI -->|"오류·지연 시 즉시 전환"| RULE

    SIGN --> UI
    POSE --> UI
    GAZE --> UI
    WATCH -->|"실시간 심박 HUD · 속마음"| UI

    REPORT --> QR
    UI -->|"익명 통계 JSONL · API"| DASH
```

- **결정론적 Fallback**: AI는 태도와 응답 여부만 판정하고 최종 호감도·성향 점수는 C# 규칙 엔진이 계산하며, 네트워크 지연이나 API 한도 초과 시 오프라인 선택지로 즉시 전환됩니다.
- **로컬 프라이버시 우선**: 웹캠 영상·음성 받아쓰기·관절 인식은 로컬에서 처리되며, 개인 원본 데이터는 외부로 전송하지 않습니다.
- **자동 회귀 검증**: PowerShell 회귀 테스트(Unity 불변식·수어 규칙·색약 대비·음성 커버리지)와 Node 통계 테스트로 변경 사항을 상시 검증합니다.

---

<a id="빠른-시작"></a>
## 🚀 빠른 시작

| 항목 | 사양 |
|---|---|
| **엔진** | **Unity 6000.3.23f1** (다른 버전으로 열면 프로젝트가 업그레이드되니 동일 버전을 사용해 주세요) |
| **OS** | Windows |
| **메인 씬** | `Assets/Scenes/Main.unity` |
| **화면** | IMGUI 1280×900 고정 논리 캔버스 (창 비율에 맞춰 레터박스 자동 적용) |

### 1. Unity 없이 바로 실행하기 (Windows)
1. [**`DugeunCampus_20261213_Windows.zip` 바로 다운로드 (`373.4 MB`)**](https://github.com/CJsw12/AI-ON/releases/download/v0.5.0-windows-build/DugeunCampus_20261213_Windows.zip) ([릴리즈 안내 보기](https://github.com/CJsw12/AI-ON/releases/latest))
2. 압축을 해제한 뒤 `DugeunCampus_20261213/DugeunCampus.exe`를 실행합니다.

### 2. Unity 에디터에서 실행 · 빌드하기
1. 저장소를 클론합니다.
   ```bash
   git clone https://github.com/CJsw12/AI-ON.git
   ```
2. **Unity Hub**에서 클론한 폴더를 **Unity 6000.3.23f1**로 엽니다.
3. Project 창에서 `Assets/Scenes/Main.unity`를 열고 상단 ▶ **Play** 버튼을 누릅니다.
4. **Windows 빌드**: `File → Build Profiles`에서 `Assets/Scenes/Main.unity` 씬 하나만 포함해 빌드합니다.
   - 모든 릴리즈 목록은 [GitHub Releases](https://github.com/CJsw12/AI-ON/releases)에서 확인할 수 있습니다.

---

<a id="16개-학과-및-교수님"></a>
## 🏫 16개 학과 및 교수님

4개 학부 **16개 학과**, 성격이 뚜렷한 **32명의 교수님**이 전용 초상화와 목소리로 함께합니다. 모든 학과에서 0번 교수님은 **엄격한 원칙파(`~합니다 / ~하세요`)**, 1번 교수님은 **유쾌한 소통파(`~해요 / ~죠!`)** 어조로 이야기합니다.

| 학부 | 개설 학과 (4개씩) |
|---|---|
| **공학부** | 컴퓨터공학과 · 스마트시스템공학과 · 기계공학과 · 건축학과 |
| **자연과학부** | 물리학과 · 화학과 · 생명과학과 · 수학과 |
| **인문사회학부** | 경영학과 · 심리학과 · 사회복지학과 · 미디어커뮤니케이션학과 |
| **예체능학부** | 체육학과 · 실용음악과 · 시각디자인학과 · 연극영화과 |

<details>
<summary>📋 전체 16개 학과 · 32명 교수님 · 스토리 구성 펼치기</summary>

| 학부 | 학과 | 첫 학기 이야기 | 엄격한 교수 (0) | 유쾌한 교수 (1) | 문제 (챕터) | 미니게임 (챕터) |
|---|---|---|---|---|---|---|
| 공학부 | **컴퓨터공학과** | 첫 코딩 수업과 팀 프로젝트 발표 | 심한뫼 | 이명희 | 3 · 6 | 용어 카드 2 · 버그 사냥 3 · 전공 강의 4 · 커피 5 |
| 공학부 | **스마트시스템공학과** | 정전된 OT에서 시작해 배달 로봇 "배달이" 살리기 | 박태준 | 최유나 | 3 · 4 · 5 | 고장 찾기 2 · 길 안내 3 · 커피 6 |
| 공학부 | **기계공학과** | 멈춘 기어박스를 다시 돌리기까지 | 탁기훈 | 하은별 | 2 · 3 · 6 | 공구 카드 1 · 드릴 타이밍 4 · 커피 5 |
| 공학부 | **건축학과** | 1:50 모형과 설계 크리틱 | 진서한 | 나윤슬 | 2 · 4 · 6 | 폼보드 타이밍 1 · 커피 3 · 건축 용어 카드 5 |
| 자연과학부 | **물리학과** | 축제에서 안전한 카트 운동 시연을 준비하는 첫 학기 | 오명환 | 임재하 | 1 · 3 · 5 | 쿠션 설계 2 · 렌즈 제동(F-t) 4 · 에너지 발사 6 |
| 자연과학부 | **화학과** | 첫날 분홍색으로 변한 플라스크, 축제 부스의 비밀 | 정도윤 | 오하람 | 2 · 4 · 6 | 분자 조립 1 · 커피 3 · 지시약 판별 4 |
| 자연과학부 | **생명과학과** | 연못의 개구리 알, 정전된 배양기, 효모 풍선 부스 | 문혜원 | 임초롱 | 1 · 4 · 6 | 현미경 2 · 커피 3 · 염기쌍 4 |
| 자연과학부 | **수학과** | √2 증명과 축제 포스터의 오류 | 구민석 | 설아라 | 1 · 3 · 6 | 기호 카드 2 · 귀납법 타이밍 4 · 계산대 5 |
| 인문사회학부 | **경영학과** | 지각한 OT에서 시작해 정문 앞 40년 된 "행운문구" 컨설팅 | 한석진 | 윤소희 | 1 · 3 · 6 | 커피 2 · 계산대 3 · 가격 정하기 5 |
| 인문사회학부 | **심리학과** | 반응 시간 실험과 연구 윤리, 확증 편향 | 오세린 | 배준우 | 1 · 4 · 6 | 스트룹 2 · 관찰 기록 3 · 커피 5 |
| 인문사회학부 | **사회복지학과** | 복지관 실습, 비밀보장과 자원 연계 | 권도경 | 백소담 | 2 · 4 · 6 | 용어 카드 1 · 경청 타이밍 3 · 커피 5 |
| 인문사회학부 | **미디어커뮤니케이션학과** | 학보사 · 채널 취재와 팩트체크 | 조민혁 | 송다온 | 1 · 4 · 6 | 팩트체크 카드 2 · 인터뷰 컷 타이밍 3 · 커피 5 |
| 예체능학부 | **체육학과** | 새벽 운동장 스트레칭, 발목 부상, 의자 안무 | 서진호 | 강하늘 | 2 · 4 · 5 | 스트레칭 리듬 1 · 식판 짜기 3 · 커피 5 |
| 예체능학부 | **실용음악과** | 믹싱 콘솔에서 축제 무대까지 | 신도윤 | 류보라 | 1 · 4 · 6 | 믹싱 콘솔 2 · 코드 진행 3 · 커피 5 |
| 예체능학부 | **시각디자인학과** | 그림 없는 포스터에서 공모전까지 | 남궁현 | 하은채 | 1 · 4 · 6 | 색채 카드 2 · 행간 타이밍 3 · 커피 5 |
| 예체능학부 | **연극영화과** | 단편영화 촬영과 막이 오르는 무대 | 엄태오 | 차유리 | 2 · 4 · 6 | 현장 용어 카드 1 · 액션 타이밍 3 · 커피 5 |

> 모든 학과 공통으로 **2장 뒤 수어 지문자 교양**, **4장 뒤 스트레칭 교양** 체험이 이어집니다.

</details>

---

<a id="조작-안내"></a>
## 🕹️ 조작 안내

| 동작 | 방법 |
|---|---|
| **대사 넘기기 / 한 번에 표시** | 대화창 클릭, `Space`, `Enter` |
| **선택지 고르기** | 클릭 또는 숫자 키 `1` `2` `3` |
| **한 줄 뒤로** | 대화창 위 **이전** 버튼 (이미 고른 선택은 되돌리지 않음) |
| **지난 대사 보기** | 대화창 위 **기록** 버튼 또는 마우스 휠 위로 |
| **읽은 대사 건너뛰기** | 대화창 위 **스킵** 켜기, 또는 `Ctrl` 누르고 있기 |
| **설정 열기 / 닫기** | 오른쪽 위 ⚙ 또는 `Esc` |
| **저장 · 불러오기** | 오른쪽 위 📁 |
| **자동 진행 켜기 / 끄기** | 오른쪽 위 ▶ |

설정 · 저장 슬롯(5개) · 엔딩 도감 · 읽은 대사 기록은 `PlayerPrefs`(`AION.*` 키)에 저장됩니다.

---

<a id="기술-스택-및-확장-도구"></a>
## 🛠️ 기술 스택 및 확장 도구

| 영역 | 기술 · 구성 | 경로 / 링크 |
|---|---|---|
| **게임 클라이언트** | Unity 6000.3.23f1 · C# · IMGUI (1280×900) | `Assets/Scripts/` |
| **AI 프록시 & 실시간 TTS** | Cloudflare Workers (`/tts`, `/analytics` 등) | [`Server/ai-proxy/`](Server/ai-proxy) |
| **음성 합성 & 받아쓰기** | Azure Speech TTS (31명) · 로컬 `faster-whisper` STT | [`Tools/Voice/`](Tools/Voice) · [`Tools/StorySpeech/`](Tools/StorySpeech) |
| **비전 · 수어 · AR** | MediaPipe / UnitEye 시선·손·자세 추적 · AR.js | [`Tools/SignTrain/`](Tools/SignTrain) · [`Tools/GazeAnalysis/`](Tools/GazeAnalysis) · [`Tools/ArCodeLab/`](Tools/ArCodeLab) |
| **웨어러블 (심박/IMU)** | Galaxy Watch4 Wear OS Kotlin 앱 (UDP `11126`) | [`Tools/WearOS/HeartRateStreamer/`](Tools/WearOS/HeartRateStreamer) |
| **플레이 통계** | 로컬 시연 서버(`local-admin.mjs`) & 정적 대시보드 | [`Tools/PlayAnalytics/`](Tools/PlayAnalytics) · [웹 대시보드](https://ai-on-aion-eea7.vercel.app) |
| **에디터 자동화 & 테스트** | Unity CLI 모듈 · PowerShell 회귀 테스트 · Node 테스트 | [`Tools/codemode/`](Tools/codemode) · [`Tests/`](Tests) |

---

<a id="핵심-코드-바로가기"></a>
## 🧭 핵심 코드 바로가기

원하는 기능의 구현 위치와 검증 코드를 바로 열어볼 수 있습니다.

| 기능 영역 | 핵심 역할 | 바로가기 |
|---|---|---|
| **스토리 & 16학과 정의** | 6챕터 · 12슬롯 · 8엔딩 공통 프레임과 학부별 스토리 | [`Story.cs`](Assets/Scripts/Stories/Story.cs) · [`Stories/`](Assets/Scripts/Stories) |
| **AI 대화 · 공정 채점 · Fallback** | 자유 답변 채점, 오프라인 fallback, Cloudflare Worker 프록시 | [`AiProfessor.cs`](Assets/Scripts/AiProfessor.cs) · [`worker.js`](Server/ai-proxy/worker.js) |
| **수어 지문자 분류기** | 21관절 기반 5자음(`ㅂ·ㅇ·ㅎ·ㄹ·ㅅ`) 규칙 + k-NN 판정 | [`SignRuleClassifier.cs`](Assets/Scripts/Sign/SignRuleClassifier.cs) |
| **자세 스트레칭 & 시선 추적** | 전신 14관절 교양 판정 및 웹캠·iPhone 시선 매핑 | [`StretchPractice.cs`](Assets/Scripts/StretchPractice.cs) · [`GazeMapper.cs`](Assets/Scripts/GazeMapper.cs) |
| **Galaxy Watch 심박 연동** | UDP `11126` 심박 수신기 및 Wear OS 송신 앱 | [`HeartRateUdpReceiver.cs`](Assets/Scripts/HeartRateUdpReceiver.cs) · [`HeartRateStreamer/`](Tools/WearOS/HeartRateStreamer) |
| **궁합 리포트 · 공식 QR · 색약 팔레트** | 엔딩 리포트 산출, 학과 안내 QR, 색약 4모드 팔레트 | [`MajorFitReport.cs`](Assets/Scripts/MajorFitReport.cs) · [`ColorVisionPalette.cs`](Assets/Scripts/ColorVisionPalette.cs) |
| **AR 코드 실행 실험실** | PC-모바일 동기화 변수 추적 및 AR 마커 실습 | [`ArCodeLab.cs`](Assets/Scripts/ArCodeLab.cs) · [`Tools/ArCodeLab/`](Tools/ArCodeLab) |
| **플레이 통계 집계 & 대시보드** | 로컬 시연 서버 및 정적 통계 대시보드 | [`dashboard.html`](Tools/PlayAnalytics/dashboard.html) · [`local-admin.mjs`](Tools/PlayAnalytics/local-admin.mjs) |
| **자동 회귀 테스트 & 위생 가드** | 46종 PowerShell 회귀 테스트 및 저장소 위생 검사 | [`Tests/`](Tests) · [`RepoHygiene.Tests.ps1`](Tests/RepoHygiene.Tests.ps1) |

---

<a id="프로젝트-구조"></a>
## 📂 프로젝트 구조

```text
AI-ON/
├── Assets/                 Unity 씬(Main.unity), C# 스크립트, 리소스(음성·배경·폰트·브랜딩)
├── Server/ai-proxy/        Cloudflare Worker AI 프록시, 실시간 TTS 및 온라인 통계 API
├── Tools/                  음성 합성·STT·수어 학습·시선 분석·AR 실습·WearOS·통계 대시보드
├── Tests/                  PowerShell 회귀 테스트 및 품질·불변식 자동 검사
├── docs/                   아키텍처·기기 연동 핸드오프·보고서 및 진행 중 계획(docs/plans/)
├── AGENTS.md               에이전트 · 협업 · 검증 · 도메인 핵심 규칙
├── PROGRESS.md             팀원 간 작업 현황(Done / Blockers / Next Steps) 동기화 로그
└── AUDIO-CREDITS.md        배경음 · 효과음 출처 및 라이선스
```

<details>
<summary>세부 스크립트 구조 보기 (Assets/Scripts/)</summary>

- **핵심 진행 · UI**: `GameController*.cs` (진행, 대화, 선택, 맛보기, 궁합 리포트, 시선/수어/교양 연동), `GameMenus.cs`, `GameEffects.cs`, `GameSettings.cs`, `GameSave.cs`, `EndingBook.cs`, `ReadLog.cs`, `NovelUI.cs`, `NovelAudio.cs`, `ColorVisionPalette.cs`
- **스토리 (`Assets/Scripts/Stories/`)**:
  - `Story.cs`: 6챕터 · 12슬롯 · 8엔딩 공통 프레임 및 학부 목록
  - `Engineering/`: `AiSwStory.cs` (및 `AiSwLectures.cs`, `AiSwPersonality.cs`, `AiSwQuizzes.cs`), `SmartSystemsStory.cs`, `MechanicalStory.cs`, `ArchitectureStory.cs`
  - `Natural/`: `PhysicsStory.cs`, `ChemistryStory.cs`, `LifeScienceStory.cs`, `MathStory.cs`
  - `HumanSocial/`: `BusinessStory.cs`, `PsychologyStory.cs`, `SocialWelfareStory.cs`, `MediaStory.cs`
  - `ArtsSports/`: `ArtsHealthStory.cs`, `MusicStory.cs`, `VisualDesignStory.cs`, `TheaterFilmStory.cs`
- **미니게임 & AI · 센서**: `MiniGames.cs` + 개별 미니게임 20종, `AiProfessor.cs`, `ProfessorVoice.cs`, `LocalSpeechWorker.cs`, `HeartRate*.cs`, `WatchImu*.cs`, `Gaze*.cs`, `StretchPractice.cs`, `ArCodeLab.cs`

</details>

---

<a id="팀원-및-개발자-가이드"></a>
## 👥 팀원 및 개발자 가이드

### 협업 핵심 원칙
1. **작업 시작 전 동기화**: `git pull` 후 [`PROGRESS.md`](PROGRESS.md)와 `bash Tools/agent-sync.sh status`로 현재 현황과 선점 파일을 확인합니다.
2. **규칙 확인**: 상세한 도메인 · 미니게임 · 스토리 · 보안 규칙은 [`AGENTS.md`](AGENTS.md)를 따릅니다.
3. **`.meta` 파일 동반 커밋**: Unity에서 새 에셋이나 스크립트를 추가할 때 생성되는 `.meta` 파일을 반드시 함께 커밋합니다.
4. **개인정보 · 스포일러 금지**: 참여자 수어 CSV, `Logs/SignPlay/`, `Logs/WatchSensors/`는 열람하거나 Git/이슈에 올리지 않으며, 엔딩 해금 조건도 커밋·문서에 적지 않습니다.

### 로컬 검증 실행

```powershell
# 1. PowerShell 회귀 테스트 전수 실행 (Windows PowerShell 5.1)
Get-ChildItem Tests/*.ps1 | ForEach-Object {
    powershell -NoProfile -ExecutionPolicy Bypass -File $_.FullName
    if ($LASTEXITCODE -ne 0) { throw "Failed: $($_.Name)" }
}

# 2. 플레이 통계 및 Worker 테스트 (PowerShell 5.1)
$nodeTests = @(Get-ChildItem Tools/PlayAnalytics -Filter '*.test.mjs' | Sort-Object Name | ForEach-Object { $_.FullName }) + (Resolve-Path Server/ai-proxy/analytics.test.mjs).Path
node --test $nodeTests

# 3. 공백 · 충돌 마커 검사
git diff --check
```

<details>
<summary>🎮 미니게임 20종 파일 매핑 & 새 학과 추가 가이드</summary>

#### 미니게임 파일 매핑 (`MiniGameKind`)
`MiniGameTheme`으로 학과별 제목과 대사를 교체할 수 있으며, `Time.unscaledTime` 대신 기본 클래스의 `Now`를 사용합니다.

| `MiniGameKind` | 담당 미니게임 | 파일 경로 |
|---|---|---|
| `Cards` | 카드 짝맞추기 (여러 학과 공통) | `Assets/Scripts/CardMatch.cs` |
| `Timing` | 타이밍 맞추기 (여러 학과 공통) | `Assets/Scripts/LoopTiming.cs` |
| `Coffee` | 커피 제조 (여러 학과 공통) | `Assets/Scripts/CoffeeOrder.cs` |
| `BugHunt` | 반복문 버그 사냥 (컴퓨터공학) | `Assets/Scripts/BugHunt.cs` |
| `Lecture` | 주제 선택형 전공 강의 (컴퓨터공학) | `Assets/Scripts/LectureQuiz.cs` |
| `CircuitProbe` | 멀티미터로 고장 찾기 (스마트시스템) | `Assets/Scripts/CircuitProbe.cs` |
| `Route` | 배달이 길 안내 (스마트시스템) | `Assets/Scripts/RobotRoute.cs` |
| `Cashier` | 계산대 거스름돈 (경영·수학) | `Assets/Scripts/ChangeMaker.cs` |
| `PriceTag` | 가격 정하기 (경영) | `Assets/Scripts/PriceTag.cs` |
| `Rhythm` | 스트레칭 리듬 (체육) | `Assets/Scripts/StretchRhythm.cs` |
| `Tray` | 식판 짜기 (체육) | `Assets/Scripts/PlateBalance.cs` |
| `Molecule` | 분자 모형 조립 · 결합 설계 (화학) | `Assets/Scripts/MoleculeBuilder.cs` · `BondDesigner.cs` |
| `Indicator` | 지시약 판별 (화학) | `Assets/Scripts/IndicatorTest.cs` |
| `Microscope` | 현미경 초점 맞추기 (생명과학) | `Assets/Scripts/MicroscopeFocus.cs` |
| `BasePair` | DNA 염기쌍 잇기 (생명과학) | `Assets/Scripts/BasePairing.cs` |
| `Stroop` | 스트룹 과제 (심리) | `Assets/Scripts/StroopTest.cs` |
| `Observation` | 행동 관찰 기록 (심리) | `Assets/Scripts/BehaviorCoding.cs` |
| `Chord` | 코드 진행 완성 (실용음악) | `Assets/Scripts/ChordProgression.cs` |
| `Mixer` | 믹싱 콘솔 (실용음악) | `Assets/Scripts/MixingBoard.cs` |
| `ImpactLab` | 멈춰라, 운동량! 3종 (물리) | `Assets/Scripts/ImpactLab.cs` |

#### 새 학과 추가 순서
1. 학부 폴더(`Assets/Scripts/Stories/<학부>/`)에 `SmartSystemsStory.cs` 등을 참고해 `○○Story.cs`를 추가합니다.
2. `College`를 `Stories.Colleges`의 학부 이름으로 지정합니다.
3. `Story.cs`의 `Stories.All` **맨 끝에** 새 학과를 추가합니다(순서 번호가 저장 슬롯과 엔딩 도감에 쓰이므로 기존 순서를 바꾸지 마세요).
4. 6챕터 × 2슬롯 = 12슬롯(일반 선택지 6 · 문제 3 · 미니게임 3)과 엔딩 8개 구성을 맞춘 뒤 `Tests/*.ps1` 전수 통과를 확인합니다.

</details>

---

<a id="크레딧-및-라이선스"></a>
## 📄 크레딧 및 라이선스

- **폰트**: [Jua](https://fonts.google.com/specimen/Jua), [Gowun Dodum](https://fonts.google.com/specimen/Gowun+Dodum) (Google Fonts, SIL Open Font License)
- **UI 텍스처 · 아이콘**: Modern UI Pack (Michsky, Unity Asset Store — 유료 에셋으로 퍼블릭 저장소에서 제외되며(`.gitignore`), 미배치 시 기본 도형 fallback으로 동작)
- **사운드**: [`AUDIO-CREDITS.md`](AUDIO-CREDITS.md)
- **한국수어 예시 영상**: 국립국어원 한국수어사전 지문자 `ㅂ·ㅇ·ㅎ·ㄹ·ㅅ` (CC BY-NC-ND 2.0 KR, 원본 재생, `Assets/StreamingAssets/SignExamples/NOTICE.txt`)
- **시선 추적 서드파티 고지**: [`docs/AI/UnitEye-THIRD-PARTY-NOTICES.md`](docs/AI/UnitEye-THIRD-PARTY-NOTICES.md)
- **음성 합성**: Azure Speech TTS (교수 31명) · ElevenLabs (초기 이명희 교수 참고 크레딧, [elevenlabs.io](https://elevenlabs.io/))
- **코드 라이선스**: [MIT License](LICENSE)
