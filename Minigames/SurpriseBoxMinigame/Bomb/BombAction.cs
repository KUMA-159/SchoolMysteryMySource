using SchoolMystery.Player;
using UnityEngine;

public class BombAction : MonoBehaviour
{
    /// <summary> 速度が非常に小さくなったと判断する際の、初期速度に対する割合 </summary>
    const float MIN_SPEED_FACTOR = 0.05f;

    [Header("ジャンプ設定")]
    /// <summary> 爆弾が初期位置から飛び上がる目標の高さ </summary>
    [SerializeField]
    private float jumpHeight = 5.0f;

    /// <summary> 爆弾が飛び出す際の初期（最大）速度 </summary>
    [SerializeField]
    private float jumpSpeed = 10.0f;

    [Header("ダメージ設定")]
    /// <summary> 爆発時にプレイヤーに与えるダメージ量 </summary>
    [SerializeField]
    private int damageAmount = 10;

    /// <summary> ダメージを与える効果範囲の半径 </summary>
    [SerializeField]
    private float damageRadius = 3.0f;

    /// <summary> 爆弾が起動した際の初期Y座標を保持 </summary>
    private Vector3 initialPosition;
    /// <summary> 爆弾が目標高度に到達したかどうかを示すフラグ </summary>
    private bool targetHeightReached = false;

    void Start()
    {
        // 初期位置を記録
        initialPosition = transform.position;
        Debug.Log("爆弾が起動しました。目標高度: " + (initialPosition.y + jumpHeight));
    }

    void Update()
    {
        // まだ目標高度に到達していない場合
        if (!targetHeightReached)
        {
            // 目標高度のY座標
            float targetYPosition = initialPosition.y + jumpHeight;
            // 現在位置から目標高度までの残りの距離
            float distanceToTarget = targetYPosition - transform.position.y;

            // 残りの距離が非常に小さい場合、または既に行き過ぎている場合は目標到達とみなす
            if (distanceToTarget <= 0.01f) 
            {
                transform.position = new Vector3(transform.position.x, targetYPosition, transform.position.z);
                targetHeightReached = true;

                DealDamageToPlayersInRadius();

                Destroy(gameObject);

                return;
            }

            float currentSpeed;
            if (jumpHeight > 0.001f)
            {
                float remainingDistanceRatio = Mathf.Clamp01(distanceToTarget / jumpHeight);
                
                currentSpeed = jumpSpeed * remainingDistanceRatio;
            }
            else
            {
                currentSpeed = 0f; 
            }
            
            currentSpeed = Mathf.Max(currentSpeed, jumpSpeed * MIN_SPEED_FACTOR);

            // 上昇処理
            transform.Translate(Vector3.up * currentSpeed * Time.deltaTime);

            // 再度、目標高度に到達または超過したか確認
            if (transform.position.y >= targetYPosition)
            {
                transform.position = new Vector3(transform.position.x, targetYPosition, transform.position.z);
                targetHeightReached = true;
                Debug.Log("目標高度に到達しました（移動後チェック）。");
                DealDamageToPlayersInRadius();

                Destroy(gameObject);
            }
        }
    }

    /// <summary>
    /// 指定された半径内の"Player"タグを持つオブジェクト全てにダメージを与える処理。
    /// </summary>
    private void DealDamageToPlayersInRadius()
    {
        // 指定範囲内のすべてのコライダーを取得
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, damageRadius);

        foreach (var hitCollider in hitColliders)
        {
            if (hitCollider.gameObject.layer == R.OBJECT_LAYER_PLAYER)
            {
                hitCollider.gameObject.GetComponent<PlayerObject>().Health -= damageAmount;
                Debug.Log("プレイヤーHP:" + hitCollider.gameObject.GetComponent<PlayerObject>().Health);
            }
        }
    }
}
