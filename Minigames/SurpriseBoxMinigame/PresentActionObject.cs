using SchoolMystery.Player;
using System.Collections;
using UnityEngine;



namespace SchoolMystery.Minigame
{
    public class PresentActionObject : MonoBehaviour, IInteractable
    {
        /// <summary> 机までの距離に応じて調整</summary>
        const float MAX_RAYCAST_RANGE = 5.0f;
        /// <summary> レイキャスト始点のY軸オフセット</summary>
        private const float RAYCAST_ORIGIN_Y_OFFSET = 0.01f;
        /// <summary> Openアニメーションの再生</summary>
        private static readonly int ANIMATION_OPEN_HASH = Animator.StringToHash("Open");
        /// <summary> 爆破（ダメージ）アニメーションの再生</summary>
        private static readonly int ANIMATION_EXPLODE_HASH = Animator.StringToHash("Explode");

        public TargetType TargetType => TargetType.Action;
        public InteractActionType ActionType => InteractActionType.Open;

        /// <summary> スポーンさせるプレハブ</summary>
        [SerializeField]
        private GameObject[] SpawnObjectPrefab;
        /// <summary> ダメージ発生プレハブ</summary>
        [SerializeField]
        private GameObject BombObjectPrefab;

        /// <summary> アイテムの底面を検出された表面からどれだけ浮かせるかのオフセット </summary>
        [Header("生成時のオフセット")]
        [SerializeField]
        private float PlacementHeightOffset = 0;

        /// <summary> アニメーション終了後の待機時間</summary>
        [Header("アニメーション")]
        [SerializeField]
        private float AnimaEndWaitTime = 1.0f;
        /// <summary> ダメージアニメーションの可能性</summary>
        [Range(0.0f, 1.0f)]
        [SerializeField]
        private float DamegeAnima = 0.5f;

        /// <summary> 既にインタラクトされたかどうかのフラグ </summary>
        private bool _isOpened = false;


        public void Interact(PlayerInteract interact)
        {
            // すでに開かれている場合は何もしない
            if (_isOpened) return;

            _isOpened = true;
            StartCoroutine(PlayAnimationAndSpawnObject());
        }

        public void OnFocus() { }

        private IEnumerator PlayAnimationAndSpawnObject()
        {
            bool isExplode = false;
            Animator animator = GetComponent<Animator>();
            if (!ObjNullCheck(animator)) yield break;

            // DamegeAnimaの確率でアニメーションナンバー2を、それ以外はアニメーションナンバー1を設定
            if (Random.value < DamegeAnima)
            {
                isExplode = true;
            }

            // アニメ再生から終了まで
            if (isExplode == true)
            {
                // 選択したオブジェクトを生成
                yield return new WaitForSeconds(animator.PlayAnimation(ANIMATION_EXPLODE_HASH, false) / 2);
                Instantiate(BombObjectPrefab, transform.position, Quaternion.identity);
                yield return new WaitForSeconds(animator.PlayAnimation(ANIMATION_EXPLODE_HASH, false) / 2);

                Debug.Log("アニメーションナンバー2を選択しました。");
            }
            else
            {
                // ランダムにオブジェクトを選択
                int randomIndex = Random.Range(0, SpawnObjectPrefab.Length);
                GameObject selectedObjectPrefab = SpawnObjectPrefab[randomIndex];
                // ピボットから底面までの距離を計算
                float pivotToBottomDistance = PivotToBottomDistance(selectedObjectPrefab);

                // 選択したオブジェクトを生成
                Vector3 spawnPosition = OrgSpawn(pivotToBottomDistance);
                Instantiate(selectedObjectPrefab, spawnPosition, Quaternion.identity);

                yield return new WaitForSeconds(animator.PlayAnimation(ANIMATION_OPEN_HASH, false));
                Debug.Log("アニメーションナンバー1を選択しました。");
            }

            Destroy(gameObject);
        }


        /// <summary>
        /// 指定されたプレハブのピボットから、その視覚的な底面までのY軸方向の距離を計算
        /// </summary>
        /// <param name="prefab">距離を計算する対象</param>
        /// <returns>ピボットから底面までのY軸方向の距離</returns>
        private float PivotToBottomDistance(GameObject prefab)
        {
            float distance = 0f;
            GameObject tempObject = Instantiate(prefab, Vector3.zero, Quaternion.identity);
            Renderer[] renderers = tempObject.GetComponentsInChildren<Renderer>();

            if (renderers.Length > 0)
            {
                Bounds combinedBounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    combinedBounds.Encapsulate(renderers[i].bounds);
                }
                distance = tempObject.transform.position.y - combinedBounds.min.y;
            }
            else
            {
                // レンダラーが存在しない場合、フォールバックとしてコライダーのバウンディングボックスを使用します。
                Collider tempCollider = tempObject.GetComponent<Collider>();
                if (tempCollider != null)
                {
                    distance = tempObject.transform.position.y - tempCollider.bounds.min.y;
                }
            }

            // 一時オブジェクトを破棄
            Destroy(tempObject);
            return distance;
        }

        /// <summary>
        /// 生成オブジェクトの底面が、プレゼントボックス下の机の表面に配置されるようなピボット位置を計算します。
        /// </summary>
        /// <param name="spawnedObjectPivotToBottomDistance">生成するオブジェクトのピボットから底面までのY軸距離</param>
        /// <returns>生成オブジェクトのピボットを配置すべきワールド座標</returns>
        private Vector3 OrgSpawn(float spawnedObjectPivotToBottomDistance)
        {
            float deskSurfaceY;
            RaycastHit hit;

            // プレゼントボックス自身のコライダーを一時的に無効化して、レイキャストが自身にヒットしないようにする
            Collider selfCollider = GetComponent<Collider>();
            bool selfColliderWasEnabled = false;
            if (selfCollider != null)
            {
                selfColliderWasEnabled = selfCollider.enabled;
                selfCollider.enabled = false;
            }

            // レイキャストの始点はプレゼントボックスの現在のピボット位置とする
            Vector3 rayOrigin = transform.position + Vector3.up * RAYCAST_ORIGIN_Y_OFFSET; // わずかに上から撃つことで、完全に同一平面の場合のヒット漏れを防ぐ

            // 下向きにレイキャストして机の表面を検出
            if (Physics.Raycast(rayOrigin, Vector3.down, out hit, MAX_RAYCAST_RANGE, ~0, QueryTriggerInteraction.Ignore))
            {
                deskSurfaceY = hit.point.y;
            }
            else
            {
                // レイキャストがヒットしなかった場合、プレゼントボックスの現在のY座標を机の表面と仮定する
                deskSurfaceY = transform.position.y;
                Debug.LogWarning("PresentActionObject: 下向きレイキャストで机を検出できませんでした。プレゼントボックスのY座標を基準とします。");
            }

            // プレゼントボックスのコライダーを元の状態に戻す
            if (selfCollider != null)
            {
                selfCollider.enabled = selfColliderWasEnabled;
            }

            // 生成オブジェクトのピボット位置を計算
            // 生成オブジェクトのピボットY = (目標の底面Y) + (ピボットから底面までの距離)
            float spawnY = (deskSurfaceY + PlacementHeightOffset) + spawnedObjectPivotToBottomDistance;

            return new Vector3(transform.position.x, spawnY, transform.position.z);
        }

        private bool ObjNullCheck(Animator Anima)
        {
            if (SpawnObjectPrefab == null || SpawnObjectPrefab.Length == 0)
            {
                Debug.LogWarning("SpawnObjectPrefabが設定されていません。");
                return false;
            }
            if (BombObjectPrefab == null)
            {
                Debug.LogWarning("BombObjectPrefabが設定されていません。");
                return false;
            }

            if (Anima == null)
            {
                Debug.LogWarning("Animatorコンポーネントが見つかりません。アニメーションなしで処理を続行します。");
                return false;
            }

            return true;
        }


        private void IsOpened()
        {
            // 既存の空メソッドは残しておきます
            // 将来的に拡張する可能性を考慮
        }
    }
}