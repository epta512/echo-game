using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Object;

// Demo остаётся исходником для общих объектов, света, камеры и интерфейса.
public static class EchoLevels
{
    static GameObject Get(string name) => GameObject.Find(name);
    static string PathFor(string scene) => "Assets/Scenes/" + scene + ".unity";

    [MenuItem("ЭХО/Пересобрать тоннель и депо")]
    public static void Generate()
    {
        if (!Application.isBatchMode && (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() ||
            !EditorUtility.DisplayDialog("ЭХО", "Заменить Tunnel и Depot сценами из генератора?", "Заменить", "Отмена"))) return;
        Build(true);
        Build(false);
        EditorBuildSettings.scenes = new[] { "Demo", "Tunnel", "Depot", "Prototype" }
            .Select(name => new EditorBuildSettingsScene(PathFor(name), true)).ToArray();
        EditorSceneManager.OpenScene(PathFor("Demo"));
    }

    static GameObject Tile(string name, string sprite, float x, float y, float w, float h, int order, bool solid = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(Get("Level").transform);
        go.transform.position = new Vector2(x, y);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Lit.mat");
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/" + sprite + ".png");
        if (sprite == "machine" || sprite == "arrow" || sprite.StartsWith("paper_"))
            go.transform.localScale = new Vector3(w / sr.sprite.bounds.size.x, h / sr.sprite.bounds.size.y, 1);
        else
        {
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(w, h);
        }
        sr.sortingOrder = order;
        if (solid) go.AddComponent<BoxCollider2D>().size = sr.size;
        return go;
    }

    static void Zone(bool water, float x, float y, float w, float h)
    {
        var go = Tile(water ? "Вода" : "Настил", water ? "floor_water" : "floor_metal", x, y, w, h, -9, true);
        go.layer = 2;
        go.GetComponent<BoxCollider2D>().isTrigger = true;
        go.AddComponent<SurfaceZone>().kind = water ? SurfaceZone.Kind.Water : SurfaceZone.Kind.Metal;
    }

    static void Wall(float x, float y, float w, float h)
    {
        Tile("Перегородка", "wall", x, y, w, h, 0, true);
        Tile("Разметка", "hazard", x, y - h / 2 + 0.06f, w, 0.12f, 1);
    }

    static void Guard(int number, float x, float y, float dx = 0, float dy = 0)
    {
        var go = Instantiate(Get("Enemy_1"), Get("Enemies").transform);
        go.name = "Пост " + number;
        go.transform.position = new Vector2(x, y);
        if (dx == 0 && dy == 0) return;
        var end = new GameObject("Маршрут " + number).transform;
        end.SetParent(Get("Enemies").transform);
        end.position = new Vector2(x + dx, y + dy);
        var start = new GameObject("Возврат " + number).transform;
        start.SetParent(end);
        start.position = go.transform.position;
        go.GetComponent<EnemyAI>().patrolPoints = new[] { end, start };
    }

    static void Build(bool tunnel)
    {
        var scene = EditorSceneManager.OpenScene(PathFor("Demo"));
        foreach (string group in new[] { "Floor", "Surfaces", "Obstacles", "PatrolPoints_2", "PatrolPoints_3",
            "Enemy_2", "Enemy_3", "Enemy_4", "Crate_3", "Crate_4", "Crate_5" })
            if (Get(group)) DestroyImmediate(Get(group));
        foreach (var tr in FindObjectsOfType<Transform>().Where(t => t.name.StartsWith("Wall_Lobby") ||
            t.name.StartsWith("Wall_Platform") || t.name == "Wall_Middle" || t.name == "arrow" ||
            t.name.StartsWith("paper_") || t.name.StartsWith("Edge_")).ToArray())
            if (tr) DestroyImmediate(tr.gameObject);

        Get("GameManager").GetComponent<GameManager>().startAir = tunnel ? 48 : 62;
        Tile("Бетон", "floor_concrete", 12.8f, 6.4f, 25.6f, 12.8f, -10);
        Get("Crate_1").transform.position = tunnel ? new Vector2(9.8f, 6) : new Vector2(14, 8);
        if (tunnel) Get("Crate_2").transform.position = new Vector2(19.9f, 5);
        else DestroyImmediate(Get("Crate_2"));

        if (tunnel)
        {
            Zone(true, 5.2f, 6.4f, 6.4f, 12.3f);
            Zone(true, 12.3f, 6.4f, 5, 12.3f);
            Zone(true, 18.6f, 6.4f, 5.4f, 12.3f);
            Zone(false, 23.2f, 6.4f, 1.4f, 12.3f);
            Wall(6, 4.4f, 0.65f, 8.4f);
            Wall(12, 8.35f, 0.65f, 8.5f);
            Wall(18, 4.4f, 0.65f, 8.4f);
            Wall(9, 6.6f, 0.65f, 4);
            Wall(15, 6.6f, 0.65f, 4);
            Guard(1, 5, 11.6f, 3.8f, 0);
            Guard(2, 10.6f, 8, 0, -6);
            Guard(3, 14, 2.4f, 0, 6);
            Guard(4, 17, 11.7f, 4, 0);
            Guard(5, 23.6f, 4.8f);
        }
        else
        {
            Zone(false, 6, 6.4f, 8, 12.3f);
            Zone(false, 17.4f, 6.4f, 11.6f, 12.3f);
            for (int row = 0; row < 3; row++)
            {
                float y = 2.2f + row * 4.2f;
                Wall(8.7f, y, 10, 1.55f);
                for (int j = 0; j < 5; j++)
                    Tile("Люк", "machine", 4.8f + 1.95f * j, y, 1.6f, 1.2f, 2);
                Tile("Рельс", "hazard", 8.7f, y + 0.72f, 10, 0.1f, 2);
            }
            Wall(17, 9.3f, 1, 3.3f);
            Wall(17, 3.5f, 1, 3.3f);
            Wall(23, 2.8f, 0.5f, 5.2f);
            Wall(23, 10, 0.5f, 5.2f);
            var gate = Tile("Ворота", "rail", 23, 6.4f, 0.21f, 2, 2, true);
            gate.AddComponent<DepotGate>();
            var motor = gate.AddComponent<AudioSource>();
            motor.playOnAwake = false;
            motor.clip = Get("Crate_1").GetComponent<Crate>().openClip;
            motor.pitch = 0.55f;
            Guard(1, 5, 5.1f);
            Guard(2, 8, 3.6f, 5, 0);
            Guard(3, 6, 9.2f, 6, 0);
            Guard(4, 11, 7.7f);
            Guard(5, 15.6f, 2, 0, 8);
            Guard(6, 18.5f, 11, 0, -8);
            Guard(7, 21, 4.6f);
            Guard(8, 21.3f, 9.5f);
        }
        DestroyImmediate(Get("Enemy_1"));
        Vector2[] lamps = tunnel
            ? new Vector2[] { new(3, 7), new(6, 10), new(10, 5), new(12, 2), new(16, 5), new(18, 10), new(21, 8), new(24, 5) }
            : new Vector2[] { new(3, 5), new(6, 9), new(10, 4), new(14, 8), new(16, 3), new(18, 10), new(20, 6), new(23, 7.8f) };
        for (int i = 0; i < lamps.Length; i++)
        {
            var lamp = Get("Lamp_" + (i + 1));
            lamp.transform.position = lamps[i];
            var light = lamp.GetComponentInChildren<Light2D>();
            light.color = i == 7 ? new Color(1, 0.25f, 0.12f) : tunnel ? new Color(0.35f, 0.85f, 1) : new Color(1, 0.62f, 0.28f);
            light.intensity = 1.65f;
            light.pointLightOuterRadius = 4;
            lamp.GetComponent<SpriteRenderer>().color = light.color;
            if (i == 1 || i == 3 || i == 5 || i == 6)
                Tile("Указатель", "arrow", lamps[i].x + 0.7f, lamps[i].y, 0.8f, 0.5f, -5);
        }
        for (int i = 0; i < 3; i++)
        {
            int id = new[] { 1, 3, 2 }[i];
            float y = tunnel ? new[] { 7.5f, 2.7f, 9.5f }[i] : new[] { 5.2f, 4.5f, 6.4f }[i];
            Tile("paper_" + id, "paper_" + id, 3 + i * 8.5f, y, 0.24f, 0.24f, -5);
        }
        if (!EditorSceneManager.SaveScene(scene, PathFor(tunnel ? "Tunnel" : "Depot"), true))
            throw new System.Exception("Не удалось сохранить сцену");
    }
}
