using Stage;
using UnityEngine;

namespace SchoolMystery.Minigame
{
    public class SleepMinigame : AbstractMinigameInfo
    {
        [Header("生成設定")]
        [Tooltip("このミニゲームで生成するエネミーのプレハブ。")]
        [SerializeField]
        private GameObject EnemyPrefab;

        [Tooltip("エネミーを生成する場所。設定しない場合はこのオブジェクトの位置を使用します。")]
        [SerializeField]
        private Transform SpawnPoint;

        private GameObject spawned_enemy_;



        void Start()
        {
            // DEBUG 後でけす
            //StartMinigame();
        }


        /// <summary>
        /// ミニゲームが開始されると、設定されたエネミーを生成します。
        /// </summary>
        public override void StartMinigame()
        {
            if (EnemyPrefab == null)
            {
                Debug.LogError("エネミーのプレハブが設定されていません。エネミーを生成できませんでした。");
                return;
            }

            if (SpawnPoint == null)
            {
                Debug.LogError("スポーン地点が未設定です。");
                return;
            }

            // エネミーを生成
            spawned_enemy_ = Instantiate(EnemyPrefab, SpawnPoint.position, SpawnPoint.rotation, transform);

            // 生成したエネミーの破壊イベントを購読
            EnemyAi enemyAi = spawned_enemy_.GetComponent<EnemyAi>();
            if (enemyAi != null)
            {
                enemyAi.SetOnStunnedCallback(CompleteMinigame);
            }

            Debug.Log($"{spawned_enemy_.name} を {SpawnPoint.position} に生成しました。");
        }

        /// <summary>
        /// ミニゲームを完了し、生成したエネミーをすべて破棄します。
        /// </summary>
        public void CompleteMinigame()
        {
            Debug.Log("SleepMinigameが完了し");
            InvokeMinigameComplete();
        }
    }
}