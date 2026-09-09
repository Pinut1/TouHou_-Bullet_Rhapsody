using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

// Opt-in result capture that re-registers after EnterPlayMode domain reloads.
[InitializeOnLoad]
public sealed class CombatValidationTestReport : ICallbacks
{
    private const string PathKey = "CombatValidationTestReport.OutputPath";
    static CombatValidationTestReport() => TestRunnerApi.RegisterTestCallback(new CombatValidationTestReport());

    public static void RunWorkshopTests(string outputPath)
    {
        SessionState.SetString(PathKey, outputPath);
        var api = ScriptableObject.CreateInstance<TestRunnerApi>();
        api.Execute(new ExecutionSettings(new Filter
        {
            testMode = TestMode.EditMode,
            groupNames = new[] { "CombatValidationPlayModeTests" }
        }));
    }

    public static void RunForestRegressionTests(string outputPath)
    {
        SessionState.SetString(PathKey, outputPath);
        var api = ScriptableObject.CreateInstance<TestRunnerApi>();
        api.Execute(new ExecutionSettings(new Filter
        {
            testMode = TestMode.EditMode,
            groupNames = new[]
            {
                "CombatValidationAssetEditModeTests",
                "CombatValidationPlayModeTests"
            }
        }));
    }

    public static void RunForestReferenceRoomTests(string outputPath)
    {
        SessionState.SetString(PathKey, outputPath);
        var api = ScriptableObject.CreateInstance<TestRunnerApi>();
        api.Execute(new ExecutionSettings(new Filter
        {
            testMode = TestMode.EditMode,
            testNames = new[]
            {
                "CombatValidationAssetEditModeTests.ForestReferenceRoomUsesAuthoredRuleTileAndPreservesArenaPhysics",
                "CombatValidationPlayModeTests.ForestCoversBlockBodiesAndEveryProjectileModeThenRestoreOnReset"
            }
        }));
    }

    public void RunStarted(ITestAdaptor testsToRun) { }
    public void TestStarted(ITestAdaptor test) { }
    public void TestFinished(ITestResultAdaptor result)
    {
        if (!result.Test.IsSuite && !string.IsNullOrEmpty(SessionState.GetString(PathKey, string.Empty)))
            Debug.Log("[WorkshopTest] " + result.FullName + ": " + result.TestStatus + " " + result.Message);
    }
    public void RunFinished(ITestResultAdaptor result)
    {
        string path = SessionState.GetString(PathKey, string.Empty);
        if (string.IsNullOrEmpty(path)) return;
        TestRunnerApi.SaveResultToFile(result, path);
        SessionState.EraseString(PathKey);
        if (System.IO.File.Exists(path))
            Debug.Log("[WorkshopTest] Results saved: " + path);
        else
            Debug.LogError("[WorkshopTest] Result export did not create a file: " + path);
    }
}
