using UnityEngine;

namespace Jelly
{
    /// <summary>
    /// Playful 3D Jelly Accessory &amp; Expressive Face Rig Controller.
    /// Builds 6 collectible accessories (None, Gold Crown, Cat Ears, Star Shades, Party Hat, Angel Halo)
    /// plus reactive blush cheeks and mouth expressions synced to Squish &amp; Snap, Fever Mode, and Wall Grazing.
    /// </summary>
    public static class JellyAccessoryAndExpressionController
    {
        public static readonly string[] AccessoryNames =
        {
            "Aksesuarsız",
            "Altın Taç",
            "Kedi Kulakları",
            "Yıldız Gözlük",
            "Parti Şapkası",
            "Melek Halesi"
        };

        public static readonly int[] AccessoryPrices = { 0, 140, 200, 260, 340, 480 };

        public static void AttachExpressiveDecorAndAccessory(Transform jellyRoot, int accessoryIndex)
        {
            if (jellyRoot == null) return;
            Transform face = jellyRoot.Find("CuteFaceRig");
            if (face == null) return;

            // Remove old accessory/cheeks before rebuilding
            for (int i = jellyRoot.childCount - 1; i >= 0; i--)
            {
                Transform ch = jellyRoot.GetChild(i);
                if (ch.name == "JellyAccessoryRig")
                {
                    if (Application.isPlaying) { ch.gameObject.SetActive(false); ch.SetParent(null, true); Object.Destroy(ch.gameObject); }
                    else Object.DestroyImmediate(ch.gameObject);
                }
            }
            for (int i = face.childCount - 1; i >= 0; i--)
            {
                Transform ch = face.GetChild(i);
                if (ch.name.StartsWith("BlushCheek") || ch.name == "CuteMouth")
                {
                    if (Application.isPlaying) { ch.gameObject.SetActive(false); ch.SetParent(null, true); Object.Destroy(ch.gameObject); }
                    else Object.DestroyImmediate(ch.gameObject);
                }
            }

            Shader toySh = Resources.Load<Shader>("Shaders/ToyPlastic") ?? Shader.Find("ProjectJelly/ToyPlastic") ?? Shader.Find("Universal Render Pipeline/Lit");

            // 1. Rosy Glossy Blush Cheeks + Expressive Smile Pill on front face (+Z)
            for (int s = -1; s <= 1; s += 2)
            {
                CreatePart(face, s < 0 ? "BlushCheekL" : "BlushCheekR", PrimitiveType.Sphere,
                    new Vector3(s * 0.28f, -0.09f, 0.03f), new Vector3(0.11f, 0.065f, 0.05f),
                    Quaternion.identity, new Color(1.00f, 0.45f, 0.62f), toySh, 3028);
            }
            CreatePart(face, "CuteMouth", PrimitiveType.Sphere,
                new Vector3(0f, -0.095f, 0.085f), new Vector3(0.11f, 0.055f, 0.05f),
                Quaternion.identity, new Color(0.24f, 0.06f, 0.12f), toySh, 3028);

            // 2. 3D Crown Accessory Rig
            int idx = Mathf.Clamp(accessoryIndex, 0, AccessoryNames.Length - 1);
            if (idx == 0) return;

            var accRoot = new GameObject("JellyAccessoryRig").transform;
            accRoot.SetParent(jellyRoot, false);
            accRoot.localPosition = new Vector3(0f, 0.44f, 0.02f);
            accRoot.localRotation = Quaternion.identity;

            switch (idx)
            {
                case 1: // Altın Taç (Gold Royal Crown)
                {
                    Color gold = new Color(1.00f, 0.82f, 0.14f);
                    CreatePart(accRoot, "CrownBase", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.46f, 0.09f, 0.46f), Quaternion.identity, gold, toySh, 3030);
                    for (int p = 0; p < 5; p++)
                    {
                        float a = p * Mathf.PI * 2f / 5f;
                        Vector3 pp = new Vector3(Mathf.Sin(a) * 0.18f, 0.12f, Mathf.Cos(a) * 0.18f);
                        CreatePart(accRoot, $"CrownProng_{p}", PrimitiveType.Cube, pp, new Vector3(0.08f, 0.16f, 0.08f), Quaternion.Euler(0f, p * 72f, 0f), gold, toySh, 3030);
                        CreatePart(accRoot, $"CrownGem_{p}", PrimitiveType.Sphere, pp + Vector3.up * 0.10f, Vector3.one * 0.07f, Quaternion.identity, p % 2 == 0 ? new Color(1f, 0.24f, 0.48f) : new Color(0.18f, 0.90f, 1f), toySh, 3031);
                    }
                    break;
                }
                case 2: // Kedi Kulakları (Adorable Glossy Cat Ears)
                {
                    Color outerCol = new Color(1.00f, 0.42f, 0.56f);
                    Color innerCol = new Color(1.00f, 0.80f, 0.88f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        CreatePart(accRoot, s < 0 ? "CatEarL" : "CatEarR", PrimitiveType.Cube,
                            new Vector3(s * 0.25f, 0.04f, 0.02f), new Vector3(0.19f, 0.22f, 0.12f),
                            Quaternion.Euler(0f, 0f, s * -22f), outerCol, toySh, 3030);
                        CreatePart(accRoot, s < 0 ? "CatInnerL" : "CatInnerR", PrimitiveType.Cube,
                            new Vector3(s * 0.25f, 0.03f, 0.06f), new Vector3(0.10f, 0.13f, 0.06f),
                            Quaternion.Euler(0f, 0f, s * -22f), innerCol, toySh, 3031);
                    }
                    break;
                }
                case 3: // Yıldız Gözlük (Arcade Sunglasses)
                {
                    accRoot.localPosition = new Vector3(0f, 0.26f, 0.34f);
                    Color frame = new Color(1.00f, 0.82f, 0.16f);
                    Color lens = new Color(0.10f, 0.14f, 0.26f);
                    CreatePart(accRoot, "Bridge", PrimitiveType.Cube, Vector3.zero, new Vector3(0.18f, 0.05f, 0.05f), Quaternion.identity, frame, toySh, 3030);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        CreatePart(accRoot, $"Lens_{s}", PrimitiveType.Cylinder,
                            new Vector3(s * 0.20f, 0f, 0f), new Vector3(0.22f, 0.03f, 0.22f),
                            Quaternion.Euler(90f, 0f, 0f), lens, toySh, 3031);
                        CreatePart(accRoot, $"Rim_{s}", PrimitiveType.Cylinder,
                            new Vector3(s * 0.20f, 0f, -0.01f), new Vector3(0.26f, 0.02f, 0.26f),
                            Quaternion.Euler(90f, 0f, 0f), frame, toySh, 3030);
                    }
                    break;
                }
                case 4: // Parti Şapkası (Festive Party Hat)
                {
                    CreatePart(accRoot, "HatBase", PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0f), new Vector3(0.36f, 0.16f, 0.36f), Quaternion.identity, new Color(0.22f, 0.84f, 1.00f), toySh, 3030);
                    CreatePart(accRoot, "HatMid", PrimitiveType.Cylinder, new Vector3(0f, 0.24f, 0f), new Vector3(0.22f, 0.14f, 0.22f), Quaternion.identity, new Color(1.00f, 0.36f, 0.62f), toySh, 3030);
                    CreatePart(accRoot, "HatPom", PrimitiveType.Sphere, new Vector3(0f, 0.42f, 0f), Vector3.one * 0.16f, Quaternion.identity, new Color(1.00f, 0.86f, 0.16f), toySh, 3031);
                    break;
                }
                case 5: // Melek Halesi (Floating Golden Halo)
                {
                    Color haloCol = new Color(1.00f, 0.90f, 0.28f);
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * Mathf.PI * 2f / 8f;
                        CreatePart(accRoot, $"HaloSeg_{k}", PrimitiveType.Sphere,
                            new Vector3(Mathf.Cos(a) * 0.26f, 0.22f, Mathf.Sin(a) * 0.26f),
                            Vector3.one * 0.085f, Quaternion.identity, haloCol, toySh, 3031);
                    }
                    break;
                }
            }
        }

        public static void AnimateExpressionAndAccessory(Transform jellyRoot, JellyRealtimeDeformer deformer, float morphAxis, bool feverActive, bool grazedRecently)
        {
            if (jellyRoot == null) return;
            float squashY = deformer != null ? deformer.CurrentTotalSquashY : 0f;
            float shearX = deformer != null ? deformer.CurrentLateralShear : 0f;

            Transform acc = jellyRoot.Find("JellyAccessoryRig");
            if (acc != null)
            {
                bool isShades = acc.Find("Bridge") != null;
                if (isShades)
                {
                    acc.localPosition = new Vector3(shearX * 0.65f, 0.26f * (1f + squashY * 0.85f), 0.34f);
                }
                else
                {
                    float hover = acc.Find("HaloSeg_0") != null ? Mathf.Sin(Time.time * 4.2f) * 0.05f : 0f;
                    acc.localPosition = new Vector3(shearX * 0.85f, 0.44f * (1f + squashY * 0.95f) + hover, 0.02f);
                    acc.localRotation = Quaternion.Euler(0f, feverActive ? Time.time * 90f : 0f, -shearX * 42f);
                }
            }

            Transform face = jellyRoot.Find("CuteFaceRig");
            if (face != null)
            {
                Transform mouth = face.Find("CuteMouth");
                if (mouth != null)
                {
                    if (grazedRecently)
                        mouth.localScale = new Vector3(0.08f, 0.13f, 0.06f); // Surprised "O"
                    else if (feverActive)
                        mouth.localScale = new Vector3(0.18f, 0.11f, 0.06f); // Big joyful grin
                    else if (morphAxis > 0.4f)
                        mouth.localScale = new Vector3(0.07f, 0.10f, 0.05f); // Focused tall "o"
                    else
                        mouth.localScale = new Vector3(0.12f, 0.055f, 0.05f); // Cute happy smile
                }
            }
        }

        private static void CreatePart(Transform parent, string name, PrimitiveType pt, Vector3 pos, Vector3 scale, Quaternion rot, Color col, Shader sh, int queue)
        {
            var go = GameObject.CreatePrimitive(pt);
            go.name = name;
            var c = go.GetComponent<Collider>();
            if (c != null)
            {
                if (Application.isPlaying) Object.Destroy(c);
                else Object.DestroyImmediate(c);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && sh != null)
            {
                var mat = new Material(sh) { name = $"Acc_{name}", renderQueue = queue };
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.78f);
                mr.sharedMaterial = mat;
            }
        }
    }
}
