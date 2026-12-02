using UnityEditor;
using UnityEngine;

namespace EditorTools
{
    /// <summary>
    /// Пройденный урок обучения запоминается в PlayerPrefs и больше не показывается.
    /// Этот пункт меню забывает уроки 1–3, чтобы снова посмотреть подсказки в редакторе.
    /// </summary>
    public static class TutorialMenu
    {
        [MenuItem("Tools/Match Stepik/Reset Tutorial")]
        private static void ResetTutorial()
        {
            Game.Tutorial.LevelTutorial.ResetAll();
            Debug.Log("Tutorial reset: hints on levels 1-3 will show again.");
        }
    }
}
