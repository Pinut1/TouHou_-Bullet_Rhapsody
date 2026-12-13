/// <summary>
/// 플레이어 조작(이동·구르기·폭탄·조준·사격·불릿 타임)을 막아야 하는 화면이 떠 있는지 한곳에서 판단한다.
/// 스펠카드 컷신 · 보스 대사 · 퍽 선택창 · 영구 강화 창이 열려 있으면 true.
/// 대사를 넘기는 클릭·Space가 사격·구르기로 새거나, 선택창 위에서 불릿 타임이 켜지는 것을 막는다.
/// </summary>
public static class InputGate
{
    public static bool Blocked =>
        (GameDirector.Instance != null && GameDirector.Instance.IsCutscenePlaying)
        || DialogueSystem.IsPlaying
        || PerkChoiceUI.IsOpen
        || MetaUpgradeUI.IsOpen;
}
