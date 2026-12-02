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

        public void LoadState()
        {
            int weekId = DateTime.Now.Year * 100 + (DateTime.Now.DayOfYear / 7);
            int savedWeek = PlayerPrefs.GetInt(PrefLeagueWeekId, 0);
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
            WeeklyPoints += runScore;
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
                // Deduct via negative droplet helper or direct PlayerPrefs sync
                meta.AddDroplets(0); // ensure loaded
                if (!SpendDroplets(meta, price)) return false;
                UnlockedAccessoryMask |= (1 << idx);
                PlayerPrefs.SetInt(PrefAccessoryMask, UnlockedAccessoryMask);
            }
            SelectedAccessoryIndex = idx;
            PlayerPrefs.SetInt(PrefSelectedAcc, SelectedAccessoryIndex);
            return true;
        }

        private static bool SpendDroplets(JellyDailyAndMetaSystem meta, int cost)
        {
            int cur = PlayerPrefs.GetInt("PJ2_Droplets", meta.Droplets);
            if (cur < cost) return false;
            PlayerPrefs.SetInt("PJ2_Droplets", cur - cost);
            meta.LoadState();
            return true;
        }

        public List<LeagueStandingEntry> BuildSortedStandings(out int playerRank)
        {
            var list = new List<LeagueStandingEntry>(RivalNames.Length + 1);
            for (int i = 0; i < RivalNames.Length; i++)
            {
                list.Add(new LeagueStandingEntry
                {
                    PlayerName = RivalNames[i],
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
            list.Sort((a, b) => b.WeeklyPoints.CompareTo(a.WeeklyPoints));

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
}
