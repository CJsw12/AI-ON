using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// The Windows local STT worker must travel with the executable, outside *_Data.
public sealed class StorySpeechBuild : IPostprocessBuildWithReport
{
    public int callbackOrder => 100;
    public void OnPostprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.StandaloneWindows64) return;
        string source = Path.GetFullPath(Path.Combine(Application.dataPath, "../Tools/StorySpeech/transcribe.py"));
        if (!File.Exists(source)) throw new BuildFailedException("Missing Tools/StorySpeech/transcribe.py");
        string folder = Path.Combine(Path.GetDirectoryName(report.summary.outputPath), "Tools", "StorySpeech");
        Directory.CreateDirectory(folder);
        File.Copy(source, Path.Combine(folder, "transcribe.py"), true);
        File.WriteAllText(Path.Combine(folder, "설치안내.txt"), "음성 인식에는 uv와 Python 실행 환경이 필요합니다. 첫 실행 시 faster-whisper와 음성 모델을 내려받습니다. 인터넷 연결이 필요하며 모델은 사용자 PC에 캐시됩니다.");
    }
}
