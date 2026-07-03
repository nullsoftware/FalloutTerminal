namespace FalloutTerminal
{
    internal enum Difficulty
    {
        Novice,
        Advanced,
        Expert,
        Master
    }

    /// <summary>
    /// Supplies the candidate password words. Fallout ties difficulty to word
    /// length: harder locks use longer words (and, here, more of them).
    /// </summary>
    internal static class WordBank
    {
        // All upper-case, letters only. Grouped loosely by length.
        private static readonly string[] Words =
        {
            // 4-5
            "COST","MIND","LOOK","FEEL","DEAL","GIVE","SAME","OVER","MOST","NEAR",
            "TEAM","RICH","HAND","BOMB","VAULT","STEEL","ATOMS","POWER","RADIO","GHOUL",
            "RIFLE","SCRAP","CAPS","DOGS","LOOT",
            // 6-8
            "REACTOR","CIRCUIT","TERMINAL","OVERSEER","SETTLER","RAIDERS","MUTANT","FUSION",
            "SYNTHS","COURSER","MINUTES","STIMPAK","RADROACH","MOLERAT","DEATHCLAW","PROTECT",
            "SALVAGE","NUCLEAR","BROTHER","COMMAND","NETWORK","MAINTAIN",
            // 9-10
            "COMMANDER","WASTELAND","INSTITUTE","PROTECTED","RADIATION","MECHANIST","LIBERTY",
            "GENERATOR","OVERRIDDEN","ASSEMBLY","DIRECTIVE","PERIMETER","OPERATIVE","CONTAGION",
            // 11-12
            "TERMINATION","INSTALLATION","CONTAINMENT","INTELLIGENT","PROTOTYPES","CALIBRATION",
            "PENETRATION","REGISTRATION","CONFISCATED","COORDINATES","EXPERIMENTS","ENCRYPTION"
        };

        public static (int minLen, int maxLen, int wordCount) Profile(Difficulty d) => d switch
        {
            Difficulty.Novice   => (4, 5, 6),
            Difficulty.Advanced => (6, 8, 8),
            Difficulty.Expert   => (8, 10, 10),
            Difficulty.Master   => (11, 12, 12),
            _ => (5, 6, 7)
        };

        /// <summary>
        /// Returns a set of same-length words for the given difficulty. All words
        /// in a round share one length (a core rule of the minigame).
        /// </summary>
        public static List<string> Pick(Difficulty difficulty, int count)
        {
            var (minLen, maxLen, _) = Profile(difficulty);

            // Choose a single length that has enough distinct words available.
            var byLength = Enumerable.Range(minLen, maxLen - minLen + 1)
                .Select(len => Words.Where(w => w.Length == len).Distinct().ToList())
                .Where(g => g.Count >= 2)
                .ToList();

            List<string> pool;
            if (byLength.Count == 0)
                pool = Words.Distinct().ToList();
            else
                pool = byLength[TerminalUI.Rng.Next(byLength.Count)];

            count = Math.Min(count, pool.Count);

            // Shuffle and take.
            return pool.OrderBy(_ => TerminalUI.Rng.Next()).Take(count).ToList();
        }
    }
}
