#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Пакетный съём скриншотов сцены для отчёта (batch-режим, GUI не нужен):
///   Unity.exe -batchmode -quit -projectPath <путь_к_проекту> -executeMethod SceneShot.Capture -logFile <лог>
///
/// Открывает сцену цеха, рендерит Main Camera в RenderTexture и сохраняет PNG:
///   1) общий вид цеха; 2) крупный план обрабатываемой ячейки (станок + манипуляторы).
/// </summary>
public static class SceneShot
{
    const string ScenePath = "Assets/Scenes/Workshop.unity";
    const string OutDir = @"C:\Users\utesh\labs\screenshots";

    public static void Capture()
    {
        Directory.CreateDirectory(OutDir);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject camGo = GameObject.Find("Main Camera");
        if (camGo == null) { Debug.LogError("SceneShot: Main Camera not found"); return; }
        Camera cam = camGo.GetComponent<Camera>();

        // Общий вид (позиция камеры задаёт WorkshopBuilder).
        SavePng(cam, Path.Combine(OutDir, "lab1_workshop.png"), 1920, 1080);

        // Крупный план ячейки: станок CNC-001 + манипуляторы + конвейеры.
        Vector3 savedPos = cam.transform.position;
        Quaternion savedRot = cam.transform.rotation;
        cam.transform.position = new Vector3(7.5f, 4.5f, -5.5f);
        cam.transform.LookAt(new Vector3(0f, 1.4f, 3.2f));
        SavePng(cam, Path.Combine(OutDir, "lab1_cell_closeup.png"), 1920, 1080);
        cam.transform.position = savedPos;
        cam.transform.rotation = savedRot;

        Debug.Log("SceneShot: done");
    }

    static void SavePng(Camera cam, string path, int w, int h)
    {
        RenderTexture rt = new RenderTexture(w, h, 24);
        rt.Create();
        RenderTexture prev = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = prev;
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Debug.Log("SceneShot: saved " + path + " (" + new FileInfo(path).Length + " bytes)");
    }
}
#endif