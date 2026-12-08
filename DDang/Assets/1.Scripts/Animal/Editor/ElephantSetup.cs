using Animal;
using Fusion;
using Online;
using UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 코끼리 테스트 준비를 한 번에 해 주는 일회용 에디터 스크립트. 다 되면 이 파일은 지워도 됨.
//  1) 프리팹 3.Prefabs/Animal/Elephant: 루트 + Elephant + OnlineAnimal + NetworkObject, 모델 자식 Scale 2 (콜라이더 없음, 거리 판정)
//  2) AnimalData 4.Data/Animal/Elephant: 코끼리, 타일 조작, 15초, onlineReady, 아이콘, 도감 설명
//  3) AnimalManager 프리팹 Roster에 추가
//  4) Mainmenu 씬: 도감 목록(MainMenuInstaller Animals)에 추가 + AnimalManager Force Animal = Elephant (테스트용, 커밋 전에 꼭 비우기)
// 프리팹이 아직 없을 때 유니티가 스크립트를 불러오며 한 번 실행. 수동 실행: 상단 메뉴 DDang → 코끼리 테스트 준비
[InitializeOnLoad]
internal static class ElephantSetup
{
    private const string ModelPath = "Assets/Resourse/Elephant.obj";
    private const string IconPath = "Assets/2.GameResource/UI/icon/Animal/Elephant.png";
    private const string PrefabPath = "Assets/3.Prefabs/Animal/Elephant.prefab";
    private const string DataPath = "Assets/4.Data/Animal/Elephant.asset";
    private const string ManagerPrefabPath = "Assets/3.Prefabs/Manager/AnimalManager.prefab";
    private const string MainmenuPath = "Assets/0.Scenes/Mainmenu.unity";

    static ElephantSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null) Run();
        };
    }

    [MenuItem("DDang/코끼리 테스트 준비")]
    private static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        GameObject prefab = BuildPrefab();
        if (prefab == null) return;
        AnimalData data = BuildData(prefab);
        AddToRoster(data);
        SetupMainmenu(data);
        AssetDatabase.SaveAssets();
        Debug.Log("[ElephantSetup] 코끼리 테스트 준비 끝! Mainmenu에서 Play 하세요.");
    }

    private static GameObject BuildPrefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab != null) return prefab;

        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null)
        {
            Debug.LogWarning($"[ElephantSetup] 모델이 없어요: {ModelPath}");
            return null;
        }

        var root = new GameObject("Elephant");
        root.AddComponent<Elephant>();                              // OnlineAnimal이 AnimalBase를 요구하므로 먼저
        root.AddComponent<OnlineAnimal>();
        root.AddComponent<NetworkObject>();

        var child = (GameObject)PrefabUtility.InstantiatePrefab(model);
        child.transform.SetParent(root.transform, false);
        child.transform.localPosition = new Vector3(0f, 0f, 0.5f); // 코가 앞으로 길어서 몸통이 2×2 가운데 오게
        child.transform.localRotation = Quaternion.identity;
        child.transform.localScale = Vector3.one * 2f;

        prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        Debug.Log($"[ElephantSetup] 프리팹 생성: {PrefabPath}", prefab);
        return prefab;
    }

    private static AnimalData BuildData(GameObject prefab)
    {
        var data = AssetDatabase.LoadAssetAtPath<AnimalData>(DataPath);
        if (data != null) return data;

        data = ScriptableObject.CreateInstance<AnimalData>();
        data.displayName = "코끼리";
        data.description = "쿵쿵! 밟은 칸이 하얗게 지워져요";
        data.codexDescription = "커다란 몸(2×2)으로 맵을 일직선으로 쿵쿵 가로질러요.\n"
            + "코끼리가 밟은 칸은 누구 색이든 <b>흰색</b>으로 돌아가요. 벽이나 맵 끝에 닿으면 \"뿌우~\" 하고 방향을 바꿔요.\n"
            + "부딪히면 2칸 밀려나요.\n\n"
            + "<b>팁</b>  코끼리가 코를 치켜들면 출발 신호! 가는 길에서 비켜서세요.";
        data.icon = AssetDatabase.LoadAssetAtPath<Sprite>(IconPath);
        data.category = AnimalType.TileControl;
        data.prefab = prefab.GetComponent<Elephant>();
        data.duration = 15f;
        data.spawnArea = AnimalSpawnArea.RandomFloor;
        data.inRotation = true;
        data.onlineReady = true;
        AssetDatabase.CreateAsset(data, DataPath);
        if (data.icon == null) Debug.LogWarning($"[ElephantSetup] 아이콘을 못 찾았어요: {IconPath}");
        Debug.Log($"[ElephantSetup] AnimalData 생성: {DataPath}", data);
        return data;
    }

    private static void AddToRoster(AnimalData data)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(ManagerPrefabPath);
        var manager = root.GetComponentInChildren<AnimalManager>(true);
        if (manager == null)
        {
            Debug.LogWarning("[ElephantSetup] AnimalManager 프리팹에서 AnimalManager를 못 찾았어요.");
            PrefabUtility.UnloadPrefabContents(root);
            return;
        }

        var so = new SerializedObject(manager);
        if (AppendUnique(so.FindProperty("roster"), data))
        {
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, ManagerPrefabPath);
            Debug.Log("[ElephantSetup] AnimalManager Roster에 코끼리 추가");
        }
        PrefabUtility.UnloadPrefabContents(root);
    }

    private static void SetupMainmenu(AnimalData data)
    {
        Scene scene = SceneManager.GetSceneByPath(MainmenuPath);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(MainmenuPath, OpenSceneMode.Additive);

        AnimalManager manager = null;
        MainMenuInstaller installer = null;
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            if (manager == null) manager = go.GetComponentInChildren<AnimalManager>(true);
            if (installer == null) installer = go.GetComponentInChildren<MainMenuInstaller>(true);
        }

        if (installer == null) Debug.LogWarning("[ElephantSetup] Mainmenu 씬에서 MainMenuInstaller(도감 목록)를 못 찾았어요.");
        else
        {
            var so = new SerializedObject(installer);
            if (AppendUnique(so.FindProperty("animals"), data))
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log("[ElephantSetup] 도감 목록에 코끼리 추가");
            }
        }

        if (manager == null) Debug.LogWarning("[ElephantSetup] Mainmenu 씬에서 AnimalManager를 못 찾았어요.");
        else
        {
            var so = new SerializedObject(manager);
            so.FindProperty("forceAnimal").objectReferenceValue = data;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[ElephantSetup] Mainmenu Force Animal = 코끼리 (커밋 전에 꼭 비우세요)");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedHere) EditorSceneManager.CloseScene(scene, true);
    }

    private static bool AppendUnique(SerializedProperty list, Object item)
    {
        if (list == null) return false;
        for (int i = 0; i < list.arraySize; i++)
            if (list.GetArrayElementAtIndex(i).objectReferenceValue == item) return false;
        list.arraySize++;
        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = item;
        return true;
    }
}
