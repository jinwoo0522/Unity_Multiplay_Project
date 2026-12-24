#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

// 로딩 화면이 미리 준비할 그래픽 상태를 기록한다 — 개발 빌드를 "-recordGraphicsStates 저장경로"로 실행했을 때만 동작한다.
// 플레이하며 화면에 나온 것만 기록되므로 캐릭터와 스킬을 두루 써본 뒤 게임을 종료하면 저장된다.
public static class GraphicsStateRecorder
{
    private const string RECORD_ARGUMENT = "-recordGraphicsStates";

    private static GraphicsStateCollection _collection;
    private static string _outputPath;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Begin()
    {
        string[] args = Environment.GetCommandLineArgs();
        int iIndex = Array.IndexOf(args, RECORD_ARGUMENT);
        if (iIndex < 0 || iIndex + 1 >= args.Length) return;

        _outputPath = args[iIndex + 1];
        _collection = new GraphicsStateCollection();
        Debug.Log($"그래픽 상태 기록 시작: {_collection.BeginTrace()}");
        Application.quitting += Save;
    }

    private static void Save()
    {
        _collection.EndTrace();
        bool isSaved = _collection.SaveToFile(_outputPath);
        Debug.Log($"그래픽 상태 {_collection.totalGraphicsStateCount}개 저장({_outputPath}): {isSaved}");
    }
}
#endif
