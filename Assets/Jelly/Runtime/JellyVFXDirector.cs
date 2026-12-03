using UnityEngine;

namespace Jelly
{
    /// <summary>
    /// Zero-GC Pooled GPU ParticleSystem & Wet Trail VFX Director.
    /// Replaces runtime GameObject.CreatePrimitive + Rigidbody + Destroy loops, and activates all 6 Trail & 6 Splash Effect cosmetics.
    /// </summary>
    public class JellyVFXDirector : MonoBehaviour
    {
        private ParticleSystem _dropletBurstPs;
        private ParticleSystem _crystalShardPs;
        private ParticleSystem _perfectRingPs;
        private ParticleSystem _asmrCubePs;
        private Material _dropletMat;
        private Material _ringMat;
        private Texture2D _softBubbleTex;
        private Texture2D _ringTex;

        private void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (_dropletBurstPs != null) return;

            _softBubbleTex = CreateSoftGlossBubbleTexture(64);
            _ringTex = CreateHollowRingTexture(64);

            Shader partSh = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                            ?? Shader.Find("Particles/Standard Unlit")
                            ?? Shader.Find("Sprites/Default");

            _dropletMat = CreateTransparentParticleMaterial(partSh, "VFX_GlossDropletMat", _softBubbleTex);
            _ringMat = CreateTransparentParticleMaterial(partSh, "VFX_ExpandingRingMat", _ringTex);

            _dropletBurstPs = CreatePooledEmitter("VFX_DropletBurstPool", _dropletMat, 220, gravityMod: 1.85f, stretchBillboard: true);
            _crystalShardPs = CreatePooledEmitter("VFX_CrystalShardPool", _dropletMat, 160, gravityMod: 1.45f, stretchBillboard: false);
            _perfectRingPs = CreateRingEmitter("VFX_PerfectFitRingPool", _ringMat, 24);
            _asmrCubePs = CreateCubeSliceEmitter("VFX_AsmrJellyCubePool", 180);
        }


        private static Material CreateTransparentParticleMaterial(Shader sh, string matName, Texture2D tex)
        {
            var m = new Material(sh) { name = matName };
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
            // Explicitly switch URP/Particles/Unlit from Opaque (0) to Transparent (1) so quads NEVER render as solid yellow squares!
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 50;
            return m;
        }

        public void PlayStyledSplash(Vector3 worldPos, Color baseColor, int count, int effectStyleIndex)
        {
            if (!Application.isPlaying) return;
            EnsureInitialized();
            if (_dropletBurstPs == null) return;

            int style = Mathf.Clamp(effectStyleIndex, 0, 5);
            Color primary = baseColor;
            Color secondary = Color.Lerp(baseColor, Color.white, 0.55f);
            float speedScale = 1.0f;
            float sizeScale = 1.0f;

            switch (style)
            {
                case 1: // Mor Şok Dalgası
                    primary = new Color(0.76f, 0.30f, 1.00f, 0.95f);
                    secondary = new Color(0.35f, 0.92f, 1.00f, 0.95f);
                    PlayRingPulse(worldPos, primary, 2.8f);
                    break;
                case 2: // Kristal Patlama
                    primary = new Color(0.24f, 0.94f, 1.00f, 0.95f);
                    secondary = Color.white;
                    speedScale = 1.25f;
                    break;
                case 3: // Altın Konfeti
                    primary = new Color(1.00f, 0.82f, 0.16f, 0.98f);
                    secondary = new Color(1.00f, 0.45f, 0.62f, 0.98f);
                    sizeScale = 1.15f;
                    break;
                case 4: // Plazma Halka
                    primary = new Color(0.12f, 0.96f, 0.86f, 0.95f);
                    secondary = new Color(1.00f, 0.36f, 0.78f, 0.95f);
                    PlayRingPulse(worldPos, primary, 3.2f);
                    break;
                case 5: // Süpernova
                    primary = new Color(1.00f, 0.52f, 0.22f, 0.98f);
                    secondary = new Color(0.32f, 0.92f, 1.00f, 0.98f);
                    speedScale = 1.35f;
                    count = Mathf.RoundToInt(count * 1.4f);
                    PlayRingPulse(worldPos, new Color(1f, 0.88f, 0.28f), 3.5f);
                    break;
            }

            _dropletBurstPs.transform.position = worldPos;
            int emitCount = Mathf.Clamp(count, 4, 48);
            for (int i = 0; i < emitCount; i++)
            {
                Vector3 dir = new Vector3(
                    Random.Range(-1.0f, 1.0f),
                    Random.Range(0.45f, 1.35f),
                    Random.Range(0.15f, 1.25f)).normalized;
                var ep = new ParticleSystem.EmitParams
                {
                    position = worldPos + Random.insideUnitSphere * 0.22f,
                    velocity = dir * (Random.Range(3.6f, 8.2f) * speedScale),
                    startSize = Random.Range(0.12f, 0.26f) * sizeScale,
                    startLifetime = Random.Range(0.38f, 0.68f),
                    startColor = (i % 2 == 0) ? primary : secondary
                };
                _dropletBurstPs.Emit(ep, 1);
            }
        }

        public void PlayCrystalShatter(Vector3 centerPos, bool rainbowFever = false)
        {
            if (!Application.isPlaying) return;
            EnsureInitialized();
            if (_crystalShardPs == null) return;

            PlayRingPulse(centerPos, rainbowFever ? new Color(1f, 0.88f, 0.30f) : new Color(0.30f, 0.96f, 1.00f), 3.6f);

            for (int i = 0; i < 24; i++)
            {
                Color c = rainbowFever
                    ? Color.HSVToRGB((i / 24f) % 1f, 0.78f, 1f)
                    : ((i % 3 == 0) ? Color.white : new Color(0.26f, 0.92f, 1.00f, 0.95f));
                var ep = new ParticleSystem.EmitParams
                {
                    position = centerPos + Random.insideUnitSphere * 0.65f,
                    velocity = new Vector3(Random.Range(-6.2f, 6.2f), Random.Range(3.4f, 8.8f), Random.Range(4.5f, 12.5f)),
                    startSize = Random.Range(0.22f, 0.46f),
                    startLifetime = Random.Range(0.55f, 0.95f),
                    startColor = c,
                    rotation = Random.Range(0f, 360f),
                    angularVelocity = Random.Range(-320f, 320f)
                };
                _crystalShardPs.Emit(ep, 1);
            }
        }

        public void PlayPerfectFitBurst(Vector3 pos)
        {
            if (!Application.isPlaying) return;
            EnsureInitialized();
            PlayRingPulse(pos, new Color(1.00f, 0.86f, 0.22f, 0.98f), 3.1f);
            PlayStyledSplash(pos, new Color(1.00f, 0.88f, 0.28f), 12, 3);
        }

        public void PlayAsmrSlicerBurst(Vector3 slicerPos, Color jellyTint, int cubeCount = 36)
        {
            if (!Application.isPlaying) return;
            EnsureInitialized();
            if (_asmrCubePs == null) return;

            PlayRingPulse(slicerPos, new Color(1f, 0.92f, 0.36f), 4.0f);
            for (int i = 0; i < cubeCount; i++)
            {
                int gx = (i % 6) - 3;
                int gy = ((i / 6) % 4);
                Vector3 gridOffset = new Vector3(gx * 0.22f, 0.25f + gy * 0.22f, Random.Range(-0.15f, 0.25f));
                Color cubeCol = Color.Lerp(jellyTint, Color.white, (i % 4) * 0.12f);
                cubeCol.a = 0.95f;

                var ep = new ParticleSystem.EmitParams
                {
                    position = slicerPos + gridOffset,
                    velocity = new Vector3(gx * 0.95f + Random.Range(-1.2f, 1.2f), Random.Range(3.8f, 8.5f), Random.Range(3.5f, 9.2f)),
                    startSize = Random.Range(0.18f, 0.28f),
                    startLifetime = Random.Range(0.85f, 1.35f),
                    startColor = cubeCol,
                    rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f)),
                    angularVelocity3D = Random.insideUnitSphere * 240f
                };
                _asmrCubePs.Emit(ep, 1);
            }
        }

        private void PlayRingPulse(Vector3 pos, Color col, float endSize)
        {
            if (_perfectRingPs == null) return;
            var ep = new ParticleSystem.EmitParams
            {
                position = pos + Vector3.up * 0.25f,
                velocity = Vector3.zero,
                startSize = endSize,
                startLifetime = 0.34f,
                startColor = col
            };
            _perfectRingPs.Emit(ep, 1);
        }

        // Unity main-thread scratch buffers; TrailRenderer copies the gradient on assignment.
        private static Gradient TrailGradient;
        private static readonly GradientColorKey[] TrailColors = new GradientColorKey[3];
        private static readonly GradientAlphaKey[] TrailAlphas = new GradientAlphaKey[3];

        public static void ConfigureWetSlideTrail(TrailRenderer tr, Color baseTint, int trailStyleIndex, bool feverActive, float speedRatio)
        {
            if (tr == null) return;

            int style = Mathf.Clamp(trailStyleIndex, 0, 5);
            Color startCol;
            Color midCol;

            if (feverActive || style == 5) // Gökkuşağı
            {
                float h = Mathf.Repeat(Time.time * 1.35f, 1f);
                startCol = Color.HSVToRGB(h, 0.80f, 1f);
                midCol = Color.HSVToRGB(Mathf.Repeat(h + 0.35f, 1f), 0.75f, 1f);
            }
            else
            {
                switch (style)
                {
                    case 1: // Neon Çizgi
                        startCol = new Color(0.14f, 0.98f, 0.92f);
                        midCol = new Color(0.55f, 0.32f, 1.00f);
                        break;
                    case 2: // Yıldız Tozu
                        startCol = new Color(1.00f, 0.90f, 0.34f);
                        midCol = new Color(1.00f, 0.62f, 0.84f);
                        break;
                    case 3: // Buz Kristali
                        startCol = new Color(0.82f, 0.97f, 1.00f);
                        midCol = new Color(0.24f, 0.78f, 1.00f);
                        break;
                    case 4: // Alev İzi
                        startCol = new Color(1.00f, 0.78f, 0.18f);
                        midCol = new Color(1.00f, 0.24f, 0.18f);
                        break;
                    default: // Klasik Islak Köpük & Jöle İzi
                        startCol = Color.Lerp(baseTint, new Color(0.75f, 0.97f, 1.00f), 0.62f);
                        midCol = Color.Lerp(baseTint, Color.white, 0.35f);
                        break;
                }
            }

            float alphaBoost = feverActive ? 0.48f : Mathf.Lerp(0.13f, 0.26f, speedRatio);
            TrailColors[0] = new GradientColorKey(Color.Lerp(startCol, Color.white, 0.35f), 0f);
            TrailColors[1] = new GradientColorKey(midCol, 0.55f);
            TrailColors[2] = new GradientColorKey(midCol, 1f);
            TrailAlphas[0] = new GradientAlphaKey(alphaBoost, 0f);
            TrailAlphas[1] = new GradientAlphaKey(alphaBoost * 0.45f, 0.55f);
            TrailAlphas[2] = new GradientAlphaKey(0f, 1f);
            if (TrailGradient == null) TrailGradient = new Gradient();
            TrailGradient.SetKeys(TrailColors, TrailAlphas);
            tr.colorGradient = TrailGradient;
            tr.time = feverActive ? 0.20f : 0.085f;
        }

        private ParticleSystem CreatePooledEmitter(string name, Material mat, int maxParticles, float gravityMod, bool stretchBillboard)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.gravityModifier = gravityMod;

            var emission = ps.emission;
            emission.enabled = false;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.05f));

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = mat;
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psr.receiveShadows = false;
            if (stretchBillboard)
            {
                psr.renderMode = ParticleSystemRenderMode.Stretch;
                psr.velocityScale = 0.04f;
                psr.lengthScale = 1.45f;
            }
            return ps;
        }

        private ParticleSystem CreateRingEmitter(string name, Material mat, int maxParticles)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.gravityModifier = 0f;

            var emission = ps.emission;
            emission.enabled = false;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.25f, 1f, 1.0f));

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = g;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = mat;
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        private ParticleSystem CreateCubeSliceEmitter(string name, int maxParticles)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.gravityModifier = 1.75f;
            main.startRotation3D = true;

            var emission = ps.emission;
            emission.enabled = false;

            var col = ps.collision;
            col.enabled = true;
            col.type = ParticleSystemCollisionType.World;
            col.bounce = 0.52f;
            col.dampen = 0.25f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            var curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.8f, 0.95f), new Keyframe(1f, 0f));
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, curve);

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Mesh;
            var tempCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh cubeMesh = tempCube.GetComponent<MeshFilter>().sharedMesh;
            if (Application.isPlaying) Destroy(tempCube);
            else DestroyImmediate(tempCube);
            psr.mesh = cubeMesh;

            Shader litSh = Shader.Find("Universal Render Pipeline/Particles/Lit")
                           ?? Shader.Find("Universal Render Pipeline/Particles/Unlit")
                           ?? Shader.Find("Sprites/Default");
            var cubeMat = new Material(litSh) { name = "VFX_AsmrJellyCubeMat" };
            if (cubeMat.HasProperty("_Smoothness")) cubeMat.SetFloat("_Smoothness", 0.92f);
            psr.sharedMaterial = cubeMat;
            return ps;
        }

        private static Texture2D CreateSoftGlossBubbleTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "SoftGlossDropletTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float alpha = Mathf.Clamp01((1f - r) * 3.2f);
                    float spec = Mathf.Exp(-((nx + 0.28f) * (nx + 0.28f) + (ny - 0.32f) * (ny - 0.32f)) * 12f);
                    byte v = (byte)Mathf.Clamp(Mathf.RoundToInt((0.82f + spec * 0.45f) * 255f), 0, 255);
                    px[y * size + x] = new Color32(v, v, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateHollowRingTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "HollowRingTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ring = Mathf.Exp(-Mathf.Pow((r - 0.78f) * 9.5f, 2f)) * Mathf.Clamp01((1f - r) * 5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(ring) * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
