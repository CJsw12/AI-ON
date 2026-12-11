using System.Collections.Generic;
using UnityEngine;

// Endings seen so far, one bitmask per faculty and professor.
public static class EndingBook
{
    public const int Endings = 8;
    static readonly Dictionary<long, int> cache = new Dictionary<long, int>();

    static string Key(int faculty, int professor) => "AION.Endings." + faculty + "." + professor;
    static long CacheKey(int faculty, int professor) => ((long)faculty << 32) | (uint)professor;

    static int Mask(int faculty, int professor)
    {
        long ck = CacheKey(faculty, professor);
        if (!cache.TryGetValue(ck, out int mask))
            cache[ck] = mask = PlayerPrefs.GetInt(Key(faculty, professor), 0);
        return mask;
    }

    public static bool Seen(int faculty, int professor, int ending) => (Mask(faculty, professor) >> ending & 1) != 0;

    // Returns true the first time an ending is seen.
    public static bool Unlock(int faculty, int professor, int ending)
    {
        int mask = Mask(faculty, professor);
        if ((mask >> ending & 1) != 0) return false;
        int updated = mask | (1 << ending);
        cache[CacheKey(faculty, professor)] = updated;
        PlayerPrefs.SetInt(Key(faculty, professor), updated);
        PlayerPrefs.Save();
        return true;
    }

    public static void Clear(int faculty, int professor)
    {
        cache.Remove(CacheKey(faculty, professor));
        PlayerPrefs.DeleteKey(Key(faculty, professor));
    }

    public static int Count(int faculty, int professor)
    {
        int mask = Mask(faculty, professor);
        int count = 0;
        for (int i = 0; i < Endings; i++) if ((mask >> i & 1) != 0) count++;
        return count;
    }
}
