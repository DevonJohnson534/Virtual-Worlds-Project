using System;
using UnityEngine;

namespace BuildingGen
{
	public class TilePrototype : MonoBehaviour
	{
		[Header("Edge order: " +
			"\n0 = X_NEG" +
			"\n1 = Y_NEG" +
			"\n2 = Z_NEG" +
			"\n3 = X_POS" +
			"\n4 = Y_POS" +
			"\n5 = Z_POS")]
		public EdgeInfo[] edges = new EdgeInfo[6];
		public bool badFirstTile = false;
		public NeighborsArray[] badNeighbors = new NeighborsArray[6];
	}

	[Serializable]
	public class NeighborsArray //this class is just to serialize in the inspector
	{
		public TilePrototype[] protos;
	}
}