using System;
using UnityEngine;

namespace Animal
{
    // 동물 도감 해금 기록. 등장 경고를 처음 본 순간 해금되고 이 PC에 저장 (PlayerPrefs, 키 = 에셋 이름)
    public static class AnimalCodex
    {
        private const string Prefix = "codex_";

        public static event Action<AnimalData> Unlocked;            // 처음 만났을 때만

        public static bool IsUnlocked(AnimalData data) =>
            data != null && PlayerPrefs.GetInt(Prefix + data.name, 0) == 1;

        // 이미 해금돼 있으면 false
        public static bool Unlock(AnimalData data)
        {
            if (data == null || IsUnlocked(data)) return false;
            PlayerPrefs.SetInt(Prefix + data.name, 1);
            PlayerPrefs.Save();
            Unlocked?.Invoke(data);
            return true;
        }

#if UNITY_EDITOR
        // 테스트용: 동물 도감 기록만 지움 (설정 등 다른 저장값은 그대로)
        [UnityEditor.MenuItem("Tools/동물 도감 초기화")]
        private static void ResetAll()
        {
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:AnimalData"))
            {
                var data = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimalData>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                if (data != null) PlayerPrefs.DeleteKey(Prefix + data.name);
            }
            PlayerPrefs.Save();
            Debug.Log("동물 도감을 초기화했습니다.");
        }
#endif
    }
}
