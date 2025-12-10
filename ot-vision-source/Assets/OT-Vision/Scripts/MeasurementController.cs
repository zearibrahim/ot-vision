using System;
using System.Collections;
using System.Collections.Generic;
using Tango;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Runtime.InteropServices;
using System.IO;

/// <summary>
/// Controller to perform point-to-point measurement.
/// </summary>
public class MeasurementController : MonoBehaviour
{
	#region Variables
	private TangoApplication m_tangoApplication;
	private TouchEventHandler m_TouchEventHandler;
	private ComputerVisionHandler m_ComputerVisionHandler;
	//private testCV2 m_test;
	
	private bool m_waitingForDepth;
	private bool m_waitingForTrueDepth;  
	private Boolean b_androidCompiler = true;

	#endregion
	
	#region RegisterTangoServices
	public void Start ()
	{
		m_TouchEventHandler = FindObjectOfType<TouchEventHandler> ();
		m_ComputerVisionHandler = FindObjectOfType<ComputerVisionHandler> ();
		//m_test = FindObjectOfType<testCV2>();
		m_tangoApplication = FindObjectOfType<TangoApplication> ();
		m_tangoApplication.Register (this);
		
		//Platform dependent compilation.
		#if UNITY_EDITOR
		b_androidCompiler = false;
		#elif UNITY_ANDROID
		b_androidCompiler = true;
		#endif
	}
	
	public void OnGUI ()
	{
		if (m_tangoApplication.HasRequiredPermissions) {
			//See UX_UITouchEvenManager
		}
	}	
	
	public void Update ()
	{
		if (b_androidCompiler) {
			AndroidTouchConfig ();
		} else {
			EditorClickConfig ();
		}
	}
	#endregion

	#region UnityTangoClosingFunctions
	// Unity destroy function.
	public void OnDestroy ()
	{
		m_tangoApplication.Unregister (this);
	}
	
	// This is called when successfully connected to Tango service.
	public void OnTangoServiceConnected ()
	{
		m_tangoApplication.SetDepthCameraRate (
			TangoEnums.TangoDepthCameraRate.DISABLED);
	}
	
	// This is called when disconnected from the Tango service.
	public void OnTangoServiceDisconnected ()
	{
		
	}
	#endregion
	
	#region AndroidTouchConfig
	private void AndroidTouchConfig ()
	{
		if (Input.touchCount == 1) {
			//Debug.Log ("Android");
			Touch deviceTouch = Input.GetTouch (0);
			RaycastHit hitInfo;
			Camera cam = Camera.main;
			
			Vector2 startPos;
			Vector2 direction;
			
			// Handle finger movements based on TouchPhase
			if (deviceTouch.phase == TouchPhase.Began) {
				
				//Debug.Log ("Android");
				if (!EventSystem.current.IsPointerOverGameObject (deviceTouch.fingerId)) {
					//Debug.Log (EventSystem.current.currentSelectedGameObject.name);
					
					//Clicked marker
					if (Physics.Raycast (cam.ScreenPointToRay (deviceTouch.position), out hitInfo)) {
						float distanceToScreen1 = cam.WorldToScreenPoint(hitInfo.transform.position).z;
						Vector3 posMove = hitInfo.transform.position;
						AndroidHelper.ShowAndroidToastMessage("first touch: " + posMove,AndroidHelper.ToastLength.SHORT);
					}
					//Place new marker
					else {
						m_ComputerVisionHandler.NNFRLS (cam, Input.mousePosition, 100);

						// Vector3 bestCoord = m_ComputerVisionHandler.FindClosestPoint (cam, Input.mousePosition, 10);
						// m_TouchEventHandler.PlaceSphere (bestCoord);

					}
				}
				//Process UI event
				else {
					m_TouchEventHandler.processUIEvent (EventSystem.current.currentSelectedGameObject, 
					                                   m_ComputerVisionHandler);
				}
			}
			
			if (deviceTouch.phase == TouchPhase.Moved || deviceTouch.phase == TouchPhase.Stationary) {
				if (!EventSystem.current.IsPointerOverGameObject (deviceTouch.fingerId)) {
					if (Physics.Raycast (cam.ScreenPointToRay (deviceTouch.position), out hitInfo)) {
						
						Vector2 position = new Vector2 (Input.mousePosition.x, Input.mousePosition.y);
						Vector3 pointIndex = m_ComputerVisionHandler.FindClosestPoint (cam, position, 10);
						
					
						hitInfo.transform.position = pointIndex;
						m_TouchEventHandler.AdjustCylinder (pointIndex, hitInfo.transform.name);
						m_TouchEventHandler.SaveMeasurementValue ();
						m_TouchEventHandler.GetMeasurementGuidanceData ();
					}
				}
			}	

		}
	}
	#endregion
	
	#region EditorClickConfig
	void EditorClickConfig ()
	{
		//Debug.Log ("Editor");
		Camera cam = Camera.main;
		RaycastHit hitInfo;
		
		if (Input.GetMouseButtonDown (0)) {
			if (!EventSystem.current.IsPointerOverGameObject ()) {
				//Clicked marker
				if (Physics.Raycast (cam.ScreenPointToRay (Input.mousePosition), out hitInfo)) {
					Debug.Log ("Clicked marker 0 " + hitInfo.transform.name);
					//Vector3 posMove1 = hitInfo.transform.position;
					
				}
				//Place new marker
				else {

		
					Vector3 bestCoord = m_ComputerVisionHandler.FindClosestPoint (cam, Input.mousePosition, 10);
					m_TouchEventHandler.PlaceSphere (bestCoord);

					//m_ComputerVisionHandler.NNFRLS (cam, Input.mousePosition, 100);
				}
			}
			//Process UI event
			else {
				m_TouchEventHandler.processUIEvent (EventSystem.current.currentSelectedGameObject, 
				                                   m_ComputerVisionHandler);
			}
		}

		if (Input.GetMouseButton (0)) {
			if (!EventSystem.current.IsPointerOverGameObject ()) {
				//Clicked marker
				if (Physics.Raycast (cam.ScreenPointToRay (Input.mousePosition), out hitInfo)) {

					Vector3 finalMove = m_ComputerVisionHandler.FindClosestPoint (cam, Input.mousePosition, 10);

					hitInfo.transform.position = finalMove;
					m_TouchEventHandler.AdjustCylinder (finalMove, hitInfo.transform.name);
					m_TouchEventHandler.SaveMeasurementValue ();
					m_TouchEventHandler.GetMeasurementGuidanceData ();
					
				}
			}
		}	
	}
	#endregion
	
	#region Coroutine

	private IEnumerator _WaitForDepth (Vector2 touchPosition)
	{
		m_ComputerVisionHandler.m_waitingForPointCloud = true;
		// Turn on the camera and wait for a single depth update
		m_tangoApplication.SetDepthCameraRate (
			TangoEnums.TangoDepthCameraRate.MAXIMUM);
		while (m_ComputerVisionHandler.m_waitingForPointCloud) {
			yield return null;
		}

		m_tangoApplication.SetDepthCameraRate (
			TangoEnums.TangoDepthCameraRate.DISABLED);
		
		Camera cam = Camera.main;
		//int pointIndex = m_ComputerVisionHandler.FindClosestPoint (cam, touchPosition, 10);
		//int pointIndex = m_pointCloud.FindClosestPoint (cam, touchPosition, 10);

		//if (pointIndex > -1) {
		// Index is valid

		//pointIndex = m_pointCloud.m_points [pointIndex];

		//m_TouchEventHandler.PlaceSphere (m_ComputerVisionHandler.m_rawPointCloud [pointIndex]);
		//m_TouchEventHandler.PlaceSphere (m_ComputerVisionHandler.m_rawPointCloud [pointIndex]);
		//m_TouchEventHandler.PlaceSphere (m_ComputerVisionHandler.m_unityPointCloud [pointIndex]);

		//}
	}
	#endregion
}
