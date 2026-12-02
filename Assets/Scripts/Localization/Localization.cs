using System;
using System.Collections.Generic;
using UnityEngine;

namespace Localization
{
    public enum Language
    {
        English,
        Russian,
        Kazakh,
    }

    /// <summary>
    /// Все тексты игры на трёх языках. Выбранный язык хранится в PlayerPrefs.
    /// Если игрок язык ещё не выбирал: русский для телефона на русском (и соседних языках), иначе английский.
    /// Казахского в SystemLanguage у Unity нет, поэтому казахский выбирается в настройках.
    /// </summary>
    public static class Loc
    {
        public const string LanguageKey = "Settings.Language";

        public static event Action Changed;

        private static Language? _current;

        public static Language Current
        {
            get
            {
                if (_current == null) _current = LoadLanguage();
                return _current.Value;
            }
        }

        public static void SetLanguage(Language language)
        {
            if (_current == language) return;
            _current = language;
            PlayerPrefs.SetInt(LanguageKey, (int)language);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>Текст по ключу на текущем языке. Неизвестный ключ возвращается как есть, чтобы его было видно.</summary>
        public static string Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            if (!Texts.TryGetValue(key, out var values)) return key;
            return values[(int)Current];
        }

        public static IEnumerable<string> Keys => Texts.Keys;

        public static string Get(string key, Language language) =>
            Texts.TryGetValue(key, out var values) ? values[(int)language] : key;

        private static Language LoadLanguage()
        {
            if (PlayerPrefs.HasKey(LanguageKey))
            {
                int saved = PlayerPrefs.GetInt(LanguageKey);
                if (Enum.IsDefined(typeof(Language), saved)) return (Language)saved;
            }

            switch (Application.systemLanguage)
            {
                case SystemLanguage.Russian:
                case SystemLanguage.Ukrainian:
                case SystemLanguage.Belarusian:
                    return Language.Russian;
                default:
                    return Language.English;
            }
        }

        // Ключ → английский, русский, казахский
        private static readonly Dictionary<string, string[]> Texts = new Dictionary<string, string[]>
        {
            ["loading"] = new[] { "Loading...", "Загрузка...", "Жүктелуде..." },

            ["hud.goal"] = new[] { "Goal", "Цель", "Мақсат" },
            ["hud.score"] = new[] { "Score", "Очки", "Ұпай" },
            ["hud.moves"] = new[] { "Moves", "Ходы", "Жүріс" },
            ["praise"] = new[] { "Awesome!", "Отлично!", "Керемет!" },
            ["bonus"] = new[] { "Bonus!", "Бонус!", "Бонус!" },

            ["end.win"] = new[] { "Victory!", "Победа!", "Жеңіс!" },
            ["end.win_last"] = new[] { "All levels complete!\nNew ones coming soon", "Все уровни пройдены!\nСкоро будут новые", "Барлық деңгей өтілді!\nЖақында жаңалары келеді" },
            ["end.lose"] = new[] { "Out of moves", "Ходы закончились", "Жүрістер бітті" },
            ["end.menu"] = new[] { "Menu", "Меню", "Мәзір" },
            ["end.retry"] = new[] { "Retry", "Ещё раз", "Қайталау" },
            ["end.next"] = new[] { "Next", "Дальше", "Келесі" },

            ["pause.title"] = new[] { "Pause", "Пауза", "Үзіліс" },
            ["pause.resume"] = new[] { "Resume", "Продолжить", "Жалғастыру" },
            ["pause.restart"] = new[] { "Restart", "Заново", "Қайта бастау" },
            ["pause.settings"] = new[] { "Settings", "Настройки", "Баптаулар" },
            ["pause.menu"] = new[] { "Menu", "В меню", "Мәзірге" },

            ["quit.title"] = new[] { "Quit the game?", "Выйти из игры?", "Ойыннан шығасыз ба?" },
            ["quit.stay"] = new[] { "Stay", "Остаться", "Қалу" },
            ["quit.quit"] = new[] { "Quit", "Выйти", "Шығу" },

            // Табличка над последним уровнем на карте
            ["map.soon"] = new[] { "More levels\ncoming soon!", "Новые уровни\nскоро!", "Жаңа деңгейлер\nжақында!" },

            ["settings.title"] = new[] { "Settings", "Настройки", "Баптаулар" },
            ["settings.music"] = new[] { "Music", "Музыка", "Музыка" },
            ["settings.sounds"] = new[] { "Sounds", "Звуки", "Дыбыстар" },
            ["settings.language"] = new[] { "Language", "Язык", "Тіл" },
            ["settings.vibration"] = new[] { "Vibration", "Вибрация", "Діріл" },
            ["settings.on"] = new[] { "On", "Вкл", "Қосулы" },
            ["settings.off"] = new[] { "Off", "Выкл", "Өшірулі" },
            ["tutorial.match3"] = new[] { "Swap two neighbouring tiles to make 3 in a row", "Поменяй две соседние фишки и собери 3 в ряд", "Көрші екі фишканы ауыстырып, қатарынан 3 жина" },
            ["tutorial.rocket"] = new[] { "Make 4 in a row to get a rocket!", "Собери 4 в ряд и получишь ракету!", "Қатарынан 4 жина, зымыран аласың!" },
            ["tutorial.collect"] = new[] { "Collect the tiles shown at the top before the moves run out", "Собери фишки, которые показаны вверху, пока не кончились ходы", "Жүрістер біткенше жоғарыда көрсетілген фишкаларды жина" },
            ["tutorial.carpet"] = new[] { "Clear the tiles on the carpet until the whole carpet is gone", "Убирай фишки с ковра, пока он не исчезнет целиком", "Кілем толық жоғалғанша оның үстіндегі фишкаларды жина" },
            ["tutorial.chest"] = new[] { "Match tiles next to the chests to break them all. A chest with iron straps takes two hits", "Собирай фишки рядом с сундуками, чтобы разбить их все. Сундук с железными ремнями выдерживает два удара", "Барлық сандықты сындыру үшін олардың қасындағы фишкаларды жина. Темір белдігі бар сандық екі соққыға шыдайды" },
            ["tutorial.drop"] = new[] { "Bring the kumys flasks to the very bottom of the board: clear the tiles under them. A rocket along the column helps a lot", "Доведи торсыки с кумысом до самого низа поля: убирай фишки под ними. Ракета по столбцу очень помогает", "Қымызы бар торсықтарды алаңның ең төменгі жағына жеткіз: астындағы фишкаларды жина. Бағана бойымен ұшатын зымыран көп көмектеседі" },
            ["tutorial.combo"] = new[] { "Swap the rocket with the bomb for a big blast!", "Поменяй ракету с бомбой: будет большой взрыв!", "Зымыран мен бомбаны ауыстыр: үлкен жарылыс болады!" },
            ["settings.done"] = new[] { "Done", "Готово", "Дайын" },
        };

        // Названия языков всегда на своём языке: так игрок найдёт свой, даже если интерфейс ему непонятен
        public static string NativeName(Language language)
        {
            switch (language)
            {
                case Language.Russian: return "Русский";
                case Language.Kazakh: return "Қазақша";
                default: return "English";
            }
        }
    }
}
