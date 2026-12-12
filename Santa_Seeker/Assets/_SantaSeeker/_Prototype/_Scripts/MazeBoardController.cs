using System;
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
        Move = 200
    }

    public class MazeBoardController : MonoBehaviour
    {
        private const int SIZE = 7;

        [Header("Tiles")]
        [SerializeField] MazeTile _tilePrefab;
        [SerializeField] private MazeTile _spareTile;

        [SerializeField] Pawn _pawn;
        [SerializeField] private Transform _spareAnchor;
        [SerializeField] private GamePhase _gamePhase;

        private readonly MazeTile[,] _mazegrid = new MazeTile[SIZE, SIZE];

        private Slot _spareExitSlot;
        private HashSet<Vector2Int> _openPaths = new();

        private readonly Direction[] _allDirections = new Direction[]
        {
            Direction.North,
            Direction.East,
            Direction.South,
            Direction.West
        };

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

        private void Awake()
        {
            BuildMaze();
            HandlePhase();
        }

        public void TryInsert(Vector2Int pointerCell)
        {

        }

        private void BuildMaze()
        {
            // 33 movable tiles for the grid + 1 for the spare, already shuffled.
            List<Direction> movablePool = CreateMovablePool();
            ShufflePool(movablePool);

            for (int i = 0; i < SIZE * SIZE; i++)
            {
                int column = i % SIZE;
                int row = i / SIZE;
                var cell = new Vector2Int(column, row);

                bool isFixed = _fixedTiles.TryGetValue(cell, out Direction directions);
                if (!isFixed)
                    directions = DrawRandomizedTile(movablePool);

                MazeTile tile = Instantiate(_tilePrefab, transform);
                tile.Init(directions, isFixed, cell);
                tile.OnTileClicked += HandleTileClicked;
                tile.transform.position = ToWorldPos(cell);
                _mazegrid[column, row] = tile;
            }

            InitSpareTile(movablePool);

            _pawn.Place(Vector2Int.zero, ToWorldPos(Vector2Int.zero));
        }

        private void HandleTileClicked(MazeTile tile)
        {
            if (_gamePhase != GamePhase.Move) return;

            Vector2Int cell = tile.CurrentCell;

            if (!_openPaths.Contains(cell)) return;

            _pawn.Place(cell, ToWorldPos(cell));
        }

        private void InitSpareTile(List<Direction> movablePool)
        {
            // The 34th movable tile is the spare.
            Vector2Int _spareTileCell = new Vector2Int(8, 8);

            _spareTile.Init(DrawRandomizedTile(movablePool), false, _spareTileCell);
            _spareTile.OnTileClicked += HandleSpareTileClicked;
        }

        private void HandleSpareTileClicked(MazeTile spareTile)
        {
            spareTile.RotateClockwise();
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
        private static void ShufflePool(List<Direction> pool)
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

        private void HandlePhase()
        {
            if (_gamePhase != GamePhase.Move) return;
            RefreshReachableHighlights();
        }

        private void RefreshReachableHighlights()
        {
            // clear previously highlighted tiles
            foreach (Vector2Int cell in _openPaths)
                _mazegrid[cell.x, cell.y].UnHighlight();

            // find and store all the reachable tiles using BFS
            FindReachableCells(_pawn.CurrentCell, _openPaths);

            // highlight all the reachable tiles, including pawn's tile
            foreach (Vector2Int cell in _openPaths)
                _mazegrid[cell.x, cell.y].Highlight();
        }

        private void FindReachableCells(Vector2Int startCell, HashSet<Vector2Int> reachableCells)
        {
            reachableCells.Clear();
            var queue = new Queue<Vector2Int>();
            reachableCells.Add(startCell);
            queue.Enqueue(startCell);

            // add connected neighbour cells to queue untill  queue becomes empty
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
                    if (!IsWithinBounds(neighbourCell) || reachableCells.Contains(neighbourCell)) continue;

                    Direction neighbourOpenDirection = _mazegrid[neighbourCell.x, neighbourCell.y].PathDirections;

                    if (!neighbourOpenDirection.HasFlag(direction.Opposite())) continue; // closed path meaning path doesn't connect neighbour path

                    reachableCells.Add(neighbourCell); // mark seen when enqueued
                    queue.Enqueue(neighbourCell);
                }
            }
        }
    }
}