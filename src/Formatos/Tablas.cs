namespace RadiataTools;

// Tablas del estándar MPEG-2 (ISO 13818-2) y la capa que el juego pone sobre sus videos
static class Tablas
{
    public static readonly int[] B14 =
    {
        3, 2, 4, 4, 5, 5, 6, 7, 38, 8, 33, 8, 10, 10, 29, 12,
        24, 12, 19, 12, 16, 12, 26, 13, 25, 13, 24, 13, 23, 13, 31, 14,
        30, 14, 29, 14, 28, 14, 27, 14, 26, 14, 25, 14, 24, 14, 23, 14,
        22, 14, 21, 14, 20, 14, 19, 14, 18, 14, 17, 14, 16, 14, 24, 15,
        23, 15, 22, 15, 21, 15, 20, 15, 19, 15, 18, 15, 17, 15, 16, 15,
        3, 3, 6, 6, 37, 8, 12, 10, 27, 12, 22, 13, 21, 13, 31, 15,
        30, 15, 29, 15, 28, 15, 27, 15, 26, 15, 25, 15, 19, 16, 18, 16,
        17, 16, 16, 16, 5, 4, 4, 7, 11, 10, 20, 12, 20, 13, 7, 5,
        36, 8, 28, 12, 19, 13, 6, 5, 15, 10, 18, 12, 7, 6, 9, 10,
        18, 13, 5, 6, 30, 12, 20, 16, 4, 6, 21, 12, 7, 7, 17, 12,
        5, 7, 17, 13, 39, 8, 16, 13, 35, 8, 26, 16, 34, 8, 25, 16,
        32, 8, 24, 16, 14, 10, 23, 16, 13, 10, 22, 16, 8, 10, 21, 16,
        31, 12, 26, 12, 25, 12, 23, 12, 22, 12, 31, 13, 30, 13, 29, 13,
        28, 13, 27, 13, 31, 16, 30, 16, 29, 16, 28, 16, 27, 16, 1, 6,
        2, 2,
    };
    public static readonly int[] B15 =
    {
        2, 2, 6, 3, 7, 4, 28, 5, 29, 5, 5, 6, 4, 6, 123, 7,
        124, 7, 35, 8, 34, 8, 250, 8, 251, 8, 254, 8, 255, 8, 31, 14,
        30, 14, 29, 14, 28, 14, 27, 14, 26, 14, 25, 14, 24, 14, 23, 14,
        22, 14, 21, 14, 20, 14, 19, 14, 18, 14, 17, 14, 16, 14, 24, 15,
        23, 15, 22, 15, 21, 15, 20, 15, 19, 15, 18, 15, 17, 15, 16, 15,
        2, 3, 6, 5, 121, 7, 39, 8, 32, 8, 22, 13, 21, 13, 31, 15,
        30, 15, 29, 15, 28, 15, 27, 15, 26, 15, 25, 15, 19, 16, 18, 16,
        17, 16, 16, 16, 5, 5, 7, 7, 252, 8, 12, 10, 20, 13, 7, 5,
        38, 8, 28, 12, 19, 13, 6, 6, 253, 8, 18, 12, 7, 6, 4, 9,
        18, 13, 6, 7, 30, 12, 20, 16, 4, 7, 21, 12, 5, 7, 17, 12,
        120, 7, 17, 13, 122, 7, 16, 13, 33, 8, 26, 16, 37, 8, 25, 16,
        36, 8, 24, 16, 5, 9, 23, 16, 7, 9, 22, 16, 13, 10, 21, 16,
        31, 12, 26, 12, 25, 12, 23, 12, 22, 12, 31, 13, 30, 13, 29, 13,
        28, 13, 27, 13, 31, 16, 30, 16, 29, 16, 28, 16, 27, 16, 1, 6,
        6, 4,
    };
    public static readonly int[] Nivel =
    {
        1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16,
        17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32,
        33, 34, 35, 36, 37, 38, 39, 40, 1, 2, 3, 4, 5, 6, 7, 8,
        9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 1, 2, 3, 4, 5, 1,
        2, 3, 4, 1, 2, 3, 1, 2, 3, 1, 2, 3, 1, 2, 1, 2,
        1, 2, 1, 2, 1, 2, 1, 2, 1, 2, 1, 2, 1, 2, 1, 2,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
    };
    public static readonly int[] Salto =
    {
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 3,
        3, 3, 3, 4, 4, 4, 5, 5, 5, 6, 6, 6, 7, 7, 8, 8,
        9, 9, 10, 10, 11, 11, 12, 12, 13, 13, 14, 14, 15, 15, 16, 16,
        17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31,
    };
    public static readonly int[] LumC =
    {
        4, 0, 1, 5, 6, 14, 30, 62, 126, 254, 510, 511,
    };
    public static readonly int[] LumB =
    {
        3, 2, 2, 3, 3, 4, 5, 6, 7, 8, 9, 9,
    };
    public static readonly int[] CroC =
    {
        0, 1, 2, 6, 14, 30, 62, 126, 254, 510, 1022, 1023,
    };
    public static readonly int[] CroB =
    {
        2, 2, 2, 3, 4, 5, 6, 7, 8, 9, 10, 10,
    };
    public static readonly int[] Inc =
    {
        1, 1, 3, 3, 2, 3, 3, 4, 2, 4, 3, 5, 2, 5, 7, 7,
        6, 7, 11, 8, 10, 8, 9, 8, 8, 8, 7, 8, 6, 8, 23, 10,
        22, 10, 21, 10, 20, 10, 19, 10, 18, 10, 35, 11, 34, 11, 33, 11,
        32, 11, 31, 11, 30, 11, 29, 11, 28, 11, 27, 11, 26, 11, 25, 11,
        24, 11, 8, 11, 15, 11, 0, 8,
    };
    public static readonly int[] Zig =
    {
        0, 1, 8, 16, 9, 2, 3, 10, 17, 24, 32, 25, 18, 11, 4, 5,
        12, 19, 26, 33, 40, 48, 41, 34, 27, 20, 13, 6, 7, 14, 21, 28,
        35, 42, 49, 56, 57, 50, 43, 36, 29, 22, 15, 23, 30, 37, 44, 51,
        58, 59, 52, 45, 38, 31, 39, 46, 53, 60, 61, 54, 47, 55, 62, 63,
    };
    public static readonly int[] Alt =
    {
        0, 8, 16, 24, 1, 9, 2, 10, 17, 25, 32, 40, 48, 56, 57, 49,
        41, 33, 26, 18, 3, 11, 4, 12, 19, 27, 34, 42, 50, 58, 35, 43,
        51, 59, 20, 28, 5, 13, 6, 14, 21, 29, 36, 44, 52, 60, 37, 45,
        53, 61, 22, 30, 7, 15, 23, 31, 38, 46, 54, 62, 39, 47, 55, 63,
    };
    public static readonly int[] QNo =
    {
        0, 1, 2, 3, 4, 5, 6, 7, 8, 10, 12, 14, 16, 18, 20, 22,
        24, 28, 32, 36, 40, 44, 48, 52, 56, 64, 72, 80, 88, 96, 104, 112,
    };
    public static readonly byte[] Clave = Convert.FromBase64String(
        "d1Ij3fDv34SKIycfulk6CpIaq90gTgTyhiZglLfbLhlNJRJwOh7Ck5j0XXm2XsKxHH9mGsXm2YSK5+kGelklCnRSI93w79+EiSMnH7pZOgqRGqvdIE4E8oUm"
            + "YJS32y4ZTiUScDoewpOb9F15tl7CsR9/ZhrF5tmEiefpBnpZJQp1UiPd8O/fhIgjJx+6WToKkBqr3SBOBPKEJmCUt9suGU8lEnA6HsKTmvRdebZewrEef2Ya"
            + "xebZhIjn6QZ6WSUKclIj3fDv34SPIycfulk6Cpcaq90gTgTygyZglLfbLhlIJRJwOh7Ck530XXm2XsKxGX9mGsXm2YSP5+kGelklCnNSI93w79+EjiMnH7pZ"
            + "OgqWGqvdIE4E8oImYJS32y4ZSSUScDoewpOc9F15tl7CsRh/ZhrF5tmEjufpBnpZJQpwUiPd8O/fhI0jJx+6WToKlRqr3SBOBPKBJmCUt9suGUolEnA6HsKT"
            + "n/RdebZewrEbf2YaxebZhI3n6QZ6WSUKcVIj3fDv34SMIycfulk6CpQaq90gTgTygCZglLfbLhlLJRJwOh7Ck570XXm2XsKxGn9mGsXm2YSM5+kGelklCg5S"
            + "I93w79+E8yMnH7pZOgrrGqvdIE4E8v8mYJS32y4ZNCUScDoewpPh9F15tl7CsWV/ZhrF5tmE8+fpBnpZJQoPUiPd8O/fhPIjJx+6WToK6hqr3SBOBPL+JmCU"
            + "t9suGTUlEnA6HsKT4PRdebZewrFkf2YaxebZhPLn6QZ6WSUKDFIj3fDv34TxIycfulk6Cukaq90gTgTy/SZglLfbLhk2JRJwOh7Ck+P0XXm2XsKxZ39mGsXm"
            + "2YTx5+kGelklCg1SI93w79+E8CMnH7pZOgroGqvdIE4E8vwmYJS32y4ZNyUScDoewpPi9F15tl7CsWZ/ZhrF5tmE8OfpBnpZJQoKUiPd8O/fhPcjJx+6WToK"
            + "7xqr3SBOBPL7JmCUt9suGTAlEnA6HsKT5fRdebZewrFhf2YaxebZhPfn6QZ6WSUKC1Ij3fDv34T2Iycfulk6Cu4aq90gTgTy+iZglLfbLhkxJRJwOh7Ck+T0"
            + "XXm2XsKxYH9mGsXm2YT25+kGelklCghSI93w79+E9SMnH7pZOgrtGqvdIE4E8vkmYJS32y4ZMiUScDoewpPn9F15tl7CsWN/ZhrF5tmE9efpBnpZJQoJUiPd"
            + "8O/fhPQjJx+6WToK7Bqr3SBOBPL4JmCUt9suGTMlEnA6HsKT5vRdebZewrFif2YaxebZhPTn6QZ6WSUKBlIj3fDv34T7Iycfulk6CuMaq90gTgTy9yZglLfb"
            + "Lhk8JRJwOh7Ck+n0XXm2XsKxbX9mGsXm2YT75+kGelklCgdSI93w79+E+iMnH7pZOgriGqvdIE4E8vYmYJS32y4ZPSUScDoewpPo9F15tl7CsWx/ZhrF5tmE"
            + "+ufpBnpZJQoEUiPd8O/fhPkjJx+6WToK4Rqr3SBOBPL1JmCUt9suGT4lEnA6HsKT6/RdebZewrFvf2YaxebZhPnn6QZ6WSUKBVIj3fDv34T4Iycfulk6CuAa"
            + "q90gTgTy9CZglLfbLhk/JRJwOh7Ck+r0XXm2XsKxbn9mGsXm2YT45+kGelklCgJSI93w79+E/yMnH7pZOgrnGqvdIE4E8vMmYJS32y4ZOCUScDoewpPt9F15"
            + "tl7CsWl/ZhrF5tmE/+fpBnpZJQoDUiPd8O/fhP4jJx+6WToK5hqr3SBOBPLyJmCUt9suGTklEnA6HsKT7PRdebZewrFof2YaxebZhP7n6QZ6WSUKAFIj3fDv"
            + "34T9Iycfulk6CuUaq90gTgTy8SZglLfbLhk6JRJwOh7Ck+/0XXm2XsKxa39mGsXm2YT95+kGelklCgFSI93w79+E/CMnH7pZOgrkGqvdIE4E8vAmYJS32y4Z"
            + "OyUScDoewpPu9F15tl7CsWp/ZhrF5tmE/OfpBnpZJQoeUiPd8O/fhOMjJx+6WToK+xqr3SBOBPLvJmCUt9suGSQlEnA6HsKT8fRdebZewrF1f2YaxebZhOPn"
            + "6QZ6WSUKH1Ij3fDv34TiIycfulk6Cvoaq90gTgTy7iZglLfbLhklJRJwOh7Ck/D0XXm2XsKxdH9mGsXm2YTi5+kGelklChxSI93w79+E4SMnH7pZOgr5Gqvd"
            + "IE4E8u0mYJS32y4ZJiUScDoewpPz9F15tl7CsXd/ZhrF5tmE4efpBnpZJQodUiPd8O/fhOAjJx+6WToK+Bqr3SBOBPLsJmCUt9suGSclEnA6HsKT8vRdebZe"
            + "wrF2f2YaxebZhODn6QZ6WSUKGlIj3fDv34TnIycfulk6Cv8aq90gTgTy6yZglLfbLhkgJRJwOh7Ck/X0XXm2XsKxcX9mGsXm2YTn5+kGelklChtSI93w79+E"
            + "5iMnH7pZOgr+GqvdIE4E8uomYJS32y4ZISUScDoewpP09F15tl7CsXB/ZhrF5tmE5ufpBnpZJQoYUiPd8O/fhOUjJx+6WToK/Rqr3SBOBPLpJmCUt9suGSIl"
            + "EnA6HsKT9/RdebZewrFzf2YaxebZhOXn6QZ6WSUKGVIj3fDv34TkIycfulk6Cvwaq90gTgTy6CZglLfbLhkjJRJwOh7Ck/b0XXm2XsKxcn9mGsXm2YTk5+kG"
            + "elklChZSI93w79+E6yMnH7pZOgrzGqvdIE4E8ucmYJS32y4ZLCUScDoewpP59F15tl7CsX1/ZhrF5tmE6+fpBnpZJQo="
    );
}
