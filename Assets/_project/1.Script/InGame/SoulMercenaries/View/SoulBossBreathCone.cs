using UnityEngine;

namespace SoulMercenaries
{
    // A complete rectangular flow texture projected from the emitter onto the actual ground sector.
    public sealed class SoulBossBreathCone : MonoBehaviour
    {
        const int Rings = 12, Slices = 32;
        SoulUnitView actor;
        SoulBossCast cast;
        SpriteRenderer animation;
        MeshRenderer surface;
        Mesh mesh;
        Vector3 origin, direction;
        Vector3 fixedEmitter;
        bool followsActor;
        float radius, angle;
        string socket;
        Rect? sourceRegion;
        readonly Vector3[] vertices = new Vector3[(Rings + 1) * (Slices + 1)];
        readonly Vector2[] uv = new Vector2[(Rings + 1) * (Slices + 1)];
        readonly Color[] colors = new Color[(Rings + 1) * (Slices + 1)];
        MaterialPropertyBlock properties;

        public void SetSourceRegion(Rect region) => sourceRegion = region;

        public void SetDirection(Vector2 heading) => direction = new Vector3(heading.x, -heading.y, 0).normalized;

        public void Setup(SoulUnitView source, Vector3 groundOrigin, Vector2 heading, float length, float degrees, string fromSocket = null)
        {
            properties = new MaterialPropertyBlock();
            actor = source; followsActor = source != null; cast = (source?.Unit as SoulMonster)?.BossCast;
            origin = groundOrigin; direction = new Vector3(heading.x, -heading.y, 0).normalized;
            radius = length; angle = degrees;
            socket = fromSocket;
            animation = GetComponent<SpriteRenderer>();
            fixedEmitter = animation.transform.position;
            animation.enabled = false;
            mesh = new Mesh { name = "Mouth-to-ground breath" }; mesh.MarkDynamic();
            var projection = new GameObject("Breath Surface", typeof(MeshFilter), typeof(MeshRenderer));
            projection.transform.SetParent(transform, false);
            projection.GetComponent<MeshFilter>().sharedMesh = mesh;
            surface = projection.GetComponent<MeshRenderer>();
            surface.sharedMaterial = animation.sharedMaterial;
            surface.sortingLayerID = animation.sortingLayerID; surface.sortingOrder = animation.sortingOrder;
            var triangles = new int[Rings * Slices * 6];
            int at = 0;
            for (int ring = 0; ring < Rings; ring++) for (int slice = 0; slice < Slices; slice++)
            {
                int a = ring * (Slices + 1) + slice, b = a + Slices + 1;
                triangles[at++] = a; triangles[at++] = b; triangles[at++] = a + 1;
                triangles[at++] = a + 1; triangles[at++] = b; triangles[at++] = b + 1;
            }
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
            mesh.vertices = vertices; mesh.triangles = triangles; mesh.colors = colors;
            LateUpdate();
        }

        void LateUpdate()
        {
            if (followsActor && actor == null || actor != null && !actor.Unit.Alive || cast != null && ((SoulMonster)actor.Unit).BossCast != cast)
            { Destroy(gameObject); return; }
            if (cast != null && cast.Elapsed >= cast.WindUp + cast.Action.ActiveTime)
            { Destroy(gameObject); return; }
            Vector3 mouth = actor == null ? fixedEmitter : socket == null ? actor.MouthPosition : actor.SocketPosition(socket);
            var sprite = animation.sprite;
            var rect = SoulFxSpriteUv.Frame(sprite, sourceRegion ?? SoulFxArt.ConeFlowRegion(sprite));
            for (int ring = 0; ring <= Rings; ring++) for (int slice = 0; slice <= Slices; slice++)
            {
                float distance = ring / (float)Rings, spread = slice / (float)Slices * 2 - 1;
                float radians = spread * angle * .5f * Mathf.Deg2Rad;
                Vector3 ray = new Vector3(direction.x * Mathf.Cos(radians) - direction.y * Mathf.Sin(radians),
                    direction.x * Mathf.Sin(radians) + direction.y * Mathf.Cos(radians), 0);
                int i = ring * (Slices + 1) + slice;
                vertices[i] = transform.InverseTransformPoint(Vector3.Lerp(mouth, origin, distance) + ray * (radius * distance));
                uv[i] = new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, distance), Mathf.Lerp(rect.yMin, rect.yMax, (spread + 1) * .5f));
                float edge = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.82f, 1, Mathf.Abs(spread)));
                float tip = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.86f, 1, distance));
                colors[i] = new Color(1, 1, 1, edge * tip);
            }
            mesh.vertices = vertices; mesh.uv = uv; mesh.colors = colors; mesh.RecalculateBounds();
            properties.SetTexture("_MainTex", sprite.texture);
            properties.SetColor("_Color", animation.color);
            surface.SetPropertyBlock(properties);
        }

        void OnDestroy()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
        }
    }

    internal static class SoulFxSpriteUv
    {
        // Sampling the exact far edge reads the next cell, including with point-filtered atlases.
        public static Rect Frame(Sprite sprite, Rect crop)
        {
            var r = sprite.textureRect;
            return new Rect((r.x + crop.x * r.width + .5f) / sprite.texture.width,
                (r.y + crop.y * r.height + .5f) / sprite.texture.height,
                Mathf.Max(0, crop.width * r.width - 1) / sprite.texture.width,
                Mathf.Max(0, crop.height * r.height - 1) / sprite.texture.height);
        }
    }
}
