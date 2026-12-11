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

    public struct CellIndex
    {
        public int column; // X-Axis
        public int row; // Y-Axis
    }
    public class MazeBoardController : MonoBehaviour
    {
        private const int SIZE = 7;

        [SerializeField] MazeTile _tilePrefab;
        [SerializeField] private MazeTile _spareTile;
        [SerializeField] Transform _spareAnchor;

        private MazeTile[,] _mazegrid = new MazeTile[SIZE, SIZE];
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
            GenerateMaze();
        }

        private void GenerateMaze()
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
                tile.Init(directions, isFixed);
                tile.transform.position = WorldPos(cell);
                _mazegrid[column, row] = tile;
            }

            // The 34th movable tile is the spare.
            _spareTile.Init(DrawRandomizedTile(movablePool), false);
        }

        private static Vector3 WorldPos(Vector2Int cell)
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
    }
}