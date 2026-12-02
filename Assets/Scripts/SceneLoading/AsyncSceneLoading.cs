using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

namespace SceneLoading
{
    public class AsyncSceneLoading : IAsyncSceneLoading
    {
        // Короткая пауза, чтобы экран загрузки успел показаться и не мигал
        private const float ShowLoadingDelay = 0.2f;

        private readonly Dictionary<string, SceneInstance> _loadedScenes = new Dictionary<string, SceneInstance>();
        private readonly LoadingView _loadingView;

        public AsyncSceneLoading(LoadingView loadingView)
        {
            _loadingView = loadingView;
        }

        /// <summary>Загружает сцену поверх Boot. Если не вышло — бросает исключение с понятным текстом.</summary>
        public async UniTask LoadAsync(string sceneName)
        {
            LoadingDone(false);
            await UniTask.Delay(TimeSpan.FromSeconds(ShowLoadingDelay));

            var handle = Addressables.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            try
            {
                await handle.ToUniTask();
            }
            catch (Exception e)
            {
                throw new InvalidOperationException($"[AsyncSceneLoading] Scene '{sceneName}' failed to load", e);
            }
            if (handle.Status != AsyncOperationStatus.Succeeded)
            {
                throw new InvalidOperationException($"[AsyncSceneLoading] Scene '{sceneName}' failed to load: {handle.OperationException?.Message}");
            }

            var loadedScene = handle.Result;
            SceneManager.SetActiveScene(loadedScene.Scene);
            _loadedScenes[sceneName] = loadedScene;
        }

        public async UniTask UnLoadAsync(string sceneName)
        {
            // Сцена уже выгружена (повторный вызов) — делать нечего
            if (!_loadedScenes.TryGetValue(sceneName, out var sceneInstance)) return;
            _loadedScenes.Remove(sceneName);
            try
            {
                await Addressables.UnloadSceneAsync(sceneInstance).ToUniTask();
                // Ресурсы ушедшей сцены (спрайты фишек, эффекты) отпущены — выгружаем их из памяти.
                // Все ресурсы лежат в одном бандле, поэтому сам бандл остаётся загруженным и без этого вызова они бы жили дальше.
                await Resources.UnloadUnusedAssets().ToUniTask();
            }
            catch (Exception e)
            {
                // Не смогли выгрузить — пишем в лог и идём дальше, чтобы переход в другую сцену не застрял
                Debug.LogException(e);
            }
        }

        public bool IsLoaded(string sceneName) => _loadedScenes.ContainsKey(sceneName);

        public void LoadingDone(bool value)
        {
            _loadingView.SetActiveScreen(value != true);
        }

        /// <summary>
        /// Аварийный выход: выгружает всё загруженное и открывает меню. Нужен, когда уровень не загрузился,
        /// чтобы игра не осталась на экране загрузки навсегда.
        /// </summary>
        public async UniTask ReturnToMenuAfterError(Exception error)
        {
            Debug.LogException(error);
            foreach (var scene in new List<string>(_loadedScenes.Keys))
            {
                if (scene == Scenes.MENU) continue;
                await UnLoadAsync(scene);
            }

            if (IsLoaded(Scenes.MENU))
            {
                LoadingDone(true);
                return;
            }

            try
            {
                await LoadAsync(Scenes.MENU);
            }
            catch (Exception menuError)
            {
                // Меню тоже не грузится — дальше идти некуда; хотя бы не держим экран загрузки
                Debug.LogException(menuError);
                LoadingDone(true);
            }
        }
    }
}
