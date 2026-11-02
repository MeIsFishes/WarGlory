using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HighLevelWar.Editor
{
    /// <summary>Offline mechanical authoring. Runtime continues to consume ordinary Crown sprites.</summary>
    public static class CrownBallistaModelAssets
    {
        private const string Output = "AutoDoc/Temp/CrownBallistaFinish";

        public static string BuildReference()
        {
            Vector2 origin;
            return Render(out origin);
        }

        private static string Render(out Vector2 projectileOrigin)
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Edit Mode only");
            projectileOrigin = Vector2.zero;
            Directory.CreateDirectory(Output);
            var scene = EditorSceneManager.NewPreviewScene();
            var owned = new List<UnityEngine.Object>();
            var geometry = new Geometry(owned);
            var previous = RenderTexture.active;
            RenderTexture target = null;
            Camera camera = null;
            try
            {
                var root = new GameObject("Symmetric ballista reference");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
                var wood = Material(owned, new Color(.64f, .39f, .18f));
                var edge = Material(owned, new Color(.79f, .53f, .28f));
                var iron = Material(owned, new Color(.32f, .35f, .36f));
                var cord = Material(owned, new Color(.85f, .75f, .50f));
                var blue = Material(owned, new Color(.16f, .42f, .64f));
                var cream = Material(owned, new Color(.90f, .85f, .64f));
                cream.SetFloat("_Outline", 0);
                cord.SetFloat("_Outline", .003f);
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Editor/Crown/Ballista/Ballista_PaintedOak.png");
                if (texture == null) throw new InvalidOperationException("Cannot load painted oak authoring texture");
                wood.mainTexture = edge.mainTexture = texture;
                wood.SetFloat("_Grain", .85f);
                edge.SetFloat("_Grain", .65f);
                Action<string, Vector3, Vector3, Material> box = (name, p, size, mat) =>
                    geometry.Primitive(root.transform, PrimitiveType.Cube, name, p, size, Quaternion.identity, mat);
                for (int side = -1; side <= 1; side += 2)
                {
                    box("Chassis rail " + side, new Vector3(0, .49f, side * .55f), new Vector3(2.6f, .19f, .18f), wood);
                    foreach (float x in new[] { -.95f, .95f })
                    {
                        var hub = new Vector3(x, .37f, side * .84f);
                        geometry.Cylinder(root.transform, "Wheel tyre", hub, .37f, .17f, iron);
                        geometry.Cylinder(root.transform, "Wheel wooden disc", hub, .32f, .19f, wood);
                        geometry.Cylinder(root.transform, "Wheel hub", hub, .105f, .25f, iron);
                        geometry.Cylinder(root.transform, "Axle end", hub, .038f, .275f, edge);
                        for (int spoke = 0; spoke < 8; spoke++)
                        {
                            float a = spoke * Mathf.PI / 4;
                            var p = hub + new Vector3(Mathf.Cos(a) * .18f, Mathf.Sin(a) * .18f, side * .103f);
                            geometry.Primitive(root.transform, PrimitiveType.Cube, "Wheel spoke", p,
                                new Vector3(.29f, .045f, .024f), Quaternion.Euler(0, 0, a * Mathf.Rad2Deg), edge);
                            p.z = hub.z - side * .103f;
                            geometry.Primitive(root.transform, PrimitiveType.Cube, "Inner wheel spoke", p,
                                new Vector3(.29f, .045f, .024f), Quaternion.Euler(0, 0, a * Mathf.Rad2Deg), edge);
                            var rivet = hub + new Vector3(Mathf.Cos(a) * .347f, Mathf.Sin(a) * .347f, side * .091f);
                            geometry.Primitive(root.transform, PrimitiveType.Sphere, "Tyre rivet", rivet, Vector3.one * .025f, Quaternion.identity, iron);
                        }
                    }
                    foreach (float x in new[] { -.84f, .62f })
                    {
                        box("Stock support", new Vector3(x, .94f, side * .15f), new Vector3(.16f, .76f, .15f), wood);
                        geometry.Beam(root.transform, "Diagonal brace", new Vector3(x - .25f, .58f, side * .53f),
                            new Vector3(x, 1.2f, side * .15f), .095f, wood);
                    }
                }
                foreach (float x in new[] { -.95f, .95f })
                {
                    box("Cross beam", new Vector3(x, .58f, 0), new Vector3(.22f, .18f, 1.34f), edge);
                    geometry.Cylinder(root.transform, "Axle", new Vector3(x, .37f, 0), .055f, 1.94f, iron);
                }
                box("Stock", new Vector3(.04f, 1.35f, 0), new Vector3(2.7f, .20f, .30f), wood);
                // Parallel rails leave a central empty bolt channel.
                foreach (int side in new[] { -1, 1 })
                    box("Bolt channel rail", new Vector3(.07f, 1.465f, side * .106f), new Vector3(2.65f, .055f, .055f), edge);
                box("Bow mounting saddle", new Vector3(.70f, 1.34f, 0), new Vector3(.23f, .28f, .50f), iron);
                foreach (float x in new[] { -1.12f, .70f, 1.28f })
                {
                    box("Stock iron underside", new Vector3(x, 1.247f, 0), new Vector3(.085f, .024f, .32f), iron);
                    foreach (int side in new[] { -1, 1 })
                    {
                        box("Stock iron strap", new Vector3(x, 1.355f, side * .157f), new Vector3(.085f, .215f, .025f), iron);
                        foreach (float height in new[] { 1.28f, 1.425f })
                            geometry.Primitive(root.transform, PrimitiveType.Sphere, "Stock rivet", new Vector3(x, height, side * .173f), Vector3.one * .030f, Quaternion.identity, iron);
                    }
                }
                geometry.Cylinder(root.transform, "Rear winding drum", new Vector3(-1.03f, 1.18f, 0), .105f, .66f, wood);
                geometry.Cylinder(root.transform, "Winding axle", new Vector3(-1.03f, 1.18f, 0), .035f, .93f, iron);
                for (int side = -1; side <= 1; side += 2)
                {
                    geometry.Beam(root.transform, "Crank", new Vector3(-1.03f, 1.18f, side * .465f),
                        new Vector3(-1.18f, 1.03f, side * .465f), .04f, iron);
                    geometry.Cylinder(root.transform, "Crank handle", new Vector3(-1.18f, 1.03f, side * .52f), .035f, .13f, wood);
                }
                box("Blue front pennant", new Vector3(1.20f, .90f, 0), new Vector3(.035f, .43f, .30f), blue);
                box("Painted tower", new Vector3(1.222f, .90f, 0), new Vector3(.002f, .22f, .15f), cream);
                for (int tooth = -1; tooth <= 1; tooth++)
                    box("Painted battlement", new Vector3(1.223f, 1.027f, tooth * .055f), new Vector3(.002f, .042f, .033f), cream);
                box("Painted tower door", new Vector3(1.225f, .82f, 0), new Vector3(.002f, .062f, .046f), blue);
                box("Painted tower window", new Vector3(1.225f, .954f, 0), new Vector3(.002f, .043f, .027f), blue);
                camera = new GameObject("Reference camera", typeof(Camera)).GetComponent<Camera>();
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camera.gameObject, scene);
                camera.scene = scene;
                camera.orthographic = true;
                camera.orthographicSize = 2.12f;
                camera.transform.position = new Vector3(6, 7, -9);
                camera.transform.LookAt(new Vector3(0, .86f, 0));
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear;
                camera.allowHDR = false;
                camera.allowMSAA = true;
                var light = new GameObject("Reference light", typeof(Light)).GetComponent<Light>();
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(light.gameObject, scene);
                light.type = LightType.Directional;
                light.intensity = 1.25f;
                light.transform.rotation = Quaternion.Euler(40, -35, 0);
                target = new RenderTexture(1024, 1024, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                target.Create();
                camera.targetTexture = target;
                var report = new System.Text.StringBuilder("Deterministic native authoring; renders require separate in-game/style acceptance.\n");
                report.AppendLine("Coordinate system: X forward, Y up, Z transverse. Wheel centres X +/-0.95, Z +/-0.84; radius 0.37.");
                foreach (float x in new[] { -.95f, .95f }) foreach (int side in new[] { -1, 1 })
                {
                    var centre = camera.WorldToViewportPoint(new Vector3(x, .37f, side * .84f));
                    report.AppendLine("Wheel " + x + "/" + side + " viewport=" + centre.ToString("F6"));
                }
                for (int pose = 0; pose < 2; pose++)
                {
                    var moving = new GameObject("Pose " + pose);
                    moving.transform.SetParent(root.transform, false);
                    float draw = pose == 0 ? 0 : .18f;
                    foreach (int side in new[] { -1, 1 })
                    {
                        var mesh = BowMesh(side, draw);
                        owned.Add(mesh);
                        var arm = new GameObject("Bow arm " + side, typeof(MeshFilter), typeof(MeshRenderer));
                        arm.transform.SetParent(moving.transform, false);
                        arm.GetComponent<MeshFilter>().sharedMesh = mesh;
                        arm.GetComponent<MeshRenderer>().sharedMaterial = wood;
                        var tip = BowPoint(side, 1, draw);
                        geometry.Primitive(moving.transform, PrimitiveType.Cube, "Bow tip binding", tip,
                            new Vector3(.095f, .09f, .07f), Quaternion.identity, iron);
                    }
                    Vector3 a = BowPoint(-1, 1, draw), b = BowPoint(1, 1, draw);
                    if (pose == 0) geometry.Beam(moving.transform, "Resting string", a, b, .012f, cord);
                    else
                    {
                        var nock = new Vector3(-.69f, 1.52f, 0);
                        geometry.Beam(moving.transform, "Drawn string left", a, nock, .012f, cord);
                        geometry.Beam(moving.transform, "Drawn string right", b, nock, .012f, cord);
                        geometry.Beam(moving.transform, "Loaded bolt", nock, new Vector3(1.24f, 1.52f, 0), .025f, edge);
                        var head = new Mesh { name = "Forged bolt head" };
                        head.vertices = new[] { new Vector3(1.46f, 1.52f, 0), new Vector3(1.20f, 1.52f, -.043f), new Vector3(1.20f, 1.52f, .043f), new Vector3(1.24f, 1.56f, 0), new Vector3(1.24f, 1.48f, 0) };
                        head.triangles = new[] { 0,1,3, 0,3,2, 0,2,4, 0,4,1, 1,4,2, 1,2,3 };
                        head.RecalculateNormals(); head.RecalculateBounds(); owned.Add(head);
                        var arrow = new GameObject("Bolt head", typeof(MeshFilter), typeof(MeshRenderer));
                        arrow.transform.SetParent(moving.transform, false);
                        arrow.GetComponent<MeshFilter>().sharedMesh = head;
                        arrow.GetComponent<MeshRenderer>().sharedMaterial = iron;
                    }
                    camera.Render();
                    var muzzle = camera.WorldToViewportPoint(new Vector3(1.46f, 1.52f, 0));
                    projectileOrigin = new Vector2(muzzle.x, muzzle.y);
                    RenderTexture.active = target;
                    var pixels = new Texture2D(1024, 1024, TextureFormat.RGBA32, false);
                    try
                    {
                        pixels.ReadPixels(new Rect(0, 0, 1024, 1024), 0, 0);
                        pixels.Apply();
                        File.WriteAllBytes(Output + (pose == 0 ? "/native-rest.png" : "/native-drawn.png"), pixels.EncodeToPNG());
                    }
                    finally { UnityEngine.Object.DestroyImmediate(pixels); }
                    float maxError = 0;
                    for (int i = 0; i <= 32; i++)
                    {
                        var left = BowPoint(-1, i / 32f, draw);
                        left.z = -left.z;
                        maxError = Mathf.Max(maxError, Vector3.Distance(left, BowPoint(1, i / 32f, draw)));
                    }
                    report.AppendLine("Pose " + pose + ": mirror residual=" + maxError + "; tips " + a + " / " + b);
                    report.AppendLine("Viewport tips: " + camera.WorldToViewportPoint(a).ToString("F6") + " / " + camera.WorldToViewportPoint(b).ToString("F6"));
                    UnityEngine.Object.DestroyImmediate(moving);
                }
                report.AppendLine("Projectile origin=" + projectileOrigin.ToString("F6"));
                File.WriteAllText(Output + "/native-geometry.txt", report.ToString());
                return report.ToString();
            }
            finally
            {
                if (camera != null) camera.targetTexture = null;
                RenderTexture.active = previous;
                if (target != null) { target.Release(); UnityEngine.Object.DestroyImmediate(target); }
                EditorSceneManager.ClosePreviewScene(scene);
                foreach (var item in owned) UnityEngine.Object.DestroyImmediate(item);
            }
        }

        private static Vector3 BowPoint(int side, float t, float draw)
        {
            return new Vector3(.70f - (.38f + draw) * t * t, 1.52f, side * (.22f + 1.13f * t));
        }

        private static Mesh BowMesh(int side, float draw)
        {
            const int count = 32;
            var vertices = new Vector3[(count + 1) * 4];
            var uv = new Vector2[vertices.Length];
            var triangles = new List<int>();
            for (int i = 0; i <= count; i++)
            {
                float t = i / (float)count;
                Vector3 centre = BowPoint(side, t, draw);
                float w = Mathf.Lerp(.12f, .045f, t), h = Mathf.Lerp(.075f, .04f, t);
                vertices[i * 4] = centre + new Vector3(-w, -h, 0);
                vertices[i * 4 + 1] = centre + new Vector3(w, -h, 0);
                vertices[i * 4 + 2] = centre + new Vector3(w, h, 0);
                vertices[i * 4 + 3] = centre + new Vector3(-w, h, 0);
                for (int j = 0; j < 4; j++) uv[i * 4 + j] = new Vector2(t, j * .10f);
                if (i == count) continue;
                for (int j = 0; j < 4; j++)
                {
                    int a = i * 4 + j, b = i * 4 + (j + 1) % 4, c = a + 4, d = b + 4;
                    triangles.AddRange(new[] { a, c, b, b, c, d });
                }
            }
            triangles.AddRange(new[] { 0, 1, 2, 0, 2, 3, 128, 130, 129, 128, 131, 130 });
            if (side > 0) for (int i = 0; i < triangles.Count; i += 3)
                { int a = triangles[i]; triangles[i] = triangles[i + 1]; triangles[i + 1] = a; }
            var mesh = new Mesh { name = "Mirrored curved bow arm" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Material Material(List<UnityEngine.Object> owned, Color color)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Scripts/HighLevelWar/Editor/CrownBallistaAuthoring.shader");
            if (shader == null) throw new InvalidOperationException("Missing authoring shader");
            var material = new Material(shader);
            material.color = color;
            owned.Add(material);
            return material;
        }

        private static Mesh BevelBox(Vector3 size)
        {
            var half = size * .5f;
            float bevel = Mathf.Min(.018f, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * .14f);
            var inner = half - Vector3.one * bevel;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            int grainAxis = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            Action<Vector3[], Vector3> face = (points, normal) =>
            {
                if (Vector3.Dot(Vector3.Cross(points[1] - points[0], points[2] - points[0]), normal) < 0)
                    Array.Reverse(points);
                int start = vertices.Count;
                int otherAxis = (grainAxis + 1) % 3;
                if (Mathf.Abs(normal[otherAxis]) > .9f) otherAxis = (otherAxis + 1) % 3;
                foreach (var point in points)
                {
                    vertices.Add(point); normals.Add(normal.normalized);
                    uv.Add(new Vector2(point[grainAxis] * .75f + .5f, point[otherAxis] * .75f + .5f));
                }
                for (int i = 1; i < points.Length - 1; i++) triangles.AddRange(new[] { start, start + i, start + i + 1 });
            };
            // Six broad planes, twelve narrow edge planes and eight corner cuts.
            for (int axis = 0; axis < 3; axis++) foreach (int sign in new[] { -1, 1 })
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                var points = new Vector3[4];
                for (int i = 0; i < 4; i++)
                {
                    points[i][axis] = sign * half[axis];
                    points[i][u] = (i == 0 || i == 3 ? -1 : 1) * inner[u];
                    points[i][v] = (i < 2 ? -1 : 1) * inner[v];
                }
                var normal = Vector3.zero; normal[axis] = sign; face(points, normal);
            }
            for (int axis = 0; axis < 3; axis++) foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 })
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                var points = new Vector3[4];
                for (int i = 0; i < 4; i++)
                {
                    points[i][axis] = (i < 2 ? -1 : 1) * inner[axis];
                    bool first = i == 0 || i == 3;
                    points[i][u] = a * (first ? half[u] : inner[u]);
                    points[i][v] = b * (first ? inner[v] : half[v]);
                }
                var normal = Vector3.zero; normal[u] = a; normal[v] = b; face(points, normal);
            }
            foreach (int x in new[] { -1, 1 }) foreach (int y in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 })
                face(new[] { new Vector3(x * half.x, y * inner.y, z * inner.z), new Vector3(x * inner.x, y * half.y, z * inner.z), new Vector3(x * inner.x, y * inner.y, z * half.z) }, new Vector3(x, y, z));
            var mesh = new Mesh { name = "Ballista bevelled beam" };
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds();
            return mesh;
        }

        private sealed class Geometry
        {
            private readonly List<UnityEngine.Object> owned;
            public Geometry(List<UnityEngine.Object> owned) { this.owned = owned; }
        public void Primitive(Transform root, PrimitiveType type, string name, Vector3 p, Vector3 size, Quaternion rotation, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.localPosition = p;
            go.transform.localRotation = rotation;
            if (type == PrimitiveType.Cube)
            {
                var mesh = BevelBox(size);
                owned.Add(mesh);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                go.transform.localScale = Vector3.one;
            }
            else go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        public void Cylinder(Transform root, string name, Vector3 p, float radius, float length, Material material)
        {
            Primitive(root, PrimitiveType.Cylinder, name, p, new Vector3(radius * 2, length / 2, radius * 2), Quaternion.Euler(90, 0, 0), material);
        }

        public void Beam(Transform root, string name, Vector3 a, Vector3 b, float thickness, Material material)
        {
            Primitive(root, PrimitiveType.Cylinder, name, (a + b) / 2, new Vector3(thickness, Vector3.Distance(a, b) / 2, thickness),
                Quaternion.FromToRotation(Vector3.up, b - a), material);
        }
        }
    }
}
