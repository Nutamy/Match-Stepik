using Animations;
using Audio;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Game.Board;
using Game.MatchTiles;
using Game.Score;
using Game.Tiles;
using System;
using System.Collections.Generic;
using System.Threading;
using UI;
using UnityEngine;
using Grid = Game.GridSystem.Grid;
namespace GameStateMachine.States
{
    public class RemoveTilesState : IState, IDisposable
    {
        private CancellationTokenSource _cts;
        private Grid _grid;
        private IStateSwitcher _stateSwitcher;
        private IAnimation _animation;
        private MatchFinder _matchFinder;
        private GameProgress _gameProgress;
        private ScoreCalculator _scoreCalculator;
        private AudioManager _audioManager;
        private FXPool _fxPool;
        private GameBoard _gameBoard;
        private readonly ScorePopups _scorePopups;
        private readonly TurnCombo _turnCombo;
        // «Керемет!» по-казахски, «Отлично!» по-русски, «Awesome!» по-английски
        private static string PraiseText => Localization.Loc.Get("praise");     

        public RemoveTilesState(Grid grid, IStateSwitcher stateSwitcher, IAnimation animation, MatchFinder matchFinder, ScoreCalculator scoreCalculator, AudioManager audioManager, FXPool fxPool, GameBoard gameBoard, ScorePopups scorePopups, TurnCombo turnCombo,
            GameProgress gameProgress = null, Game.Carpet.CarpetBoard carpet = null, Game.Chest.ChestBoard chests = null)
        {
            _gameProgress = gameProgress;
            _carpet = carpet;
            _chests = chests;
            _grid = grid;
            _stateSwitcher = stateSwitcher;
            _animation = animation;
            _matchFinder = matchFinder;
            _scoreCalculator = scoreCalculator;
            _audioManager = audioManager;
            _fxPool = fxPool;
            _gameBoard = gameBoard;
            _scorePopups = scorePopups;
            _turnCombo = turnCombo;
        }

        // Ковёр под фишками: убранная фишка снимает его со своей клетки
        private readonly Game.Carpet.CarpetBoard _carpet;
        // Сундуки: совпадение или взрыв в соседней клетке бьёт сундук
        private readonly Game.Chest.ChestBoard _chests;
        private List<(Vector2Int Cell, int Left)> _chestHits = new List<(Vector2Int, int)>();

        public void Enter() => EnterAsync().Forget(LogError);

        // Ошибка внутри хода не должна теряться молча, как было с async void
        private static void LogError(Exception e)
        {
            if (e is OperationCanceledException) return;
            Debug.LogException(e);
        }

        private async UniTask EnterAsync()
        {
            _cts?.Dispose();
            _cts = new CancellationTokenSource();

            _turnCombo.Next();
            foreach (var result in _matchFinder.AllMatchResults)
            {
                int points = _scoreCalculator.CalculateScoreToAdd(result.Direction);
                _scorePopups.ShowPoints(GroupCenter(result), points);
            }

            // Длинный каскад — похвала по центру поля
            if (_turnCombo.IsPraiseStep)
            {
                var center = _grid.GridToWorld(0, 0) + new Vector3((_grid.Width - 1) / 2f, (_grid.Height - 1) / 2f, 0f);
                _scorePopups.ShowPraise(_gameBoard.transform.TransformPoint(center), PraiseText);
            }

            HitChests();
            CreateRockets();
            await RemoveTiles(_matchFinder.TilesToRemove, _grid);
            _stateSwitcher.SwichState<RefillGridState>();
        }

        public void Exit()
        {
            _matchFinder.ClearTilesToRemove();
            _cts?.Cancel();
        }

        public void Dispose()
        {
            _cts?.Dispose();
        }

        private static Vector3 GroupCenter(MatchResult result)
        {
            var sum = Vector3.zero;
            foreach (var tile in result.ConnectedTiles) sum += tile.transform.position;
            return sum / Mathf.Max(1, result.ConnectedTiles.Count);
        }

        private Vector3 CellWorld(Vector2Int cell) =>
            _gameBoard.transform.TransformPoint(_grid.GridToWorld(cell.x, cell.y));

        private const float RocketPunch = 0.35f;

        // 4, 5 в ряд и пересечение: одна фишка группы остаётся на месте и становится ракетой или бомбой
        private void CreateRockets()
        {
            if (_matchFinder.RocketsToCreate.Count > 0) Data.Haptics.Vibrate(Data.Haptics.Light);
            foreach (var (tile, special) in _matchFinder.RocketsToCreate)
            {
                tile.SetMatched(false);
                tile.SetSpecial(special);
                _animation.DoPunchAnimate(tile.gameObject, Vector3.one * RocketPunch, 0.35f);
                // Фишка в клетке появления тоже собрана в линию: ковёр под ней снимается, хотя сама она остаётся
                ClearCarpet(_grid.WorldToGrid(tile.transform.localPosition));
            }
        }

        // Ракеты вылетают, бомбы взрываются, цветная бомба крутится и рассылает искры к своим фишкам.
        // Фишки исчезают, когда до них долетает ракета или искра, или когда взрывается бомба.
        // Возвращает задержку исчезновения для каждой задетой фишки.
        private Dictionary<Tile, float> LaunchRockets()
        {
            var delays = new Dictionary<Tile, float>();
            if (_matchFinder.RocketBlasts.Count == 0) return delays;

            // Бонус в конце уровня задаёт очередь запуска заранее
            var originDelay = new Dictionary<Vector2Int, float>(_matchFinder.StartDelays);
            // Клетки, откуда стартует какой-нибудь взрыв: задетая там фишка сработает, когда до неё дойдёт волна
            var origins = new HashSet<Vector2Int>();
            foreach (var blast in _matchFinder.RocketBlasts) origins.Add(blast.Origin);
            // Комбо цветной бомбы: фишки её цвета сначала становятся ракетами или бомбами, потом срабатывают по очереди
            var converted = new Dictionary<Tile, TileSpecial>();
            foreach (var (tile, special) in _matchFinder.Converted) converted[tile] = special;

            foreach (var blast in _matchFinder.RocketBlasts)
            {
                // Ракета, задетая другой ракетой, стартует, когда до неё долетели
                originDelay.TryGetValue(blast.Origin, out float start);
                var originTile = _grid.GetValue(blast.Origin.x, blast.Origin.y);
                // Сама фишка исчезает, когда срабатывает (у ракеты-напарника в комбо — позже)
                if (originTile != null && !delays.ContainsKey(originTile)) delays[originTile] = start;

                if (SpecialTiles.IsColorBomb(blast.Special))
                {
                    float done = ScheduleColorBomb(blast.Origin, originTile, blast.Cleared, start, converted, delays, originDelay);
                    ScoreBlastAfter(done, blast.Origin, blast.Cleared.Count);
                    continue;
                }

                if (blast.Special == TileSpecial.BombRocket || blast.Special == TileSpecial.RocketCross)
                {
                    bool withBomb = blast.Special == TileSpecial.BombRocket;
                    float comboDone = ScheduleBombRocket(blast.Origin, blast.Cleared, start, delays, originDelay, origins,
                        withBomb ? SpecialTiles.BombRadius : 0, withBomb);
                    ScoreBlastAfter(comboDone, blast.Origin, blast.Cleared.Count);
                    continue;
                }

                if (blast.Special == TileSpecial.BigBomb || blast.Special == TileSpecial.ClearBoard)
                {
                    float waveDone = ScheduleWave(blast.Origin, blast.Special, blast.Cleared, start, delays, originDelay, origins);
                    ScoreBlastAfter(waveDone, blast.Origin, blast.Cleared.Count);
                    continue;
                }

                bool isBomb = SpecialTiles.IsBomb(blast.Special);
                var blastOrigin = blast.Origin;
                if (isBomb)
                {
                    After(start + TileFXStyle.BombFuse, () =>
                    {
                        _fxPool.PlayFX(CellWorld(blastOrigin), _gameBoard.transform, BombColor, TileFXStyle.BombScale);
                        _audioManager.PlayBomb();
                        Impact(TileFXStyle.ShakeSmall, Data.Haptics.Medium);
                    }).Forget();
                }
                else
                {
                    var color = originTile != null ? TileColor(originTile) : Color.white;
                    LaunchAfter(start, blast.Origin, blast.Special, color).Forget();
                }

                float finish = start + (isBomb ? TileFXStyle.BombFuse : 0f);
                foreach (var tile in blast.Cleared)
                {
                    var cell = _grid.WorldToGrid(tile.transform.localPosition);
                    int distance = Mathf.Abs(cell.x - blast.Origin.x) + Mathf.Abs(cell.y - blast.Origin.y);
                    // Бомба убирает весь квадрат разом, ракета — по мере полёта
                    float delay = start + (isBomb ? TileFXStyle.BombFuse : RocketFlightFX.DelayFor(distance));
                    finish = Mathf.Max(finish, delay);
                    if (!delays.TryGetValue(tile, out var existing) || delay < existing) delays[tile] = delay;
                    if (origins.Contains(cell) && !originDelay.ContainsKey(cell)) originDelay[cell] = delay;
                }
                ScoreBlastAfter(finish, blast.Origin, blast.Cleared.Count);
            }
            return delays;
        }

        // Большой взрыв: камера вздрагивает, телефон коротко вибрирует.
        // Тряска не копится: новая сначала завершает прежнюю, и камера возвращается на место.
        private static void Impact(float shake, long vibration)
        {
            Data.Haptics.Vibrate(vibration);
            var camera = Camera.main;
            if (camera == null) return;
            camera.transform.DOComplete();
            camera.transform.DOShakePosition(TileFXStyle.ShakeDuration, shake, 18, 90f, false, true)
                .SetLink(camera.gameObject);
        }

        // Очки за ракету или бомбу: начисляются и всплывают над её клеткой, когда исчезла последняя задетая ею фишка
        private void ScoreBlastAfter(float finish, Vector2Int origin, int clearedTiles)
        {
            if (clearedTiles == 0) return;
            After(finish + PopDuration * 0.5f, () =>
            {
                int points = _scoreCalculator.AddRocketScore(clearedTiles);
                if (points > 0) _scorePopups.ShowPoints(CellWorld(origin), points);
            }).Forget();
        }

        // Бомба с ракетой: взрыв бомбы в клетке хода, из него по трём строкам и трём столбцам разлетаются ракеты.
        // Две ракеты (radius 0, без бомбы): из клетки хода крест — одна строка и один столбец.
        // Фишка исчезает, когда до неё долетает ближайшая ракета. Возвращает, когда исчезла последняя.
        private float ScheduleBombRocket(Vector2Int origin, List<Tile> cleared, float start,
            Dictionary<Tile, float> delays, Dictionary<Vector2Int, float> originDelay, HashSet<Vector2Int> origins,
            int radius, bool withBomb)
        {
            float launch = start + (withBomb ? TileFXStyle.BombFuse : 0f);
            After(launch, () =>
            {
                if (withBomb)
                {
                    _fxPool.PlayFX(CellWorld(origin), _gameBoard.transform, BombColor, TileFXStyle.BombScale);
                    _audioManager.PlayBomb();
                }
                else
                {
                    _fxPool.PlayFX(CellWorld(origin), _gameBoard.transform, RocketColor, TileFXStyle.CrossScale);
                }
                _audioManager.PlayRocket();
                Impact(withBomb ? TileFXStyle.ShakeBig : TileFXStyle.ShakeSmall, withBomb ? Data.Haptics.Strong : Data.Haptics.Medium);
                for (int d = -radius; d <= radius; d++)
                {
                    int row = origin.y + d;
                    if (row >= 0 && row < _grid.Height)
                        RocketFlightFX.Play(_gameBoard.transform, new Vector2Int(origin.x, row),
                            TileSpecial.RocketHorizontal, _grid.Width, _grid.Height, RocketColor);
                    int column = origin.x + d;
                    if (column >= 0 && column < _grid.Width)
                        RocketFlightFX.Play(_gameBoard.transform, new Vector2Int(column, origin.y),
                            TileSpecial.RocketVertical, _grid.Width, _grid.Height, RocketColor);
                }
            }).Forget();

            float finish = launch;
            foreach (var tile in cleared)
            {
                var cell = _grid.WorldToGrid(tile.transform.localPosition);
                float delay = launch + RocketFlightFX.DelayFor(SpecialTiles.BombRocketDistance(cell, origin, radius));
                finish = Mathf.Max(finish, delay);
                if (!delays.TryGetValue(tile, out var existing) || delay < existing) delays[tile] = delay;
                if (origins.Contains(cell) && !originDelay.ContainsKey(cell)) originDelay[cell] = delay;
            }
            return finish;
        }

        // Две бомбы: большой взрыв, квадрат 5×5 разлетается волной от центра.
        // Две цветные бомбы: золотая вспышка, волна идёт от клетки хода по всему полю.
        // Возвращает, когда исчезла последняя фишка.
        private float ScheduleWave(Vector2Int origin, TileSpecial special, List<Tile> cleared, float start,
            Dictionary<Tile, float> delays, Dictionary<Vector2Int, float> originDelay, HashSet<Vector2Int> origins)
        {
            bool bigBomb = special == TileSpecial.BigBomb;
            float launch = start + (bigBomb ? TileFXStyle.BombFuse : TileFXStyle.ClearBoardLead);
            float step = bigBomb ? TileFXStyle.BigBombRingStep : TileFXStyle.ClearBoardRingStep;
            // Фишка в клетке хода держится до взрыва; цветная бомба при этом крутится
            var originTile = _grid.GetValue(origin.x, origin.y);
            if (originTile != null) delays[originTile] = launch;
            if (!bigBomb)
            {
                After(start, () =>
                {
                    if (originTile != null) ColorBombFX.Spin(originTile, launch - start);
                    _audioManager.PlayRainbow();
                }).Forget();
            }
            After(launch, () =>
            {
                if (bigBomb)
                {
                    _fxPool.PlayFX(CellWorld(origin), _gameBoard.transform, BombColor, TileFXStyle.BigBombScale);
                    _audioManager.PlayBomb();
                }
                else
                {
                    _fxPool.PlayFX(CellWorld(origin), _gameBoard.transform, ColorBombColor, TileFXStyle.ClearBoardScale);
                }
                Impact(TileFXStyle.ShakeBig, Data.Haptics.Strong);
            }).Forget();

            float finish = launch;
            foreach (var tile in cleared)
            {
                var cell = _grid.WorldToGrid(tile.transform.localPosition);
                // Кольца: у бомбы — квадратные (Чебышёв), у цветной — ромбом от клетки хода
                int dx = Mathf.Abs(cell.x - origin.x), dy = Mathf.Abs(cell.y - origin.y);
                int ring = bigBomb ? Mathf.Max(dx, dy) : dx + dy;
                float delay = launch + (ring - 1) * step;
                finish = Mathf.Max(finish, delay);
                if (!delays.TryGetValue(tile, out var existing) || delay < existing) delays[tile] = delay;
                if (origins.Contains(cell) && !originDelay.ContainsKey(cell)) originDelay[cell] = delay;
            }
            return finish;
        }

        // Цветная бомба: крутится, потом по одной искре к каждой своей фишке, от ближних к дальним.
        // Долетела искра — фишка исчезает или (комбо) становится ракетой или бомбой.
        // Когда долетела последняя, бомба исчезает, а после паузы превращённые фишки срабатывают по очереди.
        // Возвращает, когда долетела последняя искра.
        private float ScheduleColorBomb(Vector2Int origin, Tile bombTile, List<Tile> cleared, float start,
            Dictionary<Tile, TileSpecial> converted, Dictionary<Tile, float> delays, Dictionary<Vector2Int, float> originDelay)
        {
            int count = cleared.Count;
            float lastArrival = start + (count > 0 ? ColorBombFX.ArrivalFor(count - 1, count) : ColorBombFX.SparkLead);
            float stagger = ColorBombFX.StaggerFor(count);
            var from = _grid.GridToWorld(origin.x, origin.y);

            if (bombTile != null)
            {
                delays[bombTile] = lastArrival;
                After(start, () =>
                {
                    ColorBombFX.Spin(bombTile, lastArrival - start);
                    _audioManager.PlayRainbow();
                }).Forget();
            }
            After(start + ColorBombFX.SparkLead, () =>
                _fxPool.PlayFX(CellWorld(origin), _gameBoard.transform, ColorBombColor, TileFXStyle.ColorBombScale)).Forget();

            // Первой срабатывает ракета или бомба, с которой поменяли цветную, за ней превращённые фишки
            float fire = lastArrival + TileFXStyle.ComboAutoFireDelay;
            var partner = _matchFinder.ComboPartner;
            if (partner.HasValue && converted.Count > 0)
            {
                originDelay[partner.Value] = fire;
                var partnerTile = _grid.GetValue(partner.Value.x, partner.Value.y);
                if (partnerTile != null) delays[partnerTile] = fire;
                fire += TileFXStyle.ComboFireStagger;
            }

            int convertSounds = 0;
            for (int i = 0; i < count; i++)
            {
                var tile = cleared[i];
                var cell = _grid.WorldToGrid(tile.transform.localPosition);
                float arrival = start + ColorBombFX.ArrivalFor(i, count);
                ColorBombFX.Spark(_gameBoard.transform, from, _grid.GridToWorld(cell.x, cell.y), TileColor(tile),
                    start + ColorBombFX.SparkLead + i * stagger);

                if (converted.TryGetValue(tile, out var into))
                {
                    ConvertAfter(tile, into, arrival, convertSounds++ < MaxConvertSounds).Forget();
                    delays[tile] = fire;
                    originDelay[cell] = fire;
                    fire += TileFXStyle.ComboFireStagger;
                }
                else if (!delays.TryGetValue(tile, out var existing) || arrival < existing)
                {
                    delays[tile] = arrival;
                }
            }
            return lastArrival;
        }

        // Сколько превращений в комбо озвучивать: дальше звуки сливаются в шум
        private const int MaxConvertSounds = 4;

        private async UniTaskVoid ConvertAfter(Tile tile, TileSpecial special, float delay, bool withSound)
        {
            bool cancelled = await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: _gameBoard.destroyCancellationToken)
                .SuppressCancellationThrow();
            if (cancelled || tile == null) return;
            _fxPool.PlayFX(tile.transform.position, _gameBoard.transform, TileColor(tile));
            tile.SetSpecial(special);
            _animation.DoPunchAnimate(tile.gameObject, Vector3.one * RocketPunch, 0.25f);
            if (withSound) _audioManager.PlayPop();
        }

        private async UniTaskVoid After(float delay, Action action)
        {
            if (delay > 0f)
            {
                bool cancelled = await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: _gameBoard.destroyCancellationToken)
                    .SuppressCancellationThrow();
                if (cancelled) return;
            }
            action();
        }

        private async UniTaskVoid LaunchAfter(float delay, Vector2Int origin, TileSpecial special, Color color)
        {
            if (delay > 0f)
            {
                bool cancelled = await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: _gameBoard.destroyCancellationToken)
                    .SuppressCancellationThrow();
                if (cancelled) return;
            }
            RocketFlightFX.Play(_gameBoard.transform, origin, special, _grid.Width, _grid.Height, color);
            _audioManager.PlayRocket();
        }

        private async UniTask PopOutAfter(Tile tile, float delay, Vector2Int cell)
        {
            if (delay > 0f)
            {
                bool cancelled = await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: _gameBoard.destroyCancellationToken)
                    .SuppressCancellationThrow();
                if (cancelled || tile == null) return;
            }
            _fxPool.PlayFX(tile.transform.position, _gameBoard.transform, TileColor(tile));
            CountCollected(tile);
            ClearCarpet(cell);
            await _animation.PopOut(tile.gameObject, PopDuration);
        }

        // Сундуки рядом с убранными фишками (и с клетками, где появилась ракета или бомба) получают удар.
        // Разбитые уходят из сетки сразу, а картинка меняется, когда до сундука дошла волна (ShowChestHits).
        private void HitChests()
        {
            _chestHits.Clear();
            if (_chests == null || !_chests.HasChests) return;
            var removed = new List<Vector2Int>(_matchFinder.TilesToRemove.Count + _matchFinder.RocketsToCreate.Count);
            foreach (var tile in _matchFinder.TilesToRemove) removed.Add(_grid.WorldToGrid(tile.transform.localPosition));
            foreach (var (tile, _) in _matchFinder.RocketsToCreate) removed.Add(_grid.WorldToGrid(tile.transform.localPosition));
            _chestHits = _chests.Hit(removed);
        }

        private static readonly Vector2Int[] Sides = { Vector2Int.left, Vector2Int.right, Vector2Int.down, Vector2Int.up };

        // Удар по сундуку виден, когда исчезла первая соседняя фишка
        private void ShowChestHits(List<UniTask> animations, Dictionary<Vector2Int, float> removedAt)
        {
            foreach (var (cell, left) in _chestHits)
            {
                float delay = float.MaxValue;
                foreach (var side in Sides)
                    if (removedAt.TryGetValue(cell + side, out float d)) delay = Mathf.Min(delay, d);
                if (delay == float.MaxValue) delay = 0f;
                animations.Add(ChestHitAfter(cell, left, delay));
            }
            _chestHits.Clear();
        }

        private async UniTask ChestHitAfter(Vector2Int cell, int left, float delay)
        {
            if (delay > 0f)
            {
                bool cancelled = await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: _gameBoard.destroyCancellationToken)
                    .SuppressCancellationThrow();
                if (cancelled) return;
            }
            bool broken = _chests.ShowHit(cell, left, out var world);
            _fxPool.PlayFX(CellWorld(cell), _gameBoard.transform, UI.ChestSprite.ChipColor,
                broken ? TileFXStyle.FourScale : TileFXStyle.TileScale);
            Data.Haptics.Vibrate(broken ? Data.Haptics.Medium : Data.Haptics.Light);
            if (!broken) return;
            _audioManager.PlayRemove();
            int goal = _gameProgress != null ? _gameProgress.RegisterRemoved(_chests) : -1;
            if (goal < 0) return;
            var target = _gameProgress.CollectTarget?.Invoke(goal);
            if (target.HasValue)
                CollectFly.Play(_gameBoard.transform, _chests.Icon, world, target.Value, _chests.PieceScale);
        }

        private void ClearCarpet(Vector2Int cell)
        {
            if (_carpet == null || !_carpet.TryClear(cell, out var world)) return;
            int goal = _gameProgress != null ? _gameProgress.RegisterRemoved(_carpet) : -1;
            if (goal < 0) return;
            var target = _gameProgress.CollectTarget?.Invoke(goal);
            if (target.HasValue)
                CollectFly.Play(_gameBoard.transform, _carpet.Icon, world, target.Value, _carpet.PieceScale);
        }

        private void CountCollected(Tile tile)
        {
            if (_gameProgress == null || !_gameProgress.HasCollectGoals) return;
            if (tile.Special != TileSpecial.None || tile.TileConfig == null) return;
            int goal = _gameProgress.RegisterRemoved(tile.TileConfig);
            if (goal < 0) return;
            var target = _gameProgress.CollectTarget?.Invoke(goal);
            if (target.HasValue)
                CollectFly.Play(_gameBoard.transform, tile.TileConfig.Sprite, tile.transform.position, target.Value,
                    tile.transform.lossyScale);
        }

        private const float PopDuration = 0.22f;
        // Один звук на группу; тон выше на каждом шаге каскада, особые группы звучат последними
        private void PlayGroupSounds()
        {
            float pitch = CascadeSound.PitchForStep(_turnCombo.Step);
            var directions = new List<MatchDirection>(_matchFinder.AllMatchResults.Count);
            foreach (var result in _matchFinder.AllMatchResults) directions.Add(result.Direction);

            var order = CascadeSound.PlaybackOrder(directions);
            for (int i = 0; i < order.Count; i++)
                _audioManager.PlayGroup(order[i], pitch, i * CascadeSound.GroupStagger);
        }

        // У ракеты своего цвета нет — шлейф и вспышка золотые, как сама ракета
        private static readonly Color RocketColor = new Color(1f, 0.78f, 0.3f);
        // Взрыв бомбы — огненно-оранжевый, как искра на фитиле
        private static readonly Color BombColor = new Color(1f, 0.55f, 0.2f);
        // Цветная бомба — светлое золото, как её оправа; фишки вокруг вспыхивают каждая своим цветом
        private static readonly Color ColorBombColor = new Color(1f, 0.92f, 0.55f);

        private static Color TileColor(Tile tile)
        {
            if (tile.Special == TileSpecial.Bomb) return BombColor;
            if (tile.Special == TileSpecial.ColorBomb) return ColorBombColor;
            if (tile.Special != TileSpecial.None) return RocketColor;
            return tile.TileConfig != null ? tile.TileConfig.FxColor : Color.white;
        }

        // 4, 5 в ряд и пересечение — большой взрыв в центре группы поверх обычных вспышек
        private void PlayBigExplosions()
        {
            foreach (var result in _matchFinder.AllMatchResults)
            {
                if (!TileFXStyle.IsBig(result.Direction) || result.ConnectedTiles.Count == 0) continue;
                _fxPool.PlayFX(GroupCenter(result), _gameBoard.transform,
                    TileColor(result.ConnectedTiles[0]), TileFXStyle.BigScale(result.Direction));
            }
        }

        // Все совпавшие фишки исчезают одновременно
        private async UniTask RemoveTiles(List<Tile> tilesToRemove, Grid grid)
        {
            PlayGroupSounds();
            PlayBigExplosions();

            var delays = LaunchRockets();

            var animations = new List<UniTask>(tilesToRemove.Count);
            var removedAt = new Dictionary<Vector2Int, float>(tilesToRemove.Count);
            foreach (var tile in tilesToRemove)
            {
                var position = grid.WorldToGrid(tile.transform.localPosition);
                grid.SetValue(position.x, position.y, null);
                delays.TryGetValue(tile, out float delay);
                removedAt[position] = delay;
                animations.Add(PopOutAfter(tile, delay, position));
            }
            // Клетка, где появилась ракета или бомба, тоже «собрана» сразу
            foreach (var (tile, _) in _matchFinder.RocketsToCreate)
            {
                var cell = grid.WorldToGrid(tile.transform.localPosition);
                if (!removedAt.ContainsKey(cell)) removedAt[cell] = 0f;
            }
            ShowChestHits(animations, removedAt);

            await UniTask.WhenAll(animations);
            _cts.Cancel();
        }
    }
}