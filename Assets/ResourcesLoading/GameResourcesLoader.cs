using Cysharp.Threading.Tasks;
using Data;
using Game.Tiles;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace ResourcesLoading
{
    /// <summary>
    /// Грузит ресурсы уровня (префабы фишек, эффект, набор фишек) и отпускает их, когда сцена уровня выгружается.
    /// Без отпускания каждый заход в уровень добавлял ссылки, и наборы фишек всех сыгранных уровней оставались в памяти.
    /// </summary>
    public class GameResourcesLoader : System.IDisposable
    {
        private const string TILE_PREFAB_KEY = "TilePrefab";
        private const string BLANK_PREFAB_KEY = "TileBlank";
        private const string FX_PREFAB_KEY = "FXPrefab";
        private const string BLANK_CONFIG_KEY = "BlankTile";

        public GameObject TilePrefab { get; private set; }
        public GameObject TileBlank { get; private set; }
        public GameObject FXPrefab { get; private set; }
        public TileConfig BlankConfig { get; private set; }

        public List<TileConfig> CurrentTileSet { get; private set; }
        public TileSetConfig LoadedConfig { get; private set; }

        private readonly GameData _gameData;
        private readonly CancellationTokenSource _cts = new CancellationTokenSource();
        private readonly List<AsyncOperationHandle> _handles = new List<AsyncOperationHandle>();
        private bool _disposed;

        public GameResourcesLoader(GameData gameData)
        {
            _gameData = gameData;
        }

        public async UniTask Load()
        {
            if (_gameData?.CurrentLevel == null)
            {
                throw new System.InvalidOperationException("[GameResourcesLoader] No current level selected");
            }

            // Загружаем префабы и текущий сет параллельно
            await UniTask.WhenAll(LoadBaseResources(), LoadCurrentSet());
        }

        private async UniTask<T> LoadAsset<T>(string key)
        {
            var handle = Addressables.LoadAssetAsync<T>(key);
            // Запоминаем сразу: отпустить нужно и тогда, когда загрузка ещё идёт или упала
            _handles.Add(handle);
            await handle.ToUniTask(cancellationToken: _cts.Token);
            if (handle.Status != AsyncOperationStatus.Succeeded || handle.Result == null)
            {
                throw new System.InvalidOperationException($"[GameResourcesLoader] '{key}' failed to load");
            }
            return handle.Result;
        }

        private async UniTask LoadBaseResources()
        {
            var (t, b, f, c) = await UniTask.WhenAll(
                LoadAsset<GameObject>(TILE_PREFAB_KEY),
                LoadAsset<GameObject>(BLANK_PREFAB_KEY),
                LoadAsset<GameObject>(FX_PREFAB_KEY),
                LoadAsset<TileConfig>(BLANK_CONFIG_KEY));

            TilePrefab = t;
            TileBlank = b;
            FXPrefab = f;
            BlankConfig = c;
        }

        private async UniTask LoadCurrentSet()
        {
            string setKey = _gameData.CurrentLevel.TileSets.ToString();
            var set = await LoadAsset<TileSetConfig>(setKey);
            if (set.Set.Count == 0)
            {
                throw new System.InvalidOperationException($"[GameResourcesLoader] Tile set '{setKey}' is empty");
            }

            LoadedConfig = set;
            CurrentTileSet = set.Set.ToList();
        }

        // VContainer вызывает при выгрузке сцены уровня
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _cts.Cancel();
            _cts.Dispose();

            foreach (var handle in _handles)
            {
                if (handle.IsValid()) Addressables.Release(handle);
            }
            _handles.Clear();
            TilePrefab = TileBlank = FXPrefab = null;
            BlankConfig = null;
            LoadedConfig = null;
            CurrentTileSet = null;
        }
    }
}
