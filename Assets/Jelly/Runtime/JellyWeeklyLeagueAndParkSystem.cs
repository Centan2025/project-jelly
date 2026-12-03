using System;
using System.Collections.Generic;
using UnityEngine;

namespace Jelly
{
    public struct LeagueStandingEntry
    {
        public string PlayerName;
        public int WeeklyPoints;
        public bool IsLocalPlayer;
    }

    /// <summary>
    /// Weekly Jelly League (Bronze -> Silver -> Gold -> Emerald -> Diamond)
    /// and Collectible 3D Accessories persistence for long-term D7/D30 motivation.
    /// </summary>
    public class JellyWeeklyLeagueSystem
    {
        private const string PrefWeeklyPoints = "PJ3_WeeklyLeaguePts";
        private const string PrefLeagueWeekId = "PJ3_LeagueWeekId";
        private const string PrefAccessoryMask = "PJ3_AccessoryMask";
        private const string PrefSelectedAcc = "PJ3_SelectedAccessory";

        public static readonly string[] TierNames =
        {
            "BRONZ JÖLE LİGİ",
            "GÜMÜŞ JÖLE LİGİ",
            "ALTIN JÖLE LİGİ",
            "ZÜMRÜT JÖLE LİGİ",
            "ELMAS JÖLE LİGİ"
        };

        private static readonly string[] RivalNames =
        {
            "MaviDamla", "KarpuzKral", "SüperJöle", "BalKüpü",
            "NeonKayak", "YıldızJel", "HızlıPuding", "KristalAvcı"
        };

        private static readonly int[] RivalBaseScores = { 420, 950, 1650, 2600, 3900, 5600, 7800, 10500 };

        public int WeeklyPoints { get; private set; }
        public int UnlockedAccessoryMask { get; private set; } = 1;
        public int SelectedAccessoryIndex { get; private set; }

        public int CurrentTierIndex
        {
            get
            {
                if (WeeklyPoints >= 10000) return 4;
                if (WeeklyPoints >= 5500) return 3;
                if (WeeklyPoints >= 2500) return 2;
                if (WeeklyPoints >= 900) return 1;
                return 0;
            }
        }

        public string CurrentTierName => TierNames[CurrentTierIndex];

        public static int ComputeWeekId(DateTime date)
        {
            var monday = date.Date.AddDays(-((int)date.DayOfWeek + 6) % 7);
            return monday.Year * 10000 + monday.Month * 100 + monday.Day;
        }

        public void LoadState()
        {
            int weekId = ComputeWeekId(DateTime.Now);
            int savedWeek = PlayerPrefs.GetInt(PrefLeagueWeekId, 0);
            // Migrate the legacy bucket without discarding the player's existing score.
            if (savedWeek > 0 && savedWeek < 1000000)
            {
                savedWeek = weekId;
                PlayerPrefs.SetInt(PrefLeagueWeekId, weekId);
            }
            if (savedWeek != weekId)
            {
                PlayerPrefs.SetInt(PrefLeagueWeekId, weekId);
                PlayerPrefs.SetInt(PrefWeeklyPoints, 0);
            }
            WeeklyPoints = PlayerPrefs.GetInt(PrefWeeklyPoints, 0);
            UnlockedAccessoryMask = PlayerPrefs.GetInt(PrefAccessoryMask, 1);
            SelectedAccessoryIndex = PlayerPrefs.GetInt(PrefSelectedAcc, 0);
        }

        public void AddWeeklyPoints(int runScore)
        {
            if (runScore <= 0) return;
            LoadState();
            WeeklyPoints = (int)Math.Min(int.MaxValue, (long)WeeklyPoints + runScore);
            PlayerPrefs.SetInt(PrefWeeklyPoints, WeeklyPoints);
        }

        public bool IsAccessoryUnlocked(int idx)
        {
            if (idx <= 0) return true;
            return (UnlockedAccessoryMask & (1 << idx)) != 0;
        }

        public bool TryUnlockAndEquipAccessory(int idx, JellyDailyAndMetaSystem meta)
        {
            if (idx < 0 || idx >= JellyAccessoryAndExpressionController.AccessoryPrices.Length) return false;
            if (!IsAccessoryUnlocked(idx))
            {
                int price = JellyAccessoryAndExpressionController.AccessoryPrices[idx];
                if (meta == null || meta.Droplets < price) return false;
                if (!meta.TrySpendDroplets(price)) return false;
                UnlockedAccessoryMask |= (1 << idx);
                PlayerPrefs.SetInt(PrefAccessoryMask, UnlockedAccessoryMask);
            }
            SelectedAccessoryIndex = idx;
            PlayerPrefs.SetInt(PrefSelectedAcc, SelectedAccessoryIndex);
            PlayerPrefs.Save();
            return true;
        }

        public List<LeagueStandingEntry> BuildSortedStandings(out int playerRank)
        {
            var list = new List<LeagueStandingEntry>(RivalNames.Length + 1);
            for (int i = 0; i < RivalNames.Length; i++)
            {
                list.Add(new LeagueStandingEntry
                {
                    PlayerName = RivalNames[i] + " (Bot)",
                    WeeklyPoints = RivalBaseScores[i],
                    IsLocalPlayer = false
                });
            }
            list.Add(new LeagueStandingEntry
            {
                PlayerName = "SEN (Jöle Şampiyonu)",
                WeeklyPoints = WeeklyPoints,
                IsLocalPlayer = true
            });
            list.Sort((a, b) => {
                int points = b.WeeklyPoints.CompareTo(a.WeeklyPoints);
                if (points != 0) return points;
                if (a.IsLocalPlayer != b.IsLocalPlayer) return a.IsLocalPlayer ? -1 : 1;
                return string.CompareOrdinal(a.PlayerName, b.PlayerName);
            });

            playerRank = list.Count;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].IsLocalPlayer)
                {
                    playerRank = i + 1;
                    break;
                }
            }
            return list;
        }
    }

    // Optional, permanent cosmetic progress; no timers, penalties or pay-to-win bonuses.
    public class JellyParkSystem
    {
        public const int MaxTier = 3;
        public static readonly string[] AttractionNames = { "Su Kaydırağı", "Şeker Bahçesi", "Kristal Havuzu", "Volkan Rampası", "Galaksi Kubbesi" };
        private static readonly int[] BaseCosts = { 100, 150, 200, 250, 300 };
        public static int GetTier(int index) => index < 0 || index >= AttractionNames.Length ? 0 : Mathf.Clamp(PlayerPrefs.GetInt($"PJ4_Park_{index}", 0), 0, MaxTier);
        public static int GetCost(int index, int tier) => index < 0 || index >= BaseCosts.Length || tier < 0 || tier >= MaxTier ? 0 : BaseCosts[index] * (tier + 1);
        public static int RequiredLevel(int index) => Mathf.Max(1, index * 3 + 1);
        public bool TryUpgrade(int index, int unlockedLevel, JellyDailyAndMetaSystem meta)
        {
            if (index < 0 || index >= AttractionNames.Length || unlockedLevel < RequiredLevel(index) || meta == null) return false;
            int tier = GetTier(index);
            if (tier >= MaxTier || !meta.TrySpendDroplets(GetCost(index, tier))) return false;
            PlayerPrefs.SetInt($"PJ4_Park_{index}", tier + 1);
            PlayerPrefs.Save();
            return true;
        }
    }

}
