namespace DotaStats.MVC.Models;

public static class PlayerRank
{
    private static readonly string[] Medals = ["Herald", "Guardian", "Crusader", "Archon", "Legend", "Ancient", "Divine"];
    private static readonly string[] Levels = ["I", "II", "III", "IV", "V"];

    public static string Format(int? rankTier)
    {
        if (rankTier is null or 0)
            return "Brak rangi";
        if (rankTier == 80)
            return "Immortal";

        // OpenDota encodes the medal in the tens digit and the star count in the units.
        var (medal, level) = Math.DivRem(rankTier.Value, 10);
        if (medal < 1 || medal > Medals.Length || level < 1 || level > Levels.Length)
            return "Brak danych";

        return $"{Medals[medal - 1]} {Levels[level - 1]}";
    }
}
