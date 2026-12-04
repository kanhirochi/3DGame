using UnityEngine;

// UnityのInputSystemを使用する

using UnityEngine.InputSystem;

/// <summary>

/// ボールを AddForce で転がすスクリプト

/// 壁や地面（Ground レイヤー）にぶつかったとき、勢いに応じた音を鳴らす

/// </summary>

public class Player : MonoBehaviour

{

    [Header("転がり -- 力の強さ")]

    [SerializeField] float moveForce = 12f;

    [Header("転がり -- 速さの上限（抜け防止にも効く）")]

    [SerializeField] float maxSpeed = 10f;

    [Header("ジャンプ -- 一瞬の力（使わないなら 0）")]

    [SerializeField] float jumpImpulse = 5f;

    [Header("接地判定 -- 足元からの距離（ボール半径より少し大きめ）")]

    [SerializeField] float groundCheckDistance = 0.6f;

    [Header("接地判定・衝突音 -- 地面や壁とみなすレイヤー（Ground）")]

    [SerializeField] LayerMask groundLayers;

    [Header("カメラ（力を加える前方向の基準。未設定なら Main Camera）")]

    [SerializeField] Transform cameraTransform;

    [Header("衝突音 -- 鳴らす音")]

    [SerializeField] AudioClip hitClip;

    [Header("衝突音 -- 鳴らす最低の衝突の強さ（転がっているだけでは鳴らさない）")]

    [SerializeField] float minImpactSpeed = 2f;

    [Header("衝突音 -- この強さで最大音量になる")]

    [SerializeField] float maxImpactSpeed = 10f;

    [Header("衝突音 -- 最大音量")]

    [SerializeField, Range(0f, 1f)] float maxHitVolume = 1f;

    [Header("衝突音 -- 最小音量（弱い衝突のときの音量の割合）")]

    [SerializeField, Range(0f, 1f)] float minHitVolumeRate = 0.2f;

    [Header("衝突音 -- 連続で鳴らさない間隔（秒）")]

    [SerializeField] float hitSoundCooldown = 0.1f;

    [Header("衝突音 -- 音の高さのばらつき（0 でばらつきなし）")]

    [SerializeField, Range(0f, 0.3f)] float pitchRandomRange = 0.05f;

    Rigidbody rigidBody;

    AudioSource audioSource;

    InputAction moveAction;

    InputAction jumpAction;

    Vector2 moveInput;

    bool isGrounded;        // 地面に接しているか

    float lastHitSoundTime; // 最後に音を鳴らした時刻

    /// <summary>

    /// オブジェクトが読み込まれたとき、呼ばれる

    /// </summary>

    void Awake()

    {

        rigidBody = GetComponent<Rigidbody>();

        moveAction = InputSystem.actions.FindAction("Player/Move");

        jumpAction = InputSystem.actions.FindAction("Player/Jump");

        if (cameraTransform == null && Camera.main != null)

        {

            cameraTransform = Camera.main.transform;

        }

        // 音を鳴らす AudioSource（無ければ自動で追加する）

        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)

        {

            audioSource = gameObject.AddComponent<AudioSource>();

        }

        audioSource.playOnAwake = false;

        audioSource.spatialBlend = 0f; // 2D の音（距離で小さくならない）

    }

    /// <summary>

    /// オブジェクトやスクリプトが有効になった時

    /// </summary>

    void OnEnable()

    {

        moveAction.Enable();

        if (jumpAction != null)

        {

            jumpAction.Enable();

        }

    }

    /// <summary>

    /// オブジェクトやスクリプトが無効・消えるときに呼ばれる

    /// </summary>

    void OnDisable()

    {

        moveAction.Disable();

        if (jumpAction != null)

        {

            jumpAction.Disable();

        }

    }

    /// <summary>

    /// 毎フレーム呼ばれる

    /// </summary>

    void Update()

    {

        moveInput = moveAction.ReadValue<Vector2>();

        UpdateGrounded();

        TryJump();

    }

    /// <summary>

    /// 一定間隔で、物理の計算の前に呼ばれる

    /// </summary>

    void FixedUpdate()

    {

        // カメラの水平方向を基準に、前後左右の力の向きを作る

        Vector3 forward = cameraTransform.forward;

        Vector3 right = cameraTransform.right;

        forward.y = 0f;

        right.y = 0f;

        forward.Normalize();

        right.Normalize();

        Vector3 forceDir = forward * moveInput.y + right * moveInput.x;

        if (forceDir.sqrMagnitude > 1f)

        {

            forceDir.Normalize();

        }

        // 力を加えて転がす（Force = 継続的な加速）

        rigidBody.AddForce(forceDir * moveForce, ForceMode.Force);

        // 水平方向の速さだけ上限を掛ける（速すぎると抜けやすい）

        Vector3 velocity = rigidBody.linearVelocity;

        Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);

        if (horizontal.magnitude > maxSpeed)

        {

            horizontal = horizontal.normalized * maxSpeed;

            rigidBody.linearVelocity = new Vector3(horizontal.x, velocity.y, horizontal.z);

        }

    }

    /// <summary>

    /// 何かにぶつかった瞬間に呼ばれる（壁・着地どちらもここで鳴らす）

    /// </summary>

    void OnCollisionEnter(Collision collision)

    {

        // Ground レイヤー以外は無視する

        int layerBit = 1 << collision.gameObject.layer;

        if ((groundLayers.value & layerBit) == 0)

        {

            return;

        }

        PlayHitSound(collision.relativeVelocity.magnitude);

    }

    /// <summary>

    /// ぶつかった強さに応じた音量で、衝突音を鳴らす

    /// </summary>

    void PlayHitSound(float impactSpeed)

    {

        if (hitClip == null)

        {

            return;

        }

        // 弱い衝突（転がっているだけ・細かいバウンド）では鳴らさない

        if (impactSpeed < minImpactSpeed)

        {

            return;

        }

        // 短時間に連続で鳴りすぎないようにする

        if (Time.time - lastHitSoundTime < hitSoundCooldown)

        {

            return;

        }

        lastHitSoundTime = Time.time;

        // 強いほど大きい音にする（最低〜最大の間で 0〜1 に変換）

        float t = Mathf.InverseLerp(minImpactSpeed, maxImpactSpeed, impactSpeed);

        float volume = Mathf.Lerp(minHitVolumeRate, 1f, t) * maxHitVolume;

        // 毎回少しだけ音の高さを変えて、単調に聞こえないようにする

        audioSource.pitch = 1f + Random.Range(-pitchRandomRange, pitchRandomRange);

        audioSource.PlayOneShot(hitClip, volume);

    }

    /// <summary>

    /// 真下に短い線を飛ばし、地面レイヤーに当たっていれば接地とする

    /// </summary>

    void UpdateGrounded()

    {

        // 球の中心から少し下へ Ray を飛ばす（自分の Collider に当たらないよう、少し外側から）

        Vector3 origin = transform.position + Vector3.up * 0.05f;

        isGrounded = Physics.Raycast(origin, Vector3.down, groundCheckDistance, groundLayers);

    }

    /// <summary>

    /// 地面にいるときだけ、ジャンプボタンの瞬間に上へ Impulse を加える

    /// </summary>

    void TryJump()

    {

        if (jumpAction == null || jumpImpulse <= 0f)

        {

            return;

        }

        if (!jumpAction.WasPressedThisFrame())

        {

            return;

        }

        // 空中では跳ばない（連続ジャンプ防止）

        if (!isGrounded)

        {

            return;

        }

        // Impulse は一瞬だけ力を加える

        rigidBody.AddForce(Vector3.up * jumpImpulse, ForceMode.Impulse);

    }

    /// <summary>

    /// Scene ビューで選んでいるとき、接地判定の線を緑で表示する

    /// </summary>

    void OnDrawGizmosSelected()

    {

        Gizmos.color = Color.green;

        Vector3 origin = transform.position + Vector3.up * 0.05f;

        Gizmos.DrawLine(origin, origin + Vector3.down * groundCheckDistance);

    }

}
