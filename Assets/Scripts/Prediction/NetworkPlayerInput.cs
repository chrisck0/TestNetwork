using Unity.Netcode;
using UnityEngine;

public struct NetworkPlayerInput : INetworkSerializable
{
    public int Tick;
    public Vector2 MoveInput;
    public Vector3 ViewPort;

    public NetworkPlayerInput(int tick, Vector2 moveInput, Vector3 viewPort)
    {
        Tick = tick;
        MoveInput = moveInput;
        ViewPort = viewPort;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Tick);
        serializer.SerializeValue(ref MoveInput);
        serializer.SerializeValue(ref ViewPort);
    }
}
