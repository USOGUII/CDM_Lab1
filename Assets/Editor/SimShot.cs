#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Снимки сцены в режиме Play (batch): через t секунд после старта запуска
/// рендерит общий план и крупный план ячейки, сохраняет PNG, выходит из Unity.
/// Запуск (без -quit, выход из кода):
///   Unity.exe -batchmode -projectPath <проект> -executeMethod SimShot.Capture -logFile <лог>
/// Переменные окружения: CDM_SHOT_DIR — папка снимков, CDM_SHOT_TIMES — "10,16,22" сек.
/// </summary>
public static class SimShot
{
    const string ScenePath = "Assets/Scenes/Workshop.unity";

    public static void Capture()
    {
        string dir = System.Environment.GetEnvironmentVariable("CDM_SHOT_DIR")
                     ?? @"C:\Users\utesh\labs\_shots";
        Directory.CreateDirectory(dir);
        float[] times = new float[] { 10f, 16f, 22f };
        string tEnv = System.Environment.GetEnvironmentVariable("CDM_SHOT_TIMES");
        if (!string.IsNullOrEmpty(tEnv))
            times = System.Array.ConvertAll(tEnv.Split(','), float.Parse);

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EditorApplication.isPlaying = true;

        float start = 0f; // время входа в play
        int idx = 0;
        EditorApplication.update += Tick;

        void Tick()
        {
            if (start == 0f) { start = Time.realtimeSinceStartup; return; }
            float t = Time.realtimeSinceStartup - start;
            if (t > 60f) { EditorApplication.update -= Tick; EditorApplication.Exit(1); return; }
            if (start != 0f && idx < times.Length && t >= times[idx])
            {
                Camera cam = GameObject.Find("Main Camera")?.GetComponent<Camera>();
                if (cam != null)
                {
                    SavePng(cam, Path.Combine(dir, "sim_" + idx + ".png"), 1280, 800);
                    // крупный план ячейки
                    Vector3 p = cam.transform.position, r = cam.transform.rotation * Vector3.forward;
                    cam.transform.position = new Vector3(7.5f, 4.5f, -5.5f);
                    cam.transform.LookAt(new Vector3(0f, 1.4f, 3.2f));
                    SavePng(cam, Path.Combine(dir, "sim_close_" + idx + ".png"), 1920, 1080);
                    cam.transform.position = p;
                }
                idx++;
                if (idx >= times.Length)
                {
                    EditorApplication.update -= Tick;
                    EditorApplication.isPlaying = false;
                    EditorApplication.Exit(0);
                }
            }
        }
    }

    static void SavePng(Camera cam, string path, int w, int h)
    {
        RenderTexture rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        RenderTexture.active = null;
        cam.targetTexture = null;
        Debug.Log("SimShot: saved " + path);
    }
}
#endif