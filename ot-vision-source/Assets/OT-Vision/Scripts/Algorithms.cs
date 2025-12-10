using Tango;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Algorithms : MonoBehaviour
{
	
	private Vector3[] m_unity_pointcloud;
	private const int MAX_POINTS = 30000;
	private float m_overall_unity_Z;

	public int rgbdCount;
	
	private Texture2D m_depthmap_texture;
	private Texture2D m_edge_texture;
	
	private GameObject m_AR_marker;
	private GameObject m_AR_edge;
	
	// Matrices to transform pointcloud to unity world coordinates.
	// To incorporate colour camera intrinsics:
	// Matrix4x4 unityWorldTDepthCamera =
	// cv_unityWorldTStartService * startServiceTDevice * Matrix4x4.Inverse(cv_imuTDevice) * cv_imuTDepthCamera;
	private DMatrix4x4 m_imuTDevice;
	private DMatrix4x4 m_imuTDepthCamera;
	
	// Convenience matrix for Matrix4x4.Inverse(cv_imuTDevice) * cv_imuTDepthCamera
	private DMatrix4x4 m_deviceTDepthCamera;
	private Matrix4x4 m_mostRecentUnityWorldTDepthCamera;
	private DVector4 m_currentOrientation;
	private TangoApplication ta2;
	private TangoDeltaPoseController tdpc2;
	private bool m_waitForPose;
	
	private AffineTransformationHelper transformation_helper;
	private CoordinateHandler coordinate_handler;
	private CoordinateHandler.DepthMapCoordinates depthmap_coordinate_handler;
	private CoordinateHandler.EdgeCoordinates edge_coordinate_handler;
	
	public Algorithms (TangoApplication ta, TangoDeltaPoseController tdpc)
	{
		Debug.Log ("Initiated: " + this.ToString ());
		transformation_helper = new AffineTransformationHelper (ta, tdpc);
		this.ta2 = ta;
		this.tdpc2 = tdpc;
		m_AR_marker = Resources.Load <GameObject> ("Sphere");
		m_AR_edge = Resources.Load <GameObject> ("Edge");
	}
	
	/// <summary>
	/// A Nearest Neighbour Fixed Radius Linear Search Algorithm to find the closes 3D edge for a given point.
	/// </summary>
	/// <param name="points">Points.</param>
	/// <param name="point_cloud_transform">Point_cloud_transform.</param>
	public Dictionary<Vector2,Vector3> EdgeConvolution3D (Vector2 touch_vector, int search_range, 
	                                                      TangoPointCloudData points, Transform point_cloud_transform,
	                                                      byte[] image, Camera cam)
	{
		_calculateDepthMap (transformation_helper.GetCameraIntrinsics ().width, 
		                    transformation_helper.GetCameraIntrinsics ().height, 
		                    transformation_helper.GetCameraIntrinsics ().fx, 
		                    transformation_helper.GetCameraIntrinsics ().fy, 
		                    transformation_helper.GetCameraIntrinsics ().cx, 
		                    transformation_helper.GetCameraIntrinsics ().cy, 
		                    points.m_points, points.m_numPoints, points.m_timestamp, point_cloud_transform,
		                    OTVisionHelper.Mode.POINT2POINT);
		
		edge_coordinate_handler = new CoordinateHandler.EdgeCoordinates (points.m_numPoints);
		_calculateEdges (image, 
		                 transformation_helper.GetCameraIntrinsics ().width, 
		                 transformation_helper.GetCameraIntrinsics ().height,
		                 (int)touch_vector.x, (int)touch_vector.y,
		                 (int)OTVisionHelper.EdgeType.MEDIUM, search_range,
		                 OTVisionHelper.Mode.POINT2POINT);
		
		//OTVisionHelper.print("dddd " + edge_coordinate_handler.GetEdgeCount());
		
		return edge_coordinate_handler.GetLocalEdgeList ();
	}

	public Vector3[] getPointCloud (TangoPointCloudData points, Transform point_cloud_transform)
	{
		_calculateDepthMap (transformation_helper.GetCameraIntrinsics ().width, 
		                    transformation_helper.GetCameraIntrinsics ().height, 
		                    transformation_helper.GetCameraIntrinsics ().fx, 
		                    transformation_helper.GetCameraIntrinsics ().fy, 
		                    transformation_helper.GetCameraIntrinsics ().cx, 
		                    transformation_helper.GetCameraIntrinsics ().cy, 
		                    points.m_points, points.m_numPoints, points.m_timestamp, point_cloud_transform,
		                    OTVisionHelper.Mode.POINT2POINT);

		return m_unity_pointcloud;

	}

	public void calculateASyncPointCloud (TangoPointCloudData points, Transform point_cloud_transform, out float unity_z_overall)
	{
		_calculateDepthMap (transformation_helper.GetCameraIntrinsics ().width, 
		                    transformation_helper.GetCameraIntrinsics ().height, 
		                    transformation_helper.GetCameraIntrinsics ().fx, 
		                    transformation_helper.GetCameraIntrinsics ().fy, 
		                    transformation_helper.GetCameraIntrinsics ().cx, 
		                    transformation_helper.GetCameraIntrinsics ().cy, 
		                    points.m_points, points.m_numPoints, points.m_timestamp, point_cloud_transform,
		                    OTVisionHelper.Mode.SYNCHRONOUS);

		unity_z_overall = m_overall_unity_Z;
	}


	
	#region DEPTH-MAP
	/// <summary>
	/// Calculates the depthmap as a 2D texture
	/// </summary>
	/// <returns>The depth map texture.</returns>
	/// <param name="points">Points.</param>
	/// <param name="point_cloud_transform">Point_cloud_transform.</param>
	public void CalculateDepthMapTexture (TangoPointCloudData points, Transform point_cloud_transform,
	                                      out Texture2D depthmap_texture, out Vector3[] unity_PointCloud)
	{
		m_depthmap_texture = new Texture2D (transformation_helper.GetCameraIntrinsics ().width,
		                                    transformation_helper.GetCameraIntrinsics ().height);
		
		_calculateDepthMap (transformation_helper.GetCameraIntrinsics ().width, 
		                    transformation_helper.GetCameraIntrinsics ().height, 
		                    transformation_helper.GetCameraIntrinsics ().fx, 
		                    transformation_helper.GetCameraIntrinsics ().fy, 
		                    transformation_helper.GetCameraIntrinsics ().cx, 
		                    transformation_helper.GetCameraIntrinsics ().cy, 
		                    points.m_points, points.m_numPoints, points.m_timestamp, point_cloud_transform,
		                    OTVisionHelper.Mode.DATACAPTURE);

		unity_PointCloud = m_unity_pointcloud;
		depthmap_texture = m_depthmap_texture;
	}
	
	private void _calculateDepthMap (int width, int height, 
	                                 double fx, double fy, double cx, double cy, 
	                                 float[] points, int num_points, double time_stamp, Transform point_cloud_transform,
	                                 OTVisionHelper.Mode mode)
	{
		if (num_points > 0) {
			m_unity_pointcloud = new Vector3[MAX_POINTS];
			m_overall_unity_Z = 0;

			rgbdCount = 0;
			
			depthmap_coordinate_handler = new CoordinateHandler.DepthMapCoordinates (width, height);
			transformation_helper.CalculatePointCloudTransform (point_cloud_transform, time_stamp);
			
			for (int i = 0; i < num_points; ++i) {
				//XYZ as homogenous coordinates not in unity world-space, +3 = confidence value w
				float X = points [i * 4];
				float Y = points [i * 4 + 1];
				float Z = points [i * 4 + 2]; // Depth is in metres!
				
				//Convert points array to Unity world space.
				Vector3 point = new Vector3 (X, Y, Z);
				m_unity_pointcloud [i] = transformation_helper.CalculateTRSForPoint (point);
				m_overall_unity_Z += point.z;
				
				// Interpolate X and Y to pixel-space
				int pixel_x = (int)(fx * (X / Z) + cx);
				int pixel_y = (int)(fy * (Y / Z) + cy);
				
				if (pixel_x < 0 || pixel_x > width || pixel_y < 0 || pixel_y > height) {
					continue;
				}
				
				/*
				 * 'pixel_depth_z'  is the GL_LUMINANCE value used for displaying the depth image in greyscale.
				 * We query for the depth value in mm from grayscale image buffer Z by getting a 'pixel_value' at (X,Y)
				 * and calculating pixel_value in cm * (USHRT_MAX/ Approx MaxDepthDistance). 
				 * 
				 * UCHAR_MAX = 255 (2^8-1) or greater.
				 * 1000 = mm to cm, 4500 = Max Depth Distance (i.e 4.5m)
				 * 
				 * C++ Limits: https://stopbyte.com/t/whats-the-equivalent-of-c-uint8-t-type-in-c/355/2
				 * https://en.cppreference.com/w/c/types/limits
				 */
				float pixel_depth_z = 255 - ((Z * 1000) * 255 / 4500);
				
				//Flip in y-axis = height-y-1, flip in x-axis width-x-1
				int flipped_y = height - pixel_y - 1;
				//VisionDataCoordinateHandler.AddDepthMapPoint(pixel_x, flipped_y, i);
				depthmap_coordinate_handler.AddDepthMapPoint (pixel_x, flipped_y, i);
				rgbdCount++;
				
				if (mode.Equals (OTVisionHelper.Mode.DATACAPTURE)) {
					m_depthmap_texture.SetPixel (pixel_x, flipped_y, new Color (pixel_depth_z, pixel_depth_z, pixel_depth_z));
				}
			}

			m_overall_unity_Z = m_overall_unity_Z / num_points;
			
		}
	}
	#endregion
	
	#region EDGE-DETECTION
	/// <summary>
	/// Calculates the edges as a 2D texture.
	/// </summary>
	/// <returns>The edge texture.</returns>
	/// <param name="input_image">Input_image.</param>
	/// <param name="touch_pos">Touch_pos.</param>
	/// <param name="search_range">Search_range.</param>
	/// <param name="cam">Cam.</param>
	public void CalculatedEdgeTexture (byte[] input_image, out Texture2D edge_texture)
	{
		int width = transformation_helper.GetCameraIntrinsics ().width;
		int height = transformation_helper.GetCameraIntrinsics ().height;
		
		m_edge_texture = new Texture2D (width, height);

		_dirtyCalculateEdges (width, height, input_image,
		                      0, width,
		                      0, height,
		                      (int)OTVisionHelper.SearchTreshold.FULL, 
		                      OTVisionHelper.Mode.DATACAPTURE,
		                      (int)OTVisionHelper.EdgeType.MEDIUM);
		edge_texture = m_edge_texture;
	}

	public void CalculatedEdgeDirty (byte[] input_image, int edge_treshold)
	{
		int width = transformation_helper.GetCameraIntrinsics ().width;
		int height = transformation_helper.GetCameraIntrinsics ().height;

		_dirtyCalculateEdges (width, height, input_image,
		                      (width / 2), (width / 2),
		                      (height / 2), (height / 2),
		                      (int)OTVisionHelper.SearchTreshold.MEDIUM, 
		                      OTVisionHelper.Mode.SYNCHRONOUS,
		                      edge_treshold);
	}
	
	private void _calculateEdges (byte[] image, int width, int height, 
	                              int x_pixel, int y_pixel,
	                              int edge_treshold, int search_range, 
	                              OTVisionHelper.Mode mode)
	{
		GarbageCollectionHandler gc_handler = new GarbageCollectionHandler (image, width, height);
		
		//Loop in accordance with the search range
		for (int j = y_pixel - search_range; j < (y_pixel + search_range) - 1; j++) {
			for (int i = x_pixel - search_range; i < (x_pixel + search_range) - 1; i++) {
			
				try {
					// Get pixel coordinate of the input image.
					int yv12_pixel_value = (j * width) + i;
					
					/* Format 		| Sobel X filter:   | Sobel Y filter:
					* p00, p01, p02	| -1, 0, 1,			| 1, 2, 1,
					* p10, p11, p12	| -2, 0, 2,			| 0, 0, 0,
					* p20, p21, p22	| -1, 0, 1			| -1, -2, -1 
					*/
					
					// Get pixels around the centre 3x3
					int p00 = gc_handler.managed_buffer [yv12_pixel_value - width - 1];
					int p01 = gc_handler.managed_buffer [yv12_pixel_value - width];
					int p02 = gc_handler.managed_buffer [yv12_pixel_value - width + 1];
					int p10 = gc_handler.managed_buffer [yv12_pixel_value - 1];
					int p12 = gc_handler.managed_buffer [yv12_pixel_value + 1];
					int p20 = gc_handler.managed_buffer [yv12_pixel_value + width - 1];
					int p21 = gc_handler.managed_buffer [yv12_pixel_value + width];
					int p22 = gc_handler.managed_buffer [yv12_pixel_value + width + 1];
					
					//Pixel Luminance Convolution
					int dx = -p00 - (2 * p10) - p20 + p02 + (2 * p12) + p22;
					int dy = p00 + (2 * p01) + p02 - p20 - (2 * p21) - p22;
					
					//Match engine handedness
					int x = i, flipped_y = height - j;
					
					//magnitude of absolute directional values
					//1141 is the approximate max sobel response
					//<code> (dx * dx) + (dy * dy) / 1141 </code>
					int abs_magnitude = (dx * dx) + (dy * dy);
					
					_save (abs_magnitude, edge_treshold, x, flipped_y, mode);
					
				} catch (IndexOutOfRangeException e) {
					continue; //<-- Some pixels can be missmatched
				}
			}
		}
		gc_handler.free_buffer ();
	}
	

	private void _dirtyCalculateEdges (int width, int height, byte[] image,
	                                   int x_pixel_start, int x_pixel_end,
	                                   int y_pixel_start, int y_pixel_end,
	                                   int search_treshold, 
	                                   OTVisionHelper.Mode mode,
	                                   int edge_treshold)
	{
		GarbageCollectionHandler gc_handler = new GarbageCollectionHandler (image, width, height);
		
		//Loop in accordance with the search range
		for (int j = y_pixel_start - search_treshold; j < (y_pixel_end + search_treshold) - 1; j++) {
			for (int i = x_pixel_start - search_treshold; i < (x_pixel_end + search_treshold) - 1; i++) {
				
				try {
					// Get pixel coordinate of the input image.
					int yv12_pixel_value = (j * width) + i;
					
					/* Format 		| Sobel X filter:   | Sobel Y filter:
					* p00, p01, p02	| -1, 0, 1,			| 1, 2, 1,
					* p10, p11, p12	| -2, 0, 2,			| 0, 0, 0,
					* p20, p21, p22	| -1, 0, 1			| -1, -2, -1 
					*/
					
					// Get pixels around the centre 3x3
					int p00 = gc_handler.managed_buffer [yv12_pixel_value - width - 1];
					int p01 = gc_handler.managed_buffer [yv12_pixel_value - width];
					int p02 = gc_handler.managed_buffer [yv12_pixel_value - width + 1];
					int p10 = gc_handler.managed_buffer [yv12_pixel_value - 1];
					int p12 = gc_handler.managed_buffer [yv12_pixel_value + 1];
					int p20 = gc_handler.managed_buffer [yv12_pixel_value + width - 1];
					int p21 = gc_handler.managed_buffer [yv12_pixel_value + width];
					int p22 = gc_handler.managed_buffer [yv12_pixel_value + width + 1];
					
					//Pixel Luminance Convolution
					int dx = -p00 - (2 * p10) - p20 + p02 + (2 * p12) + p22;
					int dy = p00 + (2 * p01) + p02 - p20 - (2 * p21) - p22;
					
					//Match engine handedness
					int x = i, flipped_y = height - j;
					
					//magnitude of absolute directional values
					//1141 is the approximate max sobel response
					//<code> (dx * dx) + (dy * dy) / 1141 </code>
					int abs_magnitude = (dx * dx) + (dy * dy);
					
					_save (abs_magnitude, edge_treshold, x, flipped_y, mode);
					
				} catch (IndexOutOfRangeException e) {
					continue; //<-- Some pixels can be missmatched
				}
			}
		}
		gc_handler.free_buffer ();
	}
	
	/// <summary>
	/// Save the specified magnitude response and pixel coordinates based on the capture mode
	/// </summary>
	/// <param name="magnitude">Magnitude.</param>
	/// <param name="edge_treshold">Edge_treshold.</param>
	/// <param name="x">The x coordinate.</param>
	/// <param name="y">The y coordinate.</param>
	/// <param name="mode">Mode.</param>
	private void _save (int magnitude, int edge_treshold, int x, int y, OTVisionHelper.Mode mode)
	{
		if (magnitude > edge_treshold) {
			int point_index = depthmap_coordinate_handler.FindDepthMapPoint (x, y);
			
			//OTVisionHelper.print (x + ";" + y + "-" + m_unity_pointcloud [point_index].x + "-" + m_unity_pointcloud [point_index].y);
			
			switch (mode) {
			case OTVisionHelper.Mode.DATACAPTURE:
				_applyTextureEdgePixel (x, y, point_index);
				break;
			case OTVisionHelper.Mode.SYNCHRONOUS:
				_applyConnectedOnScreenAREdges (point_index);
				break;
			case OTVisionHelper.Mode.POINT2POINT:
				_applyLocalOnScreenAREdges (point_index, new Vector2 (x, y));
				break;
			}
		} else {
			_applyTextureNonEdgePixel (x, y, mode);
		}
	}
	
	#region AR-UX Functions
	private void _applyTextureEdgePixel (int x, int y, int index)
	{
		m_edge_texture.SetPixel (x, y, new Color (255, 255, 255)); //white sobel edges
		
		if (index != 0) {
			m_edge_texture.SetPixel (x, y, new Color (255, 0, 0)); //red 3D edges
		}
	}
	
	//Set non-edges in DATACAPTURE Mode only.
	private void _applyTextureNonEdgePixel (int x, int y, OTVisionHelper.Mode mode)
	{
		if (mode.Equals (OTVisionHelper.Mode.DATACAPTURE)) {
			m_edge_texture.SetPixel (x, y, new Color (0, 0, 0));
		}
	}
	
	private void _applyConnectedOnScreenAREdges (int point_index)
	{
		if (point_index != 0) {
			VisionDataCoordinateHandler.Add3dEdgePoint (m_unity_pointcloud [point_index], point_index);
			
			GameObject g = Instantiate (m_AR_edge, m_unity_pointcloud [point_index], Quaternion.identity) as GameObject;
			float scalingDistance = Vector3.Distance (Camera.main.transform.position, m_unity_pointcloud [point_index]);
			
			scalingDistance /= 100.0f;
			g.transform.localScale = new Vector3 (scalingDistance, scalingDistance, scalingDistance);
			g.tag = OTVisionHelper.EdgeLabelType.EDGE.GetInfo ();
		}
	}
	
	//TODO: Prevent the same point from being instantiated to decrease computation.
	private void _applyLocalOnScreenAREdges (int index, Vector2 pixel)
	{
		//edge_coordinate_handler.Add3DEdge(index, m_unity_pointcloud[index]);
		if (index != 0) {
			edge_coordinate_handler.Add3DEdge (index, m_unity_pointcloud [index], pixel);
			//_InstantiateARComponent (m_unity_pointcloud [index]);
		}
	}
	
	private void _InstantiateARComponent (Vector3 position)
	{
		GameObject g = UnityEngine.Object.Instantiate (m_AR_edge, position, Quaternion.identity) as GameObject;
		float scalingDistance = Vector3.Distance (Camera.main.transform.position, position);
		
		scalingDistance /= 100.0f;
		g.transform.localScale = new Vector3 (scalingDistance, scalingDistance, scalingDistance);
		g.tag = OTVisionHelper.EdgeLabelType.EDGE.GetInfo ();
	}
	#endregion
	#endregion
	
	#region RGB-DATA
	/// <summary>
	/// Calculates the RGB Image Texture Coordinates
	/// </summary>
	/// <param name="width">Width.</param>
	/// <param name="height">Height.</param>
	private void _calculateRGB (int width, int height, byte[] image, Texture2D m_rgbTexture)
	{
		m_rgbTexture = new Texture2D (width, height);
		
		int size = width * height;
		
		for (int j = 0; j < height; j++) {
			for (int i = 0; i < width; i++) {
				int x_index = i;
				if (i % 2 != 0) {
					x_index = i - 1;
				}
				
				// Get the YUV color for this pixel.
				int yValue = image [(j * width) + i];
				int uValue = image [size + ((j / 2) * width) + x_index + 1];
				int vValue = image [size + ((j / 2) * width) + x_index];
				
				// Convert the YUV value to RGB.
				float r = yValue + (1.370705f * (vValue - 128));
				float g = yValue - (0.689001f * (vValue - 128)) - (0.337633f * (uValue - 128));
				float b = yValue + (1.732446f * (uValue - 128));
				
				Color co = new Color ();
				co.b = b < 0 ? 0 : (b > 255 ? 1 : b / 255.0f);
				co.g = g < 0 ? 0 : (g > 255 ? 1 : g / 255.0f);
				co.r = r < 0 ? 0 : (r > 255 ? 1 : r / 255.0f);
				co.a = 1.0f;
				
				m_rgbTexture.SetPixel (i - 1, height - j - 1, co);
			}
		}
	}
	#endregion
}
