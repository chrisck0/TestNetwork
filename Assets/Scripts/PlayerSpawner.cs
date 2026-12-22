using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerSpawner : NetworkBehaviour
{
    [SerializeField] private string _gameSceneName;
    [SerializeField] private NetworkObject _playerPrefab;
    [SerializeField] private Transform[] _spawnPoints;

    private Dictionary<ulong, int> _slotByClient = new();
    private Dictionary<ulong, NetworkObject> _spawnedObjects = new();

    public override void OnNetworkSpawn() => BindNetworkEvents();
    public override void OnNetworkDespawn() => UnbindNetworkEvents();

    private void BindNetworkEvents()
    {
        if (!IsServer) return;
        NetworkManager.SceneManager.OnLoadEventCompleted += HandleLoadEventCompleted;
        NetworkManager.OnConnectionEvent += HandleConnectionEvent;
    }

    private void UnbindNetworkEvents()
    {
        if (!IsServer) return;
        NetworkManager.SceneManager.OnLoadEventCompleted -= HandleLoadEventCompleted;
        NetworkManager.OnConnectionEvent -= HandleConnectionEvent;
    }

    private void HandleConnectionEvent(NetworkManager networkManager, ConnectionEventData data)
    {
        if (data.EventType == ConnectionEvent.ClientConnected)
        {
            SpawnPlayer(data.ClientId);
        }
        else if (data.EventType == ConnectionEvent.ClientDisconnected)
        {
            ReleaseSlot(data.ClientId);
            DespawnPlayer(data.ClientId);
        }
    }

    private void HandleLoadEventCompleted(string sceneName, LoadSceneMode loadSceneMode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
    {
        if (sceneName != _gameSceneName) return;

        foreach (ulong clientId in clientsCompleted)
        {
            SpawnPlayer(clientId);
        }
    }

    private void SpawnPlayer(ulong clientId)
    {
        if (_slotByClient.ContainsKey(clientId)) return;

        int slot = FindEmptySlot();
        if (slot == -1)
        {
            Debug.LogWarning($"PlayerSpawner : 빈 스폰 지점 없음 - {clientId}");
            return;
        }

        _slotByClient.Add(clientId, slot);
        Transform point = _spawnPoints[slot];
        NetworkObject player = Instantiate(_playerPrefab, point.position, point.rotation);
        player.SpawnAsPlayerObject(clientId, false);
        _spawnedObjects.Add(clientId, player);
    }

    private void DespawnPlayer(ulong clientId)
    {
        if (!_spawnedObjects.ContainsKey(clientId)) return;

        _spawnedObjects[clientId].Despawn();
        _spawnedObjects.Remove(clientId);
    }

    private int FindEmptySlot()
    {
        for (int i = 0; i < _spawnPoints.Length; i++)
        {
            if (!_slotByClient.ContainsValue(i)) return i;
        }

        return -1;
    }

    private void ReleaseSlot(ulong clientId)
    {
        _slotByClient.Remove(clientId);
    }
}
