using UnityEngine;
using System.Collections;
using Tango;

public class AffineTransformationHelper
{
	private DMatrix4x4 m_imuTDevice;
	private DMatrix4x4 m_imuTDepthCamera;
	private DMatrix4x4 m_deviceTDepthCamera;
	private Matrix4x4 m_mostRecentUnityWorldTDepthCamera;
	private DVector4 m_currentOrientation;

	private TangoApplication m_tangoApplication;
	private TangoDeltaPoseController m_tangoDeltaPoseController;
	private TangoCameraIntrinsics intrinsics;

	private bool m_waitForIMU;

	public AffineTransformationHelper(TangoApplication ta, TangoDeltaPoseController tdpc)
	{
		Debug.Log("Initiated: " + this.ToString());
		m_tangoApplication = ta;
		m_tangoDeltaPoseController = tdpc;
	}
	
	public void CalculatePointCloudTransform(Transform point_cloud_transform, double pointcloud_timestamp)
	{
		_getDeviceIMU();

		//OTVisionHelper.print(m_deviceTDepthCamera.ToString());
		
		DMatrix4x4 globalTLocal;
		bool globalTLocalSuccess = this.m_tangoApplication.GetGlobalTLocal(out globalTLocal);
		if (!globalTLocalSuccess)
		{
			return;
		}
		
		DMatrix4x4 unityWorldTGlobal = DMatrix4x4.FromMatrix4x4(TangoSupport.UNITY_WORLD_T_START_SERVICE) * globalTLocal.Inverse;
		
		TangoPoseData poseData;
		
		// Query pose to transform point cloud to world coordinates, here we are using the timestamp that we get from depth.
		bool poseSuccess = _getDevicePose(pointcloud_timestamp, out poseData);
		if (!poseSuccess)
		{
			return;
		}
		
		DMatrix4x4 unityWorldTDevice = unityWorldTGlobal * DMatrix4x4.TR(poseData.translation, poseData.orientation);
		
		// The transformation matrix that represents the point cloud's pose. 
		// The point cloud, which is in the Depth camera's frame, is put in Unity world's 
		// coordinate system (wrt Unity world.
		// Then we are extracting the position and rotation from uwTuc matrix and applying it to 
		// the point cloud's transformation matrix.
		DMatrix4x4 unityWorldTDepthCamera = unityWorldTDevice * m_deviceTDepthCamera;
		point_cloud_transform.position = Vector3.zero;
		point_cloud_transform.rotation = Quaternion.identity;
		
		// Add offset to the point cloud depending on the offset from TangoDeltaPoseController.
		if (this.m_tangoDeltaPoseController != null)
		{
			m_mostRecentUnityWorldTDepthCamera = this.m_tangoDeltaPoseController.UnityWorldOffset * unityWorldTDepthCamera.ToMatrix4x4();
		}
		else
		{
			m_mostRecentUnityWorldTDepthCamera = unityWorldTDepthCamera.ToMatrix4x4();
		}

	}

	public Vector3 CalculateTRSForPoint(Vector3 point)
	{
		return m_mostRecentUnityWorldTDepthCamera.MultiplyPoint3x4(point);
	}

#region DEVICE-IMU-VIO-FUNCTIONS
	private void _getDeviceIMU(){
		if (m_waitForIMU){
			return;
		}
		
		double timestamp = 0.0;
		TangoCoordinateFramePair pair;
		TangoPoseData poseData = new TangoPoseData();
		
		// Query the extrinsics between IMU and device frame.
		pair.baseFrame = TangoEnums.TangoCoordinateFrameType.TANGO_COORDINATE_FRAME_IMU;
		pair.targetFrame = TangoEnums.TangoCoordinateFrameType.TANGO_COORDINATE_FRAME_DEVICE;
		PoseProvider.GetPoseAtTime(poseData, timestamp, pair);
		m_imuTDevice = DMatrix4x4.FromMatrix4x4(poseData.ToMatrix4x4());
		
		// Query the extrinsics between IMU and depth camera frame.
		pair.baseFrame = TangoEnums.TangoCoordinateFrameType.TANGO_COORDINATE_FRAME_IMU;
		pair.targetFrame = TangoEnums.TangoCoordinateFrameType.TANGO_COORDINATE_FRAME_CAMERA_DEPTH;
		PoseProvider.GetPoseAtTime(poseData, timestamp, pair);
		m_imuTDepthCamera = DMatrix4x4.FromMatrix4x4(poseData.ToMatrix4x4());
		
		m_deviceTDepthCamera = m_imuTDevice.Inverse * m_imuTDepthCamera;
		m_waitForIMU = true;
	}
	
	private static bool _getDevicePose(double timestamp, out TangoPoseData poseData){
		TangoCoordinateFramePair pair;
		poseData = new TangoPoseData();
		
		pair.targetFrame = TangoEnums.TangoCoordinateFrameType.TANGO_COORDINATE_FRAME_DEVICE;
		pair.baseFrame = TangoEnums.TangoCoordinateFrameType.TANGO_COORDINATE_FRAME_START_OF_SERVICE;
		
		PoseProvider.GetPoseAtTime(poseData, timestamp, pair);
		if (poseData.status_code != TangoEnums.TangoPoseStatusType.TANGO_POSE_VALID)
		{
			return false;
		}
		return true;
	}
	
	public OTVisionCameraIntrinsics GetCameraIntrinsics()
	{
		intrinsics = new TangoCameraIntrinsics();
		VideoOverlayProvider.GetIntrinsics(TangoEnums.TangoCameraId.TANGO_CAMERA_COLOR, intrinsics);

		OTVisionCameraIntrinsics otv_camera_intrinsics = new OTVisionCameraIntrinsics(intrinsics);

		return otv_camera_intrinsics;
	}

	public class OTVisionCameraIntrinsics
	{
		private TangoCameraIntrinsics intrinsics;
		public double fx{get{return this.intrinsics.fx;}}
		public double fy{get{return this.intrinsics.fy;}}
		public double cx{get{return this.intrinsics.cx;}}
		public double cy{get{return this.intrinsics.cy;}}
		public int width{get{return (int)this.intrinsics.width;}}
		public int height{get{return (int)this.intrinsics.height;}}

		public OTVisionCameraIntrinsics(TangoCameraIntrinsics intrinsics)
		{
			this.intrinsics = intrinsics;
		}
	}
#endregion
}
