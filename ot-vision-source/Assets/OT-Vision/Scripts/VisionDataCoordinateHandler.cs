using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using System;

/// <summary>
/// Vision data coordinate handler.
/// </summary>
/// <description>
/// Implements a custom coordinate array to map the interpolated XY point-cloud points and edge pixels
/// </description>
public class VisionDataCoordinateHandler 
{
	/// <summary>
	/// The double array <param name="depth_map_points">> contains a set of interpolated XY pixel coordinates
	/// as index, and original point-cloud index as value.
	/// </summary>
	/// <description> depth_map_points[x,y] = point-cloud unity index </description>
	private static int[,] depth_map_points; 
	private static int depth_map_count;

	private static int matching_count;
	
	private static Vector3[] edge_3d_points; 
	private static int edge_3d_count;
	
	#region SETTERS
	public static void SetupDepthMapList (int x, int y) 
	{
		depth_map_count = 0;
		depth_map_points = new int[x, y];
	}
	
	public static void Setup3dEdgeList (int size) 
	{
		edge_3d_count = 0;
		edge_3d_points = new Vector3[size];
	}
	#endregion
	
	#region DEPTH-MAP
	/// <summary>
	/// Adds the interpolated XY point, and unity point-cloud index to an array 
	/// </summary>
	/// <param name="depth_x">Interpolated x.</param>
	/// <param name="depth_y">Interpolated y.</param>
	/// <param name="unity_point">Point-cloud unity index.</param>
	public static void AddDepthMapPoint (int depth_x, int depth_y, int unity_point)
	{
		depth_map_count ++;
		depth_map_points[depth_x,depth_y] = unity_point;
	}
	#endregion
	
	#region EDGE-DATA
	/// <summary>
	/// Returns the point-cloud index where an interpolated edge has been found.
	/// </summary>
	/// <returns>Integer index of unity-derrived point-cloud</returns>
	/// <param name="x">The x edge coordinate.</param>
	/// <param name="y">The y edge coordinate.</param>
	/// <remarks>
	/// This method is executed when <code>OTVisionEnums.EdgeDetectionType.SYNCHRONOUS</code> is set
	/// </remarks>
	public static int Find3dEdgePoint (int x, int y)
	{
		if(depth_map_points[x,y] != null)
		{
			matching_count++;
			return depth_map_points[x,y];
		}
	}
	
	public static void Add3dEdgePoint(Vector3 input, int index)
	{
		edge_3d_count++;
		edge_3d_points[index] = input;
	}
	#endregion
	
	#region GETTERS
	public static Vector3[] Get3dEdgeList()
	{
		return edge_3d_points;
	}
	
	public static int GetDepthMapCount()
	{
		return matching_count;
	}
	
	public static int Get3dEdgeCount()
	{
		return edge_3d_count;
	}
	#endregion
	
	#region CLEAR-LISTS
	public static void Clear3dEdgeList ()
	{
		edge_3d_count = 0;
		edge_3d_points = null;
	}
	#endregion
}
