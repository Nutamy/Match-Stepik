using UnityEngine;

namespace Game.Score
{
    /// <summary>Цель «собери», у которой ключ не фишка (например, ковёр): картинка для счётчика и полёта.</summary>
    public interface IGoalIcon
    {
        Sprite Icon { get; }
    }
}
