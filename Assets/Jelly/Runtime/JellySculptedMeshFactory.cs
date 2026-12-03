using System.Collections.Generic;
using UnityEngine;

namespace Jelly
{
    /// <summary>
    /// Cached procedural high-poly sculpted mesh library (Nintendo/Pixar toy-plastic aesthetic).
    /// Replaces harsh razor-edged Unity primitive cubes with smooth beveled boxes, curved ski-jump ramps,
    /// faceted hexagonal crystal spires, teardrop pinwheel petals, 5-point stars, volcano cones, and cupcake swirls.
    /// </summary>
    public static class JellySculptedMeshFactory
    {
        private static Mesh _roundedBox;
        private static Mesh _facetedCrystal;
        private static Mesh _curvedRamp;
        private static Mesh _teardropPetal;
        private static Mesh _fivePointStar;
        private static Mesh _volcanoCone;
        private static Mesh _cupcakeSwirl;

        public static Mesh GetRoundedBoxMesh()
        {
            if (_roundedBox != null) return _roundedBox;
            _roundedBox = BuildSuperellipsoidRoundedBox(10, 0.16f);
            return _roundedBox;
        }

        public static Mesh GetFacetedCrystalMesh()
        {
            if (_facetedCrystal != null) return _facetedCrystal;
            _facetedCrystal = BuildHexCrystalMesh();
            return _facetedCrystal;
        }

        public static Mesh GetRoundedWedgeRampMesh()
        {
            if (_curvedRamp != null) return _curvedRamp;
            _curvedRamp = BuildCurvedSkiRampMesh();
            return _curvedRamp;
        }

        public static Mesh GetTeardropPetalMesh()
        {
            if (_teardropPetal != null) return _teardropPetal;
            _teardropPetal = BuildTeardropPetalMesh();
            return _teardropPetal;
        }

        public static Mesh GetFivePointStarMesh()
        {
            if (_fivePointStar != null) return _fivePointStar;
            _fivePointStar = BuildFivePointStarMesh();
            return _fivePointStar;
        }

        public static Mesh GetVolcanoConeMesh()
        {
            if (_volcanoCone != null) return _volcanoCone;
            _volcanoCone = BuildVolcanoConeMesh();
            return _volcanoCone;
        }

        public static Mesh GetCupcakeSwirlMesh()
        {
            if (_cupcakeSwirl != null) return _cupcakeSwirl;
            _cupcakeSwirl = BuildCupcakeSwirlMesh();
            return _cupcakeSwirl;
        }

        public static void ApplyMesh(GameObject go, Mesh mesh)
        {
            if (go == null || mesh == null) return;
            var mf = go.GetComponent<MeshFilter>();
            if (mf == null) mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
        }

        // 1. Smoothly beveled 1x1x1 toy-plastic box (unit cube bounds [-0.5, 0.5])
        private static Mesh BuildSuperellipsoidRoundedBox(int segs, float roundness)
        {
            var mesh = new Mesh { name = "SculptedRoundedBox" };
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float inner = 0.5f - roundness;
            Vector3[] faceNormals =
            {
                Vector3.forward, Vector3.back, Vector3.right, Vector3.left, Vector3.up, Vector3.down
            };
            Vector3[] faceRights =
            {
                Vector3.right, Vector3.left, Vector3.back, Vector3.forward, Vector3.right, Vector3.right
            };
            Vector3[] faceUps =
            {
                Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.back, Vector3.forward
            };

            for (int f = 0; f < 6; f++)
            {
                int baseIdx = verts.Count;
                for (int y = 0; y <= segs; y++)
                {
                    float ty = (float)y / segs;
                    float py = Mathf.Lerp(-0.5f, 0.5f, ty);
                    for (int x = 0; x <= segs; x++)
                    {
                        float tx = (float)x / segs;
                        float px = Mathf.Lerp(-0.5f, 0.5f, tx);
                        Vector3 raw = faceNormals[f] * 0.5f + faceRights[f] * px + faceUps[f] * py;

                        // Clamp to inner core box, then push radially out by roundness for true rounded bevels!
                        Vector3 clamped = new Vector3(
                            Mathf.Clamp(raw.x, -inner, inner),
                            Mathf.Clamp(raw.y, -inner, inner),
                            Mathf.Clamp(raw.z, -inner, inner));
                        Vector3 delta = raw - clamped;
                        Vector3 n = delta.sqrMagnitude > 1e-6f ? delta.normalized : faceNormals[f];
                        Vector3 pos = clamped + n * roundness;

                        verts.Add(pos);
                        norms.Add(n);
                        uvs.Add(new Vector2(tx, ty));
                    }
                }
                int row = segs + 1;
                for (int y = 0; y < segs; y++)
                {
                    for (int x = 0; x < segs; x++)
                    {
                        int a = baseIdx + y * row + x;
                        int b = a + 1;
                        int c = a + row;
                        int d = c + 1;
                        tris.Add(a); tris.Add(c); tris.Add(b);
                        tris.Add(b); tris.Add(c); tris.Add(d);
                    }
                }
            }

            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // 2. Faceted hexagonal crystal spire (height 0..1, radius ~0.48)
        private static Mesh BuildHexCrystalMesh()
        {
            var mesh = new Mesh { name = "SculptedHexCrystal" };
            const int sides = 6;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            Vector3 tip = new Vector3(0f, 1.0f, 0f);
            Vector3 bot = new Vector3(0f, 0.0f, 0f);
            Vector3[] midRing = new Vector3[sides];
            Vector3[] lowRing = new Vector3[sides];

            for (int i = 0; i < sides; i++)
            {
                float ang = i * Mathf.PI * 2f / sides;
                float rMid = 0.44f + (i % 2) * 0.06f;
                float rLow = 0.50f;
                midRing[i] = new Vector3(Mathf.Cos(ang) * rMid, 0.68f, Mathf.Sin(ang) * rMid);
                lowRing[i] = new Vector3(Mathf.Cos(ang) * rLow, 0.08f, Mathf.Sin(ang) * rLow);
            }

            void AddFlatTri(Vector3 a, Vector3 b, Vector3 c)
            {
                int idx = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            }

            for (int i = 0; i < sides; i++)
            {
                int n = (i + 1) % sides;
                // Top pyramid facet
                AddFlatTri(midRing[i], tip, midRing[n]);
                // Main hexagonal shaft facet
                AddFlatTri(lowRing[i], midRing[i], midRing[n]);
                AddFlatTri(lowRing[i], midRing[n], lowRing[n]);
                // Tapered bottom cap
                AddFlatTri(bot, lowRing[i], lowRing[n]);
            }

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // 3. Curved ski-jump waterpark ramp (unit footprint X:[-0.5,0.5], Z:[-0.5,0.5], Y:[0..1])
        private static Mesh BuildCurvedSkiRampMesh()
        {
            var mesh = new Mesh { name = "SculptedCurvedRamp" };
            const int zSteps = 10;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            float TopY(float t) => Mathf.Pow(t, 1.55f) * 0.95f + 0.06f;

            // Top curved deck
            for (int i = 0; i <= zSteps; i++)
            {
                float t = (float)i / zSteps;
                float z = Mathf.Lerp(-0.5f, 0.5f, t);
                float y = TopY(t);
                verts.Add(new Vector3(-0.5f, y, z));
                verts.Add(new Vector3(+0.5f, y, z));
            }
            for (int i = 0; i < zSteps; i++)
            {
                int a = i * 2;
                int b = a + 1;
                int c = a + 2;
                int d = a + 3;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }

            // Left & Right solid skirts
            int sideBase = verts.Count;
            for (int i = 0; i <= zSteps; i++)
            {
                float t = (float)i / zSteps;
                float z = Mathf.Lerp(-0.5f, 0.5f, t);
                float y = TopY(t);
                verts.Add(new Vector3(-0.5f, 0f, z));
                verts.Add(new Vector3(-0.5f, y, z));
            }
            for (int i = 0; i < zSteps; i++)
            {
                int a = sideBase + i * 2;
                tris.Add(a); tris.Add(a + 2); tris.Add(a + 1);
                tris.Add(a + 1); tris.Add(a + 2); tris.Add(a + 3);
            }

            int rBase = verts.Count;
            for (int i = 0; i <= zSteps; i++)
            {
                float t = (float)i / zSteps;
                float z = Mathf.Lerp(-0.5f, 0.5f, t);
                float y = TopY(t);
                verts.Add(new Vector3(+0.5f, 0f, z));
                verts.Add(new Vector3(+0.5f, y, z));
            }
            for (int i = 0; i < zSteps; i++)
            {
                int a = rBase + i * 2;
                tris.Add(a); tris.Add(a + 1); tris.Add(a + 2);
                tris.Add(a + 1); tris.Add(a + 3); tris.Add(a + 2);
            }

            // Back vertical wall at z = +0.5
            int bk = verts.Count;
            float yEnd = TopY(1f);
            verts.Add(new Vector3(-0.5f, 0f, 0.5f));
            verts.Add(new Vector3(+0.5f, 0f, 0.5f));
            verts.Add(new Vector3(-0.5f, yEnd, 0.5f));
            verts.Add(new Vector3(+0.5f, yEnd, 0.5f));
            tris.Add(bk); tris.Add(bk + 1); tris.Add(bk + 2);
            tris.Add(bk + 1); tris.Add(bk + 3); tris.Add(bk + 2);

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // 4. Puffed teardrop pinwheel petal (length along +X: 0..1)
        private static Mesh BuildTeardropPetalMesh()
        {
            var mesh = new Mesh { name = "SculptedTeardropPetal" };
            const int rings = 10;
            const int segs = 12;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                float t = (float)r / rings;
                float x = t;
                float width = Mathf.Sin(Mathf.Pow(t, 0.65f) * Mathf.PI) * 0.34f;
                float thick = Mathf.Sin(t * Mathf.PI) * 0.09f;
                for (int s = 0; s < segs; s++)
                {
                    float ang = s * Mathf.PI * 2f / segs;
                    verts.Add(new Vector3(x, Mathf.Cos(ang) * width, Mathf.Sin(ang) * thick));
                }
            }
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int n = (s + 1) % segs;
                    int a = r * segs + s;
                    int b = r * segs + n;
                    int c = (r + 1) * segs + s;
                    int d = (r + 1) * segs + n;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // 5. Glossy 3D 5-point star (radius 0.55, puffed center ±0.22)
        private static Mesh BuildFivePointStarMesh()
        {
            var mesh = new Mesh { name = "SculptedFivePointStar" };
            var verts = new List<Vector3>();
            var tris = new List<int>();

            Vector3 frontCenter = new Vector3(0f, 0f, -0.22f);
            Vector3 backCenter = new Vector3(0f, 0f, +0.22f);
            Vector3[] ring = new Vector3[10];
            for (int i = 0; i < 10; i++)
            {
                float ang = (i * 36f + 90f) * Mathf.Deg2Rad;
                float rad = (i % 2 == 0) ? 0.55f : 0.25f;
                ring[i] = new Vector3(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad, 0f);
            }

            void AddTri(Vector3 a, Vector3 b, Vector3 c)
            {
                int k = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                tris.Add(k); tris.Add(k + 1); tris.Add(k + 2);
            }

            for (int i = 0; i < 10; i++)
            {
                int n = (i + 1) % 10;
                AddTri(frontCenter, ring[n], ring[i]);
                AddTri(backCenter, ring[i], ring[n]);
            }

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // 6. Sculpted volcanic cone with open crater rim
        private static Mesh BuildVolcanoConeMesh()
        {
            var mesh = new Mesh { name = "V3LayeredBasaltCrater" };
            const int segs = 32;
            float[] heights = { 0f, .12f, .29f, .48f, .65f, .82f, 1f, .98f, .84f };
            float[] radii = { .65f, .59f, .47f, .44f, .32f, .26f, .22f, .16f, .13f };
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int r = 0; r < heights.Length; r++)
            {
                for (int j = 0; j < segs; j++)
                {
                    float a = j * Mathf.PI * 2f / segs;
                    float ridge = 1f + .12f * Mathf.Sin(a * 5f) + .055f * Mathf.Cos(a * 9f + r * .35f);
                    float y = heights[r] + .025f * Mathf.Sin(a * 3f + r * .8f) * Mathf.Min(1f, r);
                    verts.Add(new Vector3(Mathf.Cos(a) * radii[r] * ridge, y, Mathf.Sin(a) * radii[r] * ridge));
                }
            }
            for (int r = 0; r < heights.Length - 1; r++)
                for (int j = 0; j < segs; j++)
                {
                    int n = (j + 1) % segs;
                    int a = r * segs + j, b = r * segs + n, c = (r + 1) * segs + j, d = (r + 1) * segs + n;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // 7. Swirled soft-serve cupcake frosting dome
        private static Mesh BuildCupcakeSwirlMesh()
        {
            var mesh = new Mesh { name = "SculptedCupcakeSwirl" };
            const int rings = 12;
            const int segs = 20;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                float t = (float)r / rings;
                float y = t;
                float baseRad = (1f - Mathf.Pow(t, 1.35f)) * 0.55f;
                float swirlWave = 1f + Mathf.Sin(t * Mathf.PI * 5f) * 0.14f;
                for (int s = 0; s < segs; s++)
                {
                    float ang = s * Mathf.PI * 2f / segs + t * 2.4f;
                    float flute = 1f + Mathf.Sin(ang * 5f) * 0.07f;
                    float rad = baseRad * swirlWave * flute;
                    verts.Add(new Vector3(Mathf.Cos(ang) * rad, y, Mathf.Sin(ang) * rad));
                }
            }
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int n = (s + 1) % segs;
                    int a = r * segs + s;
                    int b = r * segs + n;
                    int c = (r + 1) * segs + s;
                    int d = (r + 1) * segs + n;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
