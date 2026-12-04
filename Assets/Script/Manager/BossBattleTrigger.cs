
using UnityEngine;

public class BossBattleTrigger : MonoBehaviour
{
    [Header("ボスの設定")]
    [SerializeField] private GrimReaperAI grimReaper;

    [Header("カメラの設定")]
    [SerializeField] private CameraFollow cameraFollow;

    [Header("ボス戦エリア")]
    [SerializeField] private BossArena bossArena;

    private bool battleStarted = false;

    private void Awake()
    {
        Collider2D triggerCollider = GetComponent<Collider2D>();

        if (triggerCollider == null)
        {
            Debug.LogError(
                "BossBattleTrigger：Collider2Dがありません"
            );
        }
        else if (!triggerCollider.isTrigger)
        {
            Debug.LogError(
                "BossBattleTrigger：Is Triggerにチェックを入れてください"
            );
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log(
            "ボス戦トリガーに接触：" + other.name
        );

        if (battleStarted)
            return;

        // プレイヤー本体または親から取得
        PlayerMovement detectedPlayer =
            other.GetComponentInParent<PlayerMovement>();

        if (detectedPlayer == null)
        {
            Debug.Log("接触したオブジェクトはプレイヤーではありません");
            return;
        }

        if (grimReaper == null ||
            cameraFollow == null ||
            bossArena == null)
        {
            Debug.LogError(
                "BossBattleTrigger：Inspectorの参照が不足しています"
            );
            return;
        }

        battleStarted = true;

        Debug.Log("死神とのボス戦開始！");

        // プレイヤーの移動制限
        detectedPlayer.StartBossBattle(bossArena);

        // カメラのボス戦モード開始
        cameraFollow.StartBossBattle(bossArena);

        // 死神にエリアとプレイヤーを渡して戦闘開始
        grimReaper.StartBossBattle(
            bossArena,
            detectedPlayer.transform
        );
    }
}
