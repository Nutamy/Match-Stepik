using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace UI.Menu.Levels
{
    public class SetupLevelSequence
    {
        // Список уровней маленький и нужен всё время игры (выбранный уровень берётся из него),
        // поэтому грузим его один раз за запуск. Раньше каждый вход в меню добавлял ещё одну ссылку.
        private static AsyncOperationHandle<LevelSequenceConfig> _handle;

        public LevelSequenceConfig AllLevels { get; private set; }

        public async UniTask Setup()
        {
            if (!_handle.IsValid())
            {
                _handle = Addressables.LoadAssetAsync<LevelSequenceConfig>("AllLevels");
            }

            await _handle.ToUniTask();

            if (_handle.Status == AsyncOperationStatus.Succeeded && _handle.Result != null)
            {
                AllLevels = _handle.Result;
                Debug.Log($"[SetupLevelSequence] Загружено уровней: {AllLevels.LevelSequence.Count}");
                return;
            }

            // Не загрузилось: отпускаем, чтобы при следующем входе в меню попробовать заново
            Addressables.Release(_handle);
            _handle = default;
            throw new System.InvalidOperationException("[SetupLevelSequence] AllLevels failed to load");
        }
    }
}
