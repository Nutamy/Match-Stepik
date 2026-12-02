using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.MatchTiles;
using Game.Score;
using Game.Tiles;
using Levels;
using UI.Menu.Levels;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;

/// <summary>
/// Прогоняет уровни «случайным игроком» на настоящей логике поля (поиск совпадений, особые фишки, перемешивание)
/// и показывает, как часто он побеждает. Живой игрок играет лучше, но соотношение между уровнями видно верно.
/// Меню: Tools → Match Stepik → Simulate Levels.
/// </summary>
public static class LevelSimulator
{
    public const int DefaultRuns = 60;

    public struct Result
    {
        public int Level;
        public int Width, Height, Colors, Moves, Goal, Blanks;
        public float WinRate;
        public int MedianMovesToWin;
        // Сколько очков набирает игрок, если сыграет все ходы до конца: по ним подбирается цель
        public int[] FullScores;
        // Итоговый счёт побед: игра до цели, затем бонус (оставшиеся ходы → ракеты), как в игре
        public int[] WinFinalScores;
        // Уровень «собери»: сколько фишек первой цели собрано за все ходы (по ним подбирается число N)
        public int[] FullCollected;
        public string GoalText;

        public int CollectForWinRate(float winRate)
        {
            if (FullCollected == null || FullCollected.Length == 0) return 0;
            var sorted = FullCollected.OrderBy(s => s).ToArray();
            int index = Mathf.Clamp(Mathf.FloorToInt((1f - winRate) * sorted.Length), 0, sorted.Length - 1);
            return sorted[index];
        }

        public int FinalScoreAt(float share)
        {
            if (WinFinalScores == null || WinFinalScores.Length == 0) return 0;
            var sorted = WinFinalScores.OrderBy(s => s).ToArray();
            return sorted[Mathf.Clamp(Mathf.FloorToInt(share * sorted.Length), 0, sorted.Length - 1)];
        }

        public int GoalForWinRate(float winRate)
        {
            var sorted = FullScores.OrderBy(s => s).ToArray();
            int index = Mathf.Clamp(Mathf.FloorToInt((1f - winRate) * sorted.Length), 0, sorted.Length - 1);
            return sorted[index];
        }
    }

    [MenuItem("Tools/Match Stepik/Simulate Levels")]
    public static void SimulateFromMenu()
    {
        Debug.Log(Report(DefaultRuns));
    }

    public static string Report(int runs)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Уровень | поле | цветов | пустых | ходов | цель | побед | ходов до победы (медиана) | очки за все ходы: 25% / 50% / 75%");
        foreach (var level in LoadLevels())
        {
            var r = Simulate(level, runs, 12345 + level.LevelNumber);
            var s = r.FullScores.OrderBy(x => x).ToArray();
            sb.AppendLine($"{r.Level} | {r.Width}x{r.Height} | {r.Colors} | {r.Blanks} | {r.Moves} | {r.GoalText} | {r.WinRate:P0} | " +
                          $"{(r.MedianMovesToWin > 0 ? r.MedianMovesToWin.ToString() : "—")} | {s[s.Length / 4]} / {s[s.Length / 2]} / {s[s.Length * 3 / 4]}");
        }
        return sb.ToString();
    }

    public static List<LevelConfig> LoadLevels()
    {
        var sequence = AssetDatabase.FindAssets("t:" + nameof(LevelSequenceConfig))
            .Select(g => AssetDatabase.LoadAssetAtPath<LevelSequenceConfig>(AssetDatabase.GUIDToAssetPath(g)))
            .FirstOrDefault(s => s != null && s.name == "AllLevels");
        if (sequence == null) throw new InvalidOperationException("AllLevels not found");
        return sequence.LevelSequence.Where(l => l != null).ToList();
    }

    /// <summary>Сколько разных фишек в наборе уровня (ищется по адресу в Addressables, как в игре).</summary>
    public static int ColorsFor(LevelConfig level)
    {
        string key = level.TileSets.ToString();
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        foreach (var group in settings.groups)
        {
            if (group == null) continue;
            foreach (var entry in group.entries)
            {
                if (entry.address != key) continue;
                var set = AssetDatabase.LoadAssetAtPath<TileSetConfig>(entry.AssetPath);
                if (set != null) return set.Set.Count;
            }
        }
        throw new InvalidOperationException($"Tile set '{key}' not found in Addressables");
    }

    public static Result Simulate(LevelConfig level, int runs, int seed)
    {
        var blanks = new bool[level.Width, level.Height];
        int blankCount = 0;
        foreach (var b in level.BlankTilesLayout)
        {
            if (b.XPosition < level.Width && b.YPosition < level.Height && !blanks[b.XPosition, b.YPosition])
            {
                blanks[b.XPosition, b.YPosition] = true;
                blankCount++;
            }
        }

        int colors = ColorsFor(level);
        var random = new System.Random(seed);
        var board = new Board(level.Width, level.Height, colors, blanks, random);
        // Цели «собери»: номер фишки в наборе = номер цвета в модели (цвета выпадают равновероятно, как в игре)
        var goals = level.CollectGoals.Select(g => (g.TileIndex, g.Count)).ToArray();
        board.SetGoals(goals.Select(g => g.TileIndex).ToArray());
        // Ковёр: клетки, которые надо очистить (убрать с них фишку)
        var carpet = new bool[level.Width, level.Height];
        int carpetCount = 0;
        foreach (var c in level.CarpetCells)
            if (c.XPosition < level.Width && c.YPosition < level.Height && !blanks[c.XPosition, c.YPosition] && !carpet[c.XPosition, c.YPosition])
            {
                carpet[c.XPosition, c.YPosition] = true;
                carpetCount++;
            }
        board.SetCarpet(carpet);
        // Сундуки: стоят вместо фишек, ломаются от совпадений рядом
        var chests = level.Chests
            .Where(c => c.XPosition < level.Width && c.YPosition < level.Height && !blanks[c.XPosition, c.YPosition])
            .Select(c => (new Vector2Int(c.XPosition, c.YPosition), c.Strength)).ToList();
        board.SetChests(chests);
        int chestCount = board.ChestsTotal;
        // Кумыс: торсыки надо довести до нижней клетки столбца
        board.SetDrops(level.DropItems.Select(c => new Vector2Int(c.XPosition, c.YPosition)).ToList());
        int dropCount = board.DropsTotal;
        bool hasTargets = goals.Length > 0 || carpetCount > 0 || chestCount > 0 || dropCount > 0;
        bool Reached(int s) => hasTargets
            ? board.GoalsDone(goals.Select(g => g.Count).ToArray()) && board.CarpetLeft == 0 && board.ChestsLeft == 0 && board.DropsLeft == 0
            : s >= level.GoalScore;
        var fullCollected = new int[runs];
        int wins = 0;
        var movesToWin = new List<int>();
        var fullScores = new int[runs];
        var winFinal = new List<int>();

        for (int run = 0; run < runs; run++)
        {
            board.Fill();
            int score = 0;
            int wonAt = -1;
            for (int move = 1; move <= level.Moves; move++)
            {
                if (!board.TryPlayRandomMove(out int points)) break;
                score += points;
                if (wonAt < 0 && Reached(score)) wonAt = move;
            }

            fullScores[run] = score;
            fullCollected[run] = goals.Length > 0 ? board.CollectedOf(0)
                : carpetCount > 0 ? carpetCount - board.CarpetLeft
                : chestCount > 0 ? chestCount - board.ChestsLeft : dropCount - board.DropsLeft;
            if (wonAt > 0)
            {
                wins++;
                movesToWin.Add(wonAt);
            }

            // Отдельная партия так, как её играет игра: до цели, потом бонус
            board.Fill();
            int finalScore = 0;
            int used = 0;
            while (used < level.Moves && !Reached(finalScore))
            {
                if (!board.TryPlayRandomMove(out int points)) break;
                finalScore += points;
                used++;
            }
            if (Reached(finalScore))
            {
                finalScore += board.PlayBonus(level.Moves - used);
                winFinal.Add(finalScore);
            }
        }

        movesToWin.Sort();
        return new Result
        {
            Level = level.LevelNumber, Width = level.Width, Height = level.Height, Colors = colors,
            Moves = level.Moves, Goal = level.GoalScore, Blanks = blankCount,
            GoalText = hasTargets
                ? string.Join(" + ", goals.Select(g => $"собрать {g.Count} фишки #{g.TileIndex}")
                    .Concat(carpetCount > 0 ? new[] { $"ковёр {carpetCount}" } : new string[0])
                    .Concat(chestCount > 0 ? new[] { $"сундуки {chestCount}" } : new string[0])
                    .Concat(dropCount > 0 ? new[] { $"кумыс {dropCount}" } : new string[0]))
                : level.GoalScore.ToString(),
            FullCollected = fullCollected,
            WinRate = (float)wins / runs,
            MedianMovesToWin = movesToWin.Count > 0 ? movesToWin[movesToWin.Count / 2] : 0,
            FullScores = fullScores,
            WinFinalScores = winFinal.ToArray(),
        };
    }

    /// <summary>Модель поля без сцены: те же правила, что в игре, очки как в ScoreCalculator.</summary>
    private class Board
    {
        private readonly int _w, _h, _colors;
        private readonly bool[,] _blank;
        private readonly System.Random _random;
        private readonly int?[,] _color;
        private readonly TileSpecial[,] _special;
        // Особая фишка ни с чем не собирается: её ключ — она сама
        private readonly object[,] _id;

        public Board(int w, int h, int colors, bool[,] blank, System.Random random)
        {
            _w = w; _h = h; _colors = colors; _blank = blank; _random = random;
            _color = new int?[w, h];
            _special = new TileSpecial[w, h];
            _id = new object[w, h];
        }

        private bool In(int x, int y) => x >= 0 && y >= 0 && x < _w && y < _h;

        // Цели «собери»: цвета и сколько каждого убрано с начала партии (как RemoveTilesState: только обычные фишки)
        private int[] _goalColors = new int[0];
        private int[] _collected = new int[0];

        public void SetGoals(int[] colors)
        {
            _goalColors = colors;
            _collected = new int[colors.Length];
        }

        public int CollectedOf(int goal) => _collected[goal];

        private bool[,] _carpetStart;
        private bool[,] _carpet;
        public int CarpetLeft { get; private set; }

        public void SetCarpet(bool[,] carpet)
        {
            _carpetStart = carpet;
            _carpet = (bool[,])carpet.Clone();
            CarpetLeft = 0;
            foreach (bool b in carpet) if (b) CarpetLeft++;
        }

        private List<(Vector2Int, int)> _chestStart = new List<(Vector2Int, int)>();
        private Game.Chest.ChestLayer _chests;
        public int ChestsTotal => _chests != null ? _chests.Total : 0;
        public int ChestsLeft => _chests != null ? _chests.Remaining : 0;

        public void SetChests(List<(Vector2Int, int)> chests)
        {
            _chestStart = chests;
            _chests = new Game.Chest.ChestLayer(chests, _w, _h, (x, y) => !_blank[x, y]);
        }

        private bool IsChest(int x, int y) => _chests != null && _chests.Has(x, y);

        // Кумыс: торсык падает как фишка, но не собирается, не двигается и не взрывается
        private List<Vector2Int> _dropStart = new List<Vector2Int>();
        private Game.Drop.DropLayer _drops;
        private bool[,] _drop;
        public int DropsTotal => _drops != null ? _drops.Total : 0;
        public int DropsLeft => _drops != null ? _drops.Remaining : 0;

        public void SetDrops(List<Vector2Int> cells)
        {
            _dropStart = cells;
            _drops = new Game.Drop.DropLayer(cells, _w, _h, (x, y) => !_blank[x, y]);
            _drop = new bool[_w, _h];
            foreach (var c in _drops.Start) _drop[c.x, c.y] = true;
        }

        private bool IsDrop(int x, int y) => _drop != null && In(x, y) && _drop[x, y];

        private bool IsUnderDrop(Vector2Int c)
        {
            if (_drop == null) return false;
            for (int y = c.y + 1; y < _h; y++)
                if (_drop[c.x, y]) return true;
            return false;
        }

        public bool GoalsDone(int[] counts)
        {
            for (int i = 0; i < _goalColors.Length; i++)
                if (_collected[i] < counts[i]) return false;
            return true;
        }

        private object Key(int x, int y)
        {
            if (!In(x, y) || _blank[x, y] || IsChest(x, y) || IsDrop(x, y)) return null;
            if (_special[x, y] != TileSpecial.None) return _id[x, y];
            return _color[x, y];
        }

        private TileSpecial Special(int x, int y) => In(x, y) ? _special[x, y] : TileSpecial.None;
        private bool Clearable(int x, int y) => Key(x, y) != null;
        private object Color(int x, int y) =>
            In(x, y) && !_blank[x, y] && !IsChest(x, y) && !IsDrop(x, y) && _special[x, y] == TileSpecial.None ? (object)_color[x, y] : null;

        public void Fill()
        {
            for (int attempt = 0; attempt < 200; attempt++)
            {
                for (int x = 0; x < _w; x++)
                for (int y = 0; y < _h; y++)
                {
                    _special[x, y] = TileSpecial.None;
                    _id[x, y] = null;
                    _color[x, y] = null;
                }
                Array.Clear(_collected, 0, _collected.Length);
                if (_carpetStart != null) SetCarpet(_carpetStart);
                SetChests(_chestStart);
                SetDrops(_dropStart);

                for (int x = 0; x < _w; x++)
                for (int y = 0; y < _h; y++)
                {
                    if (_blank[x, y] || IsChest(x, y) || IsDrop(x, y)) continue;
                    int c = _random.Next(_colors);
                    for (int i = 0; i < 50 && MoveFinder.CreatesLineWithPlaced(Key, _w, _h, x, y, c); i++) c = _random.Next(_colors);
                    _color[x, y] = c;
                }

                if (MatchGrouping.FindGroups(_w, _h, Key).Count == 0 && MoveFinder.HasPossibleMove(_w, _h, Key)) return;
            }
        }

        private void Swap(Vector2Int a, Vector2Int b)
        {
            (_color[a.x, a.y], _color[b.x, b.y]) = (_color[b.x, b.y], _color[a.x, a.y]);
            (_special[a.x, a.y], _special[b.x, b.y]) = (_special[b.x, b.y], _special[a.x, a.y]);
            (_id[a.x, a.y], _id[b.x, b.y]) = (_id[b.x, b.y], _id[a.x, a.y]);
        }

        private static readonly Vector2Int[] Directions = { Vector2Int.right, Vector2Int.up };

        /// <summary>Случайный допустимый ход; ходом особой фишкой — через раз, если она есть. Без ходов — перемешивание.</summary>
        public bool TryPlayRandomMove(out int points)
        {
            points = 0;
            for (int shuffle = 0; shuffle < 3; shuffle++)
            {
                var all = new List<(Vector2Int, Vector2Int)>();
                var special = new List<(Vector2Int, Vector2Int)>();
                // Ходы под торсыком (в его столбце ниже него): живой игрок на уровне с кумысом целится именно туда
                var underDrop = new List<(Vector2Int, Vector2Int)>();
                for (int x = 0; x < _w; x++)
                for (int y = 0; y < _h; y++)
                foreach (var d in Directions)
                {
                    var a = new Vector2Int(x, y);
                    var b = a + d;
                    if (Key(a.x, a.y) == null || Key(b.x, b.y) == null) continue;
                    if (_special[a.x, a.y] != TileSpecial.None || _special[b.x, b.y] != TileSpecial.None)
                    {
                        all.Add((a, b));
                        special.Add((a, b));
                        continue;
                    }

                    Swap(a, b);
                    bool ok = MatchGrouping.FindGroups(_w, _h, Key).Count > 0;
                    Swap(a, b);
                    if (!ok) continue;
                    all.Add((a, b));
                    if (IsUnderDrop(a) || IsUnderDrop(b)) underDrop.Add((a, b));
                }

                if (all.Count > 0)
                {
                    var move = special.Count > 0 && _random.Next(2) == 0
                        ? special[_random.Next(special.Count)]
                        : underDrop.Count > 0 && _random.Next(2) == 0
                            ? underDrop[_random.Next(underDrop.Count)]
                            : all[_random.Next(all.Count)];
                    points = Play(move.Item1, move.Item2);
                    return true;
                }

                var map = MoveFinder.TryShuffle(_w, _h, Key, _random);
                if (map == null) return false;
                var oldColor = (int?[,])_color.Clone();
                var oldSpecial = (TileSpecial[,])_special.Clone();
                var oldId = (object[,])_id.Clone();
                foreach (var p in map)
                {
                    _color[p.Key.x, p.Key.y] = oldColor[p.Value.x, p.Value.y];
                    _special[p.Key.x, p.Key.y] = oldSpecial[p.Value.x, p.Value.y];
                    _id[p.Key.x, p.Key.y] = oldId[p.Value.x, p.Value.y];
                }
            }
            return false;
        }

        /// <summary>Как BonusState: до MaxRockets оставшихся ходов → ракеты, лишние ходы по 50 очков, всё особое срабатывает.</summary>
        public int PlayBonus(int remainingMoves)
        {
            if (remainingMoves <= 0) return 0;
            var cells = GameStateMachine.States.BonusRockets.PickCells(_w, _h,
                (x, y) => Key(x, y) != null && _special[x, y] == TileSpecial.None,
                Mathf.Min(remainingMoves, GameStateMachine.States.BonusState.MaxRockets), _random);
            foreach (var c in cells)
            {
                _special[c.x, c.y] = _random.Next(2) == 0 ? TileSpecial.RocketHorizontal : TileSpecial.RocketVertical;
                _id[c.x, c.y] = new object();
            }

            int points = (remainingMoves - cells.Count) * GameStateMachine.States.BonusState.PointsPerExtraMove;
            var forced = new List<Vector2Int>();
            for (int x = 0; x < _w; x++)
            for (int y = 0; y < _h; y++)
                if (Key(x, y) != null && _special[x, y] != TileSpecial.None) forced.Add(new Vector2Int(x, y));
            if (forced.Count > 0) points += Cascade(forced);
            return points;
        }

        private int Play(Vector2Int from, Vector2Int to)
        {
            Swap(from, to);
            return Cascade(new List<Vector2Int> { from, to });
        }

        private int Cascade(IList<Vector2Int> moved)
        {
            int points = 0;
            for (int step = 0; step < 60; step++)
            {
                var groups = MatchGrouping.FindGroups(_w, _h, Key);
                var result = SpecialTiles.Resolve(_w, _h, groups, Special, Clearable, moved, moved, Color);
                if (result.Remove.Count == 0) break;

                foreach (var g in groups) points += ScoreCalculator.PointsFor(g.Direction);
                foreach (var b in result.Blasts) points += ScoreCalculator.RocketPointsFor(b.Cleared.Count);

                // Как в игре: сундуки рядом с убранными фишками и с клетками появления особых фишек получают удар
                _chests?.Hit(result.Remove.Concat(result.Spawns.Select(sp => sp.Cell)).ToList());
                foreach (var c in result.Remove)
                {
                    if (_carpet != null && _carpet[c.x, c.y])
                    {
                        _carpet[c.x, c.y] = false;
                        CarpetLeft--;
                    }
                    if (_special[c.x, c.y] == TileSpecial.None && _color[c.x, c.y].HasValue)
                        for (int g = 0; g < _goalColors.Length; g++)
                            if (_goalColors[g] == _color[c.x, c.y].Value) _collected[g]++;
                    _color[c.x, c.y] = null;
                    _special[c.x, c.y] = TileSpecial.None;
                    _id[c.x, c.y] = null;
                }
                foreach (var s in result.Spawns)
                {
                    // Как в игре: клетка появления ракеты или бомбы тоже снимает ковёр
                    if (_carpet != null && _carpet[s.Cell.x, s.Cell.y])
                    {
                        _carpet[s.Cell.x, s.Cell.y] = false;
                        CarpetLeft--;
                    }
                    _special[s.Cell.x, s.Cell.y] = s.Special;
                    _id[s.Cell.x, s.Cell.y] = new object();
                }
                Refill();
                moved = null;
            }
            return points;
        }

        // Как RefillGridState: фишки и торсыки падают сквозь пустые клетки уровня, сверху приходят новые;
        // торсык на нижней клетке столбца засчитывается, и столбец осыпается ещё раз
        private void Refill()
        {
            RefillOnce();
            while (_drops != null)
            {
                var arrived = _drops.Arrived(IsDrop);
                if (arrived.Count == 0) break;
                foreach (var c in arrived)
                {
                    _drop[c.x, c.y] = false;
                    _drops.Collect();
                }
                RefillOnce();
            }
        }

        private void RefillOnce()
        {
            for (int x = 0; x < _w; x++)
            for (int y = 0; y < _h; y++)
            {
                if (_blank[x, y] || IsChest(x, y) || IsDrop(x, y) || Key(x, y) != null) continue;
                int source = -1;
                for (int i = y + 1; i < _h; i++)
                {
                    if (_blank[x, i] || Key(x, i) == null && !IsDrop(x, i)) continue;
                    source = i;
                    break;
                }

                if (source >= 0)
                {
                    _color[x, y] = _color[x, source];
                    _special[x, y] = _special[x, source];
                    _id[x, y] = _id[x, source];
                    if (_drop != null)
                    {
                        _drop[x, y] = _drop[x, source];
                        _drop[x, source] = false;
                    }
                    _color[x, source] = null;
                    _special[x, source] = TileSpecial.None;
                    _id[x, source] = null;
                }
                else
                {
                    _color[x, y] = _random.Next(_colors);
                    _special[x, y] = TileSpecial.None;
                    _id[x, y] = null;
                }
            }
        }
    }
}
