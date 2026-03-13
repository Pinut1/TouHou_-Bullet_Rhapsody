/// <summary>
/// RoomController가 잡몹/보스를 구별 없이 단일 리스트로 추적하기 위한 인터페이스.
/// Enemy, Boss 모두 이 인터페이스를 구현한다.
/// </summary>
public interface ITrackableEnemy
{
    /// <summary>true이면 RoomController가 클리어 조건 달성으로 간주한다.</summary>
    bool IsDead { get; }
}
