using System.Collections.Generic;
using UnityEngine;

namespace Jelly
{
    public enum RoadCurveProfile
    {
        CoastalWave = 0,
        RollercoasterHills = 1,
        DoubleSCurve = 2,
        HighSpeedStraight = 3,
        CanyonSweep = 4,
        CosmicSpiralDrift = 5
    }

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
        public bool IsEndless;
        public int EndlessSeed;
        public int DailySeed;
        public string WorldName;
        public string LevelTitle;
        public string UnlockedFeatureTitle;
        public string UnlockedFeatureDesc;
        public int BiomeIndex;
        public RoadCurveProfile CurveProfile;
        public float SpeedMultiplier;
        public float CurveIntensity;
        public float TotalTrackLength;
        public readonly List<TrackChunkSpec> Chunks = new List<TrackChunkSpec>();
    }

    public struct LevelPlanEntry
    {
        public int LevelNumber;
        public int BiomeIndex;
        public string WorldName;
        public string ShortTitle;
        public string UnlockTag;
        public string UnlockDesc;
        public RoadCurveProfile CurveProfile;
    }

    /// <summary>
    /// 5-World, 15-Level Progressive Campaign Generator + Deterministic Daily Splash Builder.
    /// Every world changes the visual environment, road geometry, and unlocks new obstacles/mechanics.
    /// </summary>
    public static class JellyProgressiveMapGenerator
    {
        public const int TotalShowcaseLevels = 15;

        public static readonly LevelPlanEntry[] CampaignPlan = new LevelPlanEntry[]
        {
            // DÜNYA 1: TURKUAZ SU PARKI (Bölüm 1-3)
            new LevelPlanEntry { LevelNumber = 1,  BiomeIndex = 0, WorldName = "DÜNYA 1 • SU PARKI",     ShortTitle = "Squish & Snap Başlangıç", UnlockTag = "DİKEY & ALÇAK GEÇİTLER",  UnlockDesc = "Yukarı/Aşağı kaydırarak şekil değiştir!", CurveProfile = RoadCurveProfile.CoastalWave },
            new LevelPlanEntry { LevelNumber = 2,  BiomeIndex = 0, WorldName = "DÜNYA 1 • SU PARKI",     ShortTitle = "Kristal Kırıcı",          UnlockTag = "KRİSTAL DUVAR & SAPAN",   UnlockDesc = "115+ kütleyle cam duvarları parçala!",     CurveProfile = RoadCurveProfile.RollercoasterHills },
            new LevelPlanEntry { LevelNumber = 3,  BiomeIndex = 0, WorldName = "DÜNYA 1 • SU PARKI",     ShortTitle = "Karar Kapıları & Fever",  UnlockTag = "FEVER MODU (5 KOMBO)",    UnlockDesc = "5 temiz geçişte Gökkuşağı Fever açılır!",  CurveProfile = RoadCurveProfile.DoubleSCurve },

            // DÜNYA 2: ŞEKER ÜLKESİ (Bölüm 4-6)
            new LevelPlanEntry { LevelNumber = 4,  BiomeIndex = 1, WorldName = "DÜNYA 2 • ŞEKER ÜLKESİ", ShortTitle = "Şeker Rampaları",         UnlockTag = "ZIPLAMA RAMPASI",         UnlockDesc = "Uçurumların üzerinden sıçrayarak geç!",    CurveProfile = RoadCurveProfile.RollercoasterHills },
            new LevelPlanEntry { LevelNumber = 5,  BiomeIndex = 1, WorldName = "DÜNYA 2 • ŞEKER ÜLKESİ", ShortTitle = "Kayar Şeker Kapıları",    UnlockTag = "KAYAR KAPI & ESNEK OLUK", UnlockDesc = "Hareketli kapı açıklığını takip et!",      CurveProfile = RoadCurveProfile.CanyonSweep },
            new LevelPlanEntry { LevelNumber = 6,  BiomeIndex = 1, WorldName = "DÜNYA 2 • ŞEKER ÜLKESİ", ShortTitle = "Trambolin & Kalkan",      UnlockTag = "ZEMİN PİSTLERİ & KALKAN", UnlockDesc = "Trambolin ve kalkanla tehlikeyi aş!",      CurveProfile = RoadCurveProfile.DoubleSCurve },

            // DÜNYA 3: BUZ KRİSTAL (Bölüm 7-9)
            new LevelPlanEntry { LevelNumber = 7,  BiomeIndex = 2, WorldName = "DÜNYA 3 • BUZ KRİSTAL",  ShortTitle = "Buzul Çatal Köprü",       UnlockTag = "ÇATAL KÖPRÜ & BÖLÜNME",   UnlockDesc = "İkiye bölünüp iki köprüden birden geç!",   CurveProfile = RoadCurveProfile.HighSpeedStraight },
            new LevelPlanEntry { LevelNumber = 8,  BiomeIndex = 2, WorldName = "DÜNYA 3 • BUZ KRİSTAL",  ShortTitle = "Sarkaç Zamanlaması",      UnlockTag = "ÖLÜMCÜL SARKAÇ",          UnlockDesc = "Sallanan dev sarkaçtan ters yöne kaç!",    CurveProfile = RoadCurveProfile.CanyonSweep },
            new LevelPlanEntry { LevelNumber = 9,  BiomeIndex = 2, WorldName = "DÜNYA 3 • BUZ KRİSTAL",  ShortTitle = "Çift Katlı Buzul Köprü",  UnlockTag = "İKİ KATLI ÜST GEÇİT",     UnlockDesc = "Üst cam köprü mü, alt dar geçit mi?",      CurveProfile = RoadCurveProfile.RollercoasterHills },

            // DÜNYA 4: VOLKANİK JEL (Bölüm 10-12)
            new LevelPlanEntry { LevelNumber = 10, BiomeIndex = 3, WorldName = "DÜNYA 4 • VOLKANİK JEL", ShortTitle = "Magma Lazer Hattı",       UnlockTag = "LAZER KESİCİ & LAV",      UnlockDesc = "Lazer ışınından eğilerek veya kaçarak geç!", CurveProfile = RoadCurveProfile.DoubleSCurve },
            new LevelPlanEntry { LevelNumber = 11, BiomeIndex = 3, WorldName = "DÜNYA 4 • VOLKANİK JEL", ShortTitle = "Dönen Magma Çarkı",       UnlockTag = "DÖNEN KOL & MAKAS KAPI",  UnlockDesc = "Dönen bariyer ve makas kapıya dikkat!",    CurveProfile = RoadCurveProfile.CanyonSweep },
            new LevelPlanEntry { LevelNumber = 12, BiomeIndex = 3, WorldName = "DÜNYA 4 • VOLKANİK JEL", ShortTitle = "Renk Bariyeri Sınavı",    UnlockTag = "RENK EŞLEŞTİRME KAPISI",  UnlockDesc = "Boya havuzundan geçip doğru renge gir!",   CurveProfile = RoadCurveProfile.CosmicSpiralDrift },

            // DÜNYA 5: UZAY JEL (Bölüm 13-15)
            new LevelPlanEntry { LevelNumber = 13, BiomeIndex = 4, WorldName = "DÜNYA 5 • UZAY JEL",     ShortTitle = "Nebula Hiper Şikanı",     UnlockTag = "HİPER HIZ & MIKNATIS",    UnlockDesc = "Yüksek hızda yıldızları mıknatısla topla!", CurveProfile = RoadCurveProfile.HighSpeedStraight },
            new LevelPlanEntry { LevelNumber = 14, BiomeIndex = 4, WorldName = "DÜNYA 5 • UZAY JEL",     ShortTitle = "Galaksi Kombo Zinciri",   UnlockTag = "TÜM TEHLİKELER AKTİF",    UnlockDesc = "Rampa, lazer, sarkaç ve kristal bir arada!", CurveProfile = RoadCurveProfile.CosmicSpiralDrift },
            new LevelPlanEntry { LevelNumber = 15, BiomeIndex = 4, WorldName = "DÜNYA 5 • UZAY JEL",     ShortTitle = "Şampiyonlar Finali",      UnlockTag = "BÜYÜK ASMR FİNALİ",       UnlockDesc = "Tüm ustalık sınavlarını geç, x10'a ulaş!",  CurveProfile = RoadCurveProfile.CosmicSpiralDrift }
        };

        public static LevelPlanEntry GetPlanEntry(int levelNumber)
        {
            int idx = ((Mathf.Max(1, levelNumber) - 1) % CampaignPlan.Length);
            var entry = CampaignPlan[idx];
            entry.LevelNumber = Mathf.Max(1, levelNumber);
            int tier = (entry.LevelNumber - 1) / TotalShowcaseLevels;
            if (tier > 0)
            {
                entry.ShortTitle += $" • USTALIK {tier}";
                entry.UnlockTag = $"USTALIK {tier}";
                entry.UnlockDesc = "Yeni engel dizilimi; temiz geçiş ve zamanlamanı geliştir.";
            }
            return entry;
        }

        public static JellyLevelBlueprint GenerateLevel(int levelNumber)
        {
            levelNumber = Mathf.Max(1, levelNumber);
            int showcaseIdx = ((levelNumber - 1) % TotalShowcaseLevels) + 1;
            int loopTier = (levelNumber - 1) / TotalShowcaseLevels;
            LevelPlanEntry plan = GetPlanEntry(levelNumber);

            var bp = new JellyLevelBlueprint
            {
                LevelNumber = levelNumber,
                IsDailySplash = false,
                WorldName = plan.WorldName,
                LevelTitle = $"BÖLÜM {levelNumber}: {plan.ShortTitle.ToUpperInvariant()}",
                UnlockedFeatureTitle = plan.UnlockTag,
                UnlockedFeatureDesc = plan.UnlockDesc,
                BiomeIndex = plan.BiomeIndex,
                CurveProfile = plan.CurveProfile,
                SpeedMultiplier = Mathf.Clamp(
                    Mathf.Lerp(1.00f, 1.34f, Mathf.Clamp01((levelNumber - 1) / 14f)) + loopTier * 0.05f,
                    1.00f, 1.52f),
                CurveIntensity = plan.CurveProfile == RoadCurveProfile.HighSpeedStraight ? 0.35f :
                                 (plan.CurveProfile == RoadCurveProfile.CanyonSweep ? 1.05f : 0.85f)
            };

            bp.Chunks.Add(EmptyRunwayChunk());
            BuildRhythmicLevelStages(bp, showcaseIdx);
            if (loopTier > 0) AddMasteryStages(bp, levelNumber, loopTier);
            bp.Chunks.Add(EmptyRunwayChunk());

            // Finale Multiplier chunks (x2/x3 + x5/x10 + ASMR Wire Slicer)
            bp.Chunks.Add(new TrackChunkSpec { ModuleType = TrackSegmentModuleType.LevelFinaleMultiplier });
            bp.Chunks.Add(new TrackChunkSpec { ModuleType = TrackSegmentModuleType.LevelFinaleMultiplier });

            bp.TotalTrackLength = bp.Chunks.Count * 12f;
            return bp;
        }

        public static JellyLevelBlueprint GenerateEndlessBlueprint(int seed)
        {
            return new JellyLevelBlueprint
            {
                IsEndless = true, EndlessSeed = seed, LevelNumber = 0,
                WorldName = "SONSUZ PARKUR", LevelTitle = "SONSUZ PARKUR • KENDİ REKORUNU KIR",
                UnlockedFeatureTitle = "SONSUZ PARKUR", UnlockedFeatureDesc = "Mümkün olduğunca uzağa git.",
                BiomeIndex = 0, CurveProfile = RoadCurveProfile.CoastalWave,
                SpeedMultiplier = 1f, CurveIntensity = 0.72f, TotalTrackLength = 240f
            };
        }

        // A runway separates every gate; periodically provide an extra recovery segment.
        public static TrackChunkSpec GenerateEndlessChunk(int seed, int index)
        {
            if (index < 2 || index % 2 == 0 || index % 12 == 11) return EmptyRunwayChunk();
            var rng = new System.Random(unchecked(seed * 397 ^ index * 7919));
            EndlessObstacleType[] pool = {
                EndlessObstacleType.SmallCenterHole, EndlessObstacleType.VerticalCrusherGate,
                EndlessObstacleType.HeavySmashWall, EndlessObstacleType.SlidingHoleWall,
                EndlessObstacleType.MultiHoleDecisionWall, EndlessObstacleType.SwingingPendulum,
                EndlessObstacleType.SpinnerBar, EndlessObstacleType.TwinSplitTunnels
            };
            int available = Mathf.Clamp(3 + index / 16, 3, pool.Length);
            var gate = pool[rng.Next(available)];
            bool bonus = index % 6 == 3;
            return gate == EndlessObstacleType.MultiHoleDecisionWall
                ? MultiHoleChunk(rng.Next(3), bonus, EndlessPickupType.Shield)
                : GateChunk(gate, bonus, EndlessPickupType.StarScore);
        }

        public static JellyLevelBlueprint GenerateDailySplashLevel(int dateSeedYYYYMMDD)
        {
            var rng = new System.Random(dateSeedYYYYMMDD);
            int month = (dateSeedYYYYMMDD / 100) % 100;
            int day = dateSeedYYYYMMDD % 100;
            int biome = rng.Next(0, 5);
            RoadCurveProfile profile = (RoadCurveProfile)rng.Next(0, 6);

            var bp = new JellyLevelBlueprint
            {
                LevelNumber = 100 + (day % 31),
                IsDailySplash = true,
                DailySeed = dateSeedYYYYMMDD,
                WorldName = "GÜNLÜK PARKUR",
                BiomeIndex = biome,
                CurveProfile = profile,
                SpeedMultiplier = 1.18f + (float)rng.NextDouble() * 0.14f,
                CurveIntensity = 0.88f,
                LevelTitle = $"GÜNLÜK PARKUR ({day:D2}.{month:D2}) - HAYALET YARIŞI!",
                UnlockedFeatureTitle = "GÜNLÜK ÖZEL KARIŞIM",
                UnlockedFeatureDesc = "Her gün değişen dünya, yol ve engeller!"
            };

            EndlessObstacleType[] corePool =
            {
                EndlessObstacleType.SmallCenterHole,
                EndlessObstacleType.VerticalCrusherGate,
                EndlessObstacleType.HeavySmashWall,
                EndlessObstacleType.SlidingHoleWall,
                EndlessObstacleType.MultiHoleDecisionWall,
                EndlessObstacleType.SwingingPendulum,
                EndlessObstacleType.SpinnerBar
            };

            bp.Chunks.Add(EmptyRunwayChunk());

            for (int wave = 0; wave < 5; wave++)
            {
                if (wave == 2)
                {
                    AddRhythmBlock(bp,
                        new TrackChunkSpec { ModuleType = TrackSegmentModuleType.JumpRampOverAbyss },
                        GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.StarScore));
                    continue;
                }

                EndlessObstacleType g1 = corePool[rng.Next(corePool.Length)];
                EndlessObstacleType g2 = corePool[rng.Next(corePool.Length)];
                if (g2 == g1) g2 = corePool[(System.Array.IndexOf(corePool, g1) + 1 + rng.Next(corePool.Length - 1)) % corePool.Length];

                bool bonus1 = (wave % 2 == 0);
                EndlessPickupType bType1 = wave == 3 ? EndlessPickupType.SpeedBoost : EndlessPickupType.StarScore;

                TrackChunkSpec c1 = g1 == EndlessObstacleType.MultiHoleDecisionWall
                    ? MultiHoleChunk(2, bonus1, bType1)
                    : GateChunk(g1, bonus1, bType1);

                TrackChunkSpec c2 = g2 == EndlessObstacleType.MultiHoleDecisionWall
                    ? MultiHoleChunk(0, wave == 4, EndlessPickupType.StarScore)
                    : GateChunk(g2, wave == 4, EndlessPickupType.Shield);

                AddRhythmBlock(bp, c1, c2);
            }

            bp.Chunks.Add(EmptyRunwayChunk());
            bp.Chunks.Add(new TrackChunkSpec { ModuleType = TrackSegmentModuleType.LevelFinaleMultiplier });
            bp.Chunks.Add(new TrackChunkSpec { ModuleType = TrackSegmentModuleType.LevelFinaleMultiplier });

            bp.TotalTrackLength = bp.Chunks.Count * 12f;
            return bp;
        }

        // Preserve handcrafted introductory routes; extend later routes with bounded, seeded practice.
        private static void AddMasteryStages(JellyLevelBlueprint bp, int levelNumber, int tier)
        {
            var rng = new System.Random(levelNumber);
            var pool = new List<TrackChunkSpec>();
            foreach (var chunk in bp.Chunks)
                if (chunk.ModuleType == TrackSegmentModuleType.StandardRoad && chunk.HasGateObstacle)
                    pool.Add(chunk);
            if (pool.Count == 0) return;
            int blocks = Mathf.Clamp(tier, 1, 3);
            for (int i = 0; i < blocks; i++)
            {
                int a = rng.Next(pool.Count);
                int b = (a + 1 + rng.Next(Mathf.Max(1, pool.Count - 1))) % pool.Count;
                var first = pool[a];
                var second = pool[b];
                // Preserve established preparation pickups; add a predictable rest reward.
                second.HasBonusPickup = true;
                second.BonusPickup = EndlessPickupType.StarScore;
                AddRhythmBlock(bp, first, second);
            }
        }

        private static void BuildRhythmicLevelStages(JellyLevelBlueprint bp, int showcaseIdx)
        {
            switch (showcaseIdx)
            {
                // ==================== DÜNYA 1: SU PARKI ====================
                case 1: // Squish & Snap Intro (Dikey + Alçak Geçit)
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole), GateChunk(EndlessObstacleType.VerticalCrusherGate, true, EndlessPickupType.StarScore));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole), GateChunk(EndlessObstacleType.VerticalCrusherGate));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.HeavySmashWall));
                    break;

                case 2: // Kristal Duvar & Sapan İvmesi (Rollercoaster Hills)
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole), GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.StarScore));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.VerticalCrusherGate), GateChunk(EndlessObstacleType.HeavySmashWall));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole, true, EndlessPickupType.SpeedBoost), GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.StarScore));
                    break;

                case 3: // Karar Kapıları & 5 Kombo Fever (Double S-Curve)
                    AddRhythmBlock(bp, MultiHoleChunk(0, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.VerticalCrusherGate));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole), MultiHoleChunk(2));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.SpeedBoost), MultiHoleChunk(2, true, EndlessPickupType.StarScore));
                    break;

                // ==================== DÜNYA 2: ŞEKER ÜLKESİ ====================
                case 4: // Zıplama Rampası & Uçurum Atlayışı!
                    AddRhythmBlock(bp, new TrackChunkSpec { ModuleType = TrackSegmentModuleType.JumpRampOverAbyss }, GateChunk(EndlessObstacleType.SmallCenterHole, true, EndlessPickupType.StarScore));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.VerticalCrusherGate), new TrackChunkSpec { ModuleType = TrackSegmentModuleType.JumpRampOverAbyss });
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.StarScore), MultiHoleChunk(2));
                    break;

                case 5: // Kayar Kapı & Esnek Oluk (Canyon Sweep)
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SlidingHoleWall), GateChunk(EndlessObstacleType.FlexibleSqueezeGate, true, EndlessPickupType.StarScore));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SlidingHoleWall, true, EndlessPickupType.SpeedBoost), GateChunk(EndlessObstacleType.VerticalCrusherGate));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.FlexibleSqueezeGate), GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.StarScore));
                    break;

                case 6: // Trambolin / Yüzey Pistleri & Kalkan
                    AddRhythmBlock(bp, HazardChunk(SurfaceHazardKind.JumpPad), GateChunk(EndlessObstacleType.SmallCenterHole, true, EndlessPickupType.Shield));
                    AddRhythmBlock(bp, HazardChunk(SurfaceHazardKind.IceDrift), GateChunk(EndlessObstacleType.SlidingHoleWall));
                    AddRhythmBlock(bp, new TrackChunkSpec { ModuleType = TrackSegmentModuleType.JumpRampOverAbyss }, GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.StarScore));
                    break;

                // ==================== DÜNYA 3: BUZ KRİSTAL ====================
                case 7: // Çatal Köprü & İkiz Bölünme!
                    AddRhythmBlock(bp, new TrackChunkSpec { ModuleType = TrackSegmentModuleType.SplitTwinBridge }, GateChunk(EndlessObstacleType.SmallCenterHole, true, EndlessPickupType.StarScore));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole), new TrackChunkSpec { ModuleType = TrackSegmentModuleType.SplitTwinBridge });
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.TwinSplitTunnels), GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.StarScore));
                    break;

                case 8: // Ölümcül Sarkaç Zamanlaması!
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SwingingPendulum, true, EndlessPickupType.Shield), GateChunk(EndlessObstacleType.SmallCenterHole));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.VerticalCrusherGate, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.SwingingPendulum));
                    AddRhythmBlock(bp, HazardChunk(SurfaceHazardKind.IceDrift), GateChunk(EndlessObstacleType.SwingingPendulum, true, EndlessPickupType.StarScore));
                    break;

                case 9: // İki Katlı Üst Geçit!
                    AddRhythmBlock(bp, DoubleDeckerChunk(EndlessObstacleType.SmallCenterHole), GateChunk(EndlessObstacleType.SlidingHoleWall, true, EndlessPickupType.StarScore));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SwingingPendulum), DoubleDeckerChunk(EndlessObstacleType.SmallCenterHole));
                    AddRhythmBlock(bp, MultiHoleChunk(2, true, EndlessPickupType.Shield), GateChunk(EndlessObstacleType.HeavySmashWall));
                    break;

                // ==================== DÜNYA 4: VOLKANİK JEL ====================
                case 10: // Lazer Kesici & Asit/Lav Havuzu!
                    AddRhythmBlock(bp, LaserChunk(LaserGateKind.RedHorizontalMassTrimmer), HazardChunk(SurfaceHazardKind.SlimeMassDrain));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole, true, EndlessPickupType.Shield), LaserChunk(LaserGateKind.BlueVerticalAutoSplitter));
                    AddRhythmBlock(bp, new TrackChunkSpec { ModuleType = TrackSegmentModuleType.JumpRampOverAbyss }, GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.StarScore));
                    break;

                case 11: // Dönen Bariyer & Makas Kapı!
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SpinnerBar, true, EndlessPickupType.Shield), GateChunk(EndlessObstacleType.PincerShutters));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.VerticalCrusherGate, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.SpinnerBar));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.PincerShutters), GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.SpeedBoost));
                    break;

                case 12: // Renk Eşleştirme Bariyeri!
                    AddRhythmBlock(bp, ColorMatchChunk(0), GateChunk(EndlessObstacleType.SlidingHoleWall, true, EndlessPickupType.StarScore));
                    AddRhythmBlock(bp, ColorMatchChunk(1), GateChunk(EndlessObstacleType.SpinnerBar));
                    AddRhythmBlock(bp, LaserChunk(LaserGateKind.RedHorizontalMassTrimmer), ColorMatchChunk(2));
                    break;

                // ==================== DÜNYA 5: UZAY JEL ====================
                case 13: // Hiper Hız & Mıknatıs Şikanı
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SmallCenterHole, true, EndlessPickupType.Magnet), GateChunk(EndlessObstacleType.SlidingHoleWall, true, EndlessPickupType.SpeedBoost));
                    AddRhythmBlock(bp, new TrackChunkSpec { ModuleType = TrackSegmentModuleType.SplitTwinBridge }, GateChunk(EndlessObstacleType.PincerShutters, true, EndlessPickupType.Shield));
                    AddRhythmBlock(bp, MultiHoleChunk(2, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.HeavySmashWall));
                    break;

                case 14: // Galaksi Kombo Zinciri
                    AddRhythmBlock(bp, new TrackChunkSpec { ModuleType = TrackSegmentModuleType.JumpRampOverAbyss }, LaserChunk(LaserGateKind.BlueVerticalAutoSplitter));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SwingingPendulum, true, EndlessPickupType.Shield), DoubleDeckerChunk(EndlessObstacleType.FlexibleSqueezeGate));
                    AddRhythmBlock(bp, GateChunk(EndlessObstacleType.SpinnerBar, true, EndlessPickupType.SpeedBoost), GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.StarScore));
                    break;

                default: // Bölüm 15: Şampiyonlar Finali!
                    AddRhythmBlock(bp, new TrackChunkSpec { ModuleType = TrackSegmentModuleType.JumpRampOverAbyss }, GateChunk(EndlessObstacleType.SwingingPendulum, true, EndlessPickupType.Shield));
                    AddRhythmBlock(bp, LaserChunk(LaserGateKind.RedHorizontalMassTrimmer), new TrackChunkSpec { ModuleType = TrackSegmentModuleType.SplitTwinBridge });
                    AddRhythmBlock(bp, DoubleDeckerChunk(EndlessObstacleType.SmallCenterHole), GateChunk(EndlessObstacleType.SpinnerBar, true, EndlessPickupType.SpeedBoost));
                    AddRhythmBlock(bp, MultiHoleChunk(2, true, EndlessPickupType.StarScore), GateChunk(EndlessObstacleType.HeavySmashWall, true, EndlessPickupType.StarScore));
                    break;
            }
        }

        private static void AddRhythmBlock(JellyLevelBlueprint bp, TrackChunkSpec first, TrackChunkSpec second)
        {
            bp.Chunks.Add(first);
            bp.Chunks.Add(EmptyRunwayChunk());
            if (first.ModuleType == TrackSegmentModuleType.JumpRampOverAbyss)
                bp.Chunks.Add(EmptyRunwayChunk()); // Guaranteed clean landing strip before next obstacle
            bp.Chunks.Add(second);
            bp.Chunks.Add(EmptyRunwayChunk());
            if (second.ModuleType == TrackSegmentModuleType.JumpRampOverAbyss)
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

        private static TrackChunkSpec DoubleDeckerChunk(EndlessObstacleType lowerGate)
        {
            return new TrackChunkSpec
            {
                ModuleType = TrackSegmentModuleType.DoubleDeckerOverpass,
                HasGateObstacle = true,
                GateType = lowerGate,
                MultiHoleVariant = -1
            };
        }

        private static TrackChunkSpec LaserChunk(LaserGateKind kind)
        {
            return new TrackChunkSpec
            {
                ModuleType = TrackSegmentModuleType.LaserSlicerGate,
                LaserKind = kind,
                HasGateObstacle = false,
                MultiHoleVariant = -1
            };
        }

        private static TrackChunkSpec ColorMatchChunk(int colorIndex)
        {
            return new TrackChunkSpec
            {
                ModuleType = TrackSegmentModuleType.ColorMatchSection,
                ColorIndex = colorIndex,
                HasGateObstacle = false,
                MultiHoleVariant = -1
            };
        }
    }
}
