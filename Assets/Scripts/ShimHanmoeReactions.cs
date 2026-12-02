using System.Collections.Generic;

// Recorded AI answer reactions. Order: tier, variation, then positive/neutral/negative.
// Text and file names match docs/plans/ShimHanmoe-Reaction-Lines.md exactly.
public static class ShimHanmoeReactions
{
    public const string Voice = "ShimHanmoe";
    public sealed class Entry
    {
        public readonly string Text, File, Key;
        public Entry(string text, string file) { Text = text; File = file; Key = "shim-reaction/" + file; }
    }
    static readonly Entry[] Entries = {
        new Entry("…이번 건 나쁘지 않네요.", "b31777c82008"),
        new Entry("그래서요.", "7aad627986c7"),
        new Entry("…또 그래요?", "4e27293c5f69"),
        new Entry("…웬일이에요. 맞는 말이네요.", "6fc2cf2a3828"),
        new Entry("…알겠어요. 다음.", "4dbdb8ecdfb7"),
        new Entry("기대 안 했어요. …그래도 다시 해요.", "d418305e3cf8"),
        new Entry("그건 맞아요. …계속 그렇게 해요.", "f961b5771225"),
        new Entry("그 정도는 다들 해요.", "5655f9b8c0cb"),
        new Entry("준비 안 해 왔네요.", "ace5a3c73adf"),
        new Entry("괜찮은 생각이네요.", "57dfde727e95"),
        new Entry("음. 그렇게 볼 수도 있죠.", "d2f4eec2ef56"),
        new Entry("조금 더 고민해 봐요.", "ab9ef21a2f30"),
        new Entry("…맞아요. 제대로 봤네요.", "2f2635047fd2"),
        new Entry("나쁘진 않아요.", "8bde7e89c5c7"),
        new Entry("…그건 아니에요. 다시 봐요.", "b3b4b1063e10"),
        new Entry("근거가 있네요. 좋아요.", "9020ca0cf897"),
        new Entry("…그래요. 계속해 봐요.", "3a214a67be81"),
        new Entry("급하게 답하지 말아요.", "287fa23f0d32"),
        new Entry("…좋네요. 꽤 생각했군요.", "9fc6e1c99e13"),
        new Entry("나쁘지 않아요.", "ce044cc145dd"),
        new Entry("다시 해 봐요. 할 수 있잖아요.", "d3a66b2f0a89"),
        new Entry("그거예요. …알고 있었네요.", "0bac3defb5d5"),
        new Entry("…거기까진 맞아요.", "238aed6d092a"),
        new Entry("…아까웠어요. 한 번 더.", "878ff332a831"),
        new Entry("나쁘지 않네요. 진짜로요.", "8c36d1c5ab49"),
        new Entry("이제 그쯤은 하죠.", "d831d4985560"),
        new Entry("틀려도 돼요. 왜 틀렸는지만 봐요.", "25e51d65d1fc"),
        new Entry("역시. …기대했어요.", "93df642b31ba"),
        new Entry("그쯤은 알죠.", "e582fd681f17"),
        new Entry("…괜찮아요. 다음엔 잘하겠죠.", "def021d28ac4"),
        new Entry("…제가 말 안 해도 알아듣네요.", "e6b365ab2ac3"),
        new Entry("…무난하네요. 학생답게.", "94f58d393a66"),
        new Entry("실수예요. 알고 있잖아요.", "69965651c59f"),
        new Entry("그 답, 마음에 들어요.", "6be17c7b35dc"),
        new Entry("괜찮아요. 그 정도면 돼요.", "a2c1aa9d38b0"),
        new Entry("…천천히 해요. 기다릴게요.", "d9872a2b8eda"),
        new Entry("…자랑스럽네요. 말은 안 하겠지만.", "0f246efed102"),
        new Entry("당연한 걸 묻네요.", "e961e5a43991"),
        new Entry("걱정 마요. 제가 봐 줄 테니까.", "2ef13ff4b264"),
        new Entry("이제 제가 배울 차례인가요.", "bd095b34f44e"),
        new Entry("…그렇게 답할 줄 알았어요.", "db4d200c8e67"),
        new Entry("…하루쯤은 그래도 돼요.", "2b0842bfbc74"),
        new Entry("…잘했어요. 정말로.", "cbd92d03a92a"),
        new Entry("네. 믿고 있었어요.", "c3e71f24057a"),
        new Entry("틀린 거 알죠? …그럼 됐어요.", "16ac42a852c5"),
    };
    public static IEnumerable<Entry> All { get { foreach (Entry entry in Entries) yield return entry; } }
    public static int Tier(int affection)
    {
        return affection < 0 ? 0 : affection < 3 ? 1 : affection < 6 ? 2 : affection < 10 ? 3 : 4;
    }
    public static Entry Select(int affection, int delta, int variant)
    {
        int category = delta > 0 ? 0 : delta == 0 ? 1 : 2;
        variant = (variant % 3 + 3) % 3;
        return Entries[Tier(affection) * 9 + variant * 3 + category];
    }
    public static Entry FromKey(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        foreach (Entry entry in Entries) if (entry.Key == key) return entry;
        return null;
    }
}