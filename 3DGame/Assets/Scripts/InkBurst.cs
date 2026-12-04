using System.Collections;

using System.Collections.Generic;

using UnityEngine;

using UnityEngine.Events;

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER

using UnityEngine.InputSystem;

#endif

public class InkBurst : MonoBehaviour

{

    [Header("インク")]

    [Tooltip("空ならInkPainterのPrefabを借りる")]

    public GameObject inkPrefab;

    public LayerMask surfaceMask = ~0;

    public float surfaceOffset = 0.01f;

    [Header("バースト")]

    public float cooldown = 3f;

    [Tooltip("撒き散らす範囲(半径m)")]

    public float radius = 10f;

    [Tooltip("光線の本数。間引く前提で多めに")]

    [Range(1, 800)] public int rayCount = 350;

    [Tooltip("1回で出すPrefabの上限")]

    public int maxPrefabs = 100;

    [Range(0f, 1f)] public float jitter = 0.15f;

    [Tooltip("インク同士の最小間隔(m)")]

    public float minSpacing = 0.9f;

    public Vector2 scale = new Vector2(1.0f, 1.8f);

    public bool scaleFalloff = true;

    public AnimationCurve falloffCurve = AnimationCurve.Linear(0, 0.8f, 1, 1.4f);

    [Tooltip("波紋のように広がる秒数(0なら一瞬)")]

    public float spreadSeconds = 0.25f;

    [Header("追従")]

    [Tooltip("ONなら、当たった面のオブジェクトの子にして一緒に動かす")]

    public bool parentToSurface = true;

    [Header("インク総数の上限(バースト分のみ)")]

    public int maxInk = 800;

    [Header("入力")]

    public bool useKeyboard = true;

    public bool useGamepad = true;

    [Header("イベント")]

    public UnityEvent onBurst;

    public UnityEvent onBurstFailed;

    // 広がる演出中に床が動いても、当たった面に正しく付くよう、面のローカル座標で保持する

    struct Spot

    {

        public Transform surface;

        public Vector3 localPoint;

        public Vector3 localNormal;

        public float distance;

        public Vector3 worldPoint;

        public Vector3 worldNormal;

    }

    InkPainter painter;

    Collider myCollider;

    SphereCollider sphere;

    float cooldownTimer;

    readonly Queue<GameObject> inkQueue = new Queue<GameObject>();

    public float CooldownRemaining => Mathf.Max(0f, cooldownTimer);

    public float Cooldown01 => cooldown <= 0f ? 0f : Mathf.Clamp01(cooldownTimer / cooldown);

    Vector3 Center => sphere != null ? transform.TransformPoint(sphere.center) : myCollider.bounds.center;

    void Start()

    {

        myCollider = GetComponent<Collider>();

        sphere = myCollider as SphereCollider;

        painter = GetComponent<InkPainter>();

        if (inkPrefab == null && painter != null) inkPrefab = painter.inkPrefab;

    }

    void Update()

    {

        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

        if (BurstPressed()) TryBurst();

    }

    bool BurstPressed()

    {

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER

        bool key = useKeyboard && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;

        bool pad = useGamepad && Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame;

        return key || pad;

#else

        bool key = useKeyboard && Input.GetKeyDown(KeyCode.F);

        bool pad = useGamepad && Input.GetKeyDown(KeyCode.JoystickButton2);

        return key || pad;

#endif

    }

    bool Consume()

    {

        var gm = GameManager.Instance;

        return gm == null || gm.TryConsumeInk(gm.burstCost);

    }

    public bool TryBurst()

    {

        if (cooldownTimer > 0f || inkPrefab == null) { onBurstFailed?.Invoke(); return false; }

        if (!Consume()) { onBurstFailed?.Invoke(); return false; }

        cooldownTimer = cooldown;

        Vector3 center = Center;

        Quaternion spin = Random.rotation;

        var hits = new List<RaycastHit>(rayCount);

        for (int i = 0; i < rayCount; i++)

        {

            Vector3 dir = spin * Fibonacci(i, rayCount);

            if (jitter > 0f) dir = (dir + Random.insideUnitSphere * jitter).normalized;

            if (RaycastNearest(center, dir, radius, out RaycastHit h)) hits.Add(h);

        }

        hits = FilterBySpacing(hits);

        while (hits.Count > maxPrefabs) hits.RemoveAt(Random.Range(0, hits.Count));

        hits.Sort((a, b) => a.distance.CompareTo(b.distance));

        var spots = new List<Spot>(hits.Count);

        foreach (var h in hits) spots.Add(ToSpot(h));

        if (spreadSeconds > 0f) StartCoroutine(SpawnRoutine(spots));

        else foreach (var s in spots) PlaceInk(s, ScaleAt(s.distance));

        onBurst?.Invoke();

        return true;

    }

    Spot ToSpot(RaycastHit h)

    {

        var s = new Spot

        {

            surface = h.transform,

            distance = h.distance,

            worldPoint = h.point,

            worldNormal = h.normal

        };

        if (h.transform != null)

        {

            s.localPoint = h.transform.InverseTransformPoint(h.point);

            s.localNormal = h.transform.InverseTransformDirection(h.normal);

        }

        return s;

    }

    List<RaycastHit> FilterBySpacing(List<RaycastHit> src)

    {

        var result = new List<RaycastHit>();

        float sq = minSpacing * minSpacing;

        for (int i = src.Count - 1; i > 0; i--)

        {

            int j = Random.Range(0, i + 1);

            (src[i], src[j]) = (src[j], src[i]);

        }

        foreach (var h in src)

        {

            bool ok = true;

            foreach (var a in result)

            {

                if ((a.point - h.point).sqrMagnitude < sq) { ok = false; break; }

            }

            if (ok) result.Add(h);

        }

        return result;

    }

    IEnumerator SpawnRoutine(List<Spot> spots)

    {

        float t = 0f;

        int idx = 0;

        while (idx < spots.Count)

        {

            t += Time.deltaTime;

            while (idx < spots.Count && spots[idx].distance / radius * spreadSeconds <= t)

            {

                PlaceInk(spots[idx], ScaleAt(spots[idx].distance));

                idx++;

            }

            yield return null;

        }

    }

    float ScaleAt(float distance)

    {

        float s = Random.Range(scale.x, scale.y);

        if (scaleFalloff) s *= falloffCurve.Evaluate(Mathf.Clamp01(distance / radius));

        return s;

    }

    static Vector3 Fibonacci(int i, int n)

    {

        float y = 1f - 2f * (i + 0.5f) / n;

        float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));

        float theta = 2.39996323f * i;

        return new Vector3(Mathf.Cos(theta) * r, y, Mathf.Sin(theta) * r);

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

    void PlaceInk(Spot spot, float s)

    {

        bool attach = parentToSurface && spot.surface != null;

        // 面が動いている最中でも、当たった場所に付くよう現在の位置を再計算する

        Vector3 point = attach ? spot.surface.TransformPoint(spot.localPoint) : spot.worldPoint;

        Vector3 normal = attach ? spot.surface.TransformDirection(spot.localNormal).normalized : spot.worldNormal;

        Vector3 pos = point + normal * surfaceOffset;

        Quaternion rot = Quaternion.AngleAxis(Random.Range(0f, 360f), normal)

                       * Quaternion.LookRotation(-normal);

        GameObject ink = Instantiate(inkPrefab, pos, rot);

        if (attach)

        {

            ink.transform.SetParent(spot.surface, true); // ワールド位置・向きを維持

            SetWorldScale(ink.transform, spot.surface, s);

        }

        else

        {

            ink.transform.localScale = new Vector3(s, s, 1f);

        }

        inkQueue.Enqueue(ink);

        while (inkQueue.Count > maxInk)

        {

            var old = inkQueue.Dequeue();

            if (old != null) Destroy(old);

        }

    }

    static void SetWorldScale(Transform ink, Transform parent, float scale)

    {

        Vector3 ps = parent.lossyScale;

        float Eff(Vector3 localAxis)

        {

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
