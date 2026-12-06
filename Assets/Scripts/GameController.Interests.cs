using System;
using System.Collections.Generic;
using UnityEngine;

public partial class GameController
{
    // Each pair shares an activity students can explore in different ways.
    static readonly string[][] InterestMajors = {
        new[] { "컴퓨터공학과", "스마트시스템공학과" },
        new[] { "기계공학과", "건축학과" },
        new[] { "화학과", "생명과학과" },
        new[] { "물리학과", "수학과" },
        new[] { "사회복지학과", "심리학과" },
        new[] { "경영학과", "미디어커뮤니케이션학과" },
        new[] { "시각디자인학과", "연극영화과" },
        new[] { "체육학과", "실용음악과" }
    };

    static readonly string[] InterestReasons = {
        "코드와 장치가 어떻게 작동하는지 알아보고 싶다고 답했어요.",
        "공간이나 구조물을 직접 설계하고 만드는 활동을 골랐어요.",
        "실험과 관찰로 물질이나 생물의 변화를 살펴보는 활동을 골랐어요.",
        "규칙을 찾고 그 원리를 설명하는 활동을 골랐어요.",
        "사람의 마음이나 생활을 이해하고 돕는 활동을 골랐어요.",
        "사람들에게 필요한 정보나 서비스를 기획하는 활동을 골랐어요.",
        "이미지나 이야기로 생각을 표현하는 활동을 골랐어요.",
        "움직임이나 리듬을 직접 연습하는 활동을 골랐어요."
    };

    static readonly string[] InterestQuestions = {
        "수업에서 가장 먼저 해 보고 싶은 활동은 무엇인가요?",
        "평소 어떤 주제에 더 궁금증이 생기나요?",
        "문제가 생기면 어떤 방식으로 해결해 보고 싶나요?",
        "어떤 활동을 할 때 새 내용을 배우기 편한가요?",
        "팀 과제에서 어떤 역할을 맡고 싶나요?",
        "이번 체험에서 가장 알아보고 싶은 것은 무엇인가요?"
    };

    static readonly string[][] InterestOptions = {
        new[] { "프로그램의 오류를 찾아 고치기", "재료를 조합해 반응 관찰하기", "도움이 필요한 사람의 이야기를 듣기", "포스터나 짧은 영상 만들기" },
        new[] { "공간과 기계 구조가 만들어지는 과정", "숫자와 자연 현상에서 발견하는 규칙", "상품이나 콘텐츠가 사람에게 전해지는 과정", "움직임과 소리가 달라지는 원리" },
        new[] { "관찰과 실험으로 가설 확인하기", "사용하는 사람의 의견부터 듣기", "여러 방법을 시험하고 코드나 장치 수정하기", "그림이나 장면으로 다른 관점 표현하기" },
        new[] { "도면을 보고 모형을 조립하기", "직접 움직이거나 리듬을 따라 하기", "예시에서 공통된 규칙을 찾아 설명하기", "사람들이 서비스를 고르는 이유를 비교하기" },
        new[] { "팀의 소개 영상이나 디자인 맡기", "구성원의 이야기를 듣고 필요한 지원 정리하기", "센서나 프로그램이 잘 작동하는지 확인하기", "실험 조건을 정하고 관찰 결과 기록하기" },
        new[] { "현상의 원리를 수식과 실험으로 설명하는 법", "상품이나 콘텐츠를 기획하고 알리는 법", "움직임이나 소리를 연습하는 법", "머릿속 구상을 설계와 모형으로 만드는 법" }
    };

    static readonly int[][] InterestOptionGroups = {
        new[] { 0, 2, 4, 6 }, new[] { 1, 3, 5, 7 }, new[] { 2, 4, 0, 6 },
        new[] { 1, 7, 3, 5 }, new[] { 6, 4, 0, 2 }, new[] { 3, 5, 7, 1 }
    };
    static readonly string[] TasteInterestOptions = { "재미있었어요", "아직 모르겠어요", "저와는 덜 맞아요" };

    readonly int[] interestAnswers = { -1, -1, -1, -1, -1, -1 };
    int interestQuestion;
    bool interestOpen;
    int[] interestRecommendations;
    string[] interestExplanations;

    void OpenInterestCheck()
    {
        interestOpen = true;
        interestQuestion = 0;
    }

    static int InterestGroup(string department)
    {
        return Array.FindIndex(InterestMajors, pair => Array.IndexOf(pair, department) >= 0);
    }

    void ShowInterestRecommendations()
    {
        var scores = new int[InterestMajors.Length];
        var liked = new string[InterestMajors.Length];
        for (int i = 0; i < interestAnswers.Length; i++)
            if (interestAnswers[i] >= 0 && interestAnswers[i] < 4)
                scores[InterestOptionGroups[i][interestAnswers[i]]]++;
        foreach (var record in tasteRecords)
        {
            int group = InterestGroup(record.Department);
            if (group < 0) continue;
            if (record.Interest == 0) { scores[group] += 2; liked[group] = record.Department; }
            else if (record.Interest == 2) scores[group]--;
        }

        var candidates = new List<int>();
        for (int i = 0; i < Stories.All.Length; i++) candidates.Add(i);
        candidates.Sort((a, b) => {
            string left = Stories.All[a].Name, right = Stories.All[b].Name;
            bool leftTasted = tasteRecords.Exists(record => record.Department == left);
            bool rightTasted = tasteRecords.Exists(record => record.Department == right);
            if (leftTasted != rightTasted) return leftTasted.CompareTo(rightTasted);
            int leftGroup = InterestGroup(left), rightGroup = InterestGroup(right);
            int byScore = (rightGroup < 0 ? 0 : scores[rightGroup]).CompareTo(leftGroup < 0 ? 0 : scores[leftGroup]);
            return byScore != 0 ? byScore : a.CompareTo(b);
        });

        interestRecommendations = new[] { candidates[0], candidates[1] };
        int firstGroup = InterestGroup(Stories.All[candidates[0]].Name);
        if (firstGroup >= 0 && scores[firstGroup] <= 0)
        {
            int alternative = candidates.FindIndex(1, index =>
                InterestGroup(Stories.All[index].Name) != firstGroup &&
                !tasteRecords.Exists(record => record.Department == Stories.All[index].Name));
            if (alternative >= 0) interestRecommendations[1] = candidates[alternative];
        }
        interestExplanations = new string[interestRecommendations.Length];
        for (int i = 0; i < interestRecommendations.Length; i++)
        {
            int group = InterestGroup(Stories.All[interestRecommendations[i]].Name);
            interestExplanations[i] = group < 0 || scores[group] <= 0 ? "관심을 넓혀 볼 수 있는 탐색 후보예요."
                : liked[group] != null ? liked[group] + " 맛보기가 재미있었다고 답했어요. 비슷한 활동을 더 살펴보세요."
                : InterestReasons[group];
        }
        interestQuestion = InterestQuestions.Length;
        interestOpen = true;
    }

    void DrawInterestCheck()
    {
        Rect card = new Rect(170, 60, 940, 780);
        NovelUI.Card(card, NovelUI.Cream, 34, NovelUI.Pink);
        bool result = interestQuestion == InterestQuestions.Length;
        NovelUI.Label(new Rect(230, 100, 820, 54), result ? "먼저 체험해 볼 학과" : "전공 관심도 체크", NovelUI.Round, 34, NovelUI.Berry, TextAnchor.MiddleCenter);
        if (result)
        {
            NovelUI.Label(new Rect(230, 166, 820, 52), "관심 답변과 이번 실행의 맛보기 소감을 참고한 제안이에요.", NovelUI.Soft, 19, NovelUI.Plum, TextAnchor.MiddleCenter);
            for (int i = 0; i < interestRecommendations.Length; i++)
            {
                int facultyIndex = interestRecommendations[i];
                Rect row = new Rect(235, 246 + i * 200, 810, 170);
                NovelUI.Card(row, Color.white, 20, NovelUI.Blush, 2);
                NovelUI.Label(new Rect(row.x + 25, row.y + 15, 750, 44), Stories.All[facultyIndex].Name, NovelUI.Round, 25, NovelUI.Berry);
                NovelUI.Label(new Rect(row.x + 25, row.y + 65, 500, 80), interestExplanations[i], NovelUI.Soft, 19, NovelUI.Plum);
                if (NovelUI.Button(new Rect(row.xMax - 255, row.y + 83, 225, 55), "이 학과 맛보기", true, 20))
                { interestOpen = false; BeginTaste(facultyIndex); return; }
            }
            if (NovelUI.Button(new Rect(415, 735, 200, 50), "답변 다시 보기", false, 20)) interestQuestion = 0;
        }
        else
        {
            NovelUI.Label(new Rect(240, 164, 800, 38), (interestQuestion + 1) + " / " + InterestQuestions.Length + " · 약 1~2분", NovelUI.Soft, 19, NovelUI.Plum, TextAnchor.MiddleCenter);
            NovelUI.Label(new Rect(240, 210, 800, 72), InterestQuestions[interestQuestion], NovelUI.Round, 25, NovelUI.Berry, TextAnchor.MiddleCenter);
            for (int i = 0; i < 5; i++)
            {
                string option = i == 4 ? "아직 모르겠어요" : InterestOptions[interestQuestion][i];
                if (!NovelUI.Button(new Rect(295, 300 + i * 74, 690, 57), option, interestAnswers[interestQuestion] == i, 21)) continue;
                interestAnswers[interestQuestion++] = i;
                if (interestQuestion == InterestQuestions.Length)
                    QueueMetric("engagement", -1, "taste", "interests", "complete");
                novelAudio.Play("Select");
                if (interestQuestion == InterestQuestions.Length) ShowInterestRecommendations();
                return;
            }
            if (interestQuestion > 0 && NovelUI.Button(new Rect(415, 735, 200, 50), "이전 문항", false, 20)) interestQuestion--;
        }
        if (NovelUI.Button(new Rect(635, 735, 230, 50), "학과 직접 고르기", false, 20) || Pressed(KeyCode.Escape))
        { interestOpen = false; tasteStep = TasteStep.Pick; }
    }

    void DrawTasteInterestFeedback(Rect card)
    {
        string department = Stories.All[tasteFaculty].Name;
        var record = tasteRecords.Find(item => item.Department == department);
        if (record == null) return;
        NovelUI.Label(new Rect(card.x + 155, card.y + 608, 630, 30), "방금 학과 체험은 어땠나요? · 선택 사항", NovelUI.Soft, 17, NovelUI.Plum, TextAnchor.MiddleCenter);
        int choice = NovelUI.Segmented(new Rect(card.x + 155, card.y + 641, 630, 45), TasteInterestOptions, record.Interest, 17);
        if (choice >= 0 && choice != record.Interest)
        {
            record.Interest = choice;
            QueueMetric("engagement", tasteFaculty, "taste", "tasteInterest", choice == 0 ? "positive" : choice == 1 ? "neutral" : "negative");
        }
        if (NovelUI.Button(new Rect(card.xMax - 285, card.yMax - 76, 245, 50), "다음 추천 보기", false, 20)) ShowInterestRecommendations();
    }
}
