using System;
using System.Collections.Generic;
using UnityEngine;

namespace Jelly
{
    [Serializable]
    public struct JellyGhostSample
    {
        public float z;
        public float x;
        public float m;
        public float mass;
        public float t;
    }

    [Serializable]
    public class JellyGhostRecording
    {
        public string trackKey;
        public int bestScore;
        public bool timed;
        public List<JellyGhostSample> samples = new List<JellyGhostSample>();
    }

    /// <summary>
    /// Daily Retention Engine: Daily Splash (date-seeded challenge & 7-day streak),
    /// Local Ghost Run Recorder/Sampler, Jelly Kitchen Cosmetic Unlocks, and Real Daily Quests.
    /// </summary>
    public class JellyDailyAndMetaSystem
    {
        private const string PrefDroplets = "PJ2_Droplets";
        private const string PrefSkinMask = "PJ2_SkinMask";
        private const string PrefTrailMask = "PJ2_TrailMask";
        private const string PrefEffectMask = "PJ2_EffectMask";
        private const string PrefLastDailyDate = "PJ2_LastDailyDate";
        private const string PrefDailyStreak = "PJ2_DailyStreak";
        private const string PrefDailyBestToday = "PJ2_DailyBestToday";
        private const string PrefQuestDate = "PJ2_QuestDate";
        private const string PrefQuestPerfect = "PJ2_QuestPerfect";
        private const string PrefQuestSmash = "PJ2_QuestSmash";
        private const string PrefQuestDailyRun = "PJ2_QuestDailyRun";
        private const string PrefQuestClaimMask = "PJ2_QuestClaimMask";

        public static readonly int[] CosmeticPrices = { 0, 120, 220, 350, 500, 750 };

        public int Droplets { get; private set; }
        public int UnlockedSkinMask { get; private set; } = 1;
        public int UnlockedTrailMask { get; private set; } = 1;
        public int UnlockedEffectMask { get; private set; } = 1;

        public int TodaySeed { get; private set; }
        public int DailyStreakCount { get; private set; }
        public bool CompletedDailyToday { get; private set; }
        public int DailyBestScoreToday { get; private set; }

        // Real daily quest counters (reset cleanly to 0 each day — zero fake initial progress!)
        public int DailyPerfectFitsCount { get; private set; }
        public int DailyCrystalSmashesCount { get; private set; }
        public int DailySplashRunsCompleted { get; private set; }
        public int DailyQuestClaimedMask { get; private set; }

        public const int QuestTargetPerfects = 8;
        public const int QuestTargetSmashes = 3;
        public const int QuestTargetDailyRuns = 1;

        // Live Ghost Run Recording & Playback
        private readonly List<JellyGhostSample> _liveSamples = new List<JellyGhostSample>(1024);
        private JellyGhostRecording _activeBestGhost;
        private string _activeTrackKey = "";
        private float _nextSampleZ;

        public bool HasActiveGhost => _activeBestGhost != null && _activeBestGhost.samples != null && _activeBestGhost.samples.Count >= 2;
        public int ActiveGhostBestScore => HasActiveGhost ? _activeBestGhost.bestScore : 0;

        public static int ComputeDateSeed(DateTime dt)
        {
            return dt.Year * 10000 + dt.Month * 100 + dt.Day;
        }

        public void LoadState()
        {
            TodaySeed = ComputeDateSeed(DateTime.Now);
            Droplets = PlayerPrefs.GetInt(PrefDroplets, 80);
            UnlockedSkinMask = PlayerPrefs.GetInt(PrefSkinMask, 1);
            UnlockedTrailMask = PlayerPrefs.GetInt(PrefTrailMask, 1);
            UnlockedEffectMask = PlayerPrefs.GetInt(PrefEffectMask, 1);

            int lastDaily = PlayerPrefs.GetInt(PrefLastDailyDate, 0);
            int savedStreak = PlayerPrefs.GetInt(PrefDailyStreak, 0);
            int yesterdaySeed = ComputeDateSeed(DateTime.Now.AddDays(-1));

            if (lastDaily == TodaySeed)
            {
                CompletedDailyToday = true;
                DailyStreakCount = Mathf.Max(1, savedStreak);
                DailyBestScoreToday = PlayerPrefs.GetInt(PrefDailyBestToday, 0);
            }
            else if (lastDaily == yesterdaySeed)
            {
                CompletedDailyToday = false;
                DailyStreakCount = savedStreak;
                DailyBestScoreToday = 0;
            }
            else
            {
                CompletedDailyToday = false;
                DailyStreakCount = 0;
                DailyBestScoreToday = 0;
            }

            int questDate = PlayerPrefs.GetInt(PrefQuestDate, 0);
            if (questDate != TodaySeed)
            {
                PlayerPrefs.SetInt(PrefQuestDate, TodaySeed);
                PlayerPrefs.SetInt(PrefQuestPerfect, 0);
                PlayerPrefs.SetInt(PrefQuestSmash, 0);
                PlayerPrefs.SetInt(PrefQuestDailyRun, 0);
                PlayerPrefs.SetInt(PrefQuestClaimMask, 0);
            }

            DailyPerfectFitsCount = PlayerPrefs.GetInt(PrefQuestPerfect, 0);
            DailyCrystalSmashesCount = PlayerPrefs.GetInt(PrefQuestSmash, 0);
            DailySplashRunsCompleted = PlayerPrefs.GetInt(PrefQuestDailyRun, 0);
            DailyQuestClaimedMask = PlayerPrefs.GetInt(PrefQuestClaimMask, 0);
        }

        public void AddDroplets(int amount)
        {
            if (amount <= 0) return;
            Droplets = (int)Math.Min(int.MaxValue, (long)Droplets + amount);
            PlayerPrefs.SetInt(PrefDroplets, Droplets);
        }

        public bool TrySpendDroplets(int cost)
        {
            if (cost < 0 || Droplets < cost) return false;
            Droplets -= cost;
            PlayerPrefs.SetInt(PrefDroplets, Droplets);
            return true;
        }

        public void RecordPerfectFit()
        {
            DailyPerfectFitsCount++;
            PlayerPrefs.SetInt(PrefQuestPerfect, DailyPerfectFitsCount);
        }

        public void RecordCrystalSmash()
        {
            DailyCrystalSmashesCount++;
            PlayerPrefs.SetInt(PrefQuestSmash, DailyCrystalSmashesCount);
        }

        public int CompleteDailySplashRun(int finalScore, out bool unlockedStreakSkin)
        {
            unlockedStreakSkin = false;
            DailySplashRunsCompleted++;
            PlayerPrefs.SetInt(PrefQuestDailyRun, DailySplashRunsCompleted);

            int bonusDroplets = 35;
            if (!CompletedDailyToday)
            {
                CompletedDailyToday = true;
                DailyStreakCount++;
                PlayerPrefs.SetInt(PrefLastDailyDate, TodaySeed);
                PlayerPrefs.SetInt(PrefDailyStreak, DailyStreakCount);
                bonusDroplets += 50 + Mathf.Min(7, DailyStreakCount) * 15;

                // 7-day streak unlocks Golden Honey Jelly (Skin #4) automatically!
                if (DailyStreakCount >= 7 && (UnlockedSkinMask & (1 << 4)) == 0)
                {
                    UnlockedSkinMask |= (1 << 4);
                    PlayerPrefs.SetInt(PrefSkinMask, UnlockedSkinMask);
                    unlockedStreakSkin = true;
                }
            }

            if (finalScore > DailyBestScoreToday)
            {
                DailyBestScoreToday = finalScore;
                PlayerPrefs.SetInt(PrefDailyBestToday, DailyBestScoreToday);
            }

            AddDroplets(bonusDroplets);
            return bonusDroplets;
        }

        public bool IsQuestCompleted(int questIdx)
        {
            switch (questIdx)
            {
                case 0: return DailyPerfectFitsCount >= QuestTargetPerfects;
                case 1: return DailyCrystalSmashesCount >= QuestTargetSmashes;
                case 2: return DailySplashRunsCompleted >= QuestTargetDailyRuns;
                default: return false;
            }
        }

        public bool IsQuestClaimed(int questIdx) => (DailyQuestClaimedMask & (1 << questIdx)) != 0;

        public bool TryClaimQuestReward(int questIdx, out int rewardDroplets)
        {
            rewardDroplets = 0;
            if (!IsQuestCompleted(questIdx) || IsQuestClaimed(questIdx)) return false;

            rewardDroplets = questIdx == 2 ? 120 : 85;
            DailyQuestClaimedMask |= (1 << questIdx);
            PlayerPrefs.SetInt(PrefQuestClaimMask, DailyQuestClaimedMask);
            AddDroplets(rewardDroplets);
            PlayerPrefs.Save();
            return true;
        }

        public bool IsCosmeticUnlocked(int tab, int index)
        {
            if (tab < 0 || tab > 2 || index < 0 || index >= CosmeticPrices.Length) return false;
            if (index == 0) return true;
            int mask = tab == 0 ? UnlockedSkinMask : (tab == 1 ? UnlockedTrailMask : UnlockedEffectMask);
            return (mask & (1 << index)) != 0;
        }

        public bool TryUnlockCosmetic(int tab, int index)
        {
            if (tab < 0 || tab > 2 || index < 0 || index >= CosmeticPrices.Length) return false;
            if (IsCosmeticUnlocked(tab, index)) return true;

            int price = CosmeticPrices[index];
            if (!TrySpendDroplets(price)) return false;

            if (tab == 0)
            {
                UnlockedSkinMask |= (1 << index);
                PlayerPrefs.SetInt(PrefSkinMask, UnlockedSkinMask);
            }
            else if (tab == 1)
            {
                UnlockedTrailMask |= (1 << index);
                PlayerPrefs.SetInt(PrefTrailMask, UnlockedTrailMask);
            }
            else
            {
                UnlockedEffectMask |= (1 << index);
                PlayerPrefs.SetInt(PrefEffectMask, UnlockedEffectMask);
            }
            PlayerPrefs.Save();
            return true;
        }

        // =====================================================================
        // LOCAL GHOST RUN RECORDER & INTERPOLATOR (2.4m spatial cadence, zero server cost)
        // =====================================================================
        public void BeginGhostSession(string trackKey)
        {
            _activeTrackKey = trackKey;
            _liveSamples.Clear();
            _nextSampleZ = 0f;

            if (string.IsNullOrEmpty(trackKey)) { _activeBestGhost = null; return; }
            string json = PlayerPrefs.GetString("PJ2_Ghost_" + trackKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    _activeBestGhost = JsonUtility.FromJson<JellyGhostRecording>(json);
                }
                catch
                {
                    _activeBestGhost = null;
                }
            }
            else
            {
                _activeBestGhost = null;
            }
        }

        public void RecordLiveStep(float distanceZ, float lateralX, float morphAxis, float mass, float elapsed = -1f)
        {
            if (distanceZ < _nextSampleZ || _liveSamples.Count >= 1024) return;
            _nextSampleZ = distanceZ + 2.4f;
            _liveSamples.Add(new JellyGhostSample
            {
                z = Mathf.Round(distanceZ * 100f) * 0.01f,
                x = Mathf.Round(lateralX * 100f) * 0.01f,
                m = Mathf.Round(morphAxis * 100f) * 0.01f,
                mass = Mathf.Round(mass),
                t = elapsed
            });
        }

        public bool CommitGhostIfNewBest(int finalScore, float finalZ, float finalX, float finalMass, float elapsed = -1f)
        {
            if (string.IsNullOrEmpty(_activeTrackKey) || _liveSamples.Count < 4) return false;
            if (_activeBestGhost != null && finalScore <= _activeBestGhost.bestScore) return false;

            _liveSamples.Add(new JellyGhostSample { z = finalZ, x = finalX, m = 0f, mass = finalMass, t = elapsed });
            var rec = new JellyGhostRecording
            {
                trackKey = _activeTrackKey,
                bestScore = finalScore,
                timed = elapsed >= 0f && _liveSamples[0].t >= 0f,
                samples = new List<JellyGhostSample>(_liveSamples)
            };
            _activeBestGhost = rec;
            PlayerPrefs.SetString("PJ2_Ghost_" + _activeTrackKey, JsonUtility.ToJson(rec));
            return true;
        }

        public bool TryEvaluateGhostAtTime(float elapsedSeconds, float avgForwardSpeed, out float ghostZ, out float ghostX, out float ghostMorph, out float ghostMass)
        {
            ghostZ = 0f;
            ghostX = 0f;
            ghostMorph = 0f;
            ghostMass = 90f;
            if (!HasActiveGhost) return false;

            var list = _activeBestGhost.samples;
            bool timed = _activeBestGhost.timed;
            float targetZ = timed ? elapsedSeconds : elapsedSeconds * Mathf.Max(6f, avgForwardSpeed);
            if (targetZ <= (timed ? list[0].t : list[0].z))
            {
                var first = list[0];
                ghostZ = first.z; ghostX = first.x; ghostMorph = first.m; ghostMass = first.mass;
                return true;
            }
            if (targetZ >= (timed ? list[list.Count - 1].t : list[list.Count - 1].z))
            {
                var last = list[list.Count - 1];
                ghostZ = last.z;
                ghostX = last.x;
                ghostMorph = last.m;
                ghostMass = last.mass;
                return true;
            }

            for (int i = 0; i < list.Count - 1; i++)
            {
                float from = timed ? list[i].t : list[i].z;
                float to = timed ? list[i + 1].t : list[i + 1].z;
                if (targetZ >= from && targetZ <= to)
                {
                    float span = Mathf.Max(0.01f, to - from);
                    float t = Mathf.Clamp01((targetZ - from) / span);
                    ghostZ = Mathf.Lerp(list[i].z, list[i + 1].z, t);
                    ghostX = Mathf.Lerp(list[i].x, list[i + 1].x, t);
                    ghostMorph = Mathf.Lerp(list[i].m, list[i + 1].m, t);
                    ghostMass = Mathf.Lerp(list[i].mass, list[i + 1].mass, t);
                    return true;
                }
            }
            return false;
        }
    }
}
