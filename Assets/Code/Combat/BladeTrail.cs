using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class BladeTrail : MonoBehaviour
{
    [SerializeField] Transform endpointA;
    [SerializeField] Transform endpointB;
    [SerializeField, Min(0.01f)] float lifetime = 0.2f;
    [SerializeField, Min(0.001f)] float minSampleDistance = 0.025f;
    [SerializeField, ColorUsage(true, true)] Color trailColor = new Color(0.2f, 1f, 1.5f, 0.8f);

    const int MaxSamples = 128;

    readonly struct Sample
    {
        public readonly Vector3 a, b;
        public readonly float time;

        public Sample(Vector3 a, Vector3 b, float time)
        {
            this.a = a;
            this.b = b;
            this.time = time;
        }
    }

    // 采样存世界坐标，每帧转换到 Mesh 所在物体的局部空间。
    readonly List<Sample> samples = new(MaxSamples);
    readonly List<Vector3> vertices = new(MaxSamples * 2);
    readonly List<Vector2> uvs = new(MaxSamples * 2);
    readonly List<Color> colors = new(MaxSamples * 2);
    readonly List<int> triangles = new((MaxSamples - 1) * 6);
    Mesh mesh;
    MeshRenderer meshRenderer;
    bool emitting;

    void Awake()
    {
        mesh = new Mesh { name = "Blade Trail (Runtime)" };
        mesh.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh = mesh;
        meshRenderer = GetComponent<MeshRenderer>();
        meshRenderer.enabled = false;
    }

    public void BeginTrail()
    {
        if (!isActiveAndEnabled || emitting) return;
        samples.Clear();
        mesh.Clear();
        meshRenderer.enabled = false;
        emitting = true;
    }

    public void EndTrail() => emitting = false;

    void LateUpdate()
    {
        if (!emitting && samples.Count == 0) return;

        float now = Time.time;
        int expired = 0;
        while (expired < samples.Count && now - samples[expired].time >= lifetime)
            expired++;
        if (expired > 0) samples.RemoveRange(0, expired);

        if (emitting) AddSample(now);
        RebuildMesh(now);
    }

    void AddSample(float now)
    {
        Vector3 a = endpointA.position;
        Vector3 b = endpointB.position;
        if (samples.Count > 0)
        {
            var last = samples[samples.Count - 1];
            float distanceSquared = minSampleDistance * minSampleDistance;
            if ((a - last.a).sqrMagnitude < distanceSquared &&
                (b - last.b).sqrMagnitude < distanceSquared) return;
        }

        if (samples.Count == MaxSamples) samples.RemoveAt(0);
        samples.Add(new Sample(a, b, now));
    }

    void RebuildMesh(float now)
    {
        mesh.Clear();
        if (samples.Count < 2)
        {
            meshRenderer.enabled = false;
            if (!emitting) samples.Clear();
            return;
        }

        vertices.Clear();
        uvs.Clear();
        colors.Clear();
        triangles.Clear();

        for (int i = 0; i < samples.Count; i++)
        {
            Sample sample = samples[i];
            float freshness = Mathf.Clamp01(1f - (now - sample.time) / lifetime);
            Color color = trailColor;
            color.a *= freshness;

            vertices.Add(transform.InverseTransformPoint(sample.a));
            vertices.Add(transform.InverseTransformPoint(sample.b));
            uvs.Add(new Vector2(freshness, 0f));
            uvs.Add(new Vector2(freshness, 1f));
            colors.Add(color);
            colors.Add(color);

            // 相邻两次采样的四个顶点组成两个三角形。
            if (i == 0) continue;
            int v = i * 2;
            triangles.Add(v - 2);
            triangles.Add(v - 1);
            triangles.Add(v);
            triangles.Add(v);
            triangles.Add(v - 1);
            triangles.Add(v + 1);
        }

        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0, true);
        meshRenderer.enabled = true;
    }

    void OnDisable()
    {
        emitting = false;
        samples.Clear();
        if (mesh != null) mesh.Clear();
        if (meshRenderer != null) meshRenderer.enabled = false;
    }

    void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
    }
}
