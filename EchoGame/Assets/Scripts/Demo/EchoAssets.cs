using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Общие ресурсы для скриптов, которые создают объекты кодом:
// спрайты и звуки из Assets/Resources/Echo, материалы и шаблон света со сцены.
public static class EchoAssets
{
    const float PixelsPerUnit = 200f;

    static readonly Dictionary<(string, float), Sprite> sprites = new Dictionary<(string, float), Sprite>();
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    static Light2D lightTemplate;
    static Font font;

    public static Sprite Sprite(string name, float pixelsPerUnit = PixelsPerUnit)
    {
        var key = (name, pixelsPerUnit);
        Sprite sprite;
        if (sprites.TryGetValue(key, out sprite) && sprite != null) return sprite;

        var texture = Resources.Load<Texture2D>("Echo/" + name);
        if (texture == null)
        {
            Debug.LogWarning("Нет текстуры Resources/Echo/" + name);
            return null;
        }
        sprite = UnityEngine.Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
        sprites[key] = sprite;
        return sprite;
    }

    public static AudioClip Clip(string name)
    {
        AudioClip clip;
        if (clips.TryGetValue(name, out clip) && clip != null) return clip;
        clip = Resources.Load<AudioClip>("Echo/" + name);
        clips[name] = clip;
        return clip;
    }

    // Материал без освещения: эффект виден даже в темноте (берём у кольца шума).
    public static Material FxMaterial
    {
        get
        {
            var player = GameManager.Instance != null ? GameManager.Instance.player : null;
            return player != null && player.noiseRing != null ? player.noiseRing.sharedMaterial : null;
        }
    }

    // Шрифт интерфейса берём у текста сообщений, чтобы всё было в одном стиле.
    public static Font Font
    {
        get
        {
            if (font != null) return font;
            var gm = GameManager.Instance;
            if (gm != null && gm.startPanel != null)
            {
                var authors = gm.startPanel.transform.Find("Authors");
                if (authors != null) font = authors.GetComponent<Text>().font;
            }
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    public static Font TitleFont
    {
        get
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.endTitle != null && gm.endTitle.font != null) return gm.endTitle.font;
            return Font;
        }
    }

    // Light2D, созданный через AddComponent, не освещает ни один слой сортировки,
    // поэтому новый свет делаем копией лампы со сцены и меняем ей цвет и радиус.
    public static Light2D CreateLight(Vector3 position, Color color, float radius, float intensity, Transform parent = null)
    {
        if (lightTemplate == null)
        {
            var lamp = Object.FindObjectOfType<FlickerLight>();
            if (lamp != null) lightTemplate = lamp.GetComponent<Light2D>();
            if (lightTemplate == null) return null;
        }

        var go = Object.Instantiate(lightTemplate.gameObject, position, Quaternion.identity, parent);
        go.name = "Light (код)";
        var flicker = go.GetComponent<FlickerLight>();
        if (flicker != null)
        {
            flicker.enabled = false;
            Object.Destroy(flicker);
        }
        for (int i = go.transform.childCount - 1; i >= 0; i--) Object.Destroy(go.transform.GetChild(i).gameObject);

        var light = go.GetComponent<Light2D>();
        light.color = color;
        light.intensity = intensity;
        light.pointLightOuterRadius = radius;
        light.pointLightInnerRadius = radius * 0.15f;
        return light;
    }

    // Ищет спрайт интерфейса (например, скруглённую плашку) среди картинок Canvas.
    public static Sprite FindUiSprite(string spriteName)
    {
        foreach (var image in Object.FindObjectsOfType<Image>(true))
            if (image.sprite != null && image.sprite.name == spriteName) return image.sprite;
        return null;
    }
}
