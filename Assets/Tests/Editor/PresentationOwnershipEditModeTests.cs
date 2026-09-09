using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Deterministic ownership tests supplement, rather than replace, scene PlayMode tests.
public class PresentationOwnershipEditModeTests
{
    private readonly List<GameObject> _owned = new List<GameObject>();
    private float _timeScale;
    private float _fixedDelta;

    [SetUp]
    public void SetUp()
    {
        _timeScale = Time.timeScale;
        _fixedDelta = Time.fixedDeltaTime;
        Assert.IsTrue(TimeManager.Instance == null, "Do not replace a live time owner.");
        Assert.IsTrue(DialogueSystem.Instance == null, "Do not replace a live dialogue.");
        Assert.IsTrue(GameDirector.Instance == null, "Do not replace a live director.");
    }

    [TearDown]
    public void TearDown()
    {
        for (int index = _owned.Count - 1; index >= 0; index--)
            if (_owned[index] != null) Object.DestroyImmediate(_owned[index]);
        _owned.Clear();
        Time.timeScale = _timeScale;
        Time.fixedDeltaTime = _fixedDelta;
    }

    [TestCase(false)]
    [TestCase(true)]
    public void CancelledDialogueCannotReleaseReplacementPause(bool disable)
    {
        TimeManager time = Create<TimeManager>();
        DialogueSystem dialogue = Create<DialogueSystem>();
        TimeManager.PauseHandle foreign = time.AcquirePause(new object());
        var lines = new[] { new DialogueLine { speakerName = "Test", text = "Old line" } };
        IEnumerator old = dialogue.PlayDialogue(lines);
        Assert.IsTrue(old.MoveNext());
        IEnumerator oldLine = (IEnumerator)old.Current;
        Assert.IsTrue(oldLine.MoveNext());
        IEnumerator oldTyping = (IEnumerator)oldLine.Current;
        Assert.IsTrue(oldTyping.MoveNext());

        if (disable) Invoke(dialogue, "OnDisable");
        else dialogue.CancelCurrentConversation();
        Assert.IsTrue(time.IsGameplayPaused, "Foreign owner must survive cancellation.");

        IEnumerator replacement = dialogue.PlayDialogue(lines);
        Assert.IsTrue(replacement.MoveNext(), "Cancel/disable must allow immediate replacement.");
        foreign.Dispose();
        Assert.IsTrue(time.IsGameplayPaused);
        Assert.IsFalse(oldTyping.MoveNext());
        Assert.IsFalse(oldLine.MoveNext());
        Assert.IsFalse(old.MoveNext());
        Assert.IsTrue(time.IsGameplayPaused, "Old finally must not release replacement.");

        dialogue.OnSkipClicked();
        Assert.IsFalse(replacement.MoveNext());
        Assert.IsFalse(time.IsGameplayPaused);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void CancelledSpellCannotReleaseReplacementPause(bool disable)
    {
        TimeManager time = Create<TimeManager>();
        GameDirector director = Create<GameDirector>();
        TimeManager.PauseHandle foreign = time.AcquirePause(new object());
        IEnumerator old = director.PlaySpellCardCutscene(null, "Old", 10f);
        LogAssert.Expect(LogType.Warning, "[GameDirector] SpellCardDisplay UI가 연결되지 않았습니다.");
        Assert.IsTrue(old.MoveNext());
        if (disable) Invoke(director, "OnDisable");
        else director.CancelCurrentCutscene();
        Assert.IsFalse(director.IsCutscenePlaying);
        Assert.IsTrue(time.IsGameplayPaused);

        IEnumerator replacement = director.PlaySpellCardCutscene(null, "New", 10f);
        LogAssert.Expect(LogType.Warning, "[GameDirector] SpellCardDisplay UI가 연결되지 않았습니다.");
        Assert.IsTrue(replacement.MoveNext());
        foreign.Dispose();
        Assert.IsFalse(old.MoveNext());
        Assert.IsTrue(director.IsCutscenePlaying);
        Assert.IsTrue(time.IsGameplayPaused);

        director.RequestSkip();
        Assert.IsFalse(replacement.MoveNext());
        Assert.IsFalse(director.IsCutscenePlaying);
        Assert.IsFalse(time.IsGameplayPaused);
    }

    private T Create<T>() where T : MonoBehaviour
    {
        var owner = new GameObject("PresentationOwnershipTest_" + typeof(T).Name);
        _owned.Add(owner);
        T component = owner.AddComponent<T>();
        Invoke(component, "Awake");
        return component;
    }

    private static void Invoke(MonoBehaviour component, string method)
        => component.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(component, null);
}
