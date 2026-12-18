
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

    private void OnTriggerEnter2D(Collider2D other)
    {

        if (battleStarted)
            return;

        // プレイヤー本体または親から取得
        PlayerMovement detectedPlayer =
            other.GetComponentInParent<PlayerMovement>();

        if (detectedPlayer == null)
        {
            return;
        }

        if (grimReaper == null ||
            cameraFollow == null ||
            bossArena == null)
        {
            return;
        }

        battleStarted = true;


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
