using UnityEngine;

using UnityEngine.UI;

public class GameManager : MonoBehaviour

{

    public static GameManager Instance { get; private set; }

    [Header("インク量(%)")]

    public float maxInk = 100f;

    public float currentInk = 100f;

    [Header("消費量(%)")]

    public float trailCost = 0.3f;    // 移動の軌跡(1回)

    public float splashCost = 10f;    // 壁衝突の飛び散り(1回)

    public float burstCost = 15f;     // Fキーバースト(1回)

    [Header("UI")]

    public Image inkLiquid;           // InkLiquid(Filled/Vertical/Bottom)

    [Tooltip("大きいほどUIが素早く追従する")]

    public float fillSmoothSpeed = 8f;

    [Header("インク切れイラスト")]

    [Tooltip("インクが0の時に表示するオブジェクト(Canvas内のImageなど)")]

    public GameObject emptyIllustration;

    [Tooltip("ONならフェードで表示/非表示する")]

    public bool illustrationFade = true;

    [Tooltip("フェードの速さ(大きいほど速い)")]

    public float illustrationFadeSpeed = 6f;

    float displayFill;

    CanvasGroup illustrationGroup;

    public float InkRatio => maxInk <= 0f ? 0f : currentInk / maxInk;

    public bool HasInk => currentInk > 0f;

    void Awake()

    {

        if (Instance != null && Instance != this) { Destroy(gameObject); return; }

        Instance = this;

        currentInk = Mathf.Clamp(currentInk, 0f, maxInk);

        displayFill = InkRatio;

        ApplyFill();

        SetupIllustration();

    }

    void OnDestroy()

    {

        if (Instance == this) Instance = null;

    }

    void Update()

    {

        float target = InkRatio;

        float k = 1f - Mathf.Exp(-fillSmoothSpeed * Time.deltaTime);

        displayFill = Mathf.Lerp(displayFill, target, k);

        if (Mathf.Abs(displayFill - target) < 0.0005f) displayFill = target;

        ApplyFill();

        UpdateIllustration();

    }

    void ApplyFill()

    {

        if (inkLiquid != null) inkLiquid.fillAmount = displayFill;

    }

    // ---------- インク切れイラスト ----------

    void SetupIllustration()

    {

        if (emptyIllustration == null) return;

        illustrationGroup = emptyIllustration.GetComponent<CanvasGroup>();

        if (illustrationGroup == null)

            illustrationGroup = emptyIllustration.AddComponent<CanvasGroup>();

        // クリックなどを邪魔しないようにする

        illustrationGroup.interactable = false;

        illustrationGroup.blocksRaycasts = false;

        // 開始時の状態を即反映

        bool show = !HasInk;

        illustrationGroup.alpha = show ? 1f : 0f;

        emptyIllustration.SetActive(show);

    }

    void UpdateIllustration()

    {

        if (emptyIllustration == null || illustrationGroup == null) return;

        bool show = !HasInk;

        if (!illustrationFade)

        {

            illustrationGroup.alpha = 1f;

            if (emptyIllustration.activeSelf != show) emptyIllustration.SetActive(show);

            return;

        }

        if (show && !emptyIllustration.activeSelf) emptyIllustration.SetActive(true);

        float targetAlpha = show ? 1f : 0f;

        illustrationGroup.alpha = Mathf.MoveTowards(

            illustrationGroup.alpha, targetAlpha, illustrationFadeSpeed * Time.unscaledDeltaTime);

        // 完全に透明になったら非表示

        if (!show && illustrationGroup.alpha <= 0f && emptyIllustration.activeSelf)

            emptyIllustration.SetActive(false);

    }

    // ---------- インク消費・回復 ----------

    // 少しでも残っていれば、足りなくても1回だけ実行できる(インクオーバー)。

    public bool TryConsumeInk(float cost)

    {

        if (cost <= 0f) return true;

        if (currentInk <= 0f) return false;

        currentInk = Mathf.Max(0f, currentInk - cost);

        return true;

    }

    // インク回復アイテム用

    public void RecoverInk(float amount)

    {

        if (amount <= 0f) return;

        currentInk = Mathf.Min(maxInk, currentInk + amount);

    }

    public void SetFull() => currentInk = maxInk;

}
