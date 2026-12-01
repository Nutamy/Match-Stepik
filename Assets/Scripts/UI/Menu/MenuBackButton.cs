using System;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer.Unity;

namespace UI.Menu
{
    /// <summary>Системная «Назад» в меню спрашивает, выйти ли из игры.</summary>
    public class MenuBackButton : IStartable, ITickable
    {
        private readonly LevelSequenceView _levelSequenceView;
        private OverlayDialog _dialog;

        public MenuBackButton(LevelSequenceView levelSequenceView)
        {
            _levelSequenceView = levelSequenceView;
        }

        public void Start()
        {
            var prefab = _levelSequenceView.ButtonPrefab;
            _dialog = OverlayDialog.Create(_levelSequenceView.gameObject.scene, "QuitCanvas",
                prefab != null ? prefab.LabelStyle : null, prefab != null ? prefab.Sprite : null,
                "Выйти из игры?", new (string, Action)[]
                {
                    ("Остаться", () => _dialog.Show(false)),
                    ("Выйти", Quit),
                });

            // Кнопка уровня нарисована без полей вокруг, поэтому растягиваем её по размеру, а не вписываем
            foreach (var button in _dialog.Root.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                button.image.preserveAspect = false;
                ((RectTransform)button.transform).sizeDelta = MenuButtonSize;
            }
        }

        private static readonly Vector2 MenuButtonSize = new Vector2(480f, 260f);

        public void Tick()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame || _dialog == null) return;
            _dialog.Show(!_dialog.IsOpen);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
