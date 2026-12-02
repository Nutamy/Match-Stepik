using System;
using System.Collections.Generic;
using Game.MatchTiles;
using UnityEngine;

namespace Game.Tutorial
{
    /// <summary>Чему учит подсказка-рука в начале уровня.</summary>
    public enum TutorialStep
    {
        None,
        // Уровень 1: поменять две соседние фишки и собрать 3 в ряд
        Match3,
        // Уровень 2: собрать 4 в ряд и получить ракету
        Rocket,
        // Уровень 3: поменять ракету с бомбой
        Combo,
        // Первый уровень «собери N фишек»: только текст
        Collect,
        // Первый уровень с ковром: только текст
        Carpet,
        // Первый уровень с сундуками: только текст
        Chest,
        // Первый уровень с кумысом: только текст
        Drop
    }

    /// <summary>
    /// Чистая логика обучения без сцены: какой урок на каком уровне и как подготовить поле,
    /// чтобы на нём точно был нужный ход.
    /// </summary>
    public static class TutorialPlan
    {
        public static TutorialStep For(int level) => For(level, false, false);

        /// <summary>Уровни 1–3 учат ходам; на первом уровне с ковром или «собери» — подсказка о цели.</summary>
        public static TutorialStep For(int level, bool isCollect, bool hasCarpet) => For(level, isCollect, hasCarpet, false);

        /// <summary>То же с сундуками: о них подсказка важнее всего — без неё непонятно, как их ломать.</summary>
        public static TutorialStep For(int level, bool isCollect, bool hasCarpet, bool hasChests) =>
            For(level, isCollect, hasCarpet, hasChests, false);

        /// <summary>То же с кумысом: торсык ведёт себя не как фишка, поэтому о нём подсказка в первую очередь.</summary>
        public static TutorialStep For(int level, bool isCollect, bool hasCarpet, bool hasChests, bool hasDrops)
        {
            switch (level)
            {
                case 1: return TutorialStep.Match3;
                case 2: return TutorialStep.Rocket;
                case 3: return TutorialStep.Combo;
            }
            if (hasDrops) return TutorialStep.Drop;
            if (hasChests) return TutorialStep.Chest;
            if (hasCarpet) return TutorialStep.Carpet;
            if (isCollect) return TutorialStep.Collect;
            return TutorialStep.None;
        }

        /// <summary>Подсказка только текстом, без руки на поле.</summary>
        public static bool IsTextOnly(TutorialStep step) => step == TutorialStep.Collect || step == TutorialStep.Carpet || step == TutorialStep.Chest
                                                          || step == TutorialStep.Drop;

        /// <summary>Ключ PlayerPrefs «урок пройден»: уроки ходов — по уровню, подсказки о цели — один раз на игру.</summary>
        public static string DoneKey(TutorialStep step, int level) =>
            IsTextOnly(step) ? "Tutorial.Done." + step : "Tutorial.Done." + level;

        /// <summary>Ключ перевода текста подсказки.</summary>
        public static string TextKey(TutorialStep step)
        {
            switch (step)
            {
                case TutorialStep.Match3: return "tutorial.match3";
                case TutorialStep.Rocket: return "tutorial.rocket";
                case TutorialStep.Combo: return "tutorial.combo";
                case TutorialStep.Collect: return "tutorial.collect";
                case TutorialStep.Carpet: return "tutorial.carpet";
                case TutorialStep.Chest: return "tutorial.chest";
                case TutorialStep.Drop: return "tutorial.drop";
                default: return null;
            }
        }

        /// <summary>
        /// Подбирает перекраску нескольких фишек так, чтобы появился ход на 4 в ряд:
        /// в строке A A B A, над B — фишка A; обмен B с ней собирает четыре A.
        /// Готовых линий после перекраски нет. Места ближе к центру поля пробуются первыми.
        /// </summary>
        /// <param name="getColor">Цвет обычной подвижной фишки; null — пусто, неподвижная или особая фишка (её не трогаем).</param>
        /// <param name="getKey">Ключ совпадения клетки, как у MoveFinder (особые фишки — свой уникальный ключ).</param>
        /// <param name="changes">Клетка → новый цвет.</param>
        public static bool TryPlantFourMove(int width, int height, Func<int, int, object> getColor,
            Func<int, int, object> getKey, out Dictionary<Vector2Int, object> changes, out Vector2Int from, out Vector2Int to)
        {
            changes = null;
            from = to = default;

            var colors = new List<object>();
            for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                var c = getColor(x, y);
                if (c != null && !colors.Contains(c)) colors.Add(c);
            }
            if (colors.Count < 2) return false;

            var starts = new List<Vector2Int>();
            for (int x = 0; x + 3 < width; x++)
            for (int y = 0; y + 1 < height; y++)
                starts.Add(new Vector2Int(x, y));
            var center = new Vector2((width - 4) / 2f, (height - 2) / 2f);
            starts.Sort((a, b) => (a - center).sqrMagnitude.CompareTo((b - center).sqrMagnitude));

            var planned = new Dictionary<Vector2Int, object>();
            Func<int, int, object> plannedKey = (x, y) =>
                planned.TryGetValue(new Vector2Int(x, y), out var k) ? k : getKey(x, y);

            foreach (var s in starts)
            {
                var row = new[] { s, s + Vector2Int.right, s + new Vector2Int(2, 0), s + new Vector2Int(3, 0) };
                var up = s + new Vector2Int(2, 1);
                bool movable = getColor(up.x, up.y) != null;
                foreach (var c in row) movable &= getColor(c.x, c.y) != null;
                if (!movable) continue;

                foreach (var a in colors)
                foreach (var b in colors)
                {
                    if (Equals(a, b)) continue;
                    planned.Clear();
                    planned[row[0]] = a;
                    planned[row[1]] = a;
                    planned[row[2]] = b;
                    planned[row[3]] = a;
                    planned[up] = a;
                    if (MoveFinder.HasLine(width, height, plannedKey)) continue;

                    changes = new Dictionary<Vector2Int, object>();
                    foreach (var pair in planned)
                        if (!Equals(getColor(pair.Key.x, pair.Key.y), pair.Value)) changes[pair.Key] = pair.Value;
                    from = up;
                    to = row[2];
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Две соседние обычные фишки ближе к центру поля для урока «ракета + бомба».
        /// first станет ракетой, second — бомбой.
        /// </summary>
        public static bool TryPickComboCells(int width, int height, Func<int, int, object> getColor,
            out Vector2Int first, out Vector2Int second)
        {
            first = second = default;
            var center = new Vector2((width - 2) / 2f, (height - 1) / 2f);
            float best = float.MaxValue;
            bool found = false;
            for (int x = 0; x + 1 < width; x++)
            for (int y = 0; y < height; y++)
            {
                if (getColor(x, y) == null || getColor(x + 1, y) == null) continue;
                float d = (new Vector2(x, y) - center).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                first = new Vector2Int(x, y);
                second = new Vector2Int(x + 1, y);
                found = true;
            }
            return found;
        }
    }
}
