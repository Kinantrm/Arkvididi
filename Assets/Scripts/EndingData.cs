public enum EndingType
{
    Ending1_TolakBiasa,      // nolak tugas tambahan sebelum hari 6
    Ending2_Dibully,         // nolak tugas di hari 6 ke atas
    Ending3_Dipecat,         // HP habis
    Ending4_BudakKorporat    // semua hari selesai
}

public static class EndingData
{
    public static EndingType Current = EndingType.Ending3_Dipecat;
}
