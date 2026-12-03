using System.Collections.Generic;
using UnityEngine;

namespace Jelly
{
    /// <summary>
    /// Loads and instantiates the high-detail 3D Blender models from ProjectJelly_Kit.fbx
    /// (Resources/Models/ProjectJelly_Kit) at runtime and in EditMode, upgrading materials
    /// (including procedural diagonal yellow/black hazard textures and glossy URP shaders)
    /// and binding animated obstacle parts to EndlessGateObstacle.
    /// </summary>
    public static class BlenderKitModelSpawner
    {
        private static GameObject _cachedKitRoot;
        private static GameObject _cachedEnvKitRoot;
        private static Texture2D _hazardStripeTexture;
        private static Texture2D _softRadialDiscTexture;
        private static Texture2D _jellyGlossGradientTexture;
        private static Mesh _uprightJellyDomeBaseMesh;
        private static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>();

        public static void ClearCaches()
        {
            _cachedKitRoot = null;
            _cachedEnvKitRoot = null;
            _uprightJellyDomeBaseMesh = null;
            MaterialCache.Clear();
        }

        public static GameObject InstantiateEnvKitGroup(string groupName, Transform parent)
        {
            if (_cachedEnvKitRoot == null)
            {
                _cachedEnvKitRoot = Resources.Load<GameObject>("Models/WaterparkPro_EnvKit");
#if UNITY_EDITOR
                if (_cachedEnvKitRoot == null)
                    _cachedEnvKitRoot = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Jelly/Resources/Models/WaterparkPro_EnvKit.fbx");
#endif
            }
            if (_cachedEnvKitRoot == null) return null;

            Transform template = _cachedEnvKitRoot.transform.Find(groupName);
            if (template == null) return null;

            GameObject inst = Object.Instantiate(template.gameObject, parent, false);
            inst.name = groupName;
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            Shader toySh = Resources.Load<Shader>("Shaders/ToyPlastic") ?? Shader.Find("ProjectJelly/ToyPlastic");
            Shader cloudSh = Resources.Load<Shader>("Shaders/PastelCloud") ?? Shader.Find("ProjectJelly/PastelCloud");
            var renderers = inst.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null || toySh == null) continue;
                    bool isCloud = mats[m].name.IndexOf("Cloud", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   groupName.IndexOf("Cloud", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    string key = (isCloud ? "EnvKitCloud_" : "EnvKitToy_") + mats[m].name;
                    if (!MaterialCache.TryGetValue(key, out Material cached) || cached == null)
                    {
                        if (isCloud && cloudSh != null)
                        {
                            cached = new Material(cloudSh) { name = key };
                            cached.SetColor("_TopColor", Color.white);
                            cached.SetColor("_BottomColor", new Color(0.84f, 0.92f, 1.00f, 1f));
                        }
                        else
                        {
                            Color col = mats[m].HasProperty("_BaseColor")
                                ? mats[m].GetColor("_BaseColor")
                                : (mats[m].HasProperty("_Color") ? mats[m].color : Color.white);
                            cached = new Material(toySh) { name = key };
                            if (cached.HasProperty("_BaseColor")) cached.SetColor("_BaseColor", col);
                            if (cached.HasProperty("_Smoothness")) cached.SetFloat("_Smoothness", 0.44f);
                            if (cached.HasProperty("_RimIntensity")) cached.SetFloat("_RimIntensity", 0.38f);
                            if (cached.HasProperty("_BottomAO")) cached.SetFloat("_BottomAO", 0.22f);
                        }
                        MaterialCache[key] = cached;
                    }
                    mats[m] = cached;
                    if (isCloud)
                    {
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        r.receiveShadows = false;
                    }
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
            return inst;
        }

        public static GameObject GetKitRoot()
        {
            if (_cachedKitRoot != null)
                return _cachedKitRoot;

            _cachedKitRoot = Resources.Load<GameObject>("Models/ProjectJelly_Kit");

#if UNITY_EDITOR
            if (_cachedKitRoot == null)
            {
                _cachedKitRoot = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Jelly/Models/ProjectJelly_Kit.fbx");
            }
            if (_cachedKitRoot == null)
            {
                _cachedKitRoot = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Jelly/Resources/Models/ProjectJelly_Kit.fbx");
            }
#endif
            return _cachedKitRoot;
        }

        public static Transform FindGroupTemplate(string groupName)
        {
            GameObject kit = GetKitRoot();
            if (kit == null)
                return null;

            string fullName = groupName.StartsWith("GRP_") ? groupName : "GRP_" + groupName;
            Transform direct = kit.transform.Find(fullName);
            if (direct != null)
                return direct;

            Transform[] all = kit.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == fullName)
                    return all[i];
            }
            return null;
        }

        public static Mesh FindMeshInGroup(string groupName, string meshNamePrefix)
        {
            Transform grp = FindGroupTemplate(groupName);
            if (grp == null)
                return null;

            MeshFilter[] filters = grp.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i].sharedMesh != null && filters[i].gameObject.name.StartsWith(meshNamePrefix))
                    return filters[i].sharedMesh;
            }
            return null;
        }

        /// <summary>
        /// Upgrades a player Jelly GameObject to use the upright Y-up organic plump flat-bottomed dome mesh
        /// from ProjectJelly_Kit AND attaches JellyRealtimeDeformer for continuous 3D vertex wave/rolling/jiggle physics.
        /// Also strips legacy primitive eyeball decorations (GlossHighlight / JellyInnerCore).
        /// </summary>
        public static void ApplyBlenderJellyMesh(GameObject jellyGo)
        {
            if (jellyGo == null)
                return;

            StripLegacyJellyPrimitives(jellyGo.transform);
            if (jellyGo.transform.parent != null)
            {
                StripLegacyJellyPrimitives(jellyGo.transform.parent);
            }

            MeshFilter mf = jellyGo.GetComponent<MeshFilter>();
            if (mf == null)
            {
                Transform vis = jellyGo.transform.Find("Visual");
                if (vis != null)
                {
                    mf = vis.GetComponent<MeshFilter>();
                }
            }
            if (mf == null)
                return;

            Mesh baseDome = GetOrCreateUprightJellyDomeBaseMesh();
            if (baseDome == null)
                return;

            var deformer = mf.gameObject.GetComponent<JellyRealtimeDeformer>();
            if (deformer == null)
            {
                deformer = mf.gameObject.AddComponent<JellyRealtimeDeformer>();
            }
            deformer.InitializeWithBaseMesh(baseDome);
        }

        public static void ApplyJellySkinMaterial(GameObject jellyGo, Color tintColor, float powerGlow = 0f)
        {
            if (jellyGo == null)
                return;

            var deformer = jellyGo.GetComponentInChildren<JellyRealtimeDeformer>();
            if (deformer != null)
            {
                deformer.SetJellyTint(tintColor, powerGlow);
            }
        }

        public static void ApplySoftShadowDiscMaterial(GameObject discGo, Color glowColor)
        {
            if (discGo == null)
                return;

            var r = discGo.GetComponent<Renderer>();
            if (r == null)
                return;

            string key = "SoftShadowDisc_" + ColorUtility.ToHtmlStringRGBA(glowColor);
            if (!MaterialCache.TryGetValue(key, out Material mat) || mat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent") ?? Shader.Find("Sprites/Default");
                mat = new Material(sh) { name = key };
                Texture2D radialTex = GetOrCreateSoftRadialDiscTexture();
                ConfigureTransparentURPMaterial(mat, glowColor, radialTex);
                MaterialCache[key] = mat;
            }
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static void StripLegacyJellyPrimitives(Transform root)
        {
            if (root == null) return;
#if UNITY_EDITOR
            UnityEditor.GameObjectUtility.RemoveMonoBehavioursWithMissingScript(root.gameObject);
#endif
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                Transform ch = root.GetChild(i);
#if UNITY_EDITOR
                UnityEditor.GameObjectUtility.RemoveMonoBehavioursWithMissingScript(ch.gameObject);
#endif
                if (ch.name == "GlossHighlight" || ch.name == "JellyInnerCore")
                {
                    if (Application.isPlaying) Object.Destroy(ch.gameObject);
                    else Object.DestroyImmediate(ch.gameObject);
                }
            }
        }

        public static Mesh GetOrCreateUprightJellyDomeBaseMesh()
        {
            if (_uprightJellyDomeBaseMesh != null)
                return _uprightJellyDomeBaseMesh;

            // Build a wide, plump, low-profile rounded Jelly cushion/dome (matching Reference Section 1:
            // wider than tall, broad rounded top, flat puddle-like base — NEVER a vertical pointed egg!)
            const int rings = 28;
            const int segs = 44;
            int vertCount = (rings + 1) * (segs + 1);
            var rawV = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var tris = new int[rings * segs * 6];

            Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 max = new Vector3(float.MinValue, float.MinValue, float.MinValue);

            int vIdx = 0;
            for (int r = 0; r <= rings; r++)
            {
                float v01 = r / (float)rings;
                float phi = (v01 - 0.5f) * Mathf.PI; // -pi/2 (bottom) .. +pi/2 (top)
                float sy = Mathf.Sin(phi);
                float cosPhi = Mathf.Max(0f, Mathf.Cos(phi));

                // Superellipse crown (pow 0.74) keeps the upper dome broad and round instead of pinching into an egg tip!
                float broadCrown = sy > 0f ? Mathf.Pow(cosPhi, 0.74f) : Mathf.Pow(cosPhi, 0.85f);
                // Softly flattened bottom cushion (sy < 0 -> compressed to 0.38)
                float yShaped = sy < 0f ? sy * 0.38f : Mathf.Pow(sy, 0.86f) * 0.82f;
                // Gentle chubby cheek fullness around equator
                float cheekBulge = 1.0f + 0.08f * Mathf.Cos(phi);

                for (int s = 0; s <= segs; s++)
                {
                    float u01 = s / (float)segs;
                    float theta = u01 * Mathf.PI * 2f;
                    float x = broadCrown * Mathf.Cos(theta) * cheekBulge;
                    float z = broadCrown * Mathf.Sin(theta) * cheekBulge;
                    float y = yShaped;

                    Vector3 p = new Vector3(x, y, z);
                    rawV[vIdx] = p;
                    if (p.x < min.x) min.x = p.x;
                    if (p.y < min.y) min.y = p.y;
                    if (p.z < min.z) min.z = p.z;
                    if (p.x > max.x) max.x = p.x;
                    if (p.y > max.y) max.y = p.y;
                    if (p.z > max.z) max.z = p.z;
                    vIdx++;
                }
            }

            Vector3 size = max - min;
            Vector3 center = (min + max) * 0.5f;
            float invX = size.x > 0.001f ? 1f / size.x : 1f;
            float invY = size.y > 0.001f ? 1f / size.y : 1f;
            float invZ = size.z > 0.001f ? 1f / size.z : 1f;

            // Proportion as a plump, adorable gumdrop jelly dome (matching Alternative 1!):
            const float targetWidthX = 1.02f;
            const float targetHeightY = 0.86f;
            const float targetDepthZ = 0.98f;

            for (int i = 0; i < vertCount; i++)
            {
                float nx = (rawV[i].x - center.x) * invX; // -0.5 .. +0.5
                float ny = (rawV[i].y - center.y) * invY; // -0.5 .. +0.5
                float nz = (rawV[i].z - center.z) * invZ; // -0.5 .. +0.5

                rawV[i] = new Vector3(nx * targetWidthX, ny * targetHeightY, nz * targetDepthZ);
                uvs[i] = new Vector2(Mathf.Clamp01(nx + 0.5f), Mathf.Clamp01(ny + 0.5f));
            }

            int tIdx = 0;
            int stride = segs + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int i0 = r * stride + s;
                    int i1 = i0 + 1;
                    int i2 = (r + 1) * stride + s;
                    int i3 = i2 + 1;

                    tris[tIdx++] = i0;
                    tris[tIdx++] = i2;
                    tris[tIdx++] = i1;

                    tris[tIdx++] = i1;
                    tris[tIdx++] = i2;
                    tris[tIdx++] = i3;
                }
            }

            _uprightJellyDomeBaseMesh = new Mesh
            {
                name = "UprightJellyDomeBaseMesh",
                vertices = rawV,
                uv = uvs,
                triangles = tris
            };
            _uprightJellyDomeBaseMesh.RecalculateNormals();
            _uprightJellyDomeBaseMesh.RecalculateBounds();
            return _uprightJellyDomeBaseMesh;
        }

        /// <summary>
        /// Instantiates a 3D model group from ProjectJelly_Kit centered inside a new holder GameObject.
        /// Strips 3D floor label meshes (LBL_*) and upgrades materials for URP/Standard rendering.
        /// </summary>
        public static GameObject InstantiateModelGroup(string groupName, Transform parent, bool alignBottomToZero, float uniformScale = 1.0f)
        {
            Transform template = FindGroupTemplate(groupName);
            if (template == null)
                return null;

            var holder = new GameObject(groupName);
            holder.transform.position = Vector3.zero;
            holder.transform.rotation = Quaternion.identity;
            holder.transform.localScale = Vector3.one;

            GameObject instance = Object.Instantiate(template.gameObject, holder.transform, false);
            instance.name = template.name;
            instance.transform.localPosition = Vector3.zero;
            // In Blender, models face -Y (towards the Blender camera), which FBX (-90 deg X) maps to +Z (away from Unity camera).
            // Rotating 180 deg around World Y makes the front face (-Y in Blender) face -Z (directly towards the Unity camera)!
            // Rotate ALL gate groups 180 deg around Y so Left/Right visual holes match Left/Right pickups & hitbox coordinates!
            instance.transform.Rotate(0f, 180f, 0f, Space.World);

            StripFloorLabelsAndSetupRenderers(instance);

            // Compute world bounds while holder is at origin & identity rotation
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds combined = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    combined.Encapsulate(renderers[i].bounds);
                }

                float targetY = alignBottomToZero ? combined.min.y : combined.center.y;
                instance.transform.position -= new Vector3(combined.center.x, targetY, combined.center.z);
            }

            if (Mathf.Abs(uniformScale - 1.0f) > 0.001f)
            {
                holder.transform.localScale = Vector3.one * uniformScale;
            }

            if (parent != null)
            {
                holder.transform.SetParent(parent, false);
            }

            return holder;
        }

        public static string GetPickupGroupName(EndlessPickupType type)
        {
            switch (type)
            {
                case EndlessPickupType.Grow: return "Pickup_Grow";
                case EndlessPickupType.Shrink: return "Pickup_Shrink";
                case EndlessPickupType.Split: return "Pickup_Split";
                case EndlessPickupType.Merge: return "Pickup_Merge";
                case EndlessPickupType.SpeedBoost: return "Pickup_Speed";
                case EndlessPickupType.Shield: return "Pickup_Shield";
                case EndlessPickupType.Magnet: return "Pickup_Magnet";
                case EndlessPickupType.StarScore: return "Pickup_Star";
                case EndlessPickupType.SlowTime: return "Pickup_Slow";
                default: return "Pickup_Grow";
            }
        }

        public static string GetObstacleGroupName(EndlessObstacleType type, float trackZ)
        {
            switch (type)
            {
                case EndlessObstacleType.SmallCenterHole:
                case EndlessObstacleType.LeftOpeningWall:
                case EndlessObstacleType.RightOpeningWall:
                case EndlessObstacleType.SlidingDoorWall:
                case EndlessObstacleType.PincerShutters:
                    return "Gate_Narrow";
                case EndlessObstacleType.VerticalCrusherGate:
                    return "Gate_Piston";
                case EndlessObstacleType.HeavySmashWall:
                    return "Obstacle_GlassWall";
                case EndlessObstacleType.TwinSplitTunnels:
                    return "Tunnel_Twin";
                case EndlessObstacleType.MovingTwinTunnels:
                    return "Tunnel_Moving";
                case EndlessObstacleType.SwingingPendulum:
                    return "Obstacle_Pendulum";
                case EndlessObstacleType.SpinnerBar:
                    return "Obstacle_Spinner";
                case EndlessObstacleType.MultiHoleDecisionWall:
                {
                    int vIdx = Mathf.Abs(Mathf.RoundToInt(trackZ / 12f)) % 3;
                    return vIdx == 0
                        ? "Gate_MultiHole_SizeChoice"
                        : (vIdx == 1 ? "Gate_MultiHole_SplitChoice" : "Gate_MultiHole_RiskReward");
                }
                case EndlessObstacleType.FlexibleSqueezeGate:
                    return "Gate_FlexibleSqueeze";
                case EndlessObstacleType.MassScaleGate:
                    return "Gate_MassScale";
                case EndlessObstacleType.SlidingHoleWall:
                    return "Gate_SlidingHoleWall";
                case EndlessObstacleType.MicroShatterGate:
                    return "Gate_MicroShatter";
                default:
                    return "Gate_Narrow";
            }
        }

        /// <summary>
        /// Populates an obstacle root with the high-detail 3D Blender model and binds moving/breakable parts.
        /// Returns true if the 3D Blender model was found and instantiated.
        /// </summary>
        public static bool PopulateObstacleWithBlenderModel(Transform gateRoot, EndlessGateObstacle obs)
        {
            if (gateRoot == null || obs == null)
                return false;

            // Concept A Signature Object: Sleek Double-Ring Waterpark Arch + 0.90m Frosted Glass Squeeze Slot
            if (obs.obstacleType == EndlessObstacleType.SmallCenterHole)
            {
                BuildWaterparkDoubleRingArch(gateRoot);
                AddGateContactShadow(gateRoot);
                return true;
            }

            // Real Animated Ground-Level Sliding Aperture Gate (opening flush at Y = 0.00m!)
            if (obs.obstacleType == EndlessObstacleType.SlidingHoleWall)
            {
                BuildAnimatedSlidingDoorGate(gateRoot, obs);
                AddGateContactShadow(gateRoot);
                return true;
            }

            // Ground-Flush Multi-Hole Decision Wall (every single tunnel opening starts strictly at Y = 0.00m on the slide!)
            if (obs.obstacleType == EndlessObstacleType.MultiHoleDecisionWall)
            {
                if (obs.multiHoleConfig == null)
                {
                    int vIdx = Mathf.Abs(Mathf.RoundToInt(obs.trackZ / 12f)) % 3;
                    MultiHoleVariantType vType = vIdx == 0
                        ? MultiHoleVariantType.SizeChoice
                        : (vIdx == 1 ? MultiHoleVariantType.SplitChoice : MultiHoleVariantType.RiskRewardChoice);
                    obs.multiHoleConfig = MultiHoleWallConfig.CreatePreset(vType);
                }
                BuildGroundFlushMultiHoleGate(gateRoot, obs.multiHoleConfig);
                AddGateContactShadow(gateRoot);
                return true;
            }

            string grpName;
            if (obs.obstacleType == EndlessObstacleType.MultiHoleDecisionWall && obs.multiHoleConfig != null)
            {
                switch (obs.multiHoleConfig.VariantType)
                {
                    case MultiHoleVariantType.SizeChoice:
                        grpName = "Gate_MultiHole_SizeChoice";
                        break;
                    case MultiHoleVariantType.SplitChoice:
                        grpName = "Gate_MultiHole_SplitChoice";
                        break;
                    default:
                        grpName = "Gate_MultiHole_RiskReward";
                        break;
                }
            }
            else
            {
                grpName = GetObstacleGroupName(obs.obstacleType, obs.trackZ);
            }

            GameObject modelHolder = InstantiateModelGroup(grpName, gateRoot, alignBottomToZero: true);
            if (modelHolder == null)
                return false;

            modelHolder.transform.localPosition = Vector3.zero;
            modelHolder.transform.localRotation = Quaternion.identity;

            if (obs.obstacleType == EndlessObstacleType.MultiHoleDecisionWall && obs.multiHoleConfig == null)
            {
                int vIdx = Mathf.Abs(Mathf.RoundToInt(obs.trackZ / 12f)) % 3;
                MultiHoleVariantType vType = vIdx == 0
                    ? MultiHoleVariantType.SizeChoice
                    : (vIdx == 1 ? MultiHoleVariantType.SplitChoice : MultiHoleVariantType.RiskRewardChoice);
                obs.multiHoleConfig = MultiHoleWallConfig.CreatePreset(vType);
            }

            BindObstacleSubParts(modelHolder.transform, obs);
            AddGateContactShadow(gateRoot);
            return true;
        }

        private static void AddGateContactShadow(Transform gateRoot)
        {
            if (gateRoot == null || gateRoot.Find("GateContactShadowAO") != null)
                return;

            var shadowGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shadowGo.name = "GateContactShadowAO";
            var col = shadowGo.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Object.Destroy(col);
                else Object.DestroyImmediate(col);
            }
            shadowGo.transform.SetParent(gateRoot, false);
            shadowGo.transform.localPosition = new Vector3(0f, 0.014f, 0f);
            shadowGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadowGo.transform.localScale = new Vector3(5.8f, 1.85f, 1f);
            ApplySoftShadowDiscMaterial(shadowGo, new Color(0.10f, 0.14f, 0.24f, 0.46f));
        }

        private static Mesh _cachedOuterArchMesh;
        private static Mesh _cachedInnerArchMesh;



        private static void BuildGroundFlushMultiHoleGate(Transform gateRoot, MultiHoleWallConfig cfg)
        {
            Shader toySh = Resources.Load<Shader>("Shaders/ToyPlastic") ?? Shader.Find("ProjectJelly/ToyPlastic") ?? Shader.Find("Universal Render Pipeline/Lit");
            Material wallMat = toySh != null ? new Material(toySh) { name = "MultiHolePearlWallMat" } : null;
            if (wallMat != null && wallMat.HasProperty("_BaseColor")) wallMat.SetColor("_BaseColor", new Color(0.95f, 0.97f, 1.00f, 1f));
            Material pillarMat = toySh != null ? new Material(toySh) { name = "MultiHoleCobaltPillarMat" } : null;
            if (pillarMat != null && pillarMat.HasProperty("_BaseColor")) pillarMat.SetColor("_BaseColor", new Color(0.18f, 0.34f, 0.72f, 1f));

            const float wallHalfW = 2.75f;
            const float wallH = 2.30f;
            const float wallD = 0.44f;

            // Sort apertures left-to-right by CenterX so solid wall pillars fill every gap cleanly from Y = 0.00m!
            var holes = new List<MultiHoleApertureSpec>(cfg != null && cfg.Apertures != null ? cfg.Apertures : System.Array.Empty<MultiHoleApertureSpec>());
            holes.Sort((a, b) => a.CenterX.CompareTo(b.CenterX));

            // Left & right cobalt end pillars
            CreateSimpleGateBlock(gateRoot, "OuterPillarL", new Vector3(-wallHalfW - 0.16f, wallH * 0.5f, 0f), new Vector3(0.36f, wallH + 0.12f, wallD + 0.10f), pillarMat);
            CreateSimpleGateBlock(gateRoot, "OuterPillarR", new Vector3(+wallHalfW + 0.16f, wallH * 0.5f, 0f), new Vector3(0.36f, wallH + 0.12f, wallD + 0.10f), pillarMat);

            float cursorX = -wallHalfW;
            for (int i = 0; i < holes.Count; i++)
            {
                var h = holes[i];
                float openW = Mathf.Clamp(h.Diameter * 1.08f, 0.86f, 1.48f);
                float openH = Mathf.Clamp(h.Diameter * 1.12f, 0.92f, 1.56f);
                float leftEdge = Mathf.Max(cursorX, h.CenterX - openW * 0.5f);
                float rightEdge = Mathf.Min(wallHalfW, h.CenterX + openW * 0.5f);

                // Solid pillar from cursorX to leftEdge (Y = 0 .. wallH)
                float segW = leftEdge - cursorX;
                if (segW > 0.04f)
                {
                    CreateSimpleGateBlock(gateRoot, $"WallPillar_{i}", new Vector3(cursorX + segW * 0.5f, wallH * 0.5f, 0f), new Vector3(segW, wallH, wallD), wallMat);
                }

                // Top lintel directly above the ground-flush tunnel opening (Y = openH .. wallH)
                float lintelH = Mathf.Max(0.28f, wallH - openH);
                CreateSimpleGateBlock(gateRoot, $"Lintel_{i}", new Vector3((leftEdge + rightEdge) * 0.5f, openH + lintelH * 0.5f, 0f), new Vector3(rightEdge - leftEdge + 0.04f, lintelH, wallD), wallMat);

                // Glowing colored frame collar around Left, Right & Top of opening — bottom is 100% OPEN at Y = 0.00m!
                Material rimMat = toySh != null ? new Material(toySh) { name = $"HoleRimMat_{i}" } : null;
                if (rimMat != null)
                {
                    Color rc = h.IsHighRiskBonus ? new Color(1.00f, 0.80f, 0.14f, 1f) : (h.RequiresSplitState ? new Color(0.68f, 0.30f, 0.98f, 1f) : new Color(0.16f, 0.88f, 1.00f, 1f));
                    if (rimMat.HasProperty("_BaseColor")) rimMat.SetColor("_BaseColor", rc);
                    if (rimMat.HasProperty("_Smoothness")) rimMat.SetFloat("_Smoothness", 0.72f);
                }
                CreateSimpleGateBlock(gateRoot, $"RimL_{i}", new Vector3(leftEdge + 0.05f, openH * 0.5f, 0f), new Vector3(0.11f, openH, wallD + 0.08f), rimMat);
                CreateSimpleGateBlock(gateRoot, $"RimR_{i}", new Vector3(rightEdge - 0.05f, openH * 0.5f, 0f), new Vector3(0.11f, openH, wallD + 0.08f), rimMat);
                CreateSimpleGateBlock(gateRoot, $"RimTop_{i}", new Vector3((leftEdge + rightEdge) * 0.5f, openH + 0.05f, 0f), new Vector3(rightEdge - leftEdge + 0.08f, 0.12f, wallD + 0.10f), rimMat);

                cursorX = rightEdge;
            }

            // Rightmost solid pillar from last hole to +wallHalfW
            float tailW = wallHalfW - cursorX;
            if (tailW > 0.04f)
            {
                CreateSimpleGateBlock(gateRoot, "WallPillar_End", new Vector3(cursorX + tailW * 0.5f, wallH * 0.5f, 0f), new Vector3(tailW, wallH, wallD), wallMat);
            }
        }

        private static void CreateSimpleGateBlock(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            JellySculptedMeshFactory.ApplyMesh(go, JellySculptedMeshFactory.GetRoundedBoxMesh());
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Object.Destroy(col);
                else Object.DestroyImmediate(col);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void BuildAnimatedSlidingDoorGate(Transform gateRoot, EndlessGateObstacle obs)
        {
            Shader toySh = Resources.Load<Shader>("Shaders/ToyPlastic") ?? Shader.Find("ProjectJelly/ToyPlastic") ?? Shader.Find("Universal Render Pipeline/Lit");
            Material wallMat = toySh != null ? new Material(toySh) { name = "SlidingDoorPearlMat" } : null;
            if (wallMat != null && wallMat.HasProperty("_BaseColor")) wallMat.SetColor("_BaseColor", new Color(0.95f, 0.97f, 1.00f, 1f));
            Material accentMat = toySh != null ? new Material(toySh) { name = "SlidingDoorCobaltMat" } : null;
            if (accentMat != null && accentMat.HasProperty("_BaseColor")) accentMat.SetColor("_BaseColor", new Color(0.18f, 0.34f, 0.72f, 1f));
            Material railMat = toySh != null ? new Material(toySh) { name = "SlidingDoorGoldMat" } : null;
            if (railMat != null && railMat.HasProperty("_BaseColor")) railMat.SetColor("_BaseColor", new Color(1.00f, 0.80f, 0.16f, 1f));

            // Sculpted Rounded Capsule Side Columns + Beveled Overhead Arch Beam!
            for (int s = -1; s <= 1; s += 2)
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                post.name = s < 0 ? "SlideGatePostL" : "SlideGatePostR";
                if (post.GetComponent<Collider>() != null) { if (Application.isPlaying) Object.Destroy(post.GetComponent<Collider>()); else Object.DestroyImmediate(post.GetComponent<Collider>()); }
                post.transform.SetParent(gateRoot, false);
                post.transform.localPosition = new Vector3(s * 2.86f, 1.16f, 0f);
                post.transform.localScale = new Vector3(0.54f, 1.24f, 0.54f);
                if (accentMat != null) post.GetComponent<MeshRenderer>().sharedMaterial = accentMat;
            }

            var topBeam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            topBeam.name = "SlideTrackTopBeam";
            if (topBeam.GetComponent<Collider>() != null) { if (Application.isPlaying) Object.Destroy(topBeam.GetComponent<Collider>()); else Object.DestroyImmediate(topBeam.GetComponent<Collider>()); }
            JellySculptedMeshFactory.ApplyMesh(topBeam, JellySculptedMeshFactory.GetRoundedBoxMesh());
            topBeam.transform.SetParent(gateRoot, false);
            topBeam.transform.localPosition = new Vector3(0f, 2.26f, 0f);
            topBeam.transform.localScale = new Vector3(6.0f, 0.44f, 0.56f);
            if (accentMat != null) topBeam.GetComponent<MeshRenderer>().sharedMaterial = accentMat;

            // Beveled Glossy Sliding Leaves (ground-level y=0..2.05m)
            var leftLeaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leftLeaf.name = "SlidingDoorLeftLeaf";
            if (leftLeaf.GetComponent<Collider>() != null) { if (Application.isPlaying) Object.Destroy(leftLeaf.GetComponent<Collider>()); else Object.DestroyImmediate(leftLeaf.GetComponent<Collider>()); }
            JellySculptedMeshFactory.ApplyMesh(leftLeaf, JellySculptedMeshFactory.GetRoundedBoxMesh());
            leftLeaf.transform.SetParent(gateRoot, false);
            leftLeaf.transform.localPosition = new Vector3(-1.8f, 1.02f, 0f);
            leftLeaf.transform.localScale = new Vector3(2.0f, 2.04f, 0.44f);
            if (wallMat != null) leftLeaf.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

            var rightLeaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rightLeaf.name = "SlidingDoorRightLeaf";
            if (rightLeaf.GetComponent<Collider>() != null) { if (Application.isPlaying) Object.Destroy(rightLeaf.GetComponent<Collider>()); else Object.DestroyImmediate(rightLeaf.GetComponent<Collider>()); }
            JellySculptedMeshFactory.ApplyMesh(rightLeaf, JellySculptedMeshFactory.GetRoundedBoxMesh());
            rightLeaf.transform.SetParent(gateRoot, false);
            rightLeaf.transform.localPosition = new Vector3(+1.8f, 1.02f, 0f);
            rightLeaf.transform.localScale = new Vector3(2.0f, 2.04f, 0.44f);
            if (wallMat != null) rightLeaf.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

            // Rounded Gold Bumper Rollers on each inner sliding edge
            for (int i = 0; i < 2; i++)
            {
                var leaf = i == 0 ? leftLeaf.transform : rightLeaf.transform;
                var trim = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                trim.name = "GoldEdgeTrim";
                if (trim.GetComponent<Collider>() != null) { if (Application.isPlaying) Object.Destroy(trim.GetComponent<Collider>()); else Object.DestroyImmediate(trim.GetComponent<Collider>()); }
                trim.transform.SetParent(leaf, false);
                trim.transform.localPosition = new Vector3(i == 0 ? 0.48f : -0.48f, 0f, 0f);
                trim.transform.localScale = new Vector3(0.09f, 0.50f, 1.12f);
                if (railMat != null) trim.GetComponent<MeshRenderer>().sharedMaterial = railMat;
            }

            obs.movingPartA = leftLeaf.transform;
            obs.movingPartB = rightLeaf.transform;
        }

        private static void BuildWaterparkDoubleRingArch(Transform gateRoot)
        {
            // High-contrast Pearl-White & Deep-Cobalt Arch + Frosted Sapphire Glass Side Baffles
            // framing the EXACT 0.90m center vertical squeeze slot (eliminates the 2.28m invisible wall bug!)
            if (_cachedOuterArchMesh == null)
                _cachedOuterArchMesh = CreateSmoothTorusMesh(2.02f, 0.42f, 48, 22);
            if (_cachedInnerArchMesh == null)
                _cachedInnerArchMesh = CreateSmoothTorusMesh(1.42f, 0.24f, 48, 20);

            Shader toySh = Resources.Load<Shader>("Shaders/ToyPlastic") ?? Shader.Find("ProjectJelly/ToyPlastic") ?? Shader.Find("Universal Render Pipeline/Lit");
            Shader glassSh = Resources.Load<Shader>("Shaders/GlassPickupOrb") ?? Shader.Find("ProjectJelly/GlassPickupOrb") ?? toySh;

            var archHolder = new GameObject("WaterparkDoubleRingArch").transform;
            archHolder.SetParent(gateRoot, false);
            archHolder.localPosition = new Vector3(0f, 1.34f, 0f);
            archHolder.localRotation = Quaternion.identity;

            // Outer Crisp Pearl-White Ring (maximum contrast against Coral Jelly & Turquoise Slide)
            var outerGo = new GameObject("OuterPearlArch");
            outerGo.transform.SetParent(archHolder, false);
            outerGo.AddComponent<MeshFilter>().sharedMesh = _cachedOuterArchMesh;
            var outerMr = outerGo.AddComponent<MeshRenderer>();
            if (toySh != null)
            {
                var mat = new Material(toySh) { name = "ArchOuterPearlMat" };
                Color c = new Color(0.95f, 0.97f, 1.00f, 1f);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.68f);
                if (mat.HasProperty("_RimIntensity")) mat.SetFloat("_RimIntensity", 0.42f);
                outerMr.sharedMaterial = mat;
            }

            // Inner Deep Cobalt-Indigo Ring
            var innerGo = new GameObject("InnerCobaltArch");
            innerGo.transform.SetParent(archHolder, false);
            innerGo.AddComponent<MeshFilter>().sharedMesh = _cachedInnerArchMesh;
            var innerMr = innerGo.AddComponent<MeshRenderer>();
            if (toySh != null)
            {
                var mat = new Material(toySh) { name = "ArchInnerCobaltMat" };
                Color c = new Color(0.16f, 0.28f, 0.62f, 1f);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.62f);
                if (mat.HasProperty("_RimIntensity")) mat.SetFloat("_RimIntensity", 0.48f);
                innerMr.sharedMaterial = mat;
            }

            // Frosted Sapphire Baffle Panels on Left & Right, leaving exact 0.90m (x = -0.45 .. +0.45) Vertical Squeeze Slot!
            Material baffleMat = glassSh != null ? new Material(glassSh) { name = "SqueezeSlotBaffleMat" } : null;
            if (baffleMat != null)
            {
                if (baffleMat.HasProperty("_BaseColor")) baffleMat.SetColor("_BaseColor", new Color(0.14f, 0.42f, 0.82f, 0.76f));
                if (baffleMat.HasProperty("_RimColor")) baffleMat.SetColor("_RimColor", new Color(0.55f, 0.94f, 1.00f, 1f));
            }
            Material railMat = toySh != null ? new Material(toySh) { name = "SqueezeSlotGoldRailMat" } : null;
            if (railMat != null && railMat.HasProperty("_BaseColor"))
                railMat.SetColor("_BaseColor", new Color(1.00f, 0.84f, 0.20f, 1f));

            for (int side = -1; side <= 1; side += 2)
            {
                var baffle = GameObject.CreatePrimitive(PrimitiveType.Cube);
                baffle.name = side < 0 ? "LeftFrostedBaffle" : "RightFrostedBaffle";
                var bc = baffle.GetComponent<Collider>();
                if (bc != null) { if (Application.isPlaying) Object.Destroy(bc); else Object.DestroyImmediate(bc); }
                baffle.transform.SetParent(gateRoot, false);
                baffle.transform.localPosition = new Vector3(side * 0.96f, 1.12f, 0f);
                baffle.transform.localScale = new Vector3(0.96f, 2.05f, 0.22f);
                if (baffleMat != null) baffle.GetComponent<MeshRenderer>().sharedMaterial = baffleMat;

                // Glowing vertical squeeze guide rail at exact ±0.45m hitbox boundary
                var rail = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                rail.name = side < 0 ? "LeftSqueezeRail" : "RightSqueezeRail";
                var rc = rail.GetComponent<Collider>();
                if (rc != null) { if (Application.isPlaying) Object.Destroy(rc); else Object.DestroyImmediate(rc); }
                rail.transform.SetParent(gateRoot, false);
                rail.transform.localPosition = new Vector3(side * 0.46f, 1.12f, 0f);
                rail.transform.localScale = new Vector3(0.12f, 1.06f, 0.12f);
                if (railMat != null) rail.GetComponent<MeshRenderer>().sharedMaterial = railMat;

                // Top upward chevron bar hinting "Swipe UP to Stretch Tall & Thin!"
                var chev = GameObject.CreatePrimitive(PrimitiveType.Cube);
                chev.name = side < 0 ? "UpChevronL" : "UpChevronR";
                var cc = chev.GetComponent<Collider>();
                if (cc != null) { if (Application.isPlaying) Object.Destroy(cc); else Object.DestroyImmediate(cc); }
                chev.transform.SetParent(gateRoot, false);
                chev.transform.localPosition = new Vector3(side * 0.16f, 2.28f, -0.14f);
                chev.transform.localRotation = Quaternion.Euler(0f, 0f, side * -36f);
                chev.transform.localScale = new Vector3(0.42f, 0.11f, 0.12f);
                if (railMat != null) chev.GetComponent<MeshRenderer>().sharedMaterial = railMat;
            }
        }

        private static Mesh CreateSmoothTorusMesh(float majorRadius, float minorRadius, int majorSegs, int minorSegs)
        {
            int vertCount = (majorSegs + 1) * (minorSegs + 1);
            var verts = new Vector3[vertCount];
            var norms = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var tris = new int[majorSegs * minorSegs * 6];

            int idx = 0;
            for (int i = 0; i <= majorSegs; i++)
            {
                float u = i / (float)majorSegs;
                float theta = u * Mathf.PI * 2f;
                float cosT = Mathf.Cos(theta);
                float sinT = Mathf.Sin(theta);
                // Upright ring in XY plane (open along Z axis)
                Vector3 ringCenter = new Vector3(cosT * majorRadius, sinT * majorRadius, 0f);

                for (int j = 0; j <= minorSegs; j++)
                {
                    float v = j / (float)minorSegs;
                    float phi = v * Mathf.PI * 2f;
                    float cosP = Mathf.Cos(phi);
                    float sinP = Mathf.Sin(phi);

                    Vector3 normal = new Vector3(cosT * cosP, sinT * cosP, sinP);
                    verts[idx] = ringCenter + normal * minorRadius;
                    norms[idx] = normal.normalized;
                    uvs[idx] = new Vector2(u, v);
                    idx++;
                }
            }

            int t = 0;
            int ringStride = minorSegs + 1;
            for (int i = 0; i < majorSegs; i++)
            {
                for (int j = 0; j < minorSegs; j++)
                {
                    int a = i * ringStride + j;
                    int b = (i + 1) * ringStride + j;
                    int c = (i + 1) * ringStride + (j + 1);
                    int d = i * ringStride + (j + 1);

                    // Outward-facing CW winding so the coral & sunny-gold arch rings catch full golden-hour light!
                    tris[t++] = a; tris[t++] = b; tris[t++] = d;
                    tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
            }

            var mesh = new Mesh { name = $"SmoothTorus_{majorRadius:F2}" };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void BindObstacleSubParts(Transform modelRoot, EndlessGateObstacle obs)
        {
            Transform[] children = modelRoot.GetComponentsInChildren<Transform>(true);

            switch (obs.obstacleType)
            {
                case EndlessObstacleType.VerticalCrusherGate:
                {
                    for (int i = 0; i < children.Length; i++)
                    {
                        if (children[i].name.StartsWith("Piston_CrusherBar"))
                        {
                            obs.movingPartA = children[i];
                            break;
                        }
                    }
                    break;
                }

                case EndlessObstacleType.HeavySmashWall:
                {
                    var smashGroup = new GameObject("BreakableVoronoiCluster").transform;
                    smashGroup.SetParent(modelRoot, false);
                    smashGroup.localPosition = Vector3.zero;
                    smashGroup.localRotation = Quaternion.identity;
                    smashGroup.localScale = Vector3.one;

                    for (int i = 0; i < children.Length; i++)
                    {
                        Transform ch = children[i];
                        if (ch != null && (ch.name.StartsWith("Glass_VoronoiBlock") || ch.name.StartsWith("Glass_CrackCore")))
                        {
                            ch.SetParent(smashGroup, true);
                        }
                    }
                    obs.breakableCenterPiece = smashGroup;
                    break;
                }

                case EndlessObstacleType.MovingTwinTunnels:
                {
                    obs.movingPartA = modelRoot;
                    break;
                }

                case EndlessObstacleType.SwingingPendulum:
                {
                    var pendPivot = new GameObject("PendulumSwingPivot").transform;
                    pendPivot.SetParent(modelRoot, false);
                    pendPivot.localPosition = new Vector3(0f, 3.13f, 0f);
                    pendPivot.localRotation = Quaternion.identity;

                    for (int i = 0; i < children.Length; i++)
                    {
                        Transform ch = children[i];
                        if (ch == null) continue;
                        if (ch.name.StartsWith("Pend_Ghost1") || ch.name.StartsWith("Pend_Ghost2"))
                        {
                            ch.gameObject.SetActive(false);
                        }
                        else if (ch.name.StartsWith("Pend_MainGold"))
                        {
                            ch.SetParent(pendPivot, true);
                        }
                    }
                    // Compensate the -26 deg static Blender rest tilt so 0 deg is straight down
                    pendPivot.localRotation = Quaternion.Euler(0f, 0f, -26f);
                    obs.movingPartA = pendPivot;
                    break;
                }

                case EndlessObstacleType.SpinnerBar:
                {
                    var rotorGroup = new GameObject("SpinnerRotorGroup").transform;
                    rotorGroup.SetParent(modelRoot, true);
                    rotorGroup.localPosition = new Vector3(0f, 1.50f, 0f);
                    rotorGroup.localRotation = Quaternion.identity;

                    for (int i = 0; i < children.Length; i++)
                    {
                        Transform ch = children[i];
                        if (ch != null && (ch.name.StartsWith("Spin_HorizArms") || ch.name.StartsWith("Spin_EndCap") || ch.name.StartsWith("Spin_CenterHub")))
                        {
                            ch.SetParent(rotorGroup, true);
                        }
                    }
                    obs.movingPartA = rotorGroup;
                    break;
                }

                case EndlessObstacleType.SlidingHoleWall:
                {
                    for (int i = 0; i < children.Length; i++)
                    {
                        if (children[i].name.StartsWith("SlideHole_Cut_Collar"))
                        {
                            obs.movingPartA = children[i];
                            break;
                        }
                    }
                    break;
                }
            }
        }

        private static void StripFloorLabelsAndSetupRenderers(GameObject instance)
        {
            Transform[] all = instance.GetComponentsInChildren<Transform>(true);
            var toDestroy = new List<GameObject>();
            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                if (t == null) continue;
                string tn = t.name;
                // Strip 3D floor text labels, Blender studio dark-interior plug cylinders, AND floating white highlight/spark capsules!
                if (tn.StartsWith("LBL_") ||
                    tn.StartsWith("Narrow_HoleDark") ||
                    tn.Contains("_DarkBack_") ||
                    tn.Contains("Pedestal") ||
                    tn.EndsWith("_Highlight") ||
                    tn.Contains("_Spark"))
                {
                    toDestroy.Add(t.gameObject);
                }
            }

            for (int i = 0; i < toDestroy.Count; i++)
            {
                if (Application.isPlaying)
                    Object.Destroy(toDestroy[i]);
                else
                    Object.DestroyImmediate(toDestroy[i]);
            }

            // Place 3D "+" and "-" emblems INSIDE the exact geometric center of the translucent Pickup_Grow and Pickup_Shrink spheres!
            Transform[] remaining = instance.GetComponentsInChildren<Transform>(true);
            Renderer sphereBodyRenderer = null;
            for (int i = 0; i < remaining.Length; i++)
            {
                Transform t = remaining[i];
                if (t == null) continue;
                string n = t.name;
                // Replace FBX HoleCollarSleeve with a clean smooth inner tube (r = 0.535m, 4.5cm inside pink wall -> zero Z-fighting!)
                if (n.IndexOf("HoleCollarSleeve", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    ReplaceCollarSleeveWithCleanTube(instance.transform, t);
                    continue;
                }
                if (n.StartsWith("Grow_Body") || n.StartsWith("Shrink_Body"))
                {
                    var bodyRenderer = t.GetComponent<Renderer>();
                    if (bodyRenderer != null)
                    {
                        // Real sun shadow only (removes inconsistent double-shadow quad offset!)
                        bodyRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                        bodyRenderer.receiveShadows = false;
                        sphereBodyRenderer = bodyRenderer;
                    }
                }
            }

            if (sphereBodyRenderer != null)
            {
                Vector3 sphereWorldCenter = sphereBodyRenderer.bounds.center;
                for (int i = 0; i < remaining.Length; i++)
                {
                    Transform t = remaining[i];
                    if (t == null) continue;
                    string n = t.name;
                    if (n.StartsWith("Grow_BarH") || n.StartsWith("Grow_BarV") || n.StartsWith("Shrink_BarH") ||
                        n.StartsWith("Grow_Plus") || n.StartsWith("Shrink_Minus"))
                    {
                        t.localScale = new Vector3(0.78f, 0.78f, 0.78f);
                        var emblemRenderer = t.GetComponent<Renderer>();
                        if (emblemRenderer != null)
                        {
                            t.position += (sphereWorldCenter - emblemRenderer.bounds.center);
                        }
                        else
                        {
                            t.position = sphereWorldCenter;
                        }
                    }
                }
            }

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null)
                    continue;

                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material upgraded = UpgradeBlenderMaterial(mats[m], r.gameObject.name);
                    if (upgraded != null && upgraded != mats[m])
                    {
                        mats[m] = upgraded;
                        changed = true;
                    }
                }
                if (changed)
                {
                    r.sharedMaterials = mats;
                }
            }
        }

        private static Mesh _cachedCleanTunnelTubeMesh;

        private static void ReplaceCollarSleeveWithCleanTube(Transform root, Transform oldSleeve)
        {
            var oldMr = oldSleeve.GetComponent<MeshRenderer>();
            if (oldMr == null) return;

            Bounds b = oldMr.bounds;
            float outerHalfW = b.size.x * 0.5f;
            float holeR = Mathf.Max(0.25f, outerHalfW - 0.14f);
            float innerR = Mathf.Max(0.22f, holeR - 0.045f);
            float depth = Mathf.Max(0.40f, b.size.z * 0.98f);
            Vector3 center = new Vector3(b.center.x, b.min.y + holeR - 0.04f, b.center.z);

            // Name includes "HoleCollar" so UpgradeBlenderMaterial automatically assigns SunnyGold Toy-Box material
            var tubeGo = new GameObject("Narrow_HoleCollarTube");
            tubeGo.transform.SetParent(root, true);
            tubeGo.transform.position = center;
            tubeGo.transform.rotation = root.rotation;
            tubeGo.transform.localScale = new Vector3(innerR, innerR, depth);

            var mf = tubeGo.AddComponent<MeshFilter>();
            mf.sharedMesh = GetOrCreateInnerTunnelTubeMesh();
            var mr = tubeGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = oldMr.sharedMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;

            oldSleeve.gameObject.SetActive(false);
        }

        private static Mesh GetOrCreateInnerTunnelTubeMesh()
        {
            if (_cachedCleanTunnelTubeMesh != null)
                return _cachedCleanTunnelTubeMesh;

            const int segs = 36;
            var verts = new Vector3[(segs + 1) * 2];
            var norms = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[(segs + 1) * 2];
            var tris = new int[segs * 6];

            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float a = u * Mathf.PI * 2f;
                float x = Mathf.Cos(a);
                float y = Mathf.Sin(a);
                Vector3 inwardNormal = new Vector3(-x, -y, 0f);

                int v0 = i * 2;
                int v1 = v0 + 1;
                verts[v0] = new Vector3(x, y, -0.5f);
                verts[v1] = new Vector3(x, y, +0.5f);
                norms[v0] = inwardNormal;
                norms[v1] = inwardNormal;
                uvs[v0] = new Vector2(u, 0f);
                uvs[v1] = new Vector2(u, 1f);

                if (i < segs)
                {
                    int t = i * 6;
                    // Unity left-handed CW winding facing inward: cross(v1-v0, v0+2-v0) = (-x, -y, 0)
                    tris[t + 0] = v0;
                    tris[t + 1] = v1;
                    tris[t + 2] = v0 + 2;

                    tris[t + 3] = v1;
                    tris[t + 4] = v1 + 2;
                    tris[t + 5] = v0 + 2;
                }
            }

            _cachedCleanTunnelTubeMesh = new Mesh { name = "CleanInnerTunnelTubeMesh" };
            _cachedCleanTunnelTubeMesh.vertices = verts;
            _cachedCleanTunnelTubeMesh.normals = norms;
            _cachedCleanTunnelTubeMesh.uv = uvs;
            _cachedCleanTunnelTubeMesh.triangles = tris;
            _cachedCleanTunnelTubeMesh.RecalculateBounds();
            return _cachedCleanTunnelTubeMesh;
        }

        private static Material UpgradeBlenderMaterial(Material srcMat, string objectName)
        {
            string matName = srcMat != null ? srcMat.name : objectName;
            string cacheKey = matName + "_" + objectName;
            if (MaterialCache.TryGetValue(cacheKey, out Material cached) && cached != null)
                return cached;

            Shader toyPlasticSh = Resources.Load<Shader>("Shaders/ToyPlastic") ?? Shader.Find("ProjectJelly/ToyPlastic");
            Shader shader = toyPlasticSh ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null)
                return srcMat;

            var m = new Material(shader) { name = matName + "_ToyPlastic" };

            // Check if this is a yellow/black diagonal hazard striped part
            if (matName.IndexOf("Hazard", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                objectName.IndexOf("Hazard", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                objectName.IndexOf("CrusherBar", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                Texture2D hzTex = GetOrCreateHazardTexture();
                m.color = Color.white;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", hzTex);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", hzTex);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.72f);
                MaterialCache[cacheKey] = m;
                return m;
            }

            // Resolve color: FBX exporter writes grey/white (0.8, 0.8, 0.8) for Blender procedural node materials (mat_jelly),
            // so always prioritize explicit semantic color mapping or saturated imported colors!
            Color baseCol = ResolveBlenderMaterialColor(srcMat, matName, objectName);

            string combinedLower = (matName + " " + objectName).ToLowerInvariant();
            bool isToyGatePart = combinedLower.Contains("sunnygold") ||
                                 combinedLower.Contains("topheadergold") ||
                                 combinedLower.Contains("holecollar") ||
                                 combinedLower.Contains("wallcoral") ||
                                 combinedLower.Contains("pillarcoral") ||
                                 combinedLower.Contains("narrow_") ||
                                 combinedLower.Contains("gate") ||
                                 combinedLower.Contains("tunnel") ||
                                 combinedLower.Contains("piston") ||
                                 combinedLower.Contains("wall") ||
                                 combinedLower.Contains("pillar") ||
                                 combinedLower.Contains("buttress") ||
                                 combinedLower.Contains("multihole") ||
                                 combinedLower.Contains("squeeze") ||
                                 combinedLower.Contains("scale");

            m.color = baseCol;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", isToyGatePart ? 0.44f : 0.62f);
            if (m.HasProperty("_Metallic"))
            {
                bool isMetal = !isToyGatePart &&
                               (matName.IndexOf("Gold", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                matName.IndexOf("Silver", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                matName.IndexOf("Metal", System.StringComparison.OrdinalIgnoreCase) >= 0);
                m.SetFloat("_Metallic", isMetal ? 0.25f : 0.0f);
            }
            bool isTranslucentPickupSphere = combinedLower.Contains("grow_body") ||
                                             combinedLower.Contains("grow_glass") ||
                                             combinedLower.Contains("shrink_body") ||
                                             combinedLower.Contains("shrink_glass") ||
                                             combinedLower.Contains("slow_glass");

            if (isTranslucentPickupSphere)
            {
                Shader glassSh = Resources.Load<Shader>("Shaders/GlassPickupOrb") ?? Shader.Find("ProjectJelly/GlassPickupOrb");
                if (glassSh != null)
                {
                    m.shader = glassSh;
                    Color shellTint = new Color(baseCol.r, baseCol.g, baseCol.b, 0.78f);
                    Color rimTint = Color.Lerp(baseCol, Color.white, 0.45f);
                    rimTint.a = 0.98f;
                    m.SetColor("_BaseColor", shellTint);
                    m.SetColor("_RimColor", rimTint);
                    m.SetFloat("_RimPower", 2.1f);
                    m.SetFloat("_SpecPower", 160f);
                }
                else
                {
                    baseCol.a = 0.34f;
                    ConfigureTransparentURPMaterial(m, baseCol, null);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.96f);
                }
            }

            bool isPureWhiteEmblem = combinedLower.Contains("barh") ||
                                     combinedLower.Contains("barv") ||
                                     combinedLower.Contains("whiteicon") ||
                                     combinedLower.Contains("highlight") ||
                                     combinedLower.Contains("splittext") ||
                                     combinedLower.Contains("split_text") ||
                                     combinedLower.Contains("plus") ||
                                     combinedLower.Contains("minus") ||
                                     combinedLower.Contains("divide") ||
                                     combinedLower.Contains("heart") ||
                                     combinedLower.Contains("glint");

            bool isArrowEmblem = combinedLower.Contains("downarrow") ||
                                 combinedLower.Contains("arrowl") ||
                                 combinedLower.Contains("arrowr") ||
                                 combinedLower.Contains("pistonarrow") ||
                                 combinedLower.Contains("tunnelarrow");

            bool isEmissive = isPureWhiteEmblem ||
                              isArrowEmblem ||
                              combinedLower.Contains("neon") ||
                              combinedLower.Contains("glow") ||
                              combinedLower.Contains("rim") ||
                              combinedLower.Contains("white") ||
                              combinedLower.Contains("crack") ||
                              combinedLower.Contains("chevron") ||
                              combinedLower.Contains("grow") ||
                              combinedLower.Contains("shrink") ||
                              combinedLower.Contains("star");

            if (isPureWhiteEmblem)
            {
                Shader litSh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (litSh != null) m.shader = litSh;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
                m.renderQueue = 3005; // Render after outer GlassPickupOrb (3000) while respecting ZTest so '+'/'-' stay pure white!
            }

            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                float emMult = isPureWhiteEmblem ? 0.95f : (isToyGatePart ? 0.10f : (isTranslucentPickupSphere ? 0.06f : (isEmissive ? 0.16f : 0.02f)));
                m.SetColor("_EmissionColor", new Color(baseCol.r, baseCol.g, baseCol.b, 1f) * emMult);
            }

            MaterialCache[cacheKey] = m;
            return m;
        }

        private static Color ResolveBlenderMaterialColor(Material srcMat, string matName, string objName)
        {
            string s = (matName + " " + objName).ToLowerInvariant();

            // 1. Explicit high-contrast pure white emblems (+, -, ÷2, ♥, highlights, silver magnet tips)
            if (s.Contains("barh") || s.Contains("barv") || s.Contains("whiteicon") ||
                s.Contains("highlight") || s.Contains("splittext") || s.Contains("split_text") ||
                s.Contains("plus") || s.Contains("minus") || s.Contains("divide") ||
                s.Contains("heart") || s.Contains("glint") ||
                s.Contains("silver") || s.Contains("magnet_tip"))
            {
                return new Color(0.98f, 0.99f, 1.00f);
            }

            // 2. Aura particles around Grow (+) and Shrink (-) orbs match their orb color
            if (s.Contains("grow_spark") || s.Contains("grow_particle"))
                return new Color(0.28f, 0.96f, 0.52f);
            if (s.Contains("shrink_spark") || s.Contains("shrink_particle"))
                return new Color(1.00f, 0.36f, 0.48f);

            // 3. Unified Toy-Box Waterpark Palette for ALL Gates, Tunnels, Pistons, Multi-Hole & Squeeze Obstacles
            if (s.Contains("rivet") || s.Contains("sunnygold") || s.Contains("topheadergold") ||
                s.Contains("holecollar") || s.Contains("narrowcollar") || s.Contains("pedestalrim") ||
                s.Contains("buttressrib") || s.Contains("buttressneon") || s.Contains("trimmag") ||
                s.Contains("arch") || s.Contains("ring") || s.Contains("frame"))
                return new Color(1.00f, 0.79f, 0.16f); // Sunny Yellow-Gold headers & collars

            if (s.Contains("pedestal") || s.Contains("panelseam") || s.Contains("darktrim") || s.Contains("buttressfoot"))
                return new Color(0.12f, 0.22f, 0.46f); // Deep Royal Navy trim for crisp grounding

            if (s.Contains("narrow_buttress") || s.Contains("buttressindigo") || s.Contains("pillarcoral") ||
                s.Contains("pillar") || s.Contains("buttress") || s.Contains("post"))
                return new Color(0.20f, 0.34f, 0.68f); // High-contrast Cobalt-Indigo structural pillars

            if (s.Contains("narrow_wall") || s.Contains("narrowwall") || s.Contains("wallcoral") ||
                s.Contains("wallindigo") || s.Contains("tunnel") || s.Contains("piston") ||
                s.Contains("multihole") || s.Contains("squeeze") || s.Contains("sliding") ||
                s.Contains("scale") || s.Contains("gate"))
                return new Color(0.94f, 0.96f, 1.00f); // Crisp Pearl-White gate body so Coral Jelly pops 100%!

            // 4. Moving mechanical hazards (Pendulum, Spinner, Spikes): High-contrast Dark Navy + Warm Orange
            if (s.Contains("pendulum") || s.Contains("spinner") || s.Contains("hammer") || s.Contains("arm"))
                return new Color(0.18f, 0.20f, 0.30f); // Deep Toy Charcoal-Navy
            if (s.Contains("spike") || s.Contains("hazard") || s.Contains("crusher"))
                return new Color(1.00f, 0.62f, 0.11f); // High-Visibility Toy Warning Orange

            // 5. Explicit Pickup & Breakable colors (deep jewel saturation like Concept A's emerald & ruby glass marbles!)
            if (s.Contains("grow") || s.Contains("green") || s.Contains("jump"))
                return new Color(0.03f, 0.58f, 0.20f); // Rich Deep Emerald Green (+)
            if (s.Contains("shrink") || s.Contains("red") || s.Contains("magnet"))
                return new Color(0.78f, 0.08f, 0.15f); // Rich Deep Ruby Red (-) / Magnet
            if (s.Contains("merge") || s.Contains("chevron") || s.Contains("star") ||
                s.Contains("gold") || s.Contains("yellow") || s.Contains("sand") ||
                s.Contains("sticky") || s.Contains("honey") ||
                s.Contains("downarrow") || s.Contains("arrowl") || s.Contains("arrowr") ||
                s.Contains("pistonarrow") || s.Contains("tunnelarrow") ||
                s.Contains("keystone"))
                return new Color(1.00f, 0.78f, 0.14f); // Vibrant Golden Yellow
            if (s.Contains("speed") || s.Contains("cyan") || s.Contains("ice") ||
                s.Contains("glass") || s.Contains("voronoi") || s.Contains("crack") ||
                s.Contains("island") || s.Contains("barrier"))
                return new Color(0.17f, 0.86f, 0.98f); // Bright Ice Turquoise (Breakable Glass)
            if (s.Contains("split") || s.Contains("diamond") || s.Contains("crystal") ||
                s.Contains("shield"))
                return new Color(0.68f, 0.30f, 0.96f); // Toy Berry Violet
            if (s.Contains("pink") || s.Contains("leaf") || s.Contains("canopy"))
                return new Color(1.00f, 0.48f, 0.72f); // Toy Pink Canopy
            if (s.Contains("magenta") || s.Contains("rib") || s.Contains("swirl") || s.Contains("neon"))
                return new Color(1.00f, 0.79f, 0.16f); // Replace legacy neon magenta with Sunny Gold
            if (s.Contains("dark") || s.Contains("barrel") || s.Contains("recess") || s.Contains("disc"))
                return new Color(0.16f, 0.19f, 0.28f); // Soft Toy Navy Recess

            // 6. Fallback to Toy-Box warm coral instead of legacy dark neon purple
            return new Color(0.96f, 0.42f, 0.48f);
        }

        private static Texture2D GetOrCreateHazardTexture()
        {
            if (_hazardStripeTexture != null)
                return _hazardStripeTexture;

            const int size = 128;
            _hazardStripeTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ProceduralHazardStripes",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            // High-contrast Amber-Gold & Deep Slate-Navy hazard stripes for instant 0.2s obstacle readability!
            Color32 yellow = new Color32(255, 204, 32, 255);
            Color32 dark = new Color32(26, 36, 62, 255);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int stripe = ((x + y) / 16) % 2;
                    pixels[y * size + x] = stripe == 0 ? yellow : dark;
                }
            }

            _hazardStripeTexture.SetPixels32(pixels);
            _hazardStripeTexture.Apply();
            return _hazardStripeTexture;
        }

        private static void ConfigureTransparentURPMaterial(Material mat, Color color, Texture2D mainTex)
        {
            if (mat == null) return;
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mainTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", mainTex);
            }
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        private static Texture2D GetOrCreateSoftRadialDiscTexture()
        {
            if (_softRadialDiscTexture != null)
                return _softRadialDiscTexture;

            const int size = 64;
            _softRadialDiscTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "SoftRadialDiscTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    // Smooth ambient-occlusion contact shadow blob (no concentric double rings)
                    float falloff = Mathf.Clamp01(1f - r);
                    float a = Mathf.Pow(falloff, 2.2f) * 0.58f;
                    byte alpha = (byte)Mathf.RoundToInt(a * 255f);
                    pixels[y * size + x] = new Color32(18, 12, 42, alpha);
                }
            }

            _softRadialDiscTexture.SetPixels32(pixels);
            _softRadialDiscTexture.Apply();
            return _softRadialDiscTexture;
        }

        internal static Texture2D GetOrCreateJellyGlossGradientTexture()
        {
            if (_jellyGlossGradientTexture != null)
                return _jellyGlossGradientTexture;

            const int size = 128;
            _jellyGlossGradientTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ProceduralJellyGlossGradient",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1); // 0 = bottom skirt, 1 = dome crown
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    // Luminous inner core in middle-lower dome + bright rim at bottom + top-left wet studio gloss crescent
                    float dxSpec = (u - 0.34f) * 1.35f;
                    float dySpec = (v - 0.74f) * 1.85f;
                    float specCrescent = Mathf.Exp(-(dxSpec * dxSpec + dySpec * dySpec) * 14f) * 0.55f;

                    float dxDot = (u - 0.64f) * 1.8f;
                    float dyDot = (v - 0.58f) * 1.8f;
                    float subHighlight = Mathf.Exp(-(dxDot * dxDot + dyDot * dyDot) * 22f) * 0.28f;

                    float verticalGrad = Mathf.Lerp(0.88f, 1.08f, Mathf.SmoothStep(0f, 1f, v));
                    float bottomNeonRim = Mathf.Exp(-v * 9.5f) * 0.35f;

                    float brightness = Mathf.Clamp(verticalGrad + specCrescent + subHighlight + bottomNeonRim, 0.75f, 1.45f);
                    byte cByte = (byte)Mathf.Clamp(Mathf.RoundToInt(brightness * 230f), 0, 255);
                    pixels[y * size + x] = new Color32(cByte, cByte, 255, 242);
                }
            }

            _jellyGlossGradientTexture.SetPixels32(pixels);
            _jellyGlossGradientTexture.Apply();
            return _jellyGlossGradientTexture;
        }

        internal static Material GetOrCreateGlossyJellyMaterial(Color tint, float powerGlow = 0f)
        {
            Color32 c32 = tint;
            int glowBucket = Mathf.RoundToInt(Mathf.Clamp01(powerGlow) * 10f);
            string key = $"JellySubsurfaceMat_{c32.r}_{c32.g}_{c32.b}_g{glowBucket}";
            if (MaterialCache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            Shader jellySh = Resources.Load<Shader>("Shaders/JellySubsurface") ?? Shader.Find("ProjectJelly/JellySubsurface");
            if (jellySh != null)
            {
                var mat = new Material(jellySh) { name = key };
                Color baseCol = new Color(tint.r, tint.g, tint.b, 1f);
                Color coreCol = Color.Lerp(tint, Color.white, 0.22f);
                coreCol.a = 1f;
                Color rimCol = Color.Lerp(tint, Color.white, 0.72f);
                rimCol.a = 1f;

                baseCol.a = 0.90f;
                mat.SetColor("_BaseColor", baseCol);
                mat.SetColor("_CoreColor", coreCol);
                mat.SetColor("_RimColor", rimCol);
                mat.SetFloat("_RimPower", 2.5f);
                mat.SetFloat("_RimIntensity", 0.32f);
                mat.SetFloat("_Subsurface", 0.70f);
                if (mat.HasProperty("_BubbleIntensity")) mat.SetFloat("_BubbleIntensity", 0.22f);
                mat.SetFloat("_SpecPower", 112f);
                mat.SetFloat("_SpecIntensity", 0.83f);
                if (mat.HasProperty("_RefractionStrength")) mat.SetFloat("_RefractionStrength", 0.025f);
                if (mat.HasProperty("_Translucency")) mat.SetFloat("_Translucency", 0.38f);
                mat.SetFloat("_PowerGlow", glowBucket * 0.1f);
                mat.SetColor("_PowerColor", new Color(1.00f, 0.88f, 0.32f, 1f));
                mat.renderQueue = 3020;

                MaterialCache[key] = mat;
                return mat;
            }

            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var fallbackMat = new Material(sh) { name = key };
            Texture2D glossTex = GetOrCreateJellyGlossGradientTexture();

            Color brightTint = new Color(
                Mathf.Clamp01(tint.r * 1.05f + 0.05f),
                Mathf.Clamp01(tint.g * 1.05f + 0.08f),
                Mathf.Clamp01(tint.b * 1.05f + 0.08f),
                0.96f);

            fallbackMat.color = brightTint;
            if (fallbackMat.HasProperty("_BaseColor")) fallbackMat.SetColor("_BaseColor", brightTint);
            if (fallbackMat.HasProperty("_BaseMap")) fallbackMat.SetTexture("_BaseMap", glossTex);
            if (fallbackMat.HasProperty("_MainTex")) fallbackMat.SetTexture("_MainTex", glossTex);
            if (fallbackMat.HasProperty("_Smoothness")) fallbackMat.SetFloat("_Smoothness", 0.96f);
            if (fallbackMat.HasProperty("_Glossiness")) fallbackMat.SetFloat("_Glossiness", 0.96f);
            if (fallbackMat.HasProperty("_Metallic")) fallbackMat.SetFloat("_Metallic", 0.08f);
            if (fallbackMat.HasProperty("_EmissionColor"))
            {
                fallbackMat.EnableKeyword("_EMISSION");
                fallbackMat.SetColor("_EmissionColor", new Color(tint.r * 0.38f, tint.g * 0.46f, tint.b * 0.52f, 1f));
            }

            MaterialCache[key] = fallbackMat;
            return fallbackMat;
        }
    }
}
