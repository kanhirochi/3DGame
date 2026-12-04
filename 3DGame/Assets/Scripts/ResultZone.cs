using UnityEngine;

/// <summary>

/// 触れたらゴール or ゲームオーバーにするエリア

/// （空のオブジェクト + Collider(Is Trigger) に付ける）

/// </summary>

public class ResultZone : MonoBehaviour

{

    public enum ZoneType

    {

        Goal,     // ゴール

        GameOver  // ゲームオーバー

    }

    [Header("このエリアの種類")]

    [SerializeField] ZoneType zoneType = ZoneType.Goal;

    [Header("反応する相手のタグ（ボール）")]

    [SerializeField] string targetTag = "Player";

    void OnTriggerEnter(Collider other)

    {

        // ボール以外は無視する

        if (!other.CompareTag(targetTag)) return;

        if (ResultManager.Instance == null) return;

        if (zoneType == ZoneType.Goal)

        {

            ResultManager.Instance.ShowGoal();

        }

        else

        {

            ResultManager.Instance.ShowGameOver();

        }

    }

}
