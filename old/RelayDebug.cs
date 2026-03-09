using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

public class RelayDebug : MonoBehaviour
{
    private const int MAX_CLIENT = 3;

    [SerializeField] TMP_InputField joinCodeInput;



    private async void Start()
    {
        // 初期化
        await UnityServices.InitializeAsync();

        AuthenticationService.Instance.SignedIn += () =>
        {
            Debug.Log("Signed In " + AuthenticationService.Instance.PlayerId);
        };
        await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }




    public async void CreateRelayButton()
    {
        try
        {
            // 部屋の作成
            Debug.Log("1 RelayService.Instance : " + RelayService.Instance);
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(MAX_CLIENT);

            // 部屋の参加コードを取得
            string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            //print(joinCode);
            Debug.Log(joinCode);

            // 作成した部屋をもとに、UTPの設定
            NetworkManager.Singleton.GetComponent<UnityTransport>().SetHostRelayData(
                allocation.RelayServer.IpV4,
                (ushort)allocation.RelayServer.Port,
                allocation.AllocationIdBytes,
                allocation.Key,
                allocation.ConnectionData
                );

            // ホストとして開始
            NetworkManager.Singleton.StartHost();
        }
        catch (RelayServiceException e)
        {
            Debug.LogException(e);
        }
    }

    public void JoinRelayButton()
    {
        JoinRelay(joinCodeInput.text);
    }

    public async void JoinRelay(string joinCode)
    {
        try
        {
            // 部屋に参加
            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode);
            Debug.Log("JoinRelay Code = " + joinCode);

            // 参加する部屋をもとに、UTPの設定
            NetworkManager.Singleton.GetComponent<UnityTransport>().SetClientRelayData(
                joinAllocation.RelayServer.IpV4,
                (ushort)joinAllocation.RelayServer.Port,
                joinAllocation.AllocationIdBytes,
                joinAllocation.Key,
                joinAllocation.ConnectionData,
                joinAllocation.HostConnectionData
                );

            // クライアントとして参加
            NetworkManager.Singleton.StartClient();
        }
        catch (RelayServiceException e)
        {
            Debug.LogException(e);
        }
    }
}