using UnityEngine;

namespace ArcanoDungeon.Features.Loot.Behaviours
{
    /// <summary>
    /// Aura sagrada con un contorno que marca su alcance en el suelo.
    /// </summary>
    public class HolyFireAuraPassive : MonoBehaviour
    {
        float radius = 3f;
        float tickSeconds = 0.5f;
        int damage = 8;

        float nextTick;
        const int RingSegments = 64;
        LineRenderer ring;
        Material ringMaterial;
        readonly RaycastHit[] groundHits = new RaycastHit[16];
        static readonly Collider[] Buffer = new Collider[32];

        public void Configure(ItemData item)
        {
            if (item == null)
                return;
            radius = item.holyAuraRadius;
            tickSeconds = Mathf.Max(0.15f, item.holyAuraTickSeconds);
            damage = item.holyAuraDamage;
            RefreshRingRadius();
        }

        public void AddStack(ItemData item)
        {
            damage += item != null ? Mathf.Max(4, item.holyAuraDamage) : 8;
            radius += 0.4f;
            tickSeconds = Mathf.Max(0.18f, tickSeconds * 0.9f);
            RefreshRingRadius();
        }

        void Start()
        {
            var shader = Shader.Find("Sprites/Default");
            if (shader == null)
                return;

            var visual = new GameObject("HolyAuraGroundRing");
            visual.transform.SetParent(transform, false);
            visual.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            ring = visual.AddComponent<LineRenderer>();
            ringMaterial = new Material(shader);
            ring.sharedMaterial = ringMaterial;
            ring.useWorldSpace = false;
            ring.alignment = LineAlignment.TransformZ;
            ring.loop = true;
            ring.widthMultiplier = 0.055f;
            ring.startColor = ring.endColor = new Color(1f, 0.77f, 0.32f, 0.75f);
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows = false;
            ring.positionCount = RingSegments;
            RefreshRingRadius();
            LateUpdate();
        }

        void RefreshRingRadius()
        {
            if (ring == null)
                return;
            for (int i = 0; i < RingSegments; i++)
            {
                float angle = i * Mathf.PI * 2f / RingSegments;
                ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
            }
        }

        void LateUpdate()
        {
            if (ring == null)
                return;

            Vector3 origin = transform.position + Vector3.up * 0.4f;
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, groundHits, 8f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = groundHits[i];
                if (hit.distance >= nearest || hit.normal.y < 0.5f || hit.transform.IsChildOf(transform)
                    || hit.collider.GetComponentInParent<EnemyHealth>() != null)
                    continue;
                nearest = hit.distance;
            }

            ring.enabled = !float.IsPositiveInfinity(nearest);
            if (ring.enabled)
                ring.transform.SetPositionAndRotation(origin + Vector3.up * (0.035f - nearest), Quaternion.Euler(90f, 0f, 0f));
        }

        void OnDisable()
        {
            if (ring != null)
                ring.enabled = false;
        }

        void OnDestroy()
        {
            if (ring != null)
                Destroy(ring.gameObject);
            if (ringMaterial != null)
                Destroy(ringMaterial);
        }

        void Update()
        {
            if (Time.time < nextTick)
                return;

            nextTick = Time.time + tickSeconds;
            Vector3 center = transform.position + Vector3.up * 0.5f;
            int count = Physics.OverlapSphereNonAlloc(center, radius, Buffer, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var col = Buffer[i];
                if (col == null)
                    continue;
                var enemy = col.GetComponentInParent<EnemyHealth>();
                if (enemy == null || enemy.IsDead)
                    continue;
                enemy.TakeDamage(damage);
            }
        }
    }
}
