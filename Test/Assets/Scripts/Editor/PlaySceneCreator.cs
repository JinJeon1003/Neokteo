#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Neokteo.Game;
using Neokteo.Game.UI;

namespace Neokteo.EditorTools
{
    /// <summary>
    /// 메뉴 Neokteo → Create Play Scene : RunView가 붙은 테스트 씬을 만들고 시즌 1 데이터까지 연결한다.
    /// 먼저 Neokteo → Generate Season 1 Data를 한 번 실행해 두면 데이터가 자동으로 연결된다.
    /// </summary>
    public static class PlaySceneCreator
    {
        const string ScenePath = "Assets/Scenes/RunPrototype.unity";
        const string DatabasePath = "Assets/Data/Season1Database.asset";

        [MenuItem("Neokteo/Create Play Scene")]
        public static void Create()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var go = new GameObject("Run");
            var view = go.AddComponent<RunView>();

            var db = AssetDatabase.LoadAssetAtPath<GameDatabaseSO>(DatabasePath);
            if (db != null)
            {
                var so = new SerializedObject(view);
                so.FindProperty("database").objectReferenceValue = db;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogWarning("[Neokteo] 시즌 1 데이터 에셋이 없어 코드 속 데이터로 실행합니다. " +
                                 "그림을 붙이려면 Neokteo → Generate Season 1 Data를 먼저 실행하세요.");
            }

            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            Selection.activeGameObject = go;
            Debug.Log("[Neokteo] 테스트 씬을 만들었습니다: " + ScenePath + "  → Play를 누르세요.");
        }
    }
}
#endif
