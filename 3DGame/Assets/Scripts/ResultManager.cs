using UnityEngine;

using UnityEngine.EventSystems;

using UnityEngine.InputSystem;

using UnityEngine.SceneManagement;

using UnityEngine.UI;

/// <summary>

/// ゴール／ゲームオーバーの表示とリトライを管理する

/// （空のオブジェクト「ResultManager」に付ける）

/// ・パネルにアニメーション（Animator）が付いていても、ゲーム停止中に再生される

/// ・結果表示中は、決定ボタン（コントローラーの A / ×、キーボードの Enter など）でリトライできる

/// </summary>

public class ResultManager : MonoBehaviour

{

    public static ResultManager Instance { get; private set; }

    [Header("ゴール時に出すUI（パネル）")]

    [SerializeField] GameObject goalPanel;

    [Header("ゲームオーバー時に出すUI（パネル）")]

    [SerializeField] GameObject gameOverPanel;

    [Header("リトライボタン（ゴール側）")]

    [SerializeField] Button goalRetryButton;

    [Header("リトライボタン（ゲームオーバー側）")]

    [SerializeField] Button gameOverRetryButton;

    [Header("アニメーション -- パネルの Animator に作った Trigger 名（無ければ空でOK）")]

    [SerializeField] string showTriggerName = "Show";

    [Header("決定ボタンの入力を受け付けるまでの待ち時間（秒）")]

    [SerializeField] float inputDelay = 0.5f;

    InputAction submitAction;   // UI/Submit（決定ボタン）

    bool isFinished;            // 二重判定を防ぐ

    bool isRetrying;            // リトライの二重実行を防ぐ

    float finishedTime;         // 結果を表示した時刻（止まった時間に影響されない）

    void Awake()

    {

        Instance = this;

        Time.timeScale = 1f; // リトライ後に止まったままにならないようにする

        submitAction = InputSystem.actions.FindAction("UI/Submit");

        // 最初は両方とも隠す

        if (goalPanel != null) goalPanel.SetActive(false);

        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        // ボタンに処理を登録する

        if (goalRetryButton != null) goalRetryButton.onClick.AddListener(Retry);

        if (gameOverRetryButton != null) gameOverRetryButton.onClick.AddListener(Retry);

    }

    void OnEnable()

    {

        if (submitAction != null && !submitAction.enabled)

        {

            submitAction.Enable();

        }

    }

    void OnDestroy()

    {

        if (Instance == this) Instance = null;

    }

    /// <summary>

    /// 結果表示中に、決定ボタンが押されたらリトライする

    /// </summary>

    void Update()

    {

        if (!isFinished || isRetrying || submitAction == null)

        {

            return;

        }

        // 表示直後の誤入力（ジャンプ連打など）で、すぐリトライしないようにする

        if (Time.unscaledTime - finishedTime < inputDelay)

        {

            return;

        }

        if (submitAction.WasPressedThisFrame())

        {

            Retry();

        }

    }

    /// <summary>ゴールしたとき</summary>

    public void ShowGoal()

    {

        Finish(goalPanel, goalRetryButton);

    }

    /// <summary>ゲームオーバーになったとき</summary>

    public void ShowGameOver()

    {

        Finish(gameOverPanel, gameOverRetryButton);

    }

    void Finish(GameObject panel, Button retryButton)

    {

        if (isFinished) return;

        isFinished = true;

        finishedTime = Time.unscaledTime;

        if (panel != null)

        {

            panel.SetActive(true);

            PlayPanelAnimation(panel);

        }

        // コントローラーでボタンが選ばれた状態にする

        if (retryButton != null && EventSystem.current != null)

        {

            EventSystem.current.SetSelectedGameObject(retryButton.gameObject);

        }

        // ゲームを止めて、ボタンを押せるようにマウスを出す

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;

        Cursor.visible = true;

    }

    /// <summary>

    /// パネルの Animator を、ゲーム停止中でも動くようにして再生する

    /// </summary>

    void PlayPanelAnimation(GameObject panel)

    {

        if (!panel.TryGetComponent(out Animator anim)) return;

        // Time.timeScale = 0 でも動くようにする

        anim.updateMode = AnimatorUpdateMode.UnscaledTime;

        // Trigger が指定されていて、実際に存在する場合だけ発動する

        if (string.IsNullOrEmpty(showTriggerName)) return;

        foreach (AnimatorControllerParameter p in anim.parameters)

        {

            if (p.type == AnimatorControllerParameterType.Trigger && p.name == showTriggerName)

            {

                anim.SetTrigger(showTriggerName);

                break;

            }

        }

    }

    /// <summary>シーンを読み込み直してやり直す</summary>

    public void Retry()

    {

        if (isRetrying) return;

        isRetrying = true;

        Time.timeScale = 1f;

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

    }

}
