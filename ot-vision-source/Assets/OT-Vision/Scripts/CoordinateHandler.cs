using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using System;

/// <summary>
/// Coordinate handler.
/// </summary>
/// <description>
/// Implements a custom coordinate array to map the interpolated XY point-cloud points and edge pixels
/// </description>
public class CoordinateHandler
{
	/// <summary>
	/// Depthmap Coordinate Handler for a given pointcloud and camera image.
	/// </summary>
	/// <param name="depthmap">Local 3D edges that is a condensed list of 'edge_points_3d'</param>
	public class DepthMapCoordinates
	{
		private int depthmap_count;
		private int matching_pd_count;
		private int[,] depthmap;

		public DepthMapCoordinates (int x, int y)
		{
			this.depthmap_count = 0;
			this.matching_pd_count = 0;
			this.depthmap = new int[x, y];
		}

		public void AddDepthMapPoint (int x, int y, int index)
		{
			this.depthmap [x, y] = index;
			this.depthmap_count++;
		}

		public int FindDepthMapPoint (int x, int y)
		{
			if (depthmap [x, y] != null) {
				this.matching_pd_count++; //matching_pixel_depthmap_count
				return depthmap [x, y];
			}
		}
	}

	/// <summary>
	/// Edge Coordinates Handler for the 2D and 3D edges in a scene.
	/// </summary>
	/// <param name="edge_points_3d">Global 3D edges that match the given pointcloud array</param>
	/// <param name="c_edge_points_3d">Local 3D edges that is a condensed list of 'edge_points_3d'</param>
	public class EdgeCoordinates
	{
		private int edge_count_3d;
		private Vector3[] global_edge_points_3d;
		private Dictionary<Vector2,Vector3> local_edge_points_3d;

		public EdgeCoordinates (int size)
		{
			this.edge_count_3d = 0;
			this.global_edge_points_3d = new Vector3[size];
			this.local_edge_points_3d = new Dictionary<Vector2,Vector3> ();
		}

		public void Add3DEdge (int index, Vector3 point, Vector2 pixel)
		{
			this.edge_count_3d++;
			this.global_edge_points_3d [index] = point;
			this.local_edge_points_3d.Add (pixel, point);
		}

		public Vector3[] GetGlobalEdgeList ()
		{
			return this.global_edge_points_3d;
		}

		public Dictionary<Vector2,Vector3> GetLocalEdgeList ()
		{
			return this.local_edge_points_3d;
		}

		public int GetEdgeCount ()
		{
			return this.edge_count_3d;
		}
	}
}
