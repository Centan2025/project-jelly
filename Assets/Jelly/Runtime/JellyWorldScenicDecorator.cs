using System.Collections.Generic;
using UnityEngine;

namespace Jelly
{
    /// <summary>
    /// Playful Theme-Park &amp; Biome World Decorator.
    /// Fills the upper sky and horizon with drifting striped Hot Air Balloons, spinning Pinwheels,
    /// festive bunting arches, 5 biome-specific signature landmarks (Beach Balls, Swirl Lollipops,
    /// Ice Spires, Lava Cauldrons, Space Neon Rings), and the ASMR Glass Candy Jar at the finish line!
    /// </summary>
    public class JellyWorldScenicDecorator : MonoBehaviour
    {
        private readonly List<Transform> _balloons = new List<Transform>();
        private readonly List<float> _balloonBaseY = new List<float>();
        private readonly List<Transform> _pinwheelRotors = new List<Transform>();
        private readonly List<Transform> _bobbingProps = new List<Transform>();
        private readonly List<float> _bobBaseY = new List<float>();
        private Shader _toyShader;

        private static readonly Color[] FestivePalette =
        {
            new Color(1.00f, 0.34f, 0.44f), // Coral Pop
            new Color(1.00f, 0.80f, 0.16f), // Sunny Gold
            new Color(0.18f, 0.88f, 0.72f), // Mint Aqua
            new Color(0.68f, 0.34f, 0.98f), // Berry Violet
            new Color(0.18f, 0.72f, 1.00f)  // Sky Cyan
        };

        public void ClearProps()
        {
            _balloons.Clear();
            _balloonBaseY.Clear();
            _pinwheelRotors.Clear();
            _bobbingProps.Clear();
            _bobBaseY.Clear();
        }

        public void PopulatePlayfulWorld(Transform farRoot, Transform midRoot, float totalTrackLen, int biomeIndex)
        {
            ClearProps();
            _toyShader = Resources.Load<Shader>("Shaders/ToyPlastic") ?? Shader.Find("ProjectJelly/ToyPlastic") ?? Shader.Find("Universal Render Pipeline/Lit");

            if (farRoot != null)
            {
                if (biomeIndex % 5 < 2) BuildSkyHotAirBalloons(farRoot, totalTrackLen);
            }
            if (midRoot != null)
            {
                BuildSlideSidePinwheelsAndBiomeLandmarks(midRoot, totalTrackLen, biomeIndex % 5);
                BuildFinishAsmrGlassJar(midRoot, totalTrackLen);
            }
        }

        public void StepScenicAnimations(float dt)
        {
            float t = Time.time;
            for (int i = 0; i < _balloons.Count; i++)
            {
                Transform b = _balloons[i];
                if (b == null) continue;
                Vector3 p = b.localPosition;
                b.localPosition = new Vector3(p.x, _balloonBaseY[i] + Mathf.Sin(t * 0.9f + i * 1.3f) * 1.15f, p.z);
                b.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.6f + i) * 3.5f, t * 14f + i * 40f, Mathf.Cos(t * 0.7f + i) * 3.5f);
            }

            for (int i = 0; i < _pinwheelRotors.Count; i++)
            {
                if (_pinwheelRotors[i] != null)
                    _pinwheelRotors[i].Rotate(0f, 0f, 165f * dt, Space.Self);
            }

            for (int i = 0; i < _bobbingProps.Count; i++)
            {
                Transform bp = _bobbingProps[i];
                if (bp == null) continue;
                Vector3 p = bp.localPosition;
                bp.localPosition = new Vector3(p.x, _bobBaseY[i] + Mathf.Sin(t * 1.8f + i * 1.1f) * 0.24f, p.z);
                bp.Rotate(0f, 24f * dt, 0f, Space.Self);
            }
        }

        private void BuildSkyHotAirBalloons(Transform parent, float totalTrackLen)
        {
            int count = Mathf.Clamp(Mathf.CeilToInt(totalTrackLen / 34f) + 2, 5, 11);
            for (int i = 0; i < count; i++)
            {
                float z = 22f + i * 32f;
                float side = (i % 2 == 0) ? -1f : 1f;
                EndlessTrackManager.EvaluateRoadCurve(Mathf.Min(z, totalTrackLen), out Vector3 bRoadPt, out _, out _);
                float x = bRoadPt.x + side * (14.5f + (i % 3) * 4.2f);
                float y = 7.4f + (i % 3) * 2.1f;

                var root = new GameObject($"HotAirBalloon_{i}").transform;
                root.SetParent(parent, false);
                root.localPosition = new Vector3(x, y, z);

                Color cMain = FestivePalette[i % FestivePalette.Length];
                Color cStripe = FestivePalette[(i + 1) % FestivePalette.Length];

                // Glossy balloon envelope + equatorial festive band + golden top cap + wicker basket
                CreateToyPart(root, "Envelope", PrimitiveType.Sphere, new Vector3(0f, 0.4f, 0f), new Vector3(3.1f, 3.6f, 3.1f), Quaternion.identity, cMain);
                CreateToyPart(root, "StripeBand", PrimitiveType.Cylinder, new Vector3(0f, 0.35f, 0f), new Vector3(3.18f, 0.48f, 3.18f), Quaternion.identity, cStripe);
                CreateToyPart(root, "WhiteBelt", PrimitiveType.Cylinder, new Vector3(0f, 0.35f, 0f), new Vector3(3.22f, 0.14f, 3.22f), Quaternion.identity, Color.white);
                CreateToyPart(root, "Neck", PrimitiveType.Cylinder, new Vector3(0f, -1.35f, 0f), new Vector3(1.1f, 0.35f, 1.1f), Quaternion.identity, Color.white);
                var bsk = CreateToyPart(root, "Basket", PrimitiveType.Cube, new Vector3(0f, -2.35f, 0f), new Vector3(1.15f, 0.88f, 1.15f), Quaternion.identity, new Color(0.86f, 0.58f, 0.28f)); JellySculptedMeshFactory.ApplyMesh(bsk, JellySculptedMeshFactory.GetRoundedBoxMesh());

                _balloons.Add(root);
                _balloonBaseY.Add(y);
            }
        }

        private void BuildSlideSidePinwheelsAndBiomeLandmarks(Transform parent, float totalTrackLen, int biomeIndex)
        {
            int count = Mathf.CeilToInt(totalTrackLen / 18f);
            for (int i = 0; i < count; i++)
            {
                float z = 14f + i * 18f;
                EndlessTrackManager.EvaluateRoadCurve(Mathf.Min(z, totalTrackLen), out Vector3 roadPt, out _, out Vector3 roadRight);
                float side = (i % 2 == 0) ? -1f : 1f;
                Vector3 basePos = roadPt + roadRight * (side * 7.4f);
                basePos.y = -0.55f;

                if (i % 2 == 0 && biomeIndex < 2)
                {
                    BuildSpinningPinwheel(parent, basePos, i);
                }
                else
                {
                    BuildBiomeSignatureLandmark(parent, basePos + roadRight * (side * 2.2f), biomeIndex, i);
                }
            }
        }

        private void BuildSpinningPinwheel(Transform parent, Vector3 pos, int idx)
        {
            var root = new GameObject($"PlayfulPinwheel_{idx}").transform;
            root.SetParent(parent, false);
            root.position = pos;

            // Candy-white pole with colorful top hub
            CreateToyPart(root, "Pole", PrimitiveType.Cylinder, new Vector3(0f, 1.8f, 0f), new Vector3(0.22f, 1.85f, 0.22f), Quaternion.identity, Color.white);
            var rotor = new GameObject("Rotor").transform;
            rotor.SetParent(root, false);
            rotor.localPosition = new Vector3(0f, 3.65f, -0.18f);

            CreateToyPart(rotor, "Hub", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.48f, Quaternion.identity, new Color(1.00f, 0.82f, 0.16f));
            for (int b = 0; b < 4; b++)
            {
                float ang = b * 90f;
                Color bladeCol = FestivePalette[(idx + b) % FestivePalette.Length];
                var bladePivot = new GameObject($"Blade_{b}").transform;
                bladePivot.SetParent(rotor, false);
                bladePivot.localRotation = Quaternion.Euler(0f, 0f, ang);
                var petal = CreateToyPart(bladePivot, "Petal", PrimitiveType.Cube, new Vector3(0.10f, 0f, 0f), new Vector3(1.38f, 1.38f, 1.38f), Quaternion.Euler(16f, 0f, 0f), bladeCol); JellySculptedMeshFactory.ApplyMesh(petal, JellySculptedMeshFactory.GetTeardropPetalMesh());
            }
            _pinwheelRotors.Add(rotor);
        }

        private void BuildBiomeSignatureLandmark(Transform parent, Vector3 pos, int biomeIdx, int idx)
        {
            var root = new GameObject($"BiomeLandmark_{biomeIdx}_{idx}").transform;
            root.SetParent(parent, false);
            root.position = pos;

            switch (biomeIdx)
            {
                case 0: // Su Parkı: Giant Glossy Striped Beach Ball floating in pool!
                {
                    root.position = new Vector3(pos.x, -0.55f, pos.z);
                    CreateToyPart(root, "BallBase", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 2.4f, Quaternion.identity, Color.white);
                    CreateToyPart(root, "Band1", PrimitiveType.Sphere, Vector3.zero, new Vector3(2.44f, 2.44f, 0.95f), Quaternion.Euler(0f, 0f, 0f), FestivePalette[0]);
                    CreateToyPart(root, "Band2", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.95f, 2.44f, 2.44f), Quaternion.Euler(0f, 0f, 0f), FestivePalette[1]);
                    CreateToyPart(root, "CapTop", PrimitiveType.Sphere, new Vector3(0f, 1.15f, 0f), new Vector3(0.75f, 0.25f, 0.75f), Quaternion.identity, FestivePalette[4]);
                    _bobbingProps.Add(root);
                    _bobBaseY.Add(root.localPosition.y);
                    break;
                }
                case 1: // Şeker Ülkesi: Giant Glossy Swirl Lollipop!
                {
                    CreateToyPart(root, "Stick", PrimitiveType.Cylinder, new Vector3(0f, 1.7f, 0f), new Vector3(0.24f, 1.75f, 0.24f), Quaternion.identity, Color.white);
                    Color candyCol = FestivePalette[idx % 2 == 0 ? 0 : 2];
                    CreateToyPart(root, "CandyDisc", PrimitiveType.Cylinder, new Vector3(0f, 3.8f, 0f), new Vector3(2.5f, 0.28f, 2.5f), Quaternion.Euler(90f, 0f, 0f), candyCol);
                    CreateToyPart(root, "CandyInner", PrimitiveType.Cylinder, new Vector3(0f, 3.8f, 0f), new Vector3(1.55f, 0.34f, 1.55f), Quaternion.Euler(90f, 0f, 0f), Color.white);
                    CreateToyPart(root, "CandyCore", PrimitiveType.Cylinder, new Vector3(0f, 3.8f, 0f), new Vector3(0.75f, 0.40f, 0.75f), Quaternion.Euler(90f, 0f, 0f), FestivePalette[1]);
                    break;
                }
                case 2: // Buz Kristal: Translucent Twin Ice Crystal Spires!
                {
                    var sp1 = CreateToyPart(root, "SpireMain", PrimitiveType.Cube, new Vector3(0f, 0f, 0f), new Vector3(1.6f, 4.2f, 1.6f), Quaternion.Euler(0f, 20f, 6f), new Color(0.52f, 0.90f, 1.00f));
                    JellySculptedMeshFactory.ApplyMesh(sp1, JellySculptedMeshFactory.GetFacetedCrystalMesh());
                    var sp2 = CreateToyPart(root, "SpireSub", PrimitiveType.Cube, new Vector3(0.95f, 0f, 0.35f), new Vector3(1.1f, 2.7f, 1.1f), Quaternion.Euler(8f, 48f, -16f), new Color(0.80f, 0.97f, 1.00f));
                    JellySculptedMeshFactory.ApplyMesh(sp2, JellySculptedMeshFactory.GetFacetedCrystalMesh());
                    break;
                }
                case 3: // Volkanik Jel: Glowing Magma Bubble Pillar!
                {
                    CreateToyPart(root, "Basalt", PrimitiveType.Cylinder, new Vector3(0f, 1.2f, 0f), new Vector3(1.6f, 1.4f, 1.6f), Quaternion.identity, new Color(0.18f, 0.20f, 0.30f));
                    CreateToyPart(root, "LavaOrb", PrimitiveType.Sphere, new Vector3(0f, 2.7f, 0f), Vector3.one * 1.45f, Quaternion.identity, new Color(1.00f, 0.48f, 0.14f));
                    for (int k = 0; k < 3; k++)
                    {
                        float a = k * 2.0944f;
                        var shard = CreateToyPart(root, "BasaltShard_" + k, PrimitiveType.Cube,
                            new Vector3(Mathf.Cos(a) * 1.15f, 0.7f, Mathf.Sin(a) * 1.15f),
                            new Vector3(0.85f, 2.1f + k * 0.35f, 0.85f), Quaternion.Euler(12f, k * 60f, 10f),
                            new Color(0.27f, 0.20f, 0.35f));
                        JellySculptedMeshFactory.ApplyMesh(shard, JellySculptedMeshFactory.GetFacetedCrystalMesh());
                    }
                    _bobbingProps.Add(root.Find("LavaOrb"));
                    _bobBaseY.Add(2.7f);
                    break;
                }
                default: // Uzay Jel: Floating Neon Saturn Planet!
                {
                    root.position = new Vector3(pos.x, 3.4f, pos.z);
                    CreateToyPart(root, "Planet", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 1.9f, Quaternion.identity, FestivePalette[3]);
                    CreateToyPart(root, "Ring", PrimitiveType.Cylinder, Vector3.zero, new Vector3(3.8f, 0.12f, 3.8f), Quaternion.Euler(22f, 0f, -18f), FestivePalette[1]);
                    _bobbingProps.Add(root);
                    _bobBaseY.Add(root.localPosition.y);
                    break;
                }
            }
        }

        private void BuildFinishAsmrGlassJar(Transform parent, float totalTrackLen)
        {
            EndlessTrackManager.EvaluateRoadCurve(totalTrackLen, out Vector3 endPt, out Quaternion endRot, out _);
            var jarRoot = new GameObject("AsmrFinishGlassJar").transform;
            jarRoot.SetParent(parent, false);
            jarRoot.SetPositionAndRotation(endPt + (endRot * Vector3.forward) * 4.2f + Vector3.down * 1.15f, endRot);

            Shader glassSh = Resources.Load<Shader>("Shaders/GlassPickupOrb") ?? Shader.Find("ProjectJelly/GlassPickupOrb");
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "JarGlassBody";
            DestroyColliderSafe(body);
            body.transform.SetParent(jarRoot, false);
            body.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            body.transform.localScale = new Vector3(4.6f, 1.35f, 4.6f);
            if (glassSh != null)
            {
                var mat = new Material(glassSh) { name = "AsmrGlassJarMat" };
                mat.SetColor("_BaseColor", new Color(0.84f, 0.96f, 1.00f, 0.34f));
                mat.SetColor("_RimColor", Color.white);
                body.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }

            // Golden festive rim around the jar mouth
            CreateToyPart(jarRoot, "JarGoldRim", PrimitiveType.Cylinder, new Vector3(0f, 2.58f, 0f), new Vector3(4.85f, 0.18f, 4.85f), Quaternion.identity, new Color(1.00f, 0.80f, 0.16f));
        }

        private GameObject CreateToyPart(Transform parent, string name, PrimitiveType pt, Vector3 pos, Vector3 scale, Quaternion rot, Color col)
        {
            var go = GameObject.CreatePrimitive(pt);
            go.name = name;
            DestroyColliderSafe(go);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && _toyShader != null)
            {
                var mat = new Material(_toyShader) { name = $"Scenic_{name}" };
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.68f);
                mr.sharedMaterial = mat;
            }
            return go;
        }

        private static void DestroyColliderSafe(GameObject go)
        {
            var c = go.GetComponent<Collider>();
            if (c != null)
            {
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
        }
    }
}
