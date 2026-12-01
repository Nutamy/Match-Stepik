using Audio;
using Data;
using SceneLoading;

namespace Game.Score
{
    public class EndGame
    {
        private GameData _gameData;
        private AudioManager _audioManager;
        private IAsyncSceneLoading _sceneLoading;

        public EndGame(GameData gameData, AudioManager audioManager, IAsyncSceneLoading sceneLoading)
        {
            _gameData = gameData;
            _audioManager = audioManager;
            _sceneLoading = sceneLoading;
        }

        private bool _isLeaving;

        /// <summary>Заново тот же уровень: выгрузить и загрузить сцену игры.</summary>
        public async void Restart()
        {
            if (_isLeaving) return;
            _isLeaving = true;
            ResumeTime();
            _audioManager.StopMusic();
            try
            {
                await _sceneLoading.UnLoadAsync(Scenes.GAME);
                await _sceneLoading.LoadAsync(Scenes.GAME);
                _audioManager.PlayGameMusic();
            }
            catch (System.Exception e)
            {
                await _sceneLoading.ReturnToMenuAfterError(e);
                _audioManager.PlayMenuMusic();
            }
        }

        // Пауза останавливает время и звук; любой выход из уровня их возвращает
        private static void ResumeTime()
        {
            UnityEngine.Time.timeScale = 1f;
            UnityEngine.AudioListener.pause = false;
        }

        /// <summary>
        /// Победа: сразу открываем следующий уровень и сохраняем звёзды, ещё до выхода из окна,
        /// чтобы прогресс не терялся, если игру закроют прямо на окне победы.
        /// Возвращает true, если звёзд больше прежнего рекорда.
        /// </summary>
        public bool RecordWin(int stars)
        {
            if (_gameData.CurrentLevel == null) return false;
            if (_gameData.CurrentLevel.LevelNumber == _gameData.CurrentLevellIndex) _gameData.OpenNextLevel();
            return LevelStars.SaveBest(_gameData.CurrentLevel.LevelNumber, stars);
        }

        /// <summary>Сразу следующий уровень, без меню. После последнего — в меню.</summary>
        public async void NextLevel()
        {
            var next = _gameData.NextLevel;
            if (next == null)
            {
                End(true);
                return;
            }

            if (_isLeaving) return;
            _isLeaving = true;
            ResumeTime();
            _gameData.SetCurrentLevelConfig(next);
            _audioManager.StopMusic();
            try
            {
                await _sceneLoading.UnLoadAsync(Scenes.GAME);
                await _sceneLoading.LoadAsync(Scenes.GAME);
                _audioManager.PlayGameMusic();
            }
            catch (System.Exception e)
            {
                await _sceneLoading.ReturnToMenuAfterError(e);
                _audioManager.PlayMenuMusic();
            }
        }

        public async void End(bool success)
        {
            if (_isLeaving) return;
            _isLeaving = true;
            ResumeTime();
            _audioManager.StopMusic();
            try
            {
                await _sceneLoading.UnLoadAsync(Scenes.GAME);
                await _sceneLoading.LoadAsync(Scenes.MENU);
            }
            catch (System.Exception e)
            {
                await _sceneLoading.ReturnToMenuAfterError(e);
            }
            _audioManager.PlayMenuMusic();
            
        }
    }
}