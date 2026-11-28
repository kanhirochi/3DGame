using System.Collections.Generic;

using UnityEngine;

public class InkPainter : MonoBehaviour

{

    [Header("インクのPrefab")]

    public GameObject inkPrefab;

    public LayerMask surfaceMask = ~0;      // 床・壁のレイヤー(ボール自身は外すのが理想)

    [Header("軌跡")]

    public float dropDistance = 0.3f;

    public Vector2 trailScale = new Vector2(0.3f, 0.6f);

    public float surfaceOffset = 0.01f;     // 面から浮かせる量(Zファイト防止)

    public float contactTolerance = 0.08f;  // 接触点がボール表面からこれ以上離れていたら無視

    [Header("衝突時の飛び散り")]

    public float splashMinSpeed = 2.0f;

    public int splashCount = 10;

    public float splashRadius = 1.2f;

    public Vector2 splashScale = new Vector2(0.2f, 0.8f);

    [Header("インク総数の上限(古い順に消す)")]

    public int maxInk = 600;

    Vector3 lastDropPos;

    Collider myCollider;

    SphereCollider sphere;

    readonly Queue<GameObject> inkQueue = new Queue<GameObject>();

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

    // 接触中(空中では呼ばれない+ゴースト接触は弾く)

    void OnCollisionStay(Collision collision)

    {

        if ((transform.position - lastDropPos).sqrMagnitude < dropDistance * dropDistance) return;

        bool placed = false;

        for (int i = 0; i < collision.contactCount; i++)

        {

            if (!TryGetSurface(collision.GetContact(i), out RaycastHit hit)) continue;

            PlaceInk(hit, Random.Range(trailScale.x, trailScale.y));

            placed = true;

        }

        if (placed) lastDropPos = transform.position;

    }

    // 衝突の瞬間:接触面(床でも壁でも)の接平面に沿って飛び散らせる

    void OnCollisionEnter(Collision collision)

    {

        if (collision.relativeVelocity.magnitude < splashMinSpeed) return;

        for (int c = 0; c < collision.contactCount; c++)

        {

            if (!TryGetSurface(collision.GetContact(c), out RaycastHit baseHit)) continue;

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

            break; // 1接触点で十分(複数面同時なら外してもOK)

        }

    }

    // ボール中心→接触点方向にレイを撃って、実際の面の位置・法線を得る

    bool TryGetSurface(ContactPoint cp, out RaycastHit hit)

    {

        hit = default;

        Vector3 center = Center;

        Vector3 toContact = cp.point - center;

        float dist = toContact.magnitude;

        // 接触点がボール表面から離れている=ゴースト接触

        if (dist > Radius + contactTolerance) return false;

        if (dist < 0.0001f) return false;

        Vector3 dir = toContact / dist;

        Vector3 origin = center + dir * (Radius * 0.5f); // ボール内側から撃つ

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

    void PlaceInk(RaycastHit hit, float scale)

    {

        if (inkPrefab == null) return;

        Vector3 pos = hit.point + hit.normal * surfaceOffset;

        // QuadのZ+を面の奥へ向ける(=表側(-Z)が法線方向を向く)

        Quaternion rot = Quaternion.AngleAxis(Random.Range(0f, 360f), hit.normal)

                       * Quaternion.LookRotation(-hit.normal);

        GameObject ink = Instantiate(inkPrefab, pos, rot);

        ink.transform.localScale = new Vector3(scale, scale, 1f);

        inkQueue.Enqueue(ink);

        if (inkQueue.Count > maxInk)

        {

            var old = inkQueue.Dequeue();

            if (old != null) Destroy(old);

        }

    }

}
