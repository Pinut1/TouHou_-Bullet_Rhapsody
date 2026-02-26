/// <summary>
/// RoomController가 적/보스/미니보스를 하나의 리스트로 관리하기 위한 인터페이스.
/// Enemy, Boss 모두 이 인터페이스를 구현하면 RoomController에서 통합 추적 가능.
/// </summary>
public interface ITrackableEnemy
{
    bool IsDead { get; }
}
