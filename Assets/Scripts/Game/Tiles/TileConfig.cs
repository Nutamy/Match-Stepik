using UnityEngine;

namespace Game.Tiles
{
    public enum TileKind
    {
        Normal,
        Blank,
        Jelly,
        // Сундук-препятствие: стоит в клетке вместо фишки, его не двигают, ломается от совпадений рядом
        Chest,
        // Кумыс-торсык: в линию не собирается, его не двигают и не взрывают, но он падает вместе с фишками;
        // дошёл до нижней клетки столбца — засчитан цели
        Drop
    }
    [CreateAssetMenu(fileName = "TileConfig", menuName = "Configs/TileConfig")]
    public class TileConfig : ScriptableObject
    {
        [SerializeField] private Sprite _sprite;
        [SerializeField] private TileKind _tileKind;
        [SerializeField] private bool _isInteractable;
        [Tooltip("Цвет частиц, когда фишка собрана")]
        [SerializeField] private Color _fxColor = Color.white;

        public Sprite Sprite => _sprite;
        public Color FxColor => _fxColor;
        public TileKind TileKind => _tileKind;
        public bool IsInteractable => _isInteractable;

        /// <summary>Конфиг, созданный кодом (для сундука: картинка рисуется в игре, ассета нет).</summary>
        public static TileConfig CreateRuntime(Sprite sprite, TileKind kind, bool isInteractable, Color fxColor)
        {
            var config = CreateInstance<TileConfig>();
            config._sprite = sprite;
            config._tileKind = kind;
            config._isInteractable = isInteractable;
            config._fxColor = fxColor;
            config.hideFlags = HideFlags.DontSave;
            return config;
        }
    }
}