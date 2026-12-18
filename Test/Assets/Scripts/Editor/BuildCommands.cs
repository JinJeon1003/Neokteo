#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Neokteo.EditorTools
{
    /// <summary>
    /// 빌드 명령. 메뉴 Neokteo → 빌드 와 배치모드(Jenkins, -executeMethod)가 같은 함수를 쓴다.
    /// 결과는 프로젝트 폴더의 Builds/(Windows|Android)/ (git 제외). 빌드 전에 그 폴더를 비운다.
    /// 배치모드 인자: -buildNumber N (Android bundleVersionCode, 로그에 표시)
    /// 배치모드에서 실패하면 종료 코드 1로 끝낸다 (Jenkins가 실패로 표시).
    /// </summary>
    public static class BuildCommands
    {
        const string AndroidPackage = "com.JoyfireGames.Neokteo";
        const string WindowsOutput = "Builds/Windows/Neokteo.exe";
        const string AndroidOutput = "Builds/Android/Neokteo.apk";

        // ---- 메뉴 ----

        [MenuItem("Neokteo/빌드/Windows (개발용)")]
        public static void MenuWindows() => BuildWindows(0);

        [MenuItem("Neokteo/빌드/Android APK (개발용)")]
        public static void MenuAndroid() => BuildAndroid(0);

        /// <summary>Android 플레이어 설정만 맞춘다 (패키지 이름·IL2CPP·ARM64·가로 화면).</summary>
        [MenuItem("Neokteo/빌드/Android 설정만 맞추기")]
        public static void MenuAndroidSettings()
        {
            ApplyAndroidSettings();
            AssetDatabase.SaveAssets();
        }

        // ---- 배치모드 (Jenkinsfile에서 부른다) ----

        public static void BuildWindowsCI() => ExitOnFail(BuildWindows(ArgInt("-buildNumber")));
        public static void BuildAndroidCI() => ExitOnFail(BuildAndroid(ArgInt("-buildNumber")));

        // ---- 본체 ----

        static bool BuildWindows(int buildNumber)
        {
            if (!CheckSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64, "Windows Build Support")) return false;
            return Build(BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone, WindowsOutput, buildNumber);
        }

        static bool BuildAndroid(int buildNumber)
        {
            if (!CheckSupported(BuildTargetGroup.Android, BuildTarget.Android, "Android Build Support")) return false;
            ApplyAndroidSettings();
            if (buildNumber > 0) PlayerSettings.Android.bundleVersionCode = buildNumber;
            EditorUserBuildSettings.buildAppBundle = false;   // 폰에 바로 까는 APK
            return Build(BuildTarget.Android, BuildTargetGroup.Android, AndroidOutput, buildNumber);
        }

        static void ApplyAndroidSettings()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, AndroidPackage);
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            // 가로 화면만 (양쪽 가로로는 돌아간다). 이 값은 모든 플랫폼 공용이지만 Windows에는 영향 없음.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            Debug.Log($"[빌드] Android 설정: {AndroidPackage}, IL2CPP, ARM64, 가로 화면");
        }

        static bool Build(BuildTarget target, BuildTargetGroup group, string output, int buildNumber)
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                Fail("Build Settings에 켜진 씬이 없습니다.");
                return false;
            }

            var dir = Path.GetDirectoryName(output);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);   // 지난 빌드 찌꺼기 제거
            Directory.CreateDirectory(dir);

            var label = buildNumber > 0 ? $" #{buildNumber}" : "";
            Debug.Log($"[빌드] {target}{label} 시작 (버전 {PlayerSettings.bundleVersion})");

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = target,
                targetGroup = group,
                options = BuildOptions.Development,   // 막 바로 가기·기록·치트 버튼이 보인다
            });

            var sum = report.summary;
            if (sum.result != BuildResult.Succeeded)
            {
                Fail($"{target} 빌드 실패: {sum.result}, 에러 {sum.totalErrors}개.");
                return false;
            }

            Debug.Log($"[빌드] {target}{label} 성공: {Path.GetFullPath(output)} ({sum.totalSize / (1024f * 1024f):0.0} MB, {sum.totalTime.TotalSeconds:0}초)");
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(output);
            return true;
        }

        // ---- 도우미 ----

        static bool CheckSupported(BuildTargetGroup group, BuildTarget target, string module)
        {
            if (BuildPipeline.IsBuildTargetSupported(group, target)) return true;
            Fail($"{module} 모듈이 없습니다. Unity Hub에서 이 버전에 추가해 주세요.");
            return false;
        }

        static void Fail(string message)
        {
            Debug.LogError("[빌드] " + message);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("빌드", message, "확인");
        }

        static void ExitOnFail(bool ok)
        {
            if (!ok) EditorApplication.Exit(1);
        }

        /// <summary>명령줄에서 "-이름 값"의 값을 정수로 읽는다. 없거나 틀리면 0.</summary>
        static int ArgInt(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out var v) ? v : 0;
        }
    }
}
#endif
