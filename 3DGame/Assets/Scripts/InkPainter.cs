using System.Collections.Generic;

using UnityEngine;

public class InkPainter : MonoBehaviour

{

    [Header("インクのPrefab(単色)")]

    public GameObject inkPrefab;

    public LayerMask surfaceMask = ~0;

    [Header("軌跡")]

    public float dropDistance = 0.3f;

    public Vector2 trailScale = new Vector2(0.3f, 0.6f);

    public float surfaceOffset = 0.01f;

    public float contactTolerance = 0.08f;

    [Header("衝突時の飛び散り")]

    public float splashMinSpeed = 2.0f;

    public int splashCount = 10;

    public float splashRadius = 1.2f;

    public Vector2 splashScale = new Vector2(0.2f, 0.8f);

    [Header("追従")]

    [Tooltip("ONなら、当たった面のオブジェクトの子にして一緒に動かす")]

    public bool parentToSurface = true;

    Vector3 lastDropPos;

    Collider myCollider;

    SphereCollider sphere;

    readonly List<RaycastHit> tmpHits = new List<RaycastHit>();

    float Radius

    {

        get

        {

            if (sphere != null)

            {

                Vector3 s = transform.lossyScale;

                return sphere.radius * Mathf.Max(s.x, s.y, s.z);

            }

            return myCollider.bounds.extents.x;

        }

    }

    Vector3 Center => sphere != null ? transform.TransformPoint(sphere.center) : myCollider.bounds.center;

    void Start()

    {

        myCollider = GetComponent<Collider>();

        sphere = myCollider as SphereCollider;

        lastDropPos = transform.position;

    }

    bool Consume(float cost)

    {

        var gm = GameManager.Instance;

        return gm == null || gm.TryConsumeInk(cost);

    }

    float TrailCost => GameManager.Instance != null ? GameManager.Instance.trailCost : 0f;

    float SplashCost => GameManager.Instance != null ? GameManager.Instance.splashCost : 0f;

    // ---------- 軌跡 ----------

    void OnCollisionStay(Collision collision)

    {

        if ((transform.position - lastDropPos).sqrMagnitude < dropDistance * dropDistance) return;

        tmpHits.Clear();

        for (int i = 0; i < collision.contactCount; i++)

            if (TryGetSurface(collision.GetContact(i), out RaycastHit hit)) tmpHits.Add(hit);

        if (tmpHits.Count == 0) return;

        if (!Consume(TrailCost)) return;

        foreach (var h in tmpHits) PlaceInk(h, Random.Range(trailScale.x, trailScale.y));

        lastDropPos = transform.position;

    }

    // ---------- 衝突の飛び散り ----------

    void OnCollisionEnter(Collision collision)

    {

        if (collision.relativeVelocity.magnitude < splashMinSpeed) return;

        for (int c = 0; c < collision.contactCount; c++)

        {

            if (!TryGetSurface(collision.GetContact(c), out RaycastHit baseHit)) continue;

            if (!Consume(SplashCost)) return;

            Vector3 n = baseHit.normal;

            Vector3 t1 = Vector3.Cross(n, Vector3.up);

            if (t1.sqrMagnitude < 0.001f) t1 = Vector3.Cross(n, Vector3.right);

            t1.Normalize();

            Vector3 t2 = Vector3.Cross(n, t1);

            for (int i = 0; i < splashCount; i++)

            {

                Vector2 r = Random.insideUnitCircle * splashRadius;

                Vector3 origin = baseHit.point + n * 0.5f + t1 * r.x + t2 * r.y;

                if (RaycastNearest(origin, -n, 1.5f, out RaycastHit h))

                    PlaceInk(h, Random.Range(splashScale.x, splashScale.y));

            }

            PlaceInk(baseHit, Random.Range(trailScale.x, trailScale.y));

            break;

        }

    }

    bool TryGetSurface(ContactPoint cp, out RaycastHit hit)

    {

        hit = default;

        Vector3 center = Center;

        Vector3 toContact = cp.point - center;

        float dist = toContact.magnitude;

        if (dist > Radius + contactTolerance) return false;

        if (dist < 0.0001f) return false;

        Vector3 dir = toContact / dist;

        Vector3 origin = center + dir * (Radius * 0.5f);

        return RaycastNearest(origin, dir, Radius * 0.5f + contactTolerance + 0.1f, out hit);

    }

    bool RaycastNearest(Vector3 origin, Vector3 dir, float maxDist, out RaycastHit best)

    {

        best = default;

        float min = float.MaxValue;

        bool found = false;

        var hits = Physics.RaycastAll(origin, dir, maxDist, surfaceMask, QueryTriggerInteraction.Ignore);

        foreach (var h in hits)

        {

            if (h.collider == myCollider) continue;

            if (h.distance < min) { min = h.distance; best = h; found = true; }

        }

        return found;

    }

    // ---------- インク生成(消さずに残す) ----------

    void PlaceInk(RaycastHit hit, float scale)

    {

        if (inkPrefab == null) return;

        Vector3 pos = hit.point + hit.normal * surfaceOffset;

        Quaternion rot = Quaternion.AngleAxis(Random.Range(0f, 360f), hit.normal)

                       * Quaternion.LookRotation(-hit.normal);

        GameObject ink = Instantiate(inkPrefab, pos, rot);

        if (parentToSurface && hit.transform != null && hit.transform != transform)

        {

            ink.transform.SetParent(hit.transform, true); // ワールド位置・向きを維持

            SetWorldScale(ink.transform, hit.transform, scale);

        }

        else

        {

            ink.transform.localScale = new Vector3(scale, scale, 1f);

        }

    }

    // 親のスケールに関係なく、ワールドでの大きさが scale になるように localScale を決める

    static void SetWorldScale(Transform ink, Transform parent, float scale)

    {

        Vector3 ps = parent.lossyScale;

        float Eff(Vector3 localAxis)

        {

            // インクの各軸が、親のどの軸の方向を向いているかを見て、伸び率を求める

            Vector3 d = parent.InverseTransformDirection(ink.TransformDirection(localAxis)).normalized;

            float x = d.x * ps.x, y = d.y * ps.y, z = d.z * ps.z;

            return Mathf.Max(0.0001f, Mathf.Sqrt(x * x + y * y + z * z));

        }

        ink.localScale = new Vector3(

            scale / Eff(Vector3.right),

            scale / Eff(Vector3.up),

            1f / Eff(Vector3.forward));

    }

}
