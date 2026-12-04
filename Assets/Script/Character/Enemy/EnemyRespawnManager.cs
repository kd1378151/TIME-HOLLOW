
using UnityEngine;
using System.Collections.Generic;
using System.Reflection;

public class EnemyRespawnManager : MonoBehaviour
{
    [System.Serializable]
    public class EnemySpawnEntry
    {
        [Header("敵のPrefab")]
        public GameObject enemyPrefab;

        [Header("敵の出現位置")]
        public Transform spawnPoint;

        [HideInInspector]
        public GameObject currentEnemy;

        [HideInInspector]
        public bool waitingForRespawn = false;
    }

    [Header("カメラ設定")]
    [SerializeField] private Camera mainCamera;

    [Header("画面外判定の余白（ワールド座標）")]
    [SerializeField] private float despawnMargin = 3f;

    [Header("敵の登録")]
    public List<EnemySpawnEntry> enemies =
        new List<EnemySpawnEntry>();

    // EnemyStatsのprivateな死亡フラグを読み取る
    private FieldInfo deadField;

    void Awake()
    {
        deadField = typeof(EnemyStats).GetField(
            "isDead",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
    }

    void Start()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        if (mainCamera == null)
        {
            Debug.LogError("Main Cameraが設定されていません");
            enabled = false;
            return;
        }

        // ステージ開始時に敵を生成
        foreach (EnemySpawnEntry entry in enemies)
        {
            if (entry.enemyPrefab == null ||
                entry.spawnPoint == null)
            {
                continue;
            }

            SpawnEnemy(entry);
        }
    }

    void Update()
    {
        foreach (EnemySpawnEntry entry in enemies)
        {
            // 現在の敵が存在する場合
            if (entry.currentEnemy != null)
            {
                // 死亡している敵は再生成対象から除外
                if (IsEnemyDead(entry.currentEnemy))
                {
                    entry.currentEnemy = null;
                    entry.waitingForRespawn = false;
                    continue;
                }

                // カメラの範囲外に出た場合
                if (IsOutsideCamera(entry.currentEnemy.transform.position))
                {
                    Destroy(entry.currentEnemy);

                    entry.currentEnemy = null;
                    entry.waitingForRespawn = true;
                }
            }

            // 再生成待ちの場合
            if (entry.waitingForRespawn)
            {
                // 出現位置がカメラに映っていない場合だけ生成
                if (!IsSpawnPointVisible(entry.spawnPoint.position))
                {
                    SpawnEnemy(entry);
                }
            }
        }
    }

    // 敵をPrefabから生成
    void SpawnEnemy(EnemySpawnEntry entry)
    {
        entry.currentEnemy = Instantiate(
            entry.enemyPrefab,
            entry.spawnPoint.position,
            entry.spawnPoint.rotation
        );

        entry.waitingForRespawn = false;

        Debug.Log(
            entry.enemyPrefab.name + " を生成しました"
        );
    }

    // 敵の死亡判定
    bool IsEnemyDead(GameObject enemy)
    {
        EnemyStats stats =
            enemy.GetComponentInChildren<EnemyStats>(true);

        if (stats != null && deadField != null)
        {
            return (bool)deadField.GetValue(stats);
        }

        // EnemyStatsがない場合は死亡アニメーションを確認
        Animator[] animators =
            enemy.GetComponentsInChildren<Animator>(true);

        foreach (Animator anim in animators)
        {
            AnimatorStateInfo current =
                anim.GetCurrentAnimatorStateInfo(0);

            if (current.IsName("Death"))
            {
                return true;
            }

            if (anim.IsInTransition(0))
            {
                AnimatorStateInfo next =
                    anim.GetNextAnimatorStateInfo(0);

                if (next.IsName("Death"))
                {
                    return true;
                }
            }
        }

        return false;
    }

    // 敵がカメラの範囲外か確認
    bool IsOutsideCamera(Vector3 position)
    {
        Vector3 view =
            mainCamera.WorldToViewportPoint(position);

        float verticalMargin =
            despawnMargin /
            (mainCamera.orthographicSize * 2f);

        float horizontalMargin =
            despawnMargin /
            (mainCamera.orthographicSize *
            mainCamera.aspect * 2f);

        return view.z <= 0 ||
               view.x < -horizontalMargin ||
               view.x > 1f + horizontalMargin ||
               view.y < -verticalMargin ||
               view.y > 1f + verticalMargin;
    }

    // 敵の出現位置がカメラに映っているか確認
    bool IsSpawnPointVisible(Vector3 position)
    {
        Vector3 view =
            mainCamera.WorldToViewportPoint(position);

        return view.z > 0 &&
               view.x >= 0f &&
               view.x <= 1f &&
               view.y >= 0f &&
               view.y <= 1f;
    }
}
