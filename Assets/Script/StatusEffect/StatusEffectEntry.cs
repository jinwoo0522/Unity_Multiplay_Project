using System;
using Unity.Netcode;

// NetworkList 전송용 효과 한 건 — fDuration이 0이면 끝나는 시점이 정해지지 않은 효과(에어본·채널링)
public struct StatusEffectEntry : INetworkSerializable, IEquatable<StatusEffectEntry>
{
    public StatusEffectType type;
    public float            fDuration;
    public double           dEndTime;   // 서버 시간 기준

    public bool HasDuration => fDuration > 0f;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref type);
        serializer.SerializeValue(ref fDuration);
        serializer.SerializeValue(ref dEndTime);
    }

    public bool Equals(StatusEffectEntry other) =>
        type      == other.type      &&
        fDuration == other.fDuration &&
        dEndTime  == other.dEndTime;
}
