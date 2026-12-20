#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Четыре снимка вокруг станка (спереди/слева/справа/сзади) — чтобы определить,
/// на какую грань корпуса смотрит дверной проём. Запуск без -quit:
///   Unity.exe -batchmode -projectPath <проект> -executeMethod FacesShot.Capture -logFile <лог>
/// </summary>
public static class FacesShot
{
    const string ScenePath = "Assets/Scenes/Workshop.unity";

    public static void Capture()
    {
        string dir = System.Environment.GetEnvironmentVariable("CDM_SHOT_DIR")
                     ?? @"C:\Users\utesh\labs\_shots";
        Directory.CreateDirectory(dir);

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EditorApplication.isPlaying = true;

        Vector3 target = new Vector3(0f, 1.6f, 6f); // центр станка
        Vector3[] offsets = {
            new Vector3(0f, 1.4f, -7f),   // спереди  (-Z, к конвейерам)
            new Vector3(-7f, 1.4f, 0f),   // слева    (-X)
            new Vector3(7f, 1.4f, 0f),    // справа   (+X)
            new Vector3(0f, 1.4f, 7f)     // сзади    (+Z)
        };
        string[] names = { "front", "left", "right", "back" };

        float start = 0f;
        int idx = 0;
        bool sunOff = false;
        EditorApplication.update += Tick;

        void Tick()
        {
            if (start == 0f) { start = Time.realtimeSinceStartup; return; }
            if (!sunOff)
            {
                sunOff = true; // убрать пересвет от солнца — вмятины проёма видны лучше
                var sun = GameObject.Find("Directional Light");
                if (sun != null) sun.SetActive(false);
            }
            float t = Time.realtimeSinceStartup - start;
            if (t > 40f || idx >= offsets.Length)
            {
                EditorApplication.update -= Tick;
                EditorApplication.Exit(0);
                return;
            }
            if (t < 3f + idx * 2f) return; // прогрев + пауза между ракурсами
            Camera cam = GameObject.Find("Main Camera")?.GetComponent<Camera>();
            if (cam != null)
            {
                cam.transform.position = target + offsets[idx];
                cam.transform.LookAt(target);
                SimShotSave(cam, Path.Combine(dir, "face_" + names[idx] + ".png"));
                idx++;
            }
        }
    }

    static void SimShotSave(Camera cam, string path)
    {
        RenderTexture rt = new RenderTexture(1280, 900, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(1280, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 900), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        RenderTexture.active = null;
        cam.targetTexture = null;
        Debug.Log("FacesShot: saved " + path);
    }
}
#endif