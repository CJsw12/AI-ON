using UnityEngine;

public partial class GameController
{
    bool colorAccessibilitySettings;

    void DrawColorAccessibilitySettings(Rect card)
    {
        float x = card.x + 40, width = card.width - 80;
        NovelUI.Label(new Rect(x, 108, width, 42), "색약 보정 · 색 이름 표시", NovelUI.Round, 27, NovelUI.Berry);
        GameSettings.ColorVisionMode = Changed(NovelUI.Segmented(new Rect(x, 166, width, 50), ColorVisionPalette.ModeNames,
            ColorVisionPalette.NormalizeMode(GameSettings.ColorVisionMode), 18), GameSettings.ColorVisionMode);
        NovelUI.Label(new Rect(x, 230, width, 54), "지시약 용액·참고 색 표와 스트룹 잉크·보기 색에 적용해요.\n교수 사진·배경은 그대로예요. 가장 구별하기 쉬운 팔레트를 골라 주세요.", NovelUI.Soft, 18, NovelUI.Plum);
        DrawColorPalettePreview(new Rect(x, 300, width, 88), false);
        DrawColorPalettePreview(new Rect(x, 410, width, 88), true);
        NovelUI.Label(new Rect(x, 523, 225, 44), "색 이름 표시", NovelUI.Round, 22, NovelUI.Berry, TextAnchor.MiddleLeft);
        GameSettings.ColorAssist = Changed(NovelUI.Segmented(new Rect(x + 240, 523, width - 240, 44), OffOn,
            GameSettings.ColorAssist ? 1 : 0), GameSettings.ColorAssist ? 1 : 0) == 1;
        NovelUI.Label(new Rect(x, 579, width, 48), "색 이름 표시는 색상 보정과 별개예요. 글자를 추가하지 않고 색상만 보정할 수도 있어요.", NovelUI.Soft, 18, NovelUI.Plum);
        NovelUI.Label(new Rect(x, 647, width, 96), "학습 안내\n보정색은 구별을 돕는 표시이며 실제 지시약 변색과 다를 수 있어요. 원래 색 이름과 참고 표의 대응은 유지해요.\n개인차가 있으니 미리보기로 확인해 주세요.", NovelUI.Soft, 17, NovelUI.Berry);
        if (NovelUI.Button(new Rect(x, card.yMax - 74, 260, 54), "일반 설정으로", false, 21))
        {
            GameSettings.Save(); colorAccessibilitySettings = false;
        }
        if (NovelUI.Button(new Rect(card.xMax - 230, card.yMax - 74, 190, 54), "닫기", true, 22)) CloseMenu();
    }

    void DrawColorPalettePreview(Rect rect, bool corrected)
    {
        NovelUI.Label(new Rect(rect.x, rect.y, rect.width, 28), corrected ? "선택한 표시색" : "원래 색", NovelUI.Round, 18, NovelUI.Berry);
        float cell = rect.width / ColorVisionPalette.Names.Length;
        for (int i = 0; i < ColorVisionPalette.Names.Length; i++)
        {
            string name = ColorVisionPalette.Names[i];
            Color color = GameColorPalette.FromRgb(ColorVisionPalette.OriginalPreview[i]);
            if (corrected) color = GameColorPalette.Resolve(name, color);
            Rect swatch = new Rect(rect.x + cell * i, rect.y + 34, cell - 6, 46);
            NovelUI.Fill(swatch, color, 9);
            NovelUI.Ring(swatch, NovelUI.Plum, 9, 1);
            NovelUI.Label(swatch, name, NovelUI.Round, 18, GameColorPalette.Foreground(color), TextAnchor.MiddleCenter);
        }
    }
}
