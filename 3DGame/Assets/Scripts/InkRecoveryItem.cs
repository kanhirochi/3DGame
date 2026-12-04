using UnityEngine;

[RequireComponent(typeof(Collider))]

public class InkRecoveryItem : MonoBehaviour

{

    [Header("回復")]

    [Tooltip("回復するインク量(%)。デフォルト100=全回復")]

    public float recoverAmount = 100f;

    [Tooltip("インクが満タンでも拾えるか(OFFだと満タン時は拾えず残る)")]

    public bool pickUpWhenFull = true;

    [Header("拾える相手")]

    public string playerTag = "Player";

    [Header("復活")]

    [Tooltip("ONなら拾った後、一定時間で復活する。OFFなら完全に消える")]

    public bool respawn = true;

    [Tooltip("復活までの秒数")]

    public float respawnSeconds = 10f;

    [Header("演出(任意)")]

    public GameObject pickupEffect;

    public AudioClip pickupSound;

    [Range(0f, 1f)] public float soundVolume = 1f;

    bool available = true;

    float timer;

    Renderer[] renderers;

    Collider[] colliders;

    void Reset()

    {

        GetComponent<Collider>().isTrigger = true;

    }

    void Awake()

    {

        renderers = GetComponentsInChildren<Renderer>(true);

        colliders = GetComponentsInChildren<Collider>(true);

    }

    void Update()

    {

        if (available) return;

        timer -= Time.deltaTime;

        if (timer <= 0f)

        {

            available = true;

            SetActive(true);

        }

    }

    void OnTriggerEnter(Collider other) { TryCollect(other); }

    // 復活した瞬間にプレイヤーが中にいても拾えるようにする

    void OnTriggerStay(Collider other) { TryCollect(other); }

    void TryCollect(Collider other)

    {

        if (!available) return;

        if (!other.CompareTag(playerTag)) return;

        var gm = GameManager.Instance;

        if (gm == null) return;

        if (!pickUpWhenFull && gm.currentInk >= gm.maxInk) return;

        gm.RecoverInk(recoverAmount);

        if (pickupEffect != null)

            Instantiate(pickupEffect, transform.position, Quaternion.identity);

        if (pickupSound != null)

            AudioSource.PlayClipAtPoint(pickupSound, transform.position, soundVolume);

        available = false;

        if (respawn)

        {

            timer = respawnSeconds;

            SetActive(false); // 見た目と判定だけ消す(スクリプトは動かし続ける)

        }

        else

        {

            Destroy(gameObject);

        }

    }

    // オブジェクト自体は無効化せず、Renderer と Collider だけ切り替える

    void SetActive(bool on)

    {

        foreach (var r in renderers) if (r != null) r.enabled = on;

        foreach (var c in colliders) if (c != null) c.enabled = on;

    }

}
