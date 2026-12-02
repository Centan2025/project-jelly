using System.Collections.Generic;
using UnityEngine;

namespace Jelly
{
    public struct TrackChunkSpec
    {
        public TrackSegmentModuleType ModuleType;
        public bool HasGateObstacle;
        public EndlessObstacleType GateType;
        public SurfaceHazardKind HazardKind;
        public LaserGateKind LaserKind;
        public int ColorIndex;
        public int MultiHoleVariant; // -1 = auto, 0 = SizeChoice, 1 = SplitChoice, 2 = RiskReward
        public bool HasBonusPickup;
        public EndlessPickupType BonusPickup;
    }

    public class JellyLevelBlueprint
    {
        public int LevelNumber;
        public bool IsDailySplash;
        public int DailySeed;
        public string LevelTitle;
        public int BiomeIndex;
        public float SpeedMultiplier;
        public float CurveIntensity;
        public float TotalTrackLength;
        public readonly List<TrackChunkSpec> Chunks = new List<TrackChunkSpec>();
    }

    /// <summary>
    /// Rhythmic Squish &amp; Snap Course Generator + Deterministic Daily Splash Challenge Builder.
    /// Centers gameplay on clear, readable morph/smash flow states and spawns BOTH Finale Multiplier chunks (x2/x3 + x5/x10 + ASMR Slicer).
    /// </summary>
    public static class JellyProgressiveMapGenerator
    {
        public const int TotalShowcaseLevels = 15;

        public static JellyLevelBlueprint GenerateLevel(int levelNumber)
        {
            levelNumber = Mathf.Max(1, levelNumber);
            int showcaseIdx = ((levelNumber - 1) % TotalShowcaseLevels) + 1;
            int loopTier = (levelNumber - 1) / TotalShowcaseLevels;

            var bp = new JellyLevelBlueprint
            {
                LevelNumber = levelNumber,
                IsDailySplash = false,
                BiomeIndex = (levelNumber - 1) % 5,
                SpeedMultiplier = Mathf.Clamp(
                    Mathf.Lerp(1.0f, 1.32f, Mathf.Clamp01((levelNumber - 1) / 14f)) + loopTier * 0.04f,
                    1.0f, 1.48f),
                CurveIntensity = 0.72f,
                LevelTitle = GetLevelThemeTitle(showcaseIdx, levelNumber)
            };

            bp.Chunks.Add(EmptyRunwayChunk());
            BuildRhythmicLevelStages(bp, showcaseIdx);
            bp.Chunks.Add(EmptyRunwayChunk());

            // Spawn BOTH Finale chunks so x2, x3, x5, x10 AND the ASMR Wire Slicer all appear cleanly!
            bp.Chunks.Add(new TrackChunkSpec { ModuleType = TrackSegmentModuleType.LevelFinaleMultiplier });
            bp.Chunks.Add(new TrackChunkSpec { ModuleType = TrackSegmentModuleType.LevelFinaleMultiplier });

            bp.TotalTrackLength = bp.Chunks.Count * 12f;
            return bp;
        }

        public static JellyLevelBlueprint GenerateDailySplashLevel(int dateSeedYYYYMMDD)
        {
            var rng = new System.Random(dateSeedYYYYMMDD);
            int month = (dateSeedYYYYMMDD / 100) % 100;
            int day = dateSeedYYYYMMDD % 100;

            var bp = new JellyLevelBlueprint
            {
                LevelNumber = 100 + (day % 31),
                IsDailySplash = true,
                DailySeed = dateSeedYYYYMMDD,
                BiomeIndex = rng.Next(0, 5),
                SpeedMultiplier = 1.16f + (float)rng.NextDouble() * 0.14f,
                CurveIntensity = 0.78f,
                LevelTitle = $"GÜNLÜK PARKUR ({day:D2}.{month:D2}) - PERFECT FIT SERİSİ!"
            };

            // 4 Core Readable Archetypes for addictive Daily Splash competition
            EndlessObstacleType[] corePool =
            {
                EndlessObstacleType.SmallCenterHole,      // Swipe UP (Tall & Thin)
                EndlessObstacleType.VerticalCrusherGate,  // Swipe DOWN (Wide & Flat)
                EndlessObstacleType.HeavySmashWall,       // Giant / Fever Crystal Smash
                EndlessObstacleType.SlidingHoleWall,      // Rhythmic Timing Aperture
                EndlessObstacleType.MultiHoleDecisionWall // Risk / Reward Lane Choice
            };

            bp.Chunks.Add(EmptyRunwayChunk());

            // 5 escalating rhythmic waves (~40-45 seconds of pure flow)
            for (int wave = 0; wave < 5; wave++)
            {
                EndlessObstacleType g1 = corePool[rng.Next(corePool.Length)];
                EndlessObstacleType g2 = corePool[rng.Next(corePool.Length)];
                if (g2 == g1) g2 = corePool[(rng.Next(corePool.Length) + 1) % corePool.Length];

                bool bonus1 = (wave % 2 == 0);
                EndlessPickupType bType1 = wave == 2 ? EndlessPickupType.SpeedBoost : EndlessPickupType.StarScore;

                TrackChunkSpec c1 = g1 == EndlessObstacleType.MultiHoleDecisionWall
                    ? MultiHoleChunk(2, bonus1, bType1)
                    : GateChunk(g1, bonus1, bType1);

                TrackChunkSpec c2 = g2 == EndlessObstacleType.MultiHoleDecisionWall
                    ? MultiHoleChunk(0, wave == 4, EndlessPickupType.StarScore)
                    : GateChunk(g2, wave == 3, EndlessPickupType.Shield);

                AddRhythmBlock(bp, c1, c2);
            }

            bp.Chunks.Add(EmptyRunwayChunk());
            bp.Chunks.Add(new TrackChunkSpec { ModuleType = TrackSegmentModuleType.LevelFinaleMultiplier });
            bp.Chunks.Add(new TrackChunkSpec { ModuleType = TrackSegmentModuleType.LevelFinaleMultiplier });

            bp.TotalTrackLength = bp.Chunks.Count * 12f;
            return bp;
        }

        public static string GetLevelThemeTitle(int showcaseIdx, int rawLevelNumber)
        {
            switch (showcaseIdx)
            {
                case 1: return $"BÖLÜM {rawLevelNumber}: YUKARI KAYDIR - DİKEY GEÇİT";
                case 2: return $"BÖLÜM {rawLevelNumber}: AŞAĞI KAYDIR — ALÇAK BARİYER";
                case 3: return $"BÖLÜM {rawLevelNumber}: SQUISH & SNAP RİTMİ";
                case 4: return $"BÖLÜM {rawLevelNumber}: KRİSTAL DUVAR PARÇALAMA";
                case 5: return $"BÖLÜM {rawLevelNumber}: PERFECT FIT KOMBO AVINA ÇIK";
                case 6: return $"BÖLÜM {rawLevelNumber}: RİSK VE ÖDÜL KAPILARI";
                case 7: return $"BÖLÜM {rawLevelNumber}: HIZ BANDI VE FEVER AKIŞI";
                case 8: return $"BÖLÜM {rawLevelNumber}: KAYAR GEÇİT ZAMANLAMASI";
                case 9: return $"BÖLÜM {rawLevelNumber}: ESNEK OLUK VE KRİSTAL ZİNCİRİ";
                case 10: return $"BÖLÜM {rawLevelNumber}: RAMPA UÇUŞU VE ÇİFT AKIŞ";
                case 11: return $"BÖLÜM {rawLevelNumber}: SARKAÇ RİTMİ VE KALKAN";
                case 12: return $"BÖLÜM {rawLevelNumber}: İKİZ AKIŞ VE HIZLI DÖNÜŞÜM";
                case 13: return $"BÖLÜM {rawLevelNumber}: DÖNEN BARİYER VE SAPAN ÇIKIŞI";
                case 14: return $"BÖLÜM {rawLevelNumber}: SÜRAT KANALINDA TAM UYUM";
                default: return $"BÖLÜM {rawLevelNumber}: ŞAMPİYONLAR FİNALİ — ASMR KESİM";
            }
        }

        private static void BuildRhythmicLevelStages(JellyLevelBlueprint bp, int showcaseIdx)
        {
            // Focused around the 4 ultra-readable Squish & Snap archetypes first so players enter Flow immediately!
            switch (showcaseIdx)
            {
                case 1: // Pure Tall/Thin Squish intro
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole), GateChunk(EndlessObstacleType.SmallCenterHole, true, EndlessPickupType.StarScore));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole), GateChunk(EndlessObstacleType.HeavySmashWall));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.SmallCenterHole));
                    break;

                case 2: // Pure Wide/Flat Slide intro
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.VerticalCrusherGate), GateChunk(EndlessObstacleType.VerticalCrusherGate, true, EndlessPickupType.StarScore));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole), GateChunk(EndlessObstacleType.VerticalCrusherGate));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.VerticalCrusherGate), GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.StarScore));
                    break;

                case 3: // Up-Down Squish & Snap Rhythm!
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole), GateChunk(EndlessObstacleType.VerticalCrusherGate));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.VerticalCrusherGate));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.HeavySmashWall), GateChunk(EndlessObstacleType.SmallCenterHole, true, EndlessPickupType.SpeedBoost));
                    break;

                case 4: // Crystal Wall Smash + Fever ignition
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole), GateChunk(EndlessObstacleType.HeavySmashWall));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.VerticalCrusherGate, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.HeavySmashWall));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole), GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.SpeedBoost));
                    break;

                case 5: // 5-Gate Fever Builder
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole), GateChunk(EndlessObstacleType.VerticalCrusherGate, true, EndlessPickupType.StarScore));
                    AddRhythmBlock(bp, MultiHoleChunk(0), GateChunk(EndlessObstacleType.SmallCenterHole));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.HeavySmashWall));
                    break;

                case 6: // Risk & Reward Choice Gates
                    AddRhythmBlock(bp, MultiHoleChunk(2, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.VerticalCrusherGate));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole), MultiHoleChunk(2));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.HeavySmashWall), MultiHoleChunk(0, true, EndlessPickupType.StarScore));
                    break;

                case 7: // High-Speed Slingshot & Fever Chain
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole, true, EndlessPickupType.SpeedBoost), GateChunk(EndlessObstacleType.VerticalCrusherGate));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.FlexibleSqueezeGate), GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.StarScore));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole), GateChunk(EndlessObstacleType.HeavySmashWall));
                    break;

                case 8: // Rhythmic Sliding Aperture
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SlidingHoleWall), GateChunk(EndlessObstacleType.VerticalCrusherGate));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.SlidingHoleWall));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.HeavySmashWall), GateChunk(EndlessObstacleType.SlidingHoleWall, true, EndlessPickupType.SpeedBoost));
                    break;

                case 9: // Flexible Squeeze + Crystal Chain
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.FlexibleSqueezeGate), GateChunk(EndlessObstacleType.VerticalCrusherGate));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.FlexibleSqueezeGate, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.HeavySmashWall));
                    AddRhythmBlock(bp, MultiHoleChunk(2), GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.StarScore));
                    break;

                case 10: // Jump Ramp + Mid-Air Landing Squish
                    AddRhythmBlock(bp, new TrackChunkSpec { ModuleType = TrackSegmentModuleType.JumpRampOverAbyss }, GateChunk(EndlessObstacleType.SmallCenterHole));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.VerticalCrusherGate, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.HeavySmashWall));
                    AddRhythmBlock(bp, new TrackChunkSpec { ModuleType = TrackSegmentModuleType.JumpRampOverAbyss }, MultiHoleChunk(2, true, EndlessPickupType.StarScore));
                    break;

                case 11: // Pendulum Rhythm + Shield
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SwingingPendulum, true, EndlessPickupType.Shield), GateChunk(EndlessObstacleType.SmallCenterHole));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.VerticalCrusherGate), GateChunk(EndlessObstacleType.SwingingPendulum));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole), GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.StarScore));
                    break;

                case 12: // Auto-Split Twin Tunnel Flow
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.TwinSplitTunnels), GateChunk(EndlessObstacleType.SmallCenterHole, true, EndlessPickupType.StarScore));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.VerticalCrusherGate), GateChunk(EndlessObstacleType.TwinSplitTunnels));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.HeavySmashWall), MultiHoleChunk(2, true, EndlessPickupType.SpeedBoost));
                    break;

                case 13: // Spinner Timing + Slingshot
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SpinnerBar), GateChunk(EndlessObstacleType.SmallCenterHole));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.VerticalCrusherGate, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.SpinnerBar));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole), GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.StarScore));
                    break;

                case 14: // Speed Pad Hydroplane
                    AddRhythmBlock(bp, HazardChunk(SurfaceHazardKind.JumpPad), GateChunk(EndlessObstacleType.VerticalCrusherGate));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole, true, EndlessPickupType.Magnet), GateChunk(EndlessObstacleType.SlidingHoleWall));
                    AddRhythmBlock(bp, MultiHoleChunk(2, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.HeavySmashWall));
                    break;

                default: // Championship Grand Finale
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole, true, EndlessPickupType.SpeedBoost), GateChunk(EndlessObstacleType.VerticalCrusherGate));
                    AddRhythmBlock(bp, MultiHoleChunk(2, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.SlidingHoleWall));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.FlexibleSqueezeGate), GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.StarScore));
                    break;
            }
        }

        private static void AddRhythmBlock(JellyLevelBlueprint bp, TrackChunkSpec first, TrackChunkSpec second)
        {
            bp.Chunks.Add(first);
            bp.Chunks.Add(EmptyRunwayChunk());
            bp.Chunks.Add(second);
            bp.Chunks.Add(EmptyRunwayChunk());
        }

        private static TrackChunkSpec EmptyRunwayChunk()
        {
            return new TrackChunkSpec
            {
                ModuleType = TrackSegmentModuleType.StandardRoad,
                HasGateObstacle = false,
                MultiHoleVariant = -1
            };
        }

        private static TrackChunkSpec GateChunk(
            EndlessObstacleType gate,
            bool hasBonus = false,
            EndlessPickupType bonus = EndlessPickupType.StarScore)
        {
            return new TrackChunkSpec
            {
                ModuleType = TrackSegmentModuleType.StandardRoad,
                HasGateObstacle = true,
                GateType = gate,
                MultiHoleVariant = -1,
                HasBonusPickup = hasBonus,
                BonusPickup = bonus
            };
        }

        private static TrackChunkSpec MultiHoleChunk(
            int variantIndex,
            bool hasBonus = false,
            EndlessPickupType bonus = EndlessPickupType.StarScore)
        {
            return new TrackChunkSpec
            {
                ModuleType = TrackSegmentModuleType.StandardRoad,
                HasGateObstacle = true,
                GateType = EndlessObstacleType.MultiHoleDecisionWall,
                MultiHoleVariant = variantIndex,
                HasBonusPickup = hasBonus,
                BonusPickup = bonus
            };
        }

        private static TrackChunkSpec HazardChunk(SurfaceHazardKind hazard)
        {
            return new TrackChunkSpec
            {
                ModuleType = TrackSegmentModuleType.SurfaceHazardZone,
                HazardKind = hazard,
                HasGateObstacle = false,
                MultiHoleVariant = -1
            };
        }
    }
}
