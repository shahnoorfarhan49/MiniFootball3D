using UnityEngine;
using UnityEngine.Rendering;

namespace MiniFootball
{
    [DisallowMultipleComponent]
    public sealed class VenueAtmosphere : MonoBehaviour
    {
        public MeshFilter GoalNet;
        public MeshFilter Standard;
        public Material FlagMaterial;

        const int Flags = 32;
        readonly Matrix4x4[] poses = new Matrix4x4[Flags];
        readonly Vector3[] anchors = new Vector3[Flags];
        static VenueAtmosphere live;
        Mesh net;
        Vector3[] rest, displaced;
        float[] flex;
        float netTime;
        bool rippling;

        void Awake()
        {
            live = this;
            for (int i = 0; i < Flags; i++)
            {
                int group = i % 4;
                float side = (group & 1) == 0 ? -1 : 1;
                int row = (i / 4) % 3 + 2;
                float along = ((i / 4) - 3.5f) * (group < 2 ? 4.6f : 3f);
                float depth = row * .74f;
                float height = .64f + row * .37f + .4f;
                anchors[i] = group < 2 ? new Vector3(side * (16.65f + depth), height, along) :
                    new Vector3(along, height, side * (24.2f + depth));
            }
        }

        public static void Goal(Vector3 position)
        {
            if (live != null && live.GoalNet != null) live.StartRipple(position);
        }

        void StartRipple(Vector3 worldPoint)
        {
            if (!net)
            {
                net = GoalNet.mesh;
                net.MarkDynamic();
                rest = net.vertices;
                displaced = (Vector3[])rest.Clone();
                flex = new float[rest.Length];
                Bounds bounds = net.bounds;
                bounds.Expand(new Vector3(0, 0, 1.2f));
                net.bounds = bounds;
            }
            Vector3 hit = GoalNet.transform.InverseTransformPoint(worldPoint);
            float sign = Mathf.Sign(hit.z);
            for (int i = 0; i < rest.Length; i++)
            {
                Vector3 p = rest[i];
                float slack = Mathf.Clamp01((sign * p.z - FootballArt.HalfLength) / 1.15f);
                float pinnedEdges = Mathf.Clamp01((FootballArt.GoalHalf - Mathf.Abs(p.x)) * 2.6f)
                    * Mathf.Clamp01((FootballArt.GoalHeight - p.y) * 4) * Mathf.Clamp01(p.y * 5);
                float dx = p.x - hit.x, dy = p.y - hit.y;
                flex[i] = sign * slack * pinnedEdges * Mathf.Exp(-.48f * (dx * dx + dy * dy));
            }
            netTime = 0;
            rippling = true;
        }

        void LateUpdate()
        {
            if (rippling && Time.deltaTime > 0)
            {
                netTime += Time.deltaTime;
                float lift = .7f * Mathf.Exp(-4.3f * netTime) * Mathf.Sin(19 * netTime);
                if (netTime >= 1.2f) { lift = 0; rippling = false; }
                for (int i = 0; i < rest.Length; i++) displaced[i].z = rest[i].z + flex[i] * lift;
                net.SetVertices(displaced, 0, displaced.Length, MeshUpdateFlags.DontRecalculateBounds);
            }

            if (!Standard || !FlagMaterial) return;
            int count = MatchPresentation.Preset == 2 ? Flags : MatchPresentation.Preset == 1 ? 16 : 4;
            bool instanced = SystemInfo.supportsInstancing && FlagMaterial.enableInstancing;
            if (!instanced) count = Mathf.Min(count, 4);
            float t = Time.time;
            var batch = new RenderParams(FlagMaterial)
            {
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                lightProbeUsage = LightProbeUsage.Off,
                layer = gameObject.layer
            };
            Matrix4x4 root = transform.localToWorldMatrix;
            for (int i = 0; i < count; i++)
            {
                float wind = Mathf.Sin(t * 2.4f + anchors[i].z * .23f + anchors[i].x * .16f);
                float facing = i % 4 < 2 ? 90f : 0f;
                var rotation = Quaternion.Euler(5 * wind, facing + 13 * wind, 9 * Mathf.Sin(t * 1.6f + i));
                poses[i] = root * Matrix4x4.TRS(anchors[i], rotation, Vector3.one);
                if (!instanced) Graphics.RenderMesh(batch, Standard.sharedMesh, 0, poses[i]);
            }
            if (instanced) Graphics.RenderMeshInstanced(batch, Standard.sharedMesh, 0, poses, count);
        }

        void OnDestroy()
        {
            if (live == this) live = null;
            if (net != null) Destroy(net);
        }
    }
}
