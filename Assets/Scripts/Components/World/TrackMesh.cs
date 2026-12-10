using System.Collections.Generic;
using UnityEngine;

namespace Hopka
{
    /* Wygląd trasy: trawa na wierzchu, ziemia z przodu, meta, wzgórza w tle. Same proste siatki. */
    static class TrackMesh
    {
        const float HalfDepth = 1.6f, Bottom = -8f, Grass = 0.18f;
        static readonly Color GrassC = new(0.36f, 0.62f, 0.25f), DirtC = new(0.47f, 0.33f, 0.22f),
            DirtTopC = new(0.4f, 0.28f, 0.18f), HillNear = new(0.42f, 0.58f, 0.4f), HillFar = new(0.55f, 0.66f, 0.72f);

        public static void Build(Track t)
        {
            var pts = t.Points;
            var root = t.transform;

            // wierzch (trawa): pas od z=-HalfDepth do z=+HalfDepth
            var top = new List<Vector3>(); var topTri = new List<int>();
            for (int i = 0; i < pts.Count; i++)
            {
                top.Add(new Vector3(pts[i].x, pts[i].y, -HalfDepth));
                top.Add(new Vector3(pts[i].x, pts[i].y, HalfDepth));
                if (i > 0) Quad(topTri, (i - 1) * 2, (i - 1) * 2 + 1, i * 2 + 1, i * 2);
            }
            Obj(root, "Top", top, topTri, GrassC);

            // przód: cienki pas trawy i ziemia do dołu
            Front(root, "GrassEdge", pts, p => p.y, p => p.y - Grass, GrassC, -HalfDepth);
            Front(root, "Dirt", pts, p => p.y - Grass, _ => Bottom, DirtC, -HalfDepth);

            // meta: dwa słupki i belka w kratkę
            float fx = t.FinishX, fy = t.HeightAt(fx);
            for (int s = -1; s <= 1; s += 2)
                BikeLook.Part(root, PrimitiveType.Cube, Color.white, new Vector3(fx, fy + 1.4f, s * 1.4f), new Vector3(0.12f, 2.8f, 0.12f));
            for (int i = 0; i < 8; i++)
                BikeLook.Part(root, PrimitiveType.Cube, i % 2 == 0 ? Color.black : Color.white,
                    new Vector3(fx, fy + 2.7f, -1.4f + 0.35f * i + 0.175f), new Vector3(0.1f, 0.35f, 0.35f));

            Hills(root, pts[0].x, pts[^1].x, 18, 3.5f, 0.06f, HillNear, 1);
            Hills(root, pts[0].x, pts[^1].x, 45, 9f, 0.025f, HillFar, 2);
        }

        static void Front(Transform root, string name, List<Vector2> pts, System.Func<Vector2, float> up,
            System.Func<Vector2, float> down, Color c, float z)
        {
            var v = new List<Vector3>(); var tri = new List<int>();
            for (int i = 0; i < pts.Count; i++)
            {
                v.Add(new Vector3(pts[i].x, up(pts[i]), z));
                v.Add(new Vector3(pts[i].x, down(pts[i]), z));
                if (i > 0) Quad(tri, (i - 1) * 2 + 1, (i - 1) * 2, i * 2, i * 2 + 1);
            }
            Obj(root, name, v, tri, c);
        }

        /* wzgórza w tle (dalej = wyżej i bledziej), widoczne zza trasy */
        static void Hills(Transform root, float x0, float x1, float z, float h, float freq, Color c, int seed)
        {
            var v = new List<Vector3>(); var tri = new List<int>();
            int i = 0;
            for (float x = x0 - 60; x <= x1 + 60; x += 2, i++)
            {
                float y = h * (0.55f + 0.45f * Mathf.Sin(x * freq + seed) * Mathf.Sin(x * freq * 2.3f + seed * 3));
                v.Add(new Vector3(x, y, z)); v.Add(new Vector3(x, Bottom, z));
                if (i > 0) Quad(tri, (i - 1) * 2 + 1, (i - 1) * 2, i * 2, i * 2 + 1);
            }
            Obj(root, "Hills" + seed, v, tri, c);
        }

        static void Quad(List<int> tri, int a, int b, int c, int d)
        {
            tri.Add(a); tri.Add(b); tri.Add(c);
            tri.Add(a); tri.Add(c); tri.Add(d);
        }

        static void Obj(Transform root, string name, List<Vector3> v, List<int> tri, Color c)
        {
            var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(v); m.SetTriangles(tri, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Mat(c);
        }

        static Material baseMat;
        internal static Material Mat(Color c)
        {
            if (!baseMat)
            {
                // domyślny materiał prymitywów (zawsze jest w buildzie, bez Shader.Find)
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Quad);
                baseMat = tmp.GetComponent<Renderer>().sharedMaterial;
                Util.Kill(tmp);
            }
            return new Material(baseMat) { color = c };
        }
    }
}
