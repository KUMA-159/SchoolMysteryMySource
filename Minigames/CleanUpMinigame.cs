using SchoolMystery.Item;
using Stage;
using System.Collections.Generic;
using UnityEngine;

namespace SchoolMystery.Minigame
{
    public class CleanUpMinigame : AbstractMinigameInfo
    {
        // public event System.Action<CleanUpMinigame> OnCompleted;

        /// <summary> ごみオブジェクト </summary>
        [Header("生成設定")]
        [SerializeField]
        private GameObject[] TrashPrefab;
        /// <summary> 各教室のTransformを格納する配列。ゴミのスポーン位置の基点となる </summary>
        [SerializeField]
        private Transform[] Classroom;
        /// <summary>  </summary>
        [SerializeField]
        private MinigameDeliveryBox TrashCanPrefab;

        /// <summary> 現在アクティブなゴミの数 </summary>
        private int _activeTrashCount = 0;

        void Start()
        {
            // ゴミをすべて掃除し終わった際にこれのinvokeを呼び出す
            // OnCompleted += _ => InvokeMinigameComplete();
            TrashCanPrefab.OnCompleted += _ => InvokeMinigameComplete();
        }

        public override void StartMinigame()
        {
            if (!ObjNullCheck()) return;

            _activeTrashCount = 0; // ゴミカウンターリセット

            // 有効な教室（Colliderがある）を収集
            var validClassrooms = new List<(Transform t, Collider col)>();
            foreach (Transform classroomTransform in Classroom)
            {
                Collider classroomCollider = classroomTransform.GetComponent<Collider>();
                if (classroomCollider == null)
                {
                    Debug.LogWarning($"{classroomTransform.name} にColliderがアタッチされていません。この教室でのゴミ生成処理をスキップします。");
                    continue;
                }
                validClassrooms.Add((classroomTransform, classroomCollider));
            }

            if (validClassrooms.Count == 0)
            {
                Debug.LogError("有効な教室(Collider付)が存在しないため、ゴミを生成できません。");
                return;
            }

            var rng = new System.Random();

            // DeliveryTargets の RequiredCount に合わせて、アイテムIDごとに生成（配置先の教室は毎回ランダム）
            if (TrashCanPrefab != null && TrashCanPrefab.DeliveryTargets != null)
            {
                foreach (var target in TrashCanPrefab.DeliveryTargets)
                {
                    if (target == null || target.RequiredCount <= 0) continue;

                    // ItemId が一致する TrashPrefab を抽出
                    List<GameObject> matchedPrefabs = GetPrefabsByItemId(target.ItemId);
                    if (matchedPrefabs.Count == 0)
                    {
                        Debug.LogWarning($"ItemId {target.ItemId} に一致するTrashPrefabが見つかりません。ランダムなTrashPrefabで代用します。");
                    }

                    for (int i = 0; i < target.RequiredCount; i++)
                    {
                        var tuple = validClassrooms[rng.Next(validClassrooms.Count)]; // 教室はランダム

                        GameObject prefabToSpawn;
                        if (matchedPrefabs.Count > 0)
                        {
                            prefabToSpawn = matchedPrefabs[rng.Next(matchedPrefabs.Count)];
                        }
                        else
                        {
                            // フォールバック: 何かしらのゴミを生成
                            prefabToSpawn = TrashPrefab[rng.Next(TrashPrefab.Length)];
                        }

                        SpawnOneTrash(prefabToSpawn, tuple.col);
                    }

                    Debug.Log($"必須アイテム(ItemId:{target.ItemId})を {target.RequiredCount} 個生成しました。");
                }
            }
        }

        private List<GameObject> GetPrefabsByItemId(int itemId)
        {
            var list = new List<GameObject>();
            if (TrashPrefab == null) return list;
            foreach (var go in TrashPrefab)
            {
                if (go == null) continue;
                var item = go.GetComponent<ItemObject>() ?? go.GetComponentInChildren<ItemObject>();
                if (item != null && item.ItemId == itemId)
                {
                    list.Add(go);
                }
            }
            return list;
        }

        private void SpawnOneTrash(GameObject selectedTrashPrefab, Collider classroomCollider)
        {
            if (selectedTrashPrefab == null || classroomCollider == null) return;

            float yOffset = 0f;
            Renderer trashRenderer = selectedTrashPrefab.GetComponentInChildren<Renderer>(); // 子に含まれる最初のレンダラーを取得
            if (trashRenderer != null)
            {
                // ピボットが中心にあると仮定し、高さの半分をオフセットとする
                yOffset = trashRenderer.bounds.extents.y;
            }
            else
            {
                Debug.LogWarning($"{selectedTrashPrefab.name} にRendererが見つかりません。Yオフセットは0で生成します。");
            }

            Bounds spawnBounds = classroomCollider.bounds;
            float randomX = Random.Range(spawnBounds.min.x, spawnBounds.max.x);
            float spawnY = spawnBounds.min.y + yOffset;
            float randomZ = Random.Range(spawnBounds.min.z, spawnBounds.max.z);
            Vector3 spawnPosition = new Vector3(randomX, spawnY, randomZ);

            Instantiate(selectedTrashPrefab, spawnPosition, Quaternion.identity);
            _activeTrashCount++;
        }

        /// <summary>
        /// ゴミが1つ掃除されたときにTrashObjectから呼び出されます。
        /// </summary>
        public void OnTrashCleanedUp()
        {
            _activeTrashCount--;
            Debug.Log($"ゴミが1つ掃除されました。残り: {_activeTrashCount}個");

            if (_activeTrashCount <= 0)
            {
            }
        }

        private bool ObjNullCheck()
        {
            if (TrashPrefab == null || TrashPrefab.Length == 0)
            {
                Debug.LogError("ゴミのプレハブが設定されていません。");
                return false;
            }

            if (Classroom == null || Classroom.Length == 0)
            {
                Debug.LogError("教室の場所(Classroom)が設定されていません。");
                return false;
            }

            if (TrashCanPrefab == null)
            {
                Debug.LogError("TrashCanPrefab(MinigameDeliveryBox) が設定されていません。");
                return false;
            }

            Debug.Log("お掃除ミニゲーム開始！");
            return true;
        }
    }
}