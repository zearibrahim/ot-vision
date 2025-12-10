using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.IO;
using System;
using Tango;
using CustomThreading;
using System.Linq;

/// <summary>
/// The Computer vision handler is based on <see cref="TangoPointCloud.cs"/> and
/// has built in additional edge-detection and interpolation depth-map functionality
/// </summary>
public class ComputerVisionHandler : MonoBehaviour, ITangoVideoOverlay, ITangoPointCloud
{
	#region VARIABLES - INIT
	private TangoApplication m_tangoApplication;
	private TangoDeltaPoseController m_tangoDeltaPoseController;
	
	private TangoPointCloudData m_rawPointCloud;
	
	private byte[] m_colourImage;
	private int width, height;
	
	private MeshFilter m_meshFilter;
	private MeshFilter m_edgeMeshFilter;
	private GameObject m_go_edge_pointcloud;
	
	private float m_overallUnityZ;
	
	public bool m_waitingForPointCloud;
	private bool m_waitingForImg;
	private bool m_waitForPose;
	public bool m_waitingForDepth;

	private OTVisionHelper.Mode m_detectionType;
	private int m_edgeMagnitude;
	
	private Texture2D m_depthMapTexture;
	private Texture2D m_edgeTexture;
	private Texture2D m_rgbTexture;
	private Texture2D m_ScreenTexture;
	
	// AR Components
	private GameObject m_measurement_marker;
	private RectTransform m_GUISearchTresholdIndicator;
	
	private DVector4 m_currentOrientation;
	
	private Algorithms algo;

	private GameObject m_AR_edge;
	
	public void Start ()
	{
		m_tangoApplication = FindObjectOfType<TangoApplication> ();
		m_tangoDeltaPoseController = FindObjectOfType<TangoDeltaPoseController> ();
		
		m_tangoApplication.Register (this);
		
		m_edgeMagnitude = (int)OTVisionHelper.EdgeType.SMALL;
		
		m_currentOrientation = new DVector4 ();
		
		m_edgeMeshFilter = GameObject.Find ("OT-Vision Edge Point Cloud").GetComponent<MeshFilter> ();
		m_meshFilter = GetComponent<MeshFilter> ();
		m_edgeMeshFilter.mesh.Clear ();
		m_meshFilter.mesh.Clear ();
		
		m_measurement_marker = Resources.Load < GameObject > ("Sphere");
		algo = new Algorithms (m_tangoApplication, m_tangoDeltaPoseController);

		m_AR_edge = Resources.Load <GameObject> ("Edge");
	}
	#endregion


	#region DEVICE-SENSOR-CALLBACK
	public void OnTangoPointCloudAvailable (TangoPointCloudData TPCD)
	{
		m_rawPointCloud = TPCD;
		m_waitingForPointCloud = false;

		if (m_detectionType.Equals (OTVisionHelper.Mode.SYNCHRONOUS)) {
			float unity_z_overall;
			algo.calculateASyncPointCloud (m_rawPointCloud, this.transform, out unity_z_overall);
			m_overallUnityZ = unity_z_overall;
		}

	}
	
	public void OnTangoImageAvailableEventHandler (TangoEnums.TangoCameraId cameraId, TangoUnityImageData TUID)
	{
		m_colourImage = TUID.data;
		width = (int)TUID.width;
		height = (int)TUID.height;
		m_waitingForImg = false;

		if (m_detectionType.Equals (OTVisionHelper.Mode.SYNCHRONOUS)) {
			if (m_colourImage.Length > 0 && m_rawPointCloud.m_numPoints > 0) {
				TangoPoseData pose_data;
				_getDevicePose (m_rawPointCloud.m_timestamp, out pose_data);


				if (!pose_data.orientation.Equals (m_currentOrientation)) {
			
					m_currentOrientation = pose_data.orientation;
					algo.CalculatedEdgeDirty (m_colourImage, m_edgeMagnitude);
				}
			}
		}

	}
	
	public void OnDestroy ()
	{
		m_tangoApplication.Unregister (this);
	}
	
	#endregion
	
	/// <summary>
	/// Finds the closest 3D edge point in accordance with the Algorithms defined in <see cref="Algorithms.cs"/>.
	/// </summary>
	/// <param name="cam">Cam.</param>
	/// <param name="pos">Position.</param>
	/// <param name="maxDist">Max dist.</param>
	public Vector3 NNFRLS (Camera cam, Vector2 pos, int maxDist)
	{
		Vector3 b_index = Vector3.zero;
		float b_sqr_distance = 0;
		Vector2 norm_pos = _normaliseTouchPosition (pos, cam, width, height);
		Dictionary<Vector2,Vector3> edges = algo.EdgeConvolution3D (norm_pos, maxDist, m_rawPointCloud, this.transform, m_colourImage, cam);


		
		//OTVisionHelper.print ("COUNT " + edges.Count ());
		// Loop through each value
		foreach (KeyValuePair<Vector2, Vector3> item in edges) {
			Vector2 pixel = item.Key;
			Vector3 pixel_edge_3d = item.Value;

			_InstantiateARComponent (pixel_edge_3d, m_AR_edge);
			
			float distance = Vector2.Distance (pixel, norm_pos);
			
			if (distance > maxDist * maxDist) {
				//OTVisionHelper.print ("STOPPED " + sqr_distance + " " + (maxDist * maxDist));
				continue;
			}
			
			if (b_index == Vector3.zero || distance < b_sqr_distance) {
				b_index = pixel_edge_3d;
				b_sqr_distance = distance;
			}


		}
		
		//Vibrate device
		if (b_index != Vector3.zero) {
			Handheld.Vibrate ();
			OTVisionHelper.print ("FOUND AN EDGE");
			Debug.Log (b_sqr_distance);
			_InstantiateARComponent (b_index, m_measurement_marker);
		}


		
		return b_index;
	}
	
	private void _InstantiateARComponent (Vector3 position, GameObject type)
	{
		GameObject g = UnityEngine.Object.Instantiate (type, position, Quaternion.identity) as GameObject;
		float scalingDistance = Vector3.Distance (Camera.main.transform.position, position);
		
		scalingDistance /= 100.0f;
		g.transform.localScale = new Vector3 (scalingDistance, scalingDistance, scalingDistance);
		g.tag = OTVisionHelper.EdgeLabelType.EDGE.GetInfo ();
	}
	
	/// <summary>
	/// Match the target engine handedness for a given touch vector.
	/// </summary>
	/// <returns>The touch position.</returns>
	/// <param name="pos">Position.</param>
	/// <param name="cam">Cam.</param>
	/// <param name="width">Width.</param>
	/// <param name="height">Height.</param>
	private Vector2 _normaliseTouchPosition (Vector2 pos, Camera cam, int width, int height)
	{
		int norm_x = Convert.ToInt32 (pos.x / cam.pixelWidth * width); //int norm_x = x * (width / cam.pixelWidth);
		int temp_y = Convert.ToInt32 (pos.y / cam.pixelHeight * height); //int norm_y = y * (height / cam.pixelHeight);
		int norm_y = height - temp_y; //flip pixel
		return new Vector2 (norm_x, norm_y);
	}
	
	/// @endcond
	/// <summary>
	/// Naivly finds the closest point from a point cloud to a position on screen.
	/// </summary>
	/// <returns>The index of the closest point, or -1 if not found.</returns>
	/// <param name="cam">The current camera.</param>
	/// <param name="pos">Position on screen (in pixels).</param>
	/// <param name="maxDist">The maximum pixel distance to allow.</param>
	public Vector3 FindClosestPoint (Camera cam, Vector2 pos, int maxDist)
	{
		int bestIndex = -1;
		float bestDistSqr = 0;

		Vector2 norm_pos = _normaliseTouchPosition (pos, cam, width, height);
		Vector3[] pointCloud = algo.getPointCloud (m_rawPointCloud, this.transform);


		for (int it = 0; it <pointCloud.Length; ++it) {

			if (pointCloud [it] == null || pointCloud [it].Equals (Vector3.zero)) {
				continue;
			}

			Vector3 screenPos3 = cam.WorldToScreenPoint (pointCloud [it]);
			Vector2 screenPos = new Vector2 (screenPos3.x, screenPos3.y);


			float distSqr = Vector2.SqrMagnitude (screenPos - pos);
			if (distSqr > maxDist * maxDist) {
				continue;
			}
			
			if (bestIndex == -1 || distSqr < bestDistSqr) {
				bestIndex = it;
				bestDistSqr = distSqr;
			}
		}
		
		return pointCloud [bestIndex];
	}

	
	/// <summary>
	/// Renders the main cam to texture.
	/// </summary>
	/// <param name="input">2DTexture.</param>
	/// <param name="width">Width.</param>
	/// <param name="height">Height.</param>
	private void _renderCamToTexture (Texture2D input, int width, int height)
	{
		Camera main = Camera.main;
		
		RenderTexture rt = new RenderTexture (width, height, 24);
		main.targetTexture = rt;
		
		main.Render ();
		
		RenderTexture.active = rt; 
		input.ReadPixels (new Rect (0, 0, width, height), 0, 0);
		
		main.targetTexture = null;
		RenderTexture.active = null;
		Destroy (rt);
	}
	
	#region TOUCH-DRIVEN-FUNCTIONS
	/// <summary>
	/// Captures a single-instace of the computer vision data.
	/// </summary>
	/// <returns>The computer vision data.</returns>
	/// <remarks>Consider usage of threads to execute</remarks>
	public void CaptureComputerVisionData ()
	{
	
		if (m_waitingForImg && m_waitingForPointCloud) {
			return; //Fix this must set back to false somewhere
		}

		
		//Export edge point cloud before it's overwritten due to Enable3DVisualisation();
		if (VisionDataCoordinateHandler.Get3dEdgeCount () == 0) {
			return;
		}
		

		//m_rgbTexture = new Texture2D (width, height);
		//m_ScreenTexture = new Texture2D (width, height);
		//m_depthMapTexture = new Texture2D (width, height);
		
		FileExporter.CreateFolderDirectory ("ABCD");

		Vector3[] unity_PointCloud;

		algo.CalculateDepthMapTexture (m_rawPointCloud, this.transform, out m_depthMapTexture, out unity_PointCloud);
		algo.CalculatedEdgeTexture (m_colourImage, out m_edgeTexture);
		
		FileExporter.MeshToFile (m_meshFilter, unity_PointCloud, m_rawPointCloud.m_numPoints, "3D Point-Cloud");
		FileExporter.MeshToFile (m_edgeMeshFilter, VisionDataCoordinateHandler.Get3dEdgeList (), 
		                         m_rawPointCloud.m_numPoints, "3D Edge Point-Cloud");



		/*
		_calculateEdges (width, height, 
		                0, width,
		                0, height,
		                m_edgeMagnitude,
		                (int)OTVisionHelper.SearchTresholdMatrixType.FULL, 
		                OTVisionHelper.VisionDetectionType.DATACAPTURE);
		_calculateRGB (width, height);
		_renderCamToTexture (m_ScreenTexture, width, height);
		*/

		//FileExporter.TextureToFile (m_ScreenTexture, "GUI-Response");
		//FileExporter.TextureToFile (m_rgbTexture, "RGB-Response");
		FileExporter.TextureToFile (m_depthMapTexture, "Depth-Map-Response");
		FileExporter.TextureToFile (m_edgeTexture, "Edge-Response");
		
		OTVisionHelper.print ("Exported session data");

		VisionDataCoordinateHandler.Clear3dEdgeList ();
		m_meshFilter.mesh.Clear ();
		m_edgeMeshFilter.mesh.Clear ();
	}



	/// <summary>
	/// Enables the 3D on-screen visualisation of the computer-vision data,
	/// upon completion the data is exported
	/// </summary>
	/// <param name="state">If set to <c>true</c> state.</param>
	public void Enable3DVisualisation (bool state)
	{
		if (state) {
			VisionDataCoordinateHandler.Setup3dEdgeList (m_rawPointCloud.m_numPoints);
			
			m_detectionType = OTVisionHelper.Mode.SYNCHRONOUS;
		} else {
			m_detectionType = OTVisionHelper.Mode.NA;
		}
	}
	
	public void SetMagnitudeSize (int size)
	{
		m_edgeMagnitude = size;
	}
	
	public float[] GetStatistics ()
	{
		float[] result = 
		{
			m_rawPointCloud.m_numPoints, 
			width * height, 
			algo.rgbdCount,
		//VisionDataCoordinateHandler.GetDepthMapCount (), 
			VisionDataCoordinateHandler.Get3dEdgeCount (),
			m_overallUnityZ
		};
		
		return result;
	}
	#endregion


	private static bool _getDevicePose (double timestamp, out TangoPoseData poseData)
	{
		TangoCoordinateFramePair pair;
		poseData = new TangoPoseData ();
		
		pair.targetFrame = TangoEnums.TangoCoordinateFrameType.TANGO_COORDINATE_FRAME_DEVICE;
		pair.baseFrame = TangoEnums.TangoCoordinateFrameType.TANGO_COORDINATE_FRAME_START_OF_SERVICE;
		
		PoseProvider.GetPoseAtTime (poseData, timestamp, pair);
		if (poseData.status_code != TangoEnums.TangoPoseStatusType.TANGO_POSE_VALID) {
			return false;
		}
		return true;
	}
}