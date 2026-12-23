using System.Collections.Generic;
using UnityEngine;

namespace Pinball
{
    public struct ScoreEntry
    {
        public string initials;
        public int score;
    }

    /// <summary>The ten best games, kept in PlayerPrefs as "ABC:1200;DEF:900".</summary>
    public class HighScores
    {
        public const int Size = 10;
        const string Key = "NovaOrbit.Table";
        const string OldKey = "NovaOrbit.HighScore";   // the single score kept by earlier versions

        public readonly List<ScoreEntry> entries = new List<ScoreEntry>();
        readonly bool persist;

        public int Best => entries.Count > 0 ? entries[0].score : 0;

        /// <summary>With persist off (the self test) nothing is read or written.</summary>
        public HighScores(bool persist)
        {
            this.persist = persist;
            if (!persist) return;

            foreach (string item in PlayerPrefs.GetString(Key, "").Split(';'))
            {
                string[] parts = item.Split(':');
                if (parts.Length == 2 && int.TryParse(parts[1], out int score)) Add(parts[0], score);
            }
            int old = PlayerPrefs.GetInt(OldKey, 0);
            if (entries.Count == 0 && old > 0) Add("---", old);
        }

        public bool Qualifies(int score)
        {
            return score > 0 && (entries.Count < Size || score > entries[entries.Count - 1].score);
        }

        /// <summary>Returns the row the score landed in, or -1. An equal score goes below the older one.</summary>
        public int Add(string initials, int score)
        {
            if (!Qualifies(score)) return -1;
            int row = 0;
            while (row < entries.Count && entries[row].score >= score) row++;
            entries.Insert(row, new ScoreEntry { initials = initials, score = score });
            if (entries.Count > Size) entries.RemoveAt(Size);
            return row;
        }

        public void Save()
        {
            if (!persist) return;
            var items = new List<string>();
            foreach (var e in entries) items.Add(e.initials + ":" + e.score);
            PlayerPrefs.SetString(Key, string.Join(";", items));
            PlayerPrefs.Save();
        }
    }
}
