using System.Collections.Generic;
using System.Linq;
using System.Text;
using Localization;
using TMPro;
using UI.Menu;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Шрифт интерфейса для трёх языков. Создаёт TMP-ассет Nunito Black со всеми буквами
/// английского, русского и казахского, ставит его на все надписи сцен и префабов
/// и привязывает постоянные надписи к ключам перевода. Повторный запуск ничего не ломает.
/// Меню: Tools → Match Stepik → Apply UI Font.
/// </summary>
public static class UiFontSetup
{
    private const string FontPath = "Assets/Font/Nunito/Nunito-Black.ttf";
    private const string AssetPath = "Assets/Font/Nunito/Nunito-Black SDF.asset";
    private const string WoodButtonPath = "Assets/Sprites/ui/WoodenButton.png";

    private static readonly string[] Scenes = { "Assets/Scenes/Boot.unity", "Assets/Scenes/Menu.unity", "Assets/Scenes/Game.unity" };
    private static readonly string[] Prefabs = { "Assets/Prefabs/ButtonLevel.prefab", "Assets/Prefabs/LoadingScreen.prefab", "Assets/Prefabs/RootScopePrefab.prefab" };

    // Английский текст в сцене → ключ перевода
    private static readonly Dictionary<string, string> KeyByText = new Dictionary<string, string>
    {
        ["Goal Score"] = "hud.goal",
        ["Score"] = "hud.score",
        ["Moves"] = "hud.moves",
        ["Menu"] = "end.menu",
        ["Loading..."] = "loading",
    };

    private static readonly HashSet<string> NumberTexts = new HashSet<string> { "ScoreText", "GoalScoreText", "MovesText" };

    // Тёмно-коричневая обводка, как у дерева интерфейса: светлые буквы читаются на любом фоне
    private static readonly Color Outline = new Color(0.27f, 0.13f, 0.04f, 1f);

    [MenuItem("Tools/Match Stepik/Apply UI Font")]
    public static void ApplyFromMenu() => Debug.Log(Apply());

    public static string Apply()
    {
        var log = new StringBuilder();
        var font = GetOrCreateFontAsset(log);

        foreach (var path in Prefabs)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            int n = ApplyTo(root.GetComponentsInChildren<TMP_Text>(true), font, log);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            log.AppendLine($"{path}: {n} texts");
        }

        var setup = EditorSceneManager.GetSceneManagerSetup();
        foreach (var path in Scenes)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var texts = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TMP_Text>(true)).ToArray();
            int n = ApplyTo(texts, font, log);

            // Окна меню (выход, настройки) — той же деревянной кнопкой, что окна уровня
            foreach (var view in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<LevelSequenceView>(true)))
            {
                var so = new SerializedObject(view);
                so.FindProperty("_dialogButtonSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(WoodButtonPath);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine($"{path}: {n} texts");
        }
        if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);

        // Надписи, созданные кодом без образца, тоже получают этот шрифт
        var settings = TMP_Settings.instance;
        if (settings != null)
        {
            var so = new SerializedObject(settings);
            so.FindProperty("m_defaultFontAsset").objectReferenceValue = font;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    private static int ApplyTo(IEnumerable<TMP_Text> texts, TMP_FontAsset font, StringBuilder log)
    {
        int count = 0;
        foreach (var text in texts)
        {
            Undo.RecordObject(text, "UI font");
            text.font = font;
            text.fontSharedMaterial = font.material;

            string current = text.text != null ? text.text.Trim() : string.Empty;
            if (KeyByText.TryGetValue(current, out var key))
            {
                var localized = text.GetComponent<LocalizedText>() ?? text.gameObject.AddComponent<LocalizedText>();
                var so = new SerializedObject(localized);
                so.FindProperty("_key").stringValue = key;
                so.ApplyModifiedPropertiesWithoutUndo();
                FitInside(text, 0.5f);
                log.AppendLine($"  {text.name}: '{current}' -> {key}");
            }
            else if (text.GetComponent<LocalizedText>() != null)
            {
                FitInside(text, 0.5f);
            }

            // Цифры над полем: поле 100×100 уже трёхзначного числа, а счёт бывает пятизначным
            if (NumberTexts.Contains(text.name))
            {
                text.enableAutoSizing = true;
                text.fontSizeMax = 80f;
                text.fontSizeMin = 48f;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.rectTransform.sizeDelta = new Vector2(300f, 120f);
            }

            // Заголовок окна конца уровня: две строки без переноса, над кнопкой и не заходя на неё.
            // Окно 1536×1024, кнопка «Меню» занимает по высоте примерно −260…−140
            if (text.name == "Title" && text.transform.parent != null && text.transform.parent.name == "Window")
            {
                text.enableAutoSizing = true;
                text.fontSizeMax = 120f;
                text.fontSizeMin = 56f;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.overflowMode = TextOverflowModes.Overflow;
                text.margin = Vector4.zero;
                text.rectTransform.sizeDelta = new Vector2(1250f, 400f);
                text.rectTransform.anchoredPosition = new Vector2(0f, 100f);
            }

            // Кнопка окна конца уровня уменьшена масштабом 0,21: надписи нужен крупный кегль
            // и поле во всю доску кнопки (доска — примерно 2/3 ширины и 2/5 высоты картинки)
            var loc = text.GetComponent<LocalizedText>();
            if (loc != null && loc.Key == "end.menu")
            {
                text.fontSizeMax = 300f;
                text.fontSizeMin = 160f;
                text.rectTransform.sizeDelta = new Vector2(980f, 400f);
                text.rectTransform.anchoredPosition = new Vector2(0f, -47f);
                // В сцене у надписи стояли отступы 135 сверху и 194 снизу: на текст оставалось 72 единицы высоты
                text.margin = Vector4.zero;
            }

            EditorUtility.SetDirty(text);
            count++;
        }
        return count;
    }

    /// <summary>Надпись без переноса строк уменьшается, если перевод длиннее места.</summary>
    private static void FitInside(TMP_Text text, float minShare)
    {
        float max = text.enableAutoSizing ? text.fontSizeMax : text.fontSize;
        text.enableAutoSizing = true;
        text.fontSizeMax = max;
        text.fontSizeMin = Mathf.Round(max * minShare);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        // У части надписей поле 100×100: шире, чтобы «Мақсат» и «Жүріс» не сжимались без нужды
        var rect = text.rectTransform;
        if (rect.sizeDelta.x < 300f) rect.sizeDelta = new Vector2(300f, Mathf.Max(rect.sizeDelta.y, 100f));
    }

    private static TMP_FontAsset GetOrCreateFontAsset(StringBuilder log)
    {
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
        if (existing != null)
        {
            AddCharacters(existing, log);
            return existing;
        }

        var source = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        if (source == null) throw new System.InvalidOperationException("Font not found: " + FontPath);

        var font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048,
            AtlasPopulationMode.Dynamic, true);
        font.name = "Nunito-Black SDF";
        AssetDatabase.CreateAsset(font, AssetPath);
        font.atlasTexture.name = "Nunito-Black Atlas";
        AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
        font.material.name = "Nunito-Black Material";
        AssetDatabase.AddObjectToAsset(font.material, font);

        var material = font.material;
        material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
        material.SetColor(ShaderUtilities.ID_OutlineColor, Outline);
        material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.1f);
        material.EnableKeyword(ShaderUtilities.Keyword_Outline);

        AddCharacters(font, log);
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        log.AppendLine("Created " + AssetPath);
        return font;
    }

    // Все буквы трёх языков сразу в атлас: в игре ничего не догружается и не мигает
    private static void AddCharacters(TMP_FontAsset font, StringBuilder log)
    {
        var chars = new StringBuilder();
        for (char c = (char)32; c < 127; c++) chars.Append(c);
        for (char c = 'Ѐ'; c <= 'џ'; c++) chars.Append(c);
        chars.Append("ӘәҒғҚқҢңӨөҰұҮүҺһІі«»—–…№°×·₸");
        foreach (var key in Loc.Keys)
        foreach (Language language in System.Enum.GetValues(typeof(Language)))
            chars.Append(Loc.Get(key, language));
        foreach (Language language in System.Enum.GetValues(typeof(Language))) chars.Append(Loc.NativeName(language));

        var unique = new string(chars.ToString().Distinct().Where(c => !char.IsControl(c)).ToArray());
        font.TryAddCharacters(unique, out _);
        EditorUtility.SetDirty(font);
        // TryAddCharacters в отчёте о пропусках перечисляет и уже добавленные буквы, поэтому проверяем сами
        var missing = new string(unique.Where(c => !font.HasCharacter(c)).ToArray());
        log.AppendLine($"Atlas: {unique.Length} characters, missing: '{missing}'");
    }
}
