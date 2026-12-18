using UnityEngine;
using UnityEngine.Rendering;

namespace RecordedRoom.Gameplay
{
    /// <summary>테이프 재생 때 소리가 난 자리에 잠깐 보이는 흔적 하나 (파동, 발자국, 형체).</summary>
    public class EchoMarker : MonoBehaviour
    {
        public enum Kind { Ring, Footprint, Ghost }

        const int RingSegments = 40;
        static readonly int ColorId = Shader.PropertyToID("_Color");

        LineRenderer ring;
        MeshRenderer footprint;
        MeshRenderer ghost;
        MaterialPropertyBlock block;
        Kind kind;
        Color color;
        float start;
        float duration;
        float maxRadius;
        float flicker;

        public static EchoMarker Create(Material material, Transform parent)
        {
            var go = new GameObject("EchoMarker");
            go.transform.SetParent(parent, false);
            var marker = go.AddComponent<EchoMarker>();
            marker.Build(material);
            go.SetActive(false);
            return marker;
        }

        void Build(Material material)
        {
            block = new MaterialPropertyBlock();

            var ringGo = new GameObject("Ring");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring = ringGo.AddComponent<LineRenderer>();
            ring.sharedMaterial = material;
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.alignment = LineAlignment.TransformZ;
            ring.widthMultiplier = 0.05f;
            ring.shadowCastingMode = ShadowCastingMode.Off;
            ring.receiveShadows = false;
            ring.positionCount = RingSegments;
            for (int i = 0; i < RingSegments; i++)
            {
                float a = i * Mathf.PI * 2f / RingSegments;
                ring.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f));
            }

            footprint = MakePrimitive(PrimitiveType.Quad, material, "Footprint");
            footprint.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            footprint.transform.localScale = new Vector3(0.15f, 0.34f, 1f);

            ghost = MakePrimitive(PrimitiveType.Capsule, material, "Ghost");
            ghost.transform.localScale = new Vector3(0.45f, 0.9f, 0.45f);
        }

        MeshRenderer MakePrimitive(PrimitiveType type, Material material, string name)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        public void PlayRing(Vector3 floorPos, float radius, Color c, float seconds)
        {
            maxRadius = radius;
            transform.rotation = Quaternion.identity;
            Begin(Kind.Ring, floorPos, c, seconds);
        }

        public void PlayFootprint(Vector3 floorPos, Vector3 direction, float sideOffset, Color c, float seconds)
        {
            direction.y = 0f;
            transform.rotation = direction.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(direction) : Quaternion.identity;
            footprint.transform.localPosition = new Vector3(sideOffset, 0.01f, 0f);
            Begin(Kind.Footprint, floorPos, c, seconds);
        }

        public void PlayGhost(Vector3 centerPos, Color c, float seconds, float flickerAmount)
        {
            flicker = flickerAmount;
            transform.rotation = Quaternion.identity;
            Begin(Kind.Ghost, centerPos, c, seconds);
        }

        void Begin(Kind k, Vector3 position, Color c, float seconds)
        {
            kind = k;
            color = c;
            start = Time.time;
            duration = Mathf.Max(0.05f, seconds);
            transform.position = position;
            ring.gameObject.SetActive(k == Kind.Ring);
            footprint.gameObject.SetActive(k == Kind.Footprint);
            ghost.gameObject.SetActive(k == Kind.Ghost);
            gameObject.SetActive(true);
            Apply(0f);
        }

        void Update()
        {
            float t = (Time.time - start) / duration;
            if (t >= 1f)
            {
                gameObject.SetActive(false);
                return;
            }
            Apply(t);
        }

        void Apply(float t)
        {
            Color c = color;
            switch (kind)
            {
                case Kind.Ring:
                    float eased = 1f - (1f - t) * (1f - t);
                    float r = Mathf.Lerp(0.15f, maxRadius, eased);
                    ring.transform.localScale = new Vector3(r, r, 1f);
                    c.a *= 1f - t;
                    ring.startColor = c;
                    ring.endColor = c;
                    break;
                case Kind.Footprint:
                    c.a *= 1f - t * t;
                    block.SetColor(ColorId, c);
                    footprint.SetPropertyBlock(block);
                    break;
                case Kind.Ghost:
                    float a = Mathf.Sin(t * Mathf.PI);
                    if (flicker > 0f && Random.value < flicker * 0.3f) a *= Random.Range(0.1f, 1f);
                    c.a *= a;
                    block.SetColor(ColorId, c);
                    ghost.SetPropertyBlock(block);
                    break;
            }
        }
    }
}
