using Unity.Netcode;
using UnityEngine;

public struct NetworkPlayerState : INetworkSerializable
{
    public int Tick;
    public Vector3 Position;
    public Quaternion Rotation;

    public NetworkPlayerState(int tick, Vector3 position, Quaternion rotation)
    {
        Tick = tick;
        Position = position;
        Rotation = rotation;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Tick);
        serializer.SerializeValue(ref Position);
        serializer.SerializeValue(ref Rotation);
    }

    public void Print()
    {
        Debug.Log($"Tick : {Tick}, Position : {Position}, Rotation : {Rotation}");
    }
}