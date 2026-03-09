using SchoolMystery.Item;
using System;
using UnityEngine;
using UnityEngine.AI;



namespace SchoolMystery.Minigame
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyAi : MonoBehaviour
    {
        private enum AiState
        {
            Wandering,
            Waiting,
            Chasing,
            Stunned
        }



        [Header("探索設定")]
        [Tooltip("徘徊する範囲の半径")]
        [SerializeField]
        private float WanderRadius = 20f;

        [Tooltip("目的地に到着してから次の目的地を設定するまでの待機時間")]
        [SerializeField]
        private float WaitTimeAtDestination = 2.0f;

        [Header("追跡設定")]
        [Tooltip("追跡する対象のレイヤー")]
        [SerializeField]
        private LayerMask ChaseLayer;

        [Tooltip("視界の半径")]
        [SerializeField]
        private float ViewRadius = 10f;

        [Tooltip("視界の角度")]
        [SerializeField]
        [Range(0, 360)]
        private float ViewAngle = 90f;

        [Tooltip("追跡を諦める距離")]
        [SerializeField]
        private float LoseTargetDistance = 15f;

        [Header("破壊設定")]
        [Tooltip("このオブジェクトを破壊するアイテムの名前")]
        [SerializeField]
        private string DestroyItemName = "Mine";

        [Tooltip("スタン状態が続く時間（秒）")]
        [SerializeField]
        private float StunDuration = 5.0f;

        /// <summary> 現在追跡しているターゲットのTransform </summary>
        private Transform chase_target_;
        /// <summary> 徘徊の中心となる座標 </summary>
        private Vector3 wander_origin_;
        /// <summary> 目的地で待機する際の残り時間タイマー </summary>
        private float wait_timer_;
        /// <summary> スタン状態の残り時間タイマー </summary>
        private float stun_timer_;
        /// <summary> AIの現在の状態</summary>
        private AiState current_state_;
        /// <summary> スタンしたときに外部から登録された処理を呼び出すためのコールバック </summary>
        private Action on_stunned_callback_;
        /// <summary> AIの移動を制御するNavMeshAgentコンポーネント </summary>
        private NavMeshAgent agent_;




        // 後で分割するかも
        void Start()
        {
            agent_ = GetComponent<NavMeshAgent>();
            // 徘徊の中心を初期位置に設定
            wander_origin_ = transform.position;

            // 最初の目的地を設定
            current_state_ = AiState.Wandering;
            SetRandomDestination();
        }

        void Update()
        {
            // 状態に応じて行動を決定
            switch (current_state_)
            {
                case AiState.Wandering:
                    // 追跡対象を探す
                    FindChaseTargetInView();
                    // 目的地に到着したら、待機状態に移行
                    if (!agent_.pathPending && agent_.remainingDistance < 0.5f)
                    {
                        current_state_ = AiState.Waiting;
                        wait_timer_ = WaitTimeAtDestination;
                        agent_.isStopped = true; // 待機中は移動を停止
                    }
                    break;

                case AiState.Waiting:
                    // 追跡対象を探す
                    FindChaseTargetInView();
                    wait_timer_ -= Time.deltaTime;
                    if (wait_timer_ <= 0)
                    {
                        agent_.isStopped = false; // 移動を再開
                        current_state_ = AiState.Wandering;
                        SetRandomDestination();
                    }
                    break;

                case AiState.Chasing:
                    if (chase_target_ != null)
                    {
                        // ターゲットとの距離をチェック
                        float distanceToTarget = Vector3.Distance(transform.position, chase_target_.position);
                        if (distanceToTarget > LoseTargetDistance)
                        {
                            // ターゲットを失ったら徘徊状態に戻る
                            chase_target_ = null;
                            current_state_ = AiState.Wandering;
                            SetRandomDestination();
                        }
                        else
                        {
                            // ターゲットを追いかける
                            agent_.SetDestination(chase_target_.position);
                        }
                    }
                    else
                    {
                        // ターゲットが何らかの理由でいなくなったら徘徊状態に戻る
                        current_state_ = AiState.Wandering;
                        SetRandomDestination();
                    }
                    break;
                case AiState.Stunned:
                    // スタンタイマーを減らす
                    stun_timer_ -= Time.deltaTime;
                    if (stun_timer_ <= 0)
                    {
                        // スタン状態から復帰
                        agent_.isStopped = false;
                        current_state_ = AiState.Wandering;
                        SetRandomDestination();
                    }
                    break;
            }
        }

        /// <summary>
        /// 敵がスタンしたときに呼び出すコールバックを設定します。
        /// </summary>
        /// <param name="callback">スタン時に実行するアクション</param>
        public void SetOnStunnedCallback(Action callback)
        {
            on_stunned_callback_ = callback;
        }


        /// <summary>
        /// 視野内の追跡対象を探します。
        /// </summary>
        private void FindChaseTargetInView()
        {
            // すでに追跡中の場合は新しいターゲットを探さない
            if (chase_target_ != null) return;

            Collider[] targetsInViewRadius = Physics.OverlapSphere(transform.position, ViewRadius, ChaseLayer);

            for (int i = 0; i < targetsInViewRadius.Length; i++)
            {
                Transform target = targetsInViewRadius[i].transform;
                Vector3 dirToTarget = (target.position - transform.position).normalized;
                if (Vector3.Angle(transform.forward, dirToTarget) < ViewAngle / 2)
                {
                    float dstToTarget = Vector3.Distance(transform.position, target.position);

                    // ターゲットまでの間に障害物がないか確認
                    if (!Physics.Raycast(transform.position, dirToTarget, dstToTarget, ~ChaseLayer))
                    {
                        chase_target_ = target;
                        current_state_ = AiState.Chasing;
                        agent_.isStopped = false; // 追跡を開始
                        return; // 最初のターゲットを見つけたら終了
                    }
                }
            }
        }

        /// <summary>
        /// ランダムな目的地を設定します。
        /// </summary>
        private void SetRandomDestination()
        {
            Vector3 randomPos = GetRandomNavMeshPosition(wander_origin_, WanderRadius);
            if (randomPos != Vector3.zero)
            {
                agent_.SetDestination(randomPos);
            }
        }

        /// <summary>
        /// 指定された中心と半径内のNavMesh上のランダムな位置を取得します。
        /// </summary>
        /// <param name="origin">中心座標</param>
        /// <param name="radius">半径</param>
        /// <returns>NavMesh上のランダムな位置。見つからない場合はVector3.zeroを返します。</returns>
        private Vector3 GetRandomNavMeshPosition(Vector3 origin, float radius)
        {
            // ランダムな方向と距離を決定
            Vector3 randomDirection = UnityEngine.Random.insideUnitSphere * radius;
            randomDirection += origin;

            NavMeshHit navHit;
            // NavMesh上で最も近い点を探す
            if (NavMesh.SamplePosition(randomDirection, out navHit, radius, NavMesh.AllAreas))
            {
                return navHit.position;
            }

            return Vector3.zero;
        }

        private void OnTriggerEnter(Collider other)
        {
            // 衝突したオブジェクトからItemObjectコンポーネントを取得
            ItemObject itemObject = other.GetComponent<ItemObject>();

            // ItemObjectがあり、その名前が指定された破壊アイテム名と一致するか確認
            if (itemObject != null && itemObject.ItemName == DestroyItemName)
            {
                // AIの動きを止めて、状態を変更する
                if (agent_ != null)
                {
                    agent_.isStopped = true;
                }
                current_state_ = AiState.Stunned;
                stun_timer_ = StunDuration; // スタンタイマーを開始

                // 登録されたコールバックを実行
                on_stunned_callback_?.Invoke();

                // アイテムのみを破壊
                itemObject.DestroyItem();
            }
        }

        // Sceneビューで視界範囲を可視化するためのギズモ
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, ViewRadius);

            Vector3 viewAngleA = DirFromAngle(-ViewAngle / 2, false);
            Vector3 viewAngleB = DirFromAngle(ViewAngle / 2, false);

            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, transform.position + viewAngleA * ViewRadius);
            Gizmos.DrawLine(transform.position, transform.position + viewAngleB * ViewRadius);

            if (chase_target_ != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawLine(transform.position, chase_target_.position);
            }
        }

        private Vector3 DirFromAngle(float angleInDegrees, bool angleIsGlobal)
        {
            if (!angleIsGlobal)
            {
                angleInDegrees += transform.eulerAngles.y;
            }
            return new Vector3(Mathf.Sin(angleInDegrees * Mathf.Deg2Rad), 0, Mathf.Cos(angleInDegrees * Mathf.Deg2Rad));
        }
    }
}