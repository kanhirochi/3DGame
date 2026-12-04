using UnityEngine;

public class MovingPlatform : MonoBehaviour

{

    [Header("移動の設定")]

    [Tooltip("動く方向と距離（例：X=5なら横に5m、Y=3なら上下に3m）")]

    public Vector3 moveOffset = new Vector3(5f, 0f, 0f);

    [Tooltip("移動するスピード")]

    public float speed = 2.0f;

    private Vector3 startPos;

    void Start()

    {

        // ゲーム開始時の位置を基準として記憶

        startPos = transform.position;

    }

    void FixedUpdate()

    {

        // 0 〜 1 の間を行ったり来たりする滑らかな数値を計算

        float t = Mathf.PingPong(Time.time * speed * 0.2f, 1.0f);

        // 端で少しゆっくり折り返す自然な動きにする

        t = Mathf.SmoothStep(0f, 1f, t);

        transform.position = startPos + moveOffset * t;

    }

    // プレイヤー（ボール）が床に乗ったら、一緒に運ぶために親子関係にする

    private void OnCollisionEnter(Collision collision)

    {

        if (collision.gameObject.CompareTag("Player"))

        {

            collision.transform.SetParent(transform);

        }

    }

    // プレイヤーが床から降りたら親子関係を解除する

    private void OnCollisionExit(Collision collision)

    {

        if (collision.gameObject.CompareTag("Player"))

        {

            collision.transform.SetParent(null);

        }

    }

}
