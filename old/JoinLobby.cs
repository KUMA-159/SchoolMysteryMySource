//using System.Collections.Generic;
//using TMPro;
//using Unity.Services.Authentication;
//using Unity.Services.Core;
//using Unity.Services.Lobbies;
//using Unity.Services.Lobbies.Models;
//using UnityEngine;
//using UnityEngine.SceneManagement;

//public class JoinLobby : MonoBehaviour
//{
//    const string KEY_RELAY_CODE = "RelayCode";

//    [SerializeField] private RelayControl relay_;
//    [SerializeField] TMP_InputField join_code_;
//    private Lobby joinedLobby;
//    private string playerName;
//    // pollingを一定時間ごとに行う
//    private float pollingTimer = 0f;


//    //void Start()
//    //{
//    //    //LobbyBanner.OnJoinLobby += (sender, lobby) =>
//    //    //{
//    //    //    Debug.Log("JoinLobby LobbyID=" + lobby.Id.ToString());
//    //    //    JoinLobby(lobby);
//    //    //};
//    //}

//    private async void Start()
//    {
//        playerName = "PlayerName" + Random.Range(0, 1000).ToString();
//        InitializationOptions initializationOptions = new InitializationOptions();
//        initializationOptions.SetProfile(playerName);

//        await UnityServices.InitializeAsync(initializationOptions);

//        AuthenticationService.Instance.SignedIn += () =>
//        {
//            Debug.Log("Signed in:" + AuthenticationService.Instance.PlayerId);
//        };
//        await AuthenticationService.Instance.SignInAnonymouslyAsync();
//    }

//    //private void Update()
//    //{
//    //    LobbyHeatbeat();
//    //}

//    //private async void LobbyHeatbeat()
//    //{
//    //    if (hostLobby != null)
//    //    {
//    //        heartbeatTimer += Time.deltaTime;
//    //        if (heartbeatTimer > heatbeatInterval)
//    //        {
//    //            heartbeatTimer = 0.0f;
//    //            await LobbyService.Instance.SendHeartbeatPingAsync(hostLobby.Id);
//    //        }
//    //    }
//    //}

//    public async void EnterLobby()
//    {
//        try
//        {
//            JoinLobbyByIdOptions options = new JoinLobbyByIdOptions()
//            {
//                Player = new Player(AuthenticationService.Instance.PlayerId)
//                {
//                    Data = new Dictionary<string, PlayerDataObject>()
//                    {
//                        {
//                            "PlayerName", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Public,"Player2")
//                        }
//                    }
//                },
//            };
//            joinedLobby = await LobbyService.Instance.JoinLobbyByIdAsync(join_code_.text, options);
//            Debug.Log("Lobby joined:" + joinedLobby.Id);

//            SceneManager.LoadScene("Lobby");
//        }
//        catch (LobbyServiceException e)
//        {
//            Debug.Log("Exception:" + e.Message);
//        }
//    }

//    //private async void HandleLobbyPolling()
//    //{
//    //    if (joinedLobby == null)
//    //    {
//    //        return;
//    //    }

//    //    pollingTimer += Time.deltaTime;
//    //    if (pollingTimer < 1f)
//    //    {
//    //        return;
//    //    }
//    //    pollingTimer = 0f;

//    //    joinedLobby = await LobbyService.Instance.GetLobbyAsync(joinedLobby.Id);

//    //    if (!isHost)
//    //    {
//    //        if (joinedLobby.Data[KEY_RELAY_CODE].Value != "0")
//    //        {
//    //            Debug.Log("StartGame");
//    //            string relayCode = joinedLobby.Data[KEY_RELAY_CODE].Value;

//    //            relay_.JoinRelay(relayCode);
//    //            joinedLobby = null;
//    //        }
//    //    }
//    //}
//}
