//using System.Collections.Generic;
//using Unity.Services.Authentication;
//using Unity.Services.Core;
//using Unity.Services.Lobbies;
//using Unity.Services.Lobbies.Models;
//using UnityEngine;

//public class CreateLobby : MonoBehaviour
//{
//    const int MAX_PLAYERS = 4;
//    const string KEY_RELAY_CODE = "RelayCode";

//    private Lobby hostLobby;
//    private bool isHost = false;
//    private string playerName;
//    private float heartbeatTimer;
//    private float heatbeatInterval = 15f;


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


//        if (hostLobby == null) Create();
//    }

//    private void Update()
//    {
//        LobbyHeatbeat();
//    }



//    public async void Create()
//    {
//        try
//        {
//            string lobbyName = "TestLobby";


//            CreateLobbyOptions createLobbyOptions = new CreateLobbyOptions()
//            {
//                IsPrivate = false,
//                Player = new Player(AuthenticationService.Instance.PlayerId)
//                {
//                    Data = new Dictionary<string, PlayerDataObject>(){
//                        //{"PlayerName", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Public,playerName)}
//                        {"PlayerName", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Public,"Player1")}
//                    }
//                },
//                Data = new Dictionary<string, DataObject>()
//                {
//                    {KEY_RELAY_CODE, new DataObject(DataObject.VisibilityOptions.Member, "0")}
//                }
//            };

//            isHost = true;
//            hostLobby = await LobbyService.Instance.CreateLobbyAsync(lobbyName, MAX_PLAYERS, createLobbyOptions);

//            Debug.Log("Lobby created:" + hostLobby.LobbyCode);
//        }
//        catch (LobbyServiceException e)
//        {
//            Debug.Log("Exception:" + e.Message);
//        }
//    }


//    private async void LobbyHeatbeat()
//    {
//        if (hostLobby != null)
//        {
//            heartbeatTimer += Time.deltaTime;
//            if (heartbeatTimer > heatbeatInterval)
//            {
//                heartbeatTimer = 0.0f;
//                await LobbyService.Instance.SendHeartbeatPingAsync(hostLobby.Id);
//            }
//        }
//    }

//    //public async void StartGame()
//    //{
//    //    if (isHost)
//    //    {
//    //        try
//    //        {
//    //            Debug.Log("StartGame");
//    //            // ここ、エラーが出ます。RelayTest更新までは右辺を"test";とかにしておいても良し
//    //            string relayCode = await relayTest.CreateRelayButton();


//    //            Lobby lobby = await Lobbies.Instance.UpdateLobbyAsync(joinedLobby.Id, new UpdateLobbyOptions
//    //            {
//    //                Data = new Dictionary<string, DataObject>{
//    //                    {KEY_RELAY_CODE, new DataObject(DataObject.VisibilityOptions.Member, relayCode)}
//    //                }
//    //            });
//    //            Debug.Log("Lobby started: " + joinedLobby.Id);
//    //        }
//    //        catch (LobbyServiceException e)
//    //        {
//    //            Debug.Log("Error starting lobby: " + e.Message);
//    //        }
//    //    }
//    //}
//}