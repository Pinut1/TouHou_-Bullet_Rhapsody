/// <summary>
/// 방의 종류를 정의하는 열거형.
/// RoomController 및 맵 생성 알고리즘에서 공통으로 사용됩니다.
/// </summary>
public enum RoomType
{
    Normal,     // 잡몹 전투방
    EliteBoss,  // 중보스 / 미니보스방
    Boss,       // 스테이지 최종 보스방
    Shop,       // 상점방 (전투 없음)
    Gamble,     // 도박방 (전투 없음)
    Secret,     // 비밀방 / 이벤트방 (전투 없음)
    Start,      // 시작방 (전투 없음)
}
