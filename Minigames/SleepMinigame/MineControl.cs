using UnityEngine;



[RequireComponent(typeof(Rigidbody))]
public class MineControl : MonoBehaviour
{
    private Rigidbody rb_;
    private int contact_count_ = 0; // 現在接触している相手の数



    void Awake()
    {
        rb_ = GetComponent<Rigidbody>();
    }

    // 通常コライダーでの接触開始
    void OnCollisionEnter(Collision collision)
    {
        contact_count_++;
        StopAndSleep();
    }

    // 通常コライダーでの接触終了
    void OnCollisionExit(Collision collision)
    {
        contact_count_ = Mathf.Max(0, contact_count_ - 1);
        if (contact_count_ == 0)
        {
            rb_.WakeUp(); // 何とも触れていないならSleep解除
        }
    }

    // isTrigger コライダーでの接触開始（必要な場合）
    void OnTriggerEnter(Collider other)
    {
        contact_count_++;
        StopAndSleep();
    }

    // isTrigger コライダーでの接触終了（必要な場合）
    void OnTriggerExit(Collider other)
    {
        contact_count_ = Mathf.Max(0, contact_count_ - 1);
        if (contact_count_ == 0)
        {
            rb_.WakeUp();
        }
    }



    /// <summary>
    /// 地雷オブジェクトの停止
    /// </summary>
    private void StopAndSleep()
    {
        if (rb_ == null) return;
        rb_.linearVelocity = Vector3.zero;  // 線形速度を止める
        rb_.angularVelocity = Vector3.zero; // 角速度も止める
        rb_.Sleep();                        // Sleepさせる
    }
}
