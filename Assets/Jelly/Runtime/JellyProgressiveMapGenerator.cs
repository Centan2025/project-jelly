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
        public string LevelTitle;
        public int BiomeIndex;
        public float SpeedMultiplier;
        public float CurveIntensity;
        public float TotalTrackLength;
        public readonly List<TrackChunkSpec> Chunks = new List<TrackChunkSpec>();
    }

    /// <summary>
    /// Short, sequential showcase & test level curriculum (Levels 1..15) so every 3D obstacle,
    /// pickup, and track mechanic can be seen and tested one by one in ~8–12 second stages.
    /// </summary>
    public static class JellyProgressiveMapGenerator
    {
        public const int TotalShowcaseLevels = 15;

        public static JellyLevelBlueprint GenerateLevel(int levelNumber)
        {
            levelNumber = Mathf.Max(1, levelNumber);
            int showcaseIdx = ((levelNumber - 1) % TotalShowcaseLevels) + 1;

            var bp = new JellyLevelBlueprint
            {
                LevelNumber = levelNumber,
                BiomeIndex = (levelNumber - 1) % 5,
                SpeedMultiplier = Mathf.Lerp(1.0f, 1.32f, Mathf.Clamp01((levelNumber - 1) / 14f)),
                // Graceful waterpark S-curve matching Toy-Box Waterpark
                CurveIntensity = 0.68f,
                LevelTitle = GetLevelThemeTitle(showcaseIdx, levelNumber)
            };

            // Clean 12m Warm-Up Runway at start so the camera has an unobstructed sightline
            bp.Chunks.Add(EmptyRunwayChunk());

            BuildRhythmicLevelStages(bp, showcaseIdx);

            // Clean 12m Breathing Runway before Finale Multiplier walls
            bp.Chunks.Add(EmptyRunwayChunk());

            // Finale Multiplier chunk at the end (~216m–252m total -> ~22–26s per level)
            bp.Chunks.Add(new TrackChunkSpec { ModuleType = TrackSegmentModuleType.LevelFinaleMultiplier });

            bp.TotalTrackLength = bp.Chunks.Count * 12f;
            return bp;
        }

        public static string GetLevelThemeTitle(int showcaseIdx, int rawLevelNumber)
        {
            switch (showcaseIdx)
            {
                case 1: return $"LVL {rawLevelNumber}: 1. DAR GEÇİT & KÜÇÜLME (-)";
                case 2: return $"LVL {rawLevelNumber}: 2. PİSTON KAPI & YAVAŞ ZAMAN (⏳)";
                case 3: return $"LVL {rawLevelNumber}: 3. KIRILABİLİR CAM DUVAR & BÜYÜME (+)";
                case 4: return $"LVL {rawLevelNumber}: 4. İKİZ TÜNEL & BÖLÜNME (÷2) / BİRLEŞME (><)";
                case 5: return $"LVL {rawLevelNumber}: 5A. ÇOKLU DELİK — BOYUT SEÇİMİ";
                case 6: return $"LVL {rawLevelNumber}: 5B. ÇOKLU DELİK — BÖLÜNME SEÇİMİ";
                case 7: return $"LVL {rawLevelNumber}: 5C. ÇOKLU DELİK — RİSK & ÖDÜL (⭐)";
                case 8: return $"LVL {rawLevelNumber}: 6. HAREKETLİ İKİZ TÜNEL & HIZ BANDI (⚡)";
                case 9: return $"LVL {rawLevelNumber}: 7. SARKAÇ (PENDULUM) & KALKAN (🛡)";
                case 10: return $"LVL {rawLevelNumber}: 8. DÖNEN ENGEL (SPINNER) & MIKNATIS (🧲)";
                case 11: return $"LVL {rawLevelNumber}: 9. ESNEK GEÇİT & KÜTLE TERAZİSİ";
                case 12: return $"LVL {rawLevelNumber}: 10. HAREKETLİ DELİK & PARÇALANMA KAPISI";
                case 13: return $"LVL {rawLevelNumber}: 11. KÖPRÜ RAMPA & İKİZ KÖPRÜ";
                case 14: return $"LVL {rawLevelNumber}: 12. MIKNATIS ALANI, YAPIŞKAN ZEMİN & ZIPLAMA PEDİ";
                default: return $"LVL {rawLevelNumber}: 13. LAZER KESİCİ & RENK EŞLEŞTİRME";
            }
        }

        private static void BuildRhythmicLevelStages(JellyLevelBlueprint bp, int showcaseIdx)
        {
            // Helper pattern: ~15-17 gameplay chunks (+3 start/end/finale = 18-20 chunks = 216-240m = ~22-26s)
            switch (showcaseIdx)
            {
                case 1: // Intro: Dar Geçit + Piston Kapı (Active Morph & Size Basics)
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole), GateChunk(EndlessObstacleType.SmallCenterHole, true, EndlessPickupType.StarScore));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.VerticalCrusherGate), GateChunk(EndlessObstacleType.SmallCenterHole));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.VerticalCrusherGate, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.HeavySmashWall));
                    break;

                case 2: // Piston Kapı + Kırılabilir Cam Duvar
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.VerticalCrusherGate, true, EndlessPickupType.SlowTime), GateChunk(EndlessObstacleType.HeavySmashWall));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole), GateChunk(EndlessObstacleType.VerticalCrusherGate));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.VerticalCrusherGate));
                    break;

                case 3: // Kırılabilir Cam Duvar + İkiz Tünel (÷2)
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.HeavySmashWall), GateChunk(EndlessObstacleType.TwinSplitTunnels));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.HeavySmashWall));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.TwinSplitTunnels), GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.SpeedBoost));
                    break;

                case 4: // İkiz Tünel + Sarkaç
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.TwinSplitTunnels), GateChunk(EndlessObstacleType.SwingingPendulum, true, EndlessPickupType.Shield));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole), GateChunk(EndlessObstacleType.TwinSplitTunnels));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SwingingPendulum), GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.StarScore));
                    break;

                case 5: // Çoklu Delik (Boyut Seçimi) + Piston + Cam
                    AddRhythmBlock(bp, MultiHoleChunk(0), GateChunk(EndlessObstacleType.VerticalCrusherGate));
                    AddRhythmBlock(bp, MultiHoleChunk(0, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.HeavySmashWall));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole), MultiHoleChunk(0));
                    break;

                case 6: // Çoklu Delik (Bölünme Seçimi) + İkiz Tünel
                    AddRhythmBlock(bp, MultiHoleChunk(1), GateChunk(EndlessObstacleType.TwinSplitTunnels));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.VerticalCrusherGate), MultiHoleChunk(1, true, EndlessPickupType.StarScore));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.HeavySmashWall), MultiHoleChunk(1));
                    break;

                case 7: // Risk-Ödül + Hız Bandı + Sarkaç
                    AddRhythmBlock(bp, MultiHoleChunk(2, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.SwingingPendulum));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.SpeedBoost), MultiHoleChunk(2));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.VerticalCrusherGate), MultiHoleChunk(2, true, EndlessPickupType.StarScore));
                    break;

                case 8: // Hareketli İkiz Tünel + Spinner
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.MovingTwinTunnels, true, EndlessPickupType.SpeedBoost), GateChunk(EndlessObstacleType.SpinnerBar));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole), GateChunk(EndlessObstacleType.MovingTwinTunnels));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.HeavySmashWall), GateChunk(EndlessObstacleType.SpinnerBar, true, EndlessPickupType.StarScore));
                    break;

                case 9: // Sarkaç + Kalkan + Esnek Geçit
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SwingingPendulum, true, EndlessPickupType.Shield), GateChunk(EndlessObstacleType.FlexibleSqueezeGate));
                    AddRhythmBlock(bp, MultiHoleChunk(0), GateChunk(EndlessObstacleType.SwingingPendulum));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.FlexibleSqueezeGate), GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.StarScore));
                    break;

                case 10: // Dönen Engel + Mıknatıs + Kütle Terazisi
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SpinnerBar, true, EndlessPickupType.Magnet), GateChunk(EndlessObstacleType.MassScaleGate));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.VerticalCrusherGate), GateChunk(EndlessObstacleType.SpinnerBar, true, EndlessPickupType.StarScore));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.MassScaleGate), MultiHoleChunk(2));
                    break;

                case 11: // Esnek Geçit + Kütle Terazisi + Hareketli Delik
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.FlexibleSqueezeGate), GateChunk(EndlessObstacleType.SlidingHoleWall));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.MassScaleGate), GateChunk(EndlessObstacleType.FlexibleSqueezeGate, true, EndlessPickupType.StarScore));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SlidingHoleWall), GateChunk(EndlessObstacleType.HeavySmashWall));
                    break;

                case 12: // Hareketli Delik + Parçalanma Kapısı + İkiz Tünel
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SlidingHoleWall), GateChunk(EndlessObstacleType.MicroShatterGate));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.TwinSplitTunnels), GateChunk(EndlessObstacleType.SlidingHoleWall, true, EndlessPickupType.SlowTime));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.MicroShatterGate), MultiHoleChunk(1, true, EndlessPickupType.StarScore));
                    break;

                case 13: // Köprü Rampa + İkiz Köprü + Cam Duvar
                    AddRhythmBlock(bp, new TrackChunkSpec { ModuleType = TrackSegmentModuleType.JumpRampOverAbyss }, GateChunk(EndlessObstacleType.SmallCenterHole));
                    AddRhythmBlock(bp, new TrackChunkSpec { ModuleType = TrackSegmentModuleType.SplitTwinBridge }, GateChunk(EndlessObstacleType.HeavySmashWall));
                    AddRhythmBlock(bp, new TrackChunkSpec { ModuleType = TrackSegmentModuleType.JumpRampOverAbyss }, MultiHoleChunk(2, true, EndlessPickupType.StarScore));
                    break;

                case 14: // Yüzey Tuzakları + Hareketli Engeller
                    AddRhythmBlock(bp, HazardChunk(SurfaceHazardKind.MagneticField), GateChunk(EndlessObstacleType.VerticalCrusherGate));
                    AddRhythmBlock(bp, HazardChunk(SurfaceHazardKind.StickyFloor), GateChunk(EndlessObstacleType.SwingingPendulum));
                    AddRhythmBlock(bp, HazardChunk(SurfaceHazardKind.JumpPad), GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.StarScore));
                    break;

                default: // Master Mix: Lazer Kesici + Renk Eşleştirme + Çoklu Delik + Hareketli İkiz
                    AddRhythmBlock(bp,
                        new TrackChunkSpec { ModuleType = TrackSegmentModuleType.LaserSlicerGate, LaserKind = LaserGateKind.BlueVerticalAutoSplitter },
                        GateChunk(EndlessObstacleType.MovingTwinTunnels));
                    AddRhythmBlock(bp,
                        new TrackChunkSpec { ModuleType = TrackSegmentModuleType.ColorMatchSection, ColorIndex = 0 },
                        MultiHoleChunk(2, true, EndlessPickupType.StarScore));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SlidingHoleWall), GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.SpeedBoost));
                    break;
            }
        }

        private static void AddRhythmBlock(JellyLevelBlueprint bp, TrackChunkSpec first, TrackChunkSpec second)
        {
            bp.Chunks.Add(first);
            bp.Chunks.Add(EmptyRunwayChunk()); // Preparation / breathing runway
            bp.Chunks.Add(second);
            bp.Chunks.Add(EmptyRunwayChunk()); // Recovery runway before next tension beat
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
