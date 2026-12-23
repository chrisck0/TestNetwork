using Unity.Netcode;
using UnityEngine;

public struct NetworkPlayerInput : INetworkSerializable
{
    public int Tick;
    public Vector2 MoveInput;
    public Vector3 MouseWorldPosition;

    public NetworkPlayerInput(int tick, Vector2 moveInput, Vector3 mouseWorldPosition)
    {
        Tick = tick;
        MoveInput = moveInput;
        MouseWorldPosition = mouseWorldPosition;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Tick);
        serializer.SerializeValue(ref MoveInput);
        serializer.SerializeValue(ref MouseWorldPosition);
    }

    public void Print()
    {
        Debug.Log($"Tick : {Tick}, MoveInput : {MoveInput}, MouseWorldPosition : {MouseWorldPosition}");
    }
}
