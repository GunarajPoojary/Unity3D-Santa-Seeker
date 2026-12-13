using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SantaSeeker
{
    /* 
    form a 7x7 grid of maze tiles
    x is column, y is row
    These below are permanently fixed:
    [0,0],[2,0],[4,0],[6,0]
    [0,2],[2,2],[4,2],[6,2]
    [0,4],[2,4],[4,4],[6,4]
    [0,6],[2,6],[4,6],[6,6] 
    */
    public enum GamePhase
    {
        None = 0,
        Insert = 100,
        Move = 200,
        Walk = 300,
        Won = 400,
    }

    public class MazeBoardController : MonoBehaviour
    {
        private static readonly Dictionary<Vector2Int, Direction> _fixedTiles = new()
        {
            // corners        
        { new Vector2Int(0, 0), Direction.North  | Direction.East },
        { new Vector2Int(6, 0), Direction.North | Direction.West  },
        { new Vector2Int(0, 6), Direction.South | Direction.East  },
        { new Vector2Int(6, 6), Direction.South | Direction.West  },

// Edges
        { new Vector2Int(2, 0), Direction.East  | Direction.North | Direction.West  },
        { new Vector2Int(4, 0), Direction.East  | Direction.North | Direction.West  },
        { new Vector2Int(2, 6), Direction.South | Direction.East  | Direction.West  },
        { new Vector2Int(4, 6), Direction.South | Direction.East  | Direction.West  },
        { new Vector2Int(0, 2), Direction.North | Direction.East  | Direction.South },
        { new Vector2Int(0, 4), Direction.North | Direction.East  | Direction.South },
        { new Vector2Int(6, 2), Direction.North | Direction.South | Direction.West  },
        { new Vector2Int(6, 4), Direction.North | Direction.South | Direction.West  },

// interiors
        { new Vector2Int(2, 2), Direction.East  | Direction.South | Direction.North  },
        { new Vector2Int(4, 2), Direction.North | Direction.East | Direction.West  },
        { new Vector2Int(2, 4), Direction.West | Direction.East  | Direction.South },
        { new Vector2Int(4, 4), Direction.North | Direction.South  | Direction.West  },
        };

        private static readonly Vector2Int _spareCell = new Vector2Int(8, 8);
        private const int SIZE = 7;

        [Header("Tiles")]
        [SerializeField] MazeTile _tilePrefab;
        [SerializeField] private MazeTile _spareTile;

        [SerializeField] Pawn _pawn;
        [SerializeField] private Transform _spareAnchor;

        [Header("Treasures")]
        [SerializeField] private Treasure[] _treasures;

        private int _activeTreasureIndex = 0;
        private GamePhase _gamePhase;

        // entry cell that would undo the last push. Null before the first push
        private Vector2Int? _blockedEntryCell;
        private readonly MazeTile[,] _mazegrid = new MazeTile[SIZE, SIZE];
        private readonly Vector2Int[] _line = new Vector2Int[SIZE];

        // <current cell, cell it came from or previous cell>
        private readonly Dictionary<Vector2Int, Vector2Int> _cameFrom = new();
        private readonly List<MazeTile> _walkPath = new();
        private readonly Direction[] _allDirections = new Direction[]
        {
            Direction.North,
            Direction.East,
            Direction.South,
            Direction.West
        };

        public bool AllTreasuresCollected
        {
            get
            {
                return _treasures.Length > 0 && _activeTreasureIndex >= _treasures.Length;
            }
        }

        public event Action<int, int> OnTreasureCollected; // collected so far
        public event Action OnAllTreasuresCollected; // total

        private void Awake()
        {
            BuildMaze();
            SpawnNextTreasure();
            SwitchPhase(GamePhase.Insert);
        }

        public void TryInsert(Vector2Int entryCell)
        {
            if (_gamePhase != GamePhase.Insert) return;

            if (!TryGetPushDirection(entryCell, out Direction pushDirection)) return;

            if (_blockedEntryCell == entryCell) return; // avoid undoing the previous insert

            Vector2Int step = pushDirection.ToOffset();
            BuildLine(entryCell, step);
            Vector2Int exitCell = _line[SIZE - 1];

            bool pawnEjected = _pawn.CurrentCell == exitCell; // check before tiles move

            // store the tile that falls off the far end the line
            MazeTile ejectedTile = _mazegrid[exitCell.x, exitCell.y];


            // shift every tile one step along. Start from the exit end so nothing is overwritten
            for (int i = SIZE - 1; i > 0; i--)
            {
                Vector2Int targetCell = _line[i];
                Vector2Int currentCell = _line[i - 1];
                _mazegrid[targetCell.x, targetCell.y] = _mazegrid[currentCell.x, currentCell.y];
            }


            // the spare takes the entry cell
            _mazegrid[entryCell.x, entryCell.y] = _spareTile;

            // the spare starts just outside the edge entry so we can slide in along with other tiles of line
            // Vector2Int step = pushDirection.ToOffset();
            _spareTile.SnapTo(ToWorldPos(entryCell) - new Vector3(step.x, 0, step.y));



            // update cell data and move every tile in the line to its new world position
            foreach (Vector2Int cell in _line)
            {
                MazeTile tile = _mazegrid[cell.x, cell.y];
                tile.SetCell(cell);
                tile.MoveTo(ToWorldPos(cell));
            }


            // the ejected tile becomes the new spare
            ejectedTile.SetCell(_spareCell);
            Vector3 pushedOutPosition = ToWorldPos(exitCell) + new Vector3(step.x, 0, step.y);
            ejectedTile.Eject(pushedOutPosition, _spareAnchor.position);
            _spareTile = ejectedTile;

            // the pawn rides along as a child of its tile.
            // if that tile is being pushed off, move it to the entering tile.
            if (pawnEjected)
                _pawn.AttachTo(_mazegrid[entryCell.x, entryCell.y]);

            // the opposite slot (whose entry is this push's exit) is blocked next turn
            _blockedEntryCell = exitCell;







            PushCount++;









            // a push can carry the pawn onto a treasure
            TryCollect(_pawn.CurrentTile);

            SwitchPhase(AllTreasuresCollected ? GamePhase.Won : GamePhase.Move);
        }

        private void BuildMaze()
        {
            // 33 movable tiles for the grid + 1 for the spare, already shuffled.
            List<Direction> movablePool = CreateMovablePool();

            Shuffle(movablePool);

            for (int i = 0; i < SIZE * SIZE; i++)
            {
                int column = i % SIZE;
                int row = i / SIZE;
                var cell = new Vector2Int(column, row);

                if (!_fixedTiles.TryGetValue(cell, out Direction directions))
                    directions = DrawRandomizedTile(movablePool);

                MazeTile tile = Instantiate(_tilePrefab, transform);
                tile.Init(directions, cell);
                tile.OnTileClicked += HandleTileClicked;
                tile.SnapTo(ToWorldPos(cell));
                _mazegrid[column, row] = tile;
            }

            InitSpareTile(movablePool);

            _pawn.AttachTo(_mazegrid[0, 0]);
        }

        private void HandleTileClicked(MazeTile tile)
        {
            // The spare can only be rotated, and only while inserting.
            if (tile == _spareTile)
            {
                if (_gamePhase == GamePhase.Insert)
                    tile.RotateClockwise();
                return;
            }

            if (_gamePhase != GamePhase.Move) return;

            Vector2Int cell = tile.CurrentCell;
            if (!_cameFrom.ContainsKey(cell)) return;

            BuildWalkPath(cell); // before SwitchPhase clears _cameFrom
            SwitchPhase(GamePhase.Walk);
            _pawn.Walk(_walkPath, HandleWalkFinished, TryCollect);
        }

        // collects the tile's treasure if there is one
        private void TryCollect(MazeTile tile)
        {
            if (tile == null || tile.Treasure == null) return;

            Treasure treasure = tile.Treasure;
            tile.ReleaseTreasure();
            treasure.Collect();
            _activeTreasureIndex++;

            OnTreasureCollected?.Invoke(_activeTreasureIndex, _treasures.Length);

            if (AllTreasuresCollected)
                OnAllTreasuresCollected?.Invoke();
            else
                SpawnNextTreasure();
        }

        private void HandleWalkFinished()
        {
            StartCoroutine(SwitchPhaseWhenSettled(AllTreasuresCollected ? GamePhase.Won : GamePhase.Insert));
        }

        // the next push must not start while the ejected tile is still in the air
        private IEnumerator SwitchPhaseWhenSettled(GamePhase phase)
        {
            while (_spareTile != null && _spareTile.IsMoving)
                yield return null;

            SwitchPhase(phase);
        }

        // selected cell will be the target
        private void BuildWalkPath(Vector2Int target)
        {
            _walkPath.Clear();

            // start from the target and reach the pawn's cell using _cameFrom cells
            for (Vector2Int cell = target; cell != _pawn.CurrentCell; cell = _cameFrom[cell])
                _walkPath.Add(_mazegrid[cell.x, cell.y]);

            _walkPath.Reverse();
        }

        private void InitSpareTile(List<Direction> movablePool)
        {
            // The 34th movable tile is the spare.
            _spareTile.Init(DrawRandomizedTile(movablePool), _spareCell);
            _spareTile.OnTileClicked += HandleTileClicked;
            _spareTile.SnapTo(_spareAnchor.position);
        }

        private static Vector3 ToWorldPos(Vector2Int cell)
        {
            return new Vector3(cell.x - 3, 0, cell.y - 3);
        }

        // create 15 straights + 13 corners + 6 T-junctions = 34 movable tiles
        private static List<Direction> CreateMovablePool()
        {
            var pool = new List<Direction>(34);
            for (int i = 0; i < 15; i++) pool.Add(Direction.North | Direction.South); // straight
            for (int i = 0; i < 13; i++) pool.Add(Direction.North | Direction.East); // corner
            for (int i = 0; i < 6; i++) pool.Add(Direction.North | Direction.East | Direction.West); // T-junction
            return pool;
        }

        // shuffle the tiles using Fisher-Yates shuffle
        private static void Shuffle<T>(List<T> pool)
        {
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
        }

        // draw the last tile from the pool and randomly rotate its directions
        private static Direction DrawRandomizedTile(List<Direction> pool)
        {
            Direction shape = pool[pool.Count - 1];
            pool.RemoveAt(pool.Count - 1);

            for (int turns = UnityEngine.Random.Range(0, 4); turns > 0; turns--)
                shape = shape.RotateClockwise();

            return shape;
        }

        private static bool IsWithinBounds(Vector2Int cell)
        {
            return cell.x >= 0 && cell.y >= 0 && cell.x < SIZE && cell.y < SIZE;
        }
        private void FindReachableCells(Vector2Int startCell)
        {
            var queue = new Queue<Vector2Int>();
            _cameFrom[startCell] = startCell;
            queue.Enqueue(startCell);

            // add connected neighbour cells to queue untill queue becomes empty
            while (queue.Count > 0)
            {
                Vector2Int cell = queue.Dequeue();
                Direction openDirections = _mazegrid[cell.x, cell.y].PathDirections;

                if ((openDirections & Direction.None) != 0)
                    throw new Exception($"Tile at {cell} has invalid path directions: {openDirections}");

                foreach (Direction direction in _allDirections)
                {
                    if (!openDirections.HasFlag(direction)) continue; // this tile has no opening 

                    Vector2Int neighbourCell = cell + direction.ToOffset();

                    // check whether the cell is within bounds and not already added to reachable cells
                    if (!IsWithinBounds(neighbourCell) || _cameFrom.ContainsKey(neighbourCell)) continue;

                    Direction neighbourOpenDirection = _mazegrid[neighbourCell.x, neighbourCell.y].PathDirections;

                    if (!neighbourOpenDirection.HasFlag(direction.Opposite())) continue; // closed path meaning path doesn't connect neighbour path

                    _cameFrom[neighbourCell] = cell;
                    queue.Enqueue(neighbourCell);
                }
            }
        }

        private void ClearHighlights()
        {
            foreach (Vector2Int cell in _cameFrom.Keys)
                _mazegrid[cell.x, cell.y].UnHighlight();

            _cameFrom.Clear();
        }

        // Slots are on the edge at odd positions, so the push direction follows from the cell.
        private static bool TryGetPushDirection(Vector2Int cell, out Direction pushDirection)
        {
            pushDirection = Direction.None;
            if (!IsWithinBounds(cell)) return false;

            // check for non-fixed
            bool movableColumn = cell.x % 2 == 1;
            bool movableRow = cell.y % 2 == 1;

            // bottom slots
            if (cell.y == 0 && movableColumn) pushDirection = Direction.North;
            // top slots
            else if (cell.y == SIZE - 1 && movableColumn) pushDirection = Direction.South;
            //left slots
            else if (cell.x == 0 && movableRow) pushDirection = Direction.East;
            // right slots
            else if (cell.x == SIZE - 1 && movableRow) pushDirection = Direction.West;

            return pushDirection != Direction.None;
        }

        private void SwitchPhase(GamePhase phase)
        {
            _gamePhase = phase;

            if (phase == GamePhase.Move)
                RefreshReachableHighlights();
            else
                ClearHighlights();

            OnPhaseChanged?.Invoke(phase);
        }

        private void RefreshReachableHighlights()
        {
            ClearHighlights();
            FindReachableCells(_pawn.CurrentCell);

            foreach (Vector2Int cell in _cameFrom.Keys)
                _mazegrid[cell.x, cell.y].Highlight();
        }

        // Cells from the entry edge to the exit edge, in order
        // Fills _line from the entry edge to the exit edge
        private void BuildLine(Vector2Int entryCell, Vector2Int step)
        {
            for (int i = 0; i < SIZE; i++)
                _line[i] = entryCell + step * i;
        }

        // puts the next treasure on a random board tile, never the pawn's tile
        private void SpawnNextTreasure()
        {
            if (_activeTreasureIndex >= _treasures.Length) return;

            var cells = new List<Vector2Int>();
            for (int column = 0; column < SIZE; column++)
                for (int row = 0; row < SIZE; row++)
                {
                    var cell = new Vector2Int(column, row);
                    if (cell != _pawn.CurrentCell) cells.Add(cell);
                }

            Vector2Int chosenCell = cells[UnityEngine.Random.Range(0, cells.Count)];
            Treasure treasure = _treasures[_activeTreasureIndex];

            _mazegrid[chosenCell.x, chosenCell.y].AttachTreasure(treasure); // attach first, then show it
            treasure.gameObject.SetActive(true);
        }






















        public event Action<GamePhase> OnPhaseChanged;

        public GamePhase Phase { get { return _gamePhase; } }
        public int PushCount { get; private set; }
        public int CollectedCount { get { return _activeTreasureIndex; } }
        public int TreasureCount { get { return _treasures.Length; } }
        public Treasure CurrentTreasure
        {
            get { return _activeTreasureIndex < _treasures.Length ? _treasures[_activeTreasureIndex] : null; }
        }
        public Treasure GetTreasure(int index) { return _treasures[index]; }

        // true for the slot whose push would undo the previous one
        public bool IsEntryBlocked(Vector2Int entryCell) { return _blockedEntryCell == entryCell; }
    }
}