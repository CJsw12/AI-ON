using System.Collections.Generic;
using UnityEngine;
using Entry = ProfessorDodgeEyes.Entry;

// Neutral-image pupil centres measured offline with MediaPipe Face Landmarker.
// Coordinates use original PNG pixels. SourceHash is the source file MD5.
public static class ProfessorMatchEyes
{
    static readonly Dictionary<string, Entry> Eyes = new Dictionary<string, Entry>
    {
        ["ProfessorBaeJunWooTransparent"] = new Entry(1699.000f, 926.000f, new Vector2(800.361f, 204.288f), new Vector2(883.102f, 204.613f), "3ca4e91353e28c8a1df3a323067b0f2b"),
        ["ProfessorBaekSoDamTransparent"] = new Entry(1699.000f, 926.000f, new Vector2(829.457f, 87.749f), new Vector2(865.463f, 86.669f), "135dff8b4ceefc309e0eb7ab6b01151b"),
        ["ProfessorChaTransparent"] = new Entry(1699.000f, 926.000f, new Vector2(807.442f, 267.707f), new Vector2(895.735f, 267.755f), "a77dbb9dce23f4f266311c06547b6005"),
        ["ProfessorChaYuRiTransparent"] = new Entry(1024.000f, 1536.000f, new Vector2(445.863f, 223.929f), new Vector2(529.685f, 204.947f), "bfd975d2a01b1e4418ae26336167e793"),
        ["ProfessorChoiTransparent"] = new Entry(1698.000f, 926.000f, new Vector2(825.023f, 84.902f), new Vector2(860.517f, 84.586f), "50768c1a7e96431d8be31058b51f2573"),
        ["ProfessorEomTaeOTransparent"] = new Entry(1024.000f, 1536.000f, new Vector2(402.128f, 167.152f), new Vector2(487.438f, 145.179f), "337d6c4dd16085d199757538dfb56f8c"),
        ["ProfessorGuMathTransparent"] = new Entry(1024.000f, 1536.000f, new Vector2(467.692f, 207.443f), new Vector2(540.368f, 185.432f), "556ee80b3cedcc4fcedbf45164621cbf"),
        ["ProfessorHaEunByeolTransparent"] = new Entry(1699.000f, 926.000f, new Vector2(806.295f, 188.176f), new Vector2(885.714f, 186.805f), "8a8974d3b436dd5d26a6a33982f17a2a"),
        ["ProfessorHaEunChaeTransparent"] = new Entry(1024.000f, 1536.000f, new Vector2(441.463f, 266.793f), new Vector2(530.246f, 236.797f), "077c1ce059d608c45e17cb4f03a5dd1e"),
        ["ProfessorHaTransparent"] = new Entry(1698.000f, 926.000f, new Vector2(812.985f, 268.461f), new Vector2(901.794f, 265.316f), "2761e8e628fc5d4578b0e819d43db85a"),
        ["ProfessorHanTransparent"] = new Entry(1699.000f, 926.000f, new Vector2(827.713f, 90.656f), new Vector2(863.474f, 90.342f), "1da4c98cb24be328a8078b420c1d6db6"),
        ["ProfessorImTransparent"] = new Entry(1698.000f, 926.000f, new Vector2(834.339f, 194.024f), new Vector2(899.165f, 175.054f), "f04ee1d5fde027448ad579de64983f45"),
        ["ProfessorJinSeoHanTransparent"] = new Entry(1699.000f, 926.000f, new Vector2(810.769f, 204.036f), new Vector2(890.958f, 204.593f), "a565bbe006e24c65b92e6181c1d24aad"),
        ["ProfessorJoMinHyukTransparent"] = new Entry(1699.000f, 926.000f, new Vector2(808.721f, 187.210f), new Vector2(884.292f, 186.751f), "889b1b8193920f01b9c7fc8f5a666286"),
        ["ProfessorJungChemTransparent"] = new Entry(1024.000f, 1536.000f, new Vector2(453.632f, 222.769f), new Vector2(549.023f, 210.797f), "cce04416b2c096efedc81f9047e5a7e4"),
        ["ProfessorJungDoYoonTransparent"] = new Entry(1698.000f, 926.000f, new Vector2(777.852f, 319.739f), new Vector2(907.241f, 317.812f), "deb8b9f4a9bb35123e5cd02d0af1b28b"),
        ["ProfessorKangTransparent"] = new Entry(1699.000f, 926.000f, new Vector2(829.361f, 92.318f), new Vector2(862.661f, 92.187f), "58b85173a238aaf94a186c3d4c9026d7"),
        ["ProfessorKimTransparent"] = new Entry(1086.000f, 1448.000f, new Vector2(484.880f, 255.003f), new Vector2(599.707f, 258.860f), "550ec9aebdb6cacb98b0d44e013f0687"),
        ["ProfessorKwonDoKyungTransparent"] = new Entry(1699.000f, 926.000f, new Vector2(802.977f, 198.502f), new Vector2(884.818f, 197.538f), "9943734a27c45d19d863145795b9302c"),
        ["ProfessorLeeTransparent"] = new Entry(1698.000f, 926.000f, new Vector2(807.453f, 191.990f), new Vector2(881.136f, 191.605f), "b757724d1dd51dc879ec106c518a2775"),
        ["ProfessorLimBioTransparent"] = new Entry(1024.000f, 1536.000f, new Vector2(519.246f, 260.427f), new Vector2(603.942f, 269.420f), "5d788dbe056f1df1a8640df1db70e30f"),
        ["ProfessorMoonBioTransparent"] = new Entry(1024.000f, 1536.000f, new Vector2(478.048f, 237.740f), new Vector2(573.949f, 215.229f), "e427a3930ab7822361583defdddd0b4d"),
        ["ProfessorNaYunSeulTransparent"] = new Entry(1699.000f, 926.000f, new Vector2(810.362f, 198.300f), new Vector2(886.436f, 197.117f), "18cd1f57b8d70918085d28809618dc46"),
        ["ProfessorNamgungHyunTransparent"] = new Entry(1024.000f, 1536.000f, new Vector2(417.796f, 201.980f), new Vector2(511.596f, 177.968f), "08f420448ccc2b9660ef159ca5876010"),
        ["ProfessorOhChemTransparent"] = new Entry(1086.000f, 1448.000f, new Vector2(477.602f, 238.775f), new Vector2(579.837f, 214.698f), "ac8a04a1548ee7e3f2fc1afd7735e078"),
        ["ProfessorOhHaRamTransparent"] = new Entry(1698.000f, 926.000f, new Vector2(792.838f, 268.639f), new Vector2(896.209f, 264.996f), "b3418eed9061466dfcbaf77cb3c69ff2"),
        ["ProfessorOhSeRinTransparent"] = new Entry(1699.000f, 926.000f, new Vector2(806.126f, 192.398f), new Vector2(887.189f, 192.095f), "2e4492c44219788899f97ead3a3df025"),
        ["ProfessorOhTransparent"] = new Entry(1698.000f, 926.000f, new Vector2(814.178f, 147.510f), new Vector2(880.579f, 142.070f), "6e3284e022572f65aabfcdbbfd8e4de3"),
        ["ProfessorParkTransparent"] = new Entry(1698.000f, 926.000f, new Vector2(815.633f, 86.298f), new Vector2(852.449f, 85.624f), "869f437cce2b76d0e1d764aeda39d86f"),
        ["ProfessorRyuBoRaTransparent"] = new Entry(1024.000f, 1536.000f, new Vector2(490.353f, 190.951f), new Vector2(577.115f, 163.528f), "97749f48141e3743b831654c7dd1af1d"),
        ["ProfessorSeoTransparent"] = new Entry(1699.000f, 926.000f, new Vector2(829.119f, 85.702f), new Vector2(865.296f, 85.794f), "2da06f68151360a4b94de3226178e889"),
        ["ProfessorSeolMathTransparent"] = new Entry(1024.000f, 1536.000f, new Vector2(458.073f, 190.909f), new Vector2(551.761f, 173.121f), "f583ad94709533f875be545237f22e6e"),
        ["ProfessorShinDoYoonTransparent"] = new Entry(1024.000f, 1536.000f, new Vector2(505.212f, 222.981f), new Vector2(595.025f, 236.064f), "4fda0a314821b9d5f686e69831c64fe0"),
        ["ProfessorShinTransparent"] = new Entry(1698.000f, 926.000f, new Vector2(800.927f, 276.107f), new Vector2(899.987f, 277.090f), "884501151078f74595234942fa547a78"),
        ["ProfessorSongDaOnTransparent"] = new Entry(1699.000f, 926.000f, new Vector2(807.537f, 199.152f), new Vector2(888.938f, 199.491f), "0be30329294e16d2fa45731caae64625"),
        ["ProfessorTakGiHunTransparent"] = new Entry(1699.000f, 926.000f, new Vector2(806.729f, 209.538f), new Vector2(885.706f, 208.390f), "274825c63402ef71bbe775adb9825158"),
        ["ProfessorYoonTransparent"] = new Entry(1699.000f, 926.000f, new Vector2(825.848f, 85.674f), new Vector2(859.001f, 85.630f), "04c9b2a9c0d85de00f551173e3a748e1"),
    };

    public static bool TryGet(string picture, out Entry entry) => Eyes.TryGetValue(picture, out entry);
}
