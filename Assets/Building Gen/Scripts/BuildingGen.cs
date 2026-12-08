using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BuildingGen
{
	public class BuildingGenerator : MonoBehaviour
	{
		public Vector3Int dimensions; //in tiles
		public Vector3 tileSize; //the size of each tile in unity units
		public bool enforceMinSize=false; //it must be at least 5x5

		[SerializeField]
		[DictionaryDisplay(keyLabel = "Tile Prototype", valueLabel = "Probabilty", keyColumnFraction = 0.6f)]
		private Dictionary<TilePrototype, float> tilePrototypes = new Dictionary<TilePrototype, float>();

		[Header("Boundaries")]
		public bool useBoundaries;
		public bool groundUsesAirBoundary;

		[Header("Special tiles")]
		public TilePrototype magicTilePrototype;  //the magic tile can be next to anything b/c all -1 edges
		public TilePrototype airTilePrototype;    //used as the boundary for the sides and top
																//public TilePrototype groundTilePrototype; //used as the boundary for bottom

		[Header("First collapse settings")]
		public bool firstCollapseInBottomMiddle; //otherwise uses a random spot
		public bool useFirstCollapseTile;
		public TilePrototype firstCollapseTilePrototype;

		private Tile magicTile;
		private Tile airTile;
		//private Tile groundTile;
		private Tile firstCollapseTile;

		private List<Tile> tileSet;
		private Cell[,,] cells; //x,y,z

		private bool firstCollapse = true; //gives more control over the first tile that is collapsed

		public IEnumerator StartGeneration(Vector3Int _dimensions)
		{
			dimensions = _dimensions;
			if (enforceMinSize)
				dimensions = new Vector3Int(Math.Max(dimensions.x,5), dimensions.y, Math.Max(dimensions.z, 5));

			normalizeProbs();
			Setup();
			InitCells();
			if (useBoundaries) CreateBoundaries();

			bool generating = true;
			while (generating)
			{
				List<Vector3Int> collapseCandidates = FindCollapseCandidates();

				if (collapseCandidates == null)
				{
					generating = false;
					Cleanup();
					//Debug.Log("Generation complete");
				}
				else
				{
					Vector3Int cords = CollapseCell(collapseCandidates);
					PropagateConstraints(cords);
				}
				yield return null;
			}
		}

		private void normalizeProbs()
		{
			// normalize all the tile prototype probabilities so they add up to 1
			float total = 0f;
			foreach (TilePrototype key in tilePrototypes.Keys.ToList())
			{
				tilePrototypes[key] = Math.Max(0.0001f, tilePrototypes[key]); //no zeros
				total += tilePrototypes[key];
			}
			foreach (TilePrototype key in tilePrototypes.Keys.ToList())
			{
				tilePrototypes[key] /= total;
			}
		}

		private void Setup() //in the future this should maybe be done once and stored, not at runtime. or at least shared between buildings of the same type
		{
			//Generate rotated versions of all tile prototypes
			tileSet = new List<Tile>();
			foreach (var (proto, probability) in tilePrototypes)
			{
				for (int i = 0; i < 4; i++)
				{
					tileSet.Add(new Tile(i, proto, probability/4)); //TODO don't generate 4 and divide by 4 for all of them
				}
			}

			//See which tiles have matching sockets, add to neighbor_list
			for (int x = 0; x < tileSet.Count; x++)
			{
				for (int y = 0; y < tileSet.Count; y++)
				{
					if (y >= x) //don't double up
					{
						tileSet[y].ConsiderNeighboring(tileSet[x]);
					}
				}
			}

			//Create the magic tile and generate its neighbor rules. same for air and ground tiles
			magicTile = SetupSpecialTile(magicTilePrototype, new Tile[0]);
			airTile = SetupSpecialTile(airTilePrototype, new Tile[] { magicTile });
			//groundTile = SetupSpecialTile(groundTilePrototype, new Tile[] { magicTile, airTile});
			if (useFirstCollapseTile)
				firstCollapseTile = SetupSpecialTile(firstCollapseTilePrototype, new Tile[] { magicTile, airTile });
		}
		private Tile SetupSpecialTile(TilePrototype proto, Tile[] otherSpecials)
		{
			Tile specialTile = (new Tile(0, proto, 10)); //TODO probability?
			foreach (Tile t in tileSet.Union(otherSpecials))
			{
				t.ConsiderNeighboring(specialTile);
			}
			specialTile.ConsiderNeighboring(specialTile);
			return specialTile;
		}

		private void Cleanup()
		{
			//Removes some things that aren't needed anymore after generation.
			cells = null;
			tileSet = null;
		}

		private void InitCells()
		{
			//Create cells at every grid location.
			//dimensions = dimensions + new Vector3Int(2, 2, 2); //make dimensions bigger to accomidate boundary "cells"
			dimensions = dimensions + new Vector3Int(2, 1, 2); //make dimensions bigger to accomidate boundary "cells"
			cells = new Cell[dimensions.x, dimensions.y, dimensions.z];

			for (int x = 0; x < dimensions.x; x++)
			{
				for (int y = 0; y < dimensions.y; y++)
				{
					for (int z = 0; z < dimensions.z; z++)
					{
						Cell newCell = new Cell();
						cells[x, y, z] = newCell;
						newCell.InitCell(false, tileSet);

					}
				}
			}
		}
		private void CreateBoundaries()
		{
			//Create boundaries, so the outside is air and the bottom is ground. these don't actually get instantiated
			//This could be a bit faster without the whole loop but its fine
			for (int x = 0; x < dimensions.x; x++)
			{
				for (int y = 0; y < dimensions.y; y++)
				{
					for (int z = 0; z < dimensions.z; z++)
					{
						//on the top or sides, not a real cell and used for boundary constraint
						if (x == 0 || z == 0 || x == dimensions.x - 1 || y == dimensions.y - 1 || z == dimensions.z - 1)
						{
							cells[x, y, z].collapsed = true;
							cells[x, y, z].possibleTiles = new() { airTile };
							PropagateConstraints(new Vector3Int(x, y, z));

							////TEMP DEBUG
							//TilePrototype instantiated = Instantiate(airTile.prototype, this.transform); //instantiated tiles are children of this building
							//instantiated.transform.localPosition = new Vector3(x * tileSize.x, y * tileSize.y, z * tileSize.z); //TODO -1,-1,-1?
							//instantiated.transform.localRotation = airTile.getRotation();

						}
						//on the bottom, also not a real cell and used for boundary constraint
						else if (y == 0 && groundUsesAirBoundary)
						{
							cells[x, y, z].collapsed = true;
							cells[x, y, z].possibleTiles = new() { airTile };
							PropagateConstraints(new Vector3Int(x, y, z));
						}
					}
				}
			}
		}

		private float CalculateEntropy(Cell c)
		{
			//Calculates the entropy of a cell, which is like the amount of possibilites it has after considering tile probability
			//entropy is based on the probability of all of the cells possible tiles https://en.wikipedia.org/wiki/Entropy_(information_theory)
			float entropy = 0;
			foreach (Tile t in c.possibleTiles)
			{
				entropy -= t.plogp;
			}
			return entropy;
		}

		private List<Vector3Int> FindCollapseCandidates() //TODO this could be a lot faster
		{
			//Return a list of the lowest entropy tiles. If everything is collapsed, return null.
			if (firstCollapse && firstCollapseInBottomMiddle)
			{
				int yIndex = 0;
				if (groundUsesAirBoundary)
					yIndex = 1;
				Vector3Int cords = new(dimensions.x/2, yIndex, dimensions.z/2);
				return new List<Vector3Int>{ cords };
			}

			float currentEntropy = int.MaxValue;
			List<Vector3Int> currentCords = null;

			for (int x = 0; x < dimensions.x; x++)
			{
				for (int y = 0; y < dimensions.y; y++)
				{
					for (int z = 0; z < dimensions.z; z++)
					{
						Cell c = cells[x, y, z];

						if (c.collapsed == true) continue; //skip collapsed cells
						else if (c.possibleTiles.Count == 0) //avoid impossible collapses by adding the magic tile
						{
							//Debug.Log("possible tiles is zero, but not collapsed. adding magic tile.");
							c.possibleTiles.Add(magicTile);
						}

						float entropy = CalculateEntropy(c);

						if (entropy < currentEntropy) //new lowest entropy found
						{
							currentEntropy = entropy;
							currentCords = new List<Vector3Int> { new Vector3Int(x, y, z) };
						}
						else if (entropy == currentEntropy)
						{
							currentCords.Add(new Vector3Int(x, y, z));
						}
					}
				}
			}

			return currentCords;
		}
		private Vector3 getInsideDimensions()
		{
			//Dimensions for just the building, minus any border edges
			if (useBoundaries)
				return dimensions - new Vector3(2, 0, 2);
			else return dimensions;
		}
		private Tile PickTileForCollapse(List<Tile> tiles)
		{
			if (firstCollapse) //limit first collapse options
			{
				firstCollapse = false;
				if (useFirstCollapseTile)
				{
					return firstCollapseTile;
				}
				for (int i = tiles.Count - 1; i >= 0; i--)
				{
					if (tiles[i].prototype.badFirstTile)
					{
						tiles.RemoveAt(i);
					}
				}
			}

			float total = 0f; //since the p's won't actually add to one
			for (int i = 0; i < tiles.Count; i++)
			{
				total += tiles[i].p;
			}

			float roll = UnityEngine.Random.Range(0f, total);
			for (int i = 0; i < tiles.Count; i++)
			{
				if (roll <= tiles[i].p)
					return tiles[i];
				roll -= tiles[i].p;
			}
			return tiles[tiles.Count - 1];
		}
		private Vector3Int CollapseCell(List<Vector3Int> candidates)
		{
			//Collapses a random candiate cell to to a single tile and instantiates that tile.
			Vector3Int cords = candidates[UnityEngine.Random.Range(0, candidates.Count)];

			Cell collapsingCell = cells[cords.x, cords.y, cords.z];
			collapsingCell.collapsed = true;

			Tile collapsedTile = PickTileForCollapse(collapsingCell.possibleTiles);
			collapsingCell.possibleTiles = new List<Tile> { collapsedTile };

			if (collapsedTile.prototype.name == "Empty")
				return cords; //don't instantiate empty objects

			TilePrototype instantiated = Instantiate(collapsedTile.prototype, this.transform); //instantiated tiles are children of this building
			instantiated.gameObject.layer = this.gameObject.layer;

			//instantiate the tile in the correct spot
			Vector3 boundaryOffset;
			if (useBoundaries)
			{
				boundaryOffset = new Vector3(1, 0, 1);
				if (groundUsesAirBoundary)
					boundaryOffset = new Vector3(1, 1, 1);
			}
			else
				boundaryOffset = Vector3.zero;

			Vector3 insideDims = getInsideDimensions();
			Vector3 center = new Vector3((insideDims.x - 1) / 2f, 0, (insideDims.z - 1) / 2f);

			instantiated.transform.localPosition = Vector3.Scale(cords - boundaryOffset - center, tileSize);
			instantiated.transform.localRotation = collapsedTile.getRotation();

			return cords;
		}

		private void PropagateConstraints(Vector3Int firstCords)
		{
			//Starting with the neighbors of "firstCords", remove invalid possible tiles from cells.

			Queue<Vector3Int> cordsToProcess = new Queue<Vector3Int>();
			cordsToProcess.Enqueue(firstCords);

			while (cordsToProcess.Count > 0)
			{
				Vector3Int cords = cordsToProcess.Dequeue();

				List<Vector3Int> changedCords = UpdateNeighbors(cords);
				foreach (Vector3Int n in changedCords)
				{
					if (!cordsToProcess.Contains(n)) cordsToProcess.Enqueue(n);
				}
			}
		}
		private List<Vector3Int> UpdateNeighbors(Vector3Int cords)
		{
			// For every cell surrounding "cords":
			//		Check the cell in each direction. remove any elements of its possibleTiles that are no longer viable.
			//    For every cell that got updated, return its neighbors so they can also get checked

			List<Tile> possibleAtCords = cells[cords.x, cords.y, cords.z].possibleTiles;
			if (possibleAtCords.Count == 0) return new List<Vector3Int>(); // don't update any neighbors because theres a magic tile

			Vector3Int[] neighborDirs = { new Vector3Int(1, 0, 0), new Vector3Int(-1, 0, 0),
												new Vector3Int(0, 1, 0), new Vector3Int(0, -1, 0),
												new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1)};
			HashSet<Tile>[] validNeighborsOrdered = new HashSet<Tile>[6] { new(), new(), new(), new(), new(), new() }; //TODO improve syntax...
			foreach (Tile t in possibleAtCords)
			{
				validNeighborsOrdered[0].UnionWith(t.neighbors[Directions.X_POS]);
				validNeighborsOrdered[1].UnionWith(t.neighbors[Directions.X_NEG]);
				validNeighborsOrdered[2].UnionWith(t.neighbors[Directions.Y_POS]);
				validNeighborsOrdered[3].UnionWith(t.neighbors[Directions.Y_NEG]);
				validNeighborsOrdered[4].UnionWith(t.neighbors[Directions.Z_POS]);
				validNeighborsOrdered[5].UnionWith(t.neighbors[Directions.Z_NEG]);
			}

			List<Vector3Int> impactedCords = new List<Vector3Int>();
			for (int i = 0; i < neighborDirs.Length; i++)
			{
				Vector3Int nCords = neighborDirs[i] + cords;
				if (!InBounds(nCords)) continue;

				Cell neighbor = cells[nCords.x, nCords.y, nCords.z];
				if (neighbor.collapsed) continue;

				bool listChanged = EnsureValidity(neighbor.possibleTiles, validNeighborsOrdered[i]);
				if (listChanged) impactedCords.Add(nCords);
			}
			return impactedCords;
		}

		private bool InBounds(Vector3Int cords)
		{
			return (cords.x < dimensions.x & cords.y < dimensions.y & cords.z < dimensions.z
					& cords.x > -1 & cords.y > -1 & cords.z > -1);
		}

		private bool EnsureValidity(List<Tile> optionList, HashSet<Tile> validOptions)
		{
			// If a tile can't be next to another tile, remove it from the list of possible tiles
			bool listEdited = false;

			for (int x = optionList.Count - 1; x >= 0; x--)
			{
				var element = optionList[x];

				if (!validOptions.Contains(element))
				{
					optionList.RemoveAt(x);
					listEdited = true;
				}
			}

			return listEdited;
		}

	}
}