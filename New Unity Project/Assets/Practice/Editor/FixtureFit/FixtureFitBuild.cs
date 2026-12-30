#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;

namespace First180.Practice
{
    [BuildCallbackVersion(1)]
    public sealed class FixtureFitBuild : IProcessSceneWithReport
    {
        // Run on the supplied scene before normal batching. AssetBundle builds are excluded.
        public int callbackOrder => -1000;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (BuildPipeline.isBuildingPlayer || (report == null && EditorApplication.isPlayingOrWillChangePlaymode))
                FixtureFit.PrepareSceneCopy(scene);
        }
    }
}
#endif
