using System;
using Unity.Collections;
using Unity.Netcode;

// 대기방 참가자 한 명 — NetworkList 전송용, 서버 쓰기·전 클라 읽기
public struct LobbyPlayer : INetworkSerializable, IEquatable<LobbyPlayer>
{
    public ulong              clientId;
    public FixedString32Bytes name;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref clientId);
        serializer.SerializeValue(ref name);
    }

    public bool Equals(LobbyPlayer other) =>
        clientId == other.clientId &&
        name     == other.name;
}
