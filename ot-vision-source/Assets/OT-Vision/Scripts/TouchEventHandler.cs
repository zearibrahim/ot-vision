using UnityEngine;
using UnityEngine.UI;
using Tango;
using System.Collections;
using System.Collections.Generic;

public class TouchEventHandler: MonoBehaviour
{
	
	private TangoApplication m_tangoApplication;
	private float m_updateFrequency = 1.0f;
	private int m_currentFPS;
	private int m_framesSinceUpdate;
	private float m_accumulation;
	private float m_currentTime;

	private Text m_average_depth;
	private Text m_pc_count;
	private Text m_depth_map_count;
	private Text m_pixel_count;
	private Text m_edges_count;
	private Text m_FPS_count;

	
	private GameObject Sphere, Marker, CylinderMarker, MeasurementTag, GUI, Statistics, EdgeMagnitude, Colour;
	
	private List < GameObject > l_Markers, l_Cylinders;
	private Renderer rend;
	private Shader SphereOutline, CylinderOutline;
	private Slider EdgeMagnitudeSlider;
	private ComputerVisionHandler CVH;
	
	private float m_distance;
	private Text m_text, ItemName, ItemPoint2Point, ItemValue;
	
	private bool isCylinderActive;
	private string t_noMarkerToDelete = "There are no measurements to delete.", t_exceededMarkerLimit = "Exceeded marker limit, delete one First";
	
	//Change to static access (i.e one instance of this object only)
	MeasurementGuidanceItemsHandler MGIH; 
	private string[] result = null;
	private int currentPosition = 0, min = 0, max = 11;
	
	void Start ()
	{
		Debug.Log (this.ToString () + " has been initialised");
		
		m_tangoApplication = FindObjectOfType<TangoApplication> ();
		m_tangoApplication.Register (this);
		
		m_currentFPS = 0;
		m_framesSinceUpdate = 0;
		m_currentTime = 0.0f;
		
/*		m_pc_count = GameObject.FindGameObjectWithTag("pc-count").GetComponent < Text > ();
		m_pixel_count = GameObject.FindGameObjectWithTag("pixel-count").GetComponent < Text > ();
		m_depth_map_count = GameObject.FindGameObjectWithTag("depth-map-count").GetComponent < Text > ();
		m_edges_count = GameObject.FindGameObjectWithTag("edges-count").GetComponent < Text > ();
		m_FPS_count = GameObject.FindGameObjectWithTag("fps-count").GetComponent < Text > ();
		m_average_depth = GameObject.FindGameObjectWithTag("depth-count").GetComponent < Text > ();*/
		
		
		l_Markers = new List < GameObject > ();
		l_Cylinders = new List < GameObject > ();
		
		// Replace this with Enums...
		Sphere = Resources.Load < GameObject > ("Sphere");
		CylinderMarker = Resources.Load < GameObject > ("Cylinder");
		//MeasurementTag = Resources.Load < GameObject > ("MeasurementTag");
		
		//CylinderOutline = Shader.Find("Outlined/Sphere");
		//SphereOutline = Shader.Find("Outlined/Cylinder");
		//rend = GetComponent<Renderer>();
		//rend.material.shader = SphereOutline;

		m_currentFPS = 0;
		m_framesSinceUpdate = 0;
		m_currentTime = 0.0f;

		m_average_depth = GameObject.FindGameObjectWithTag ("depth-count").GetComponent < Text > ();
		m_pc_count = GameObject.FindGameObjectWithTag ("point-count").GetComponent < Text > ();
		m_depth_map_count = GameObject.FindGameObjectWithTag ("depth-map-count").GetComponent < Text > ();
		m_pixel_count = GameObject.FindGameObjectWithTag ("pixel-count").GetComponent < Text > ();
		m_edges_count = GameObject.FindGameObjectWithTag ("edge-count").GetComponent < Text > ();
		m_FPS_count = GameObject.FindGameObjectWithTag ("fps-count").GetComponent < Text > ();

		// Replace this with Enums...
		ItemName = GameObject.FindGameObjectWithTag ("IndicatorItem").GetComponent < Text > ();
		ItemPoint2Point = GameObject.FindGameObjectWithTag ("IndicatorMeasurementP2P").GetComponent < Text > ();
		ItemValue = GameObject.FindGameObjectWithTag ("IndicatorValue").GetComponent < Text > ();
		GUI = GameObject.FindGameObjectWithTag ("GUI-Canvas");

		EdgeMagnitude = GameObject.FindGameObjectWithTag ("EdgeSelector");
		EdgeMagnitude.SetActive (false);
		EdgeMagnitudeSlider = EdgeMagnitude.GetComponent<Slider> ();

		Colour = GameObject.FindGameObjectWithTag ("Colour");
		Colour.SetActive (false);
		
		Statistics = GameObject.FindGameObjectWithTag ("Statistics");
		Statistics.SetActive (false);

		CVH = FindObjectOfType<ComputerVisionHandler> ();

		//Get first MGIH value
		MGIH = new MeasurementGuidanceItemsHandler ();
		GetMeasurementGuidanceData ();
	}
	
	public void OnGUI ()
	{
		if (m_tangoApplication.HasRequiredPermissions) {
			if (Statistics.activeSelf) {
				m_currentTime += Time.deltaTime;
				++m_framesSinceUpdate;
				m_accumulation += Time.timeScale / Time.deltaTime;
				if (m_currentTime >= m_updateFrequency) {
					float[] data = CVH.GetStatistics ();
					
					m_currentFPS = (int)(m_accumulation / m_framesSinceUpdate);
					m_currentTime = 0.0f;
					m_framesSinceUpdate = 0;
					m_accumulation = 0.0f;
					
					m_pc_count.text = data [0].ToString ();
					m_pixel_count.text = data [1].ToString ();
					m_depth_map_count.text = data [2].ToString ();
					m_edges_count.text = data [3].ToString ();
					m_average_depth.text = data [4].ToString ("#.000") + "m";
					m_FPS_count.text = m_currentFPS.ToString ();
				}
			}
		}
	}
	
	//*******************************************************/
	//Handle UI button presses
	//*******************************************************/
	public void processUIEvent (GameObject SelectedGameObject, ComputerVisionHandler obj)
	{
		
		//CVH = obj;
		string s_buttonName = SelectedGameObject.name;
		
		//TODO: Change to enums
		switch (s_buttonName) {
		//TOOLS PANEL
		case "Save":
			SaveMeasurementValue ();
			CVH.CaptureComputerVisionData ();
			break;
		case "Delete":
			DestroySphere (0);
			break;
		case "Next":
			changeDirection ("Next");
			break;
		case "Colour":
			bool cState = !SelectedGameObject.GetComponent<Toggle> ().isOn;
			Colour.SetActive (cState);
			break;
		case "Visualise":
			bool state = !SelectedGameObject.GetComponent<Toggle> ().isOn;
			EdgeMagnitude.SetActive (state);
			Statistics.SetActive (state);
			CVH.Enable3DVisualisation (state);
			break;
		case "EdgeMagnitude":
			EdgeMagnitudeSlider.onValueChanged.AddListener (EdgeMagnitudeSliderValueChange);
			break;

		//MEASUREMENT PANEL
		case "Previous":
			changeDirection ("Previous");
			break;
		case "MeasurementItemGuidanceButton":
			MGIH._SetPanel ();
			break;
		case "Hide":
			HideGUI ();
			break;
		default:
			Debug.Log (s_buttonName);
			break;
		}
	}

	private void EdgeMagnitudeSliderValueChange (float value)
	{
		//Debug.Log ((int)value);
		CVH.SetMagnitudeSize ((int)value);
	}
	
	
	/*******************************************************/
	//Process of Saving current values and objects
	//changing direction and updating measurement indicator panel
	/*******************************************************/
	public void changeDirection (string direction)
	{
		Debug.Log (currentPosition);
		
		SaveMeasurementValue ();
		DestroySphere (1); // 1 = all
		
		if (direction == "Next") {
			if (!(currentPosition == max)) {
				currentPosition++;
			}
		} else if (direction == "Previous") {
			if (!(currentPosition == min)) {
				currentPosition--;
			}
		}
		GetMeasurementGuidanceData (); //Edit pulls latest measurement data from handler
		Debug.Log (currentPosition);
	}
	
	//Get the object values and update the indicator and guidance panels, avoid destroying objects here.
	public void GetMeasurementGuidanceData ()
	{
		result = MGIH.GetMeasurementItem (currentPosition);
		ItemName.text = result [1];
		ItemPoint2Point.text = result [2];
		ItemValue.text = result [3];
		result = null;
	}
	
	//Save the current measurement value only, avoid destroying objects here.
	public void SaveMeasurementValue ()
	{
		if (l_Markers.Count == 2) {
			m_distance = Vector3.Distance (l_Markers [0].transform.position, l_Markers [1].transform.position);
			Debug.Log ("Saving: " + ItemName.text + 
				" " + ItemPoint2Point.text + 
				" " + m_distance.ToString ());
			ItemValue.text = MGIH.UpdateMeasurementValue (currentPosition, m_distance).ToString ();
		}
	}
	
	//Place the marker and simultaneously save it.
	public void PlaceSphere (Vector3 position)
	{
		Debug.Log ("Placement here...");

		if (l_Markers.Count > 1) {
			AndroidHelper.ShowAndroidToastMessage (t_exceededMarkerLimit, AndroidHelper.ToastLength.SHORT);
			//Debug.Log(t_exceededMarkerLimit);
		} else {

			//Scale it
			float scalingDistance = Vector3.Distance (Camera.main.transform.position, position);
			scalingDistance /= 45.0f;
			
			//SphereMarker.GetComponent<Renderer>().sharedMaterial.SetFloat("_Outline",scalingDistance);
			
			Sphere.transform.localScale = new Vector3 (scalingDistance, scalingDistance, scalingDistance);
			//Debug.Log ("Scale " +scalingDistance.ToString() + " " + SphereMarker.transform.localScale);
			Sphere.name = "Marker " + (l_Markers.Count + 1) + " "; //+1 for naming convention
			l_Markers.Add (Instantiate (Sphere, position, Quaternion.identity) as GameObject);
			
			//As the 2nd marker is placed, straight away format the cylinder
			//and update the MeasurementValue in the Handler.
			if (l_Markers.Count == 2) {
				PlaceCylinder (l_Markers [0].transform.position, l_Markers [1].transform.position);
				SaveMeasurementValue ();
			}
		}
	}
	
	private void DestroySphere (int destroyAll)
	{
		if (l_Markers.Count < 1) {
			Debug.Log (t_noMarkerToDelete);
			
			GameObject[] edge_spheres = GameObject.FindGameObjectsWithTag (OTVisionHelper.EdgeLabelType.EDGE.GetInfo ());
			for (int k = 0; k < edge_spheres.Length; k++) {
				DestroyObject (edge_spheres [k]);
			}
			
			VisionDataCoordinateHandler.Clear3dEdgeList ();
			
			return;
		}
		if (l_Cylinders.Count == 1) { 
			DestroyObject (l_Cylinders [(l_Cylinders.Count - 1)].transform.gameObject);
			l_Cylinders.Clear ();
		}
		
		//Destroy circle then remove index from list
		DestroyObject (l_Markers [(l_Markers.Count - 1)].transform.gameObject);
		l_Markers.RemoveAt (l_Markers.Count - 1);
		ItemValue.text = "0.00";
		
		if (destroyAll == 1) {
			foreach (GameObject m in l_Markers) {
				DestroyObject (m.transform.gameObject);
			}
			l_Markers.Clear ();
			ItemValue.text = "0.00";
		}
	}
	
	public void PlaceCylinder (Vector3 pos1, Vector3 pos2)
	{
		// Position the cylinder in local space
		CylinderMarker.transform.position = (pos2 - pos1) / 2.0f + pos1;
		
		// Scale it
		Vector3 temp = new Vector3 (0.009f, 0.009f, 0.009f);
		temp.y = (pos2 - pos1).magnitude / 2.0f; // div by float 2 to reduce world height of the cylinders. The built-in cylinders have a height of 2.0.
		CylinderMarker.transform.localScale = temp;
		
		// Rotate it
		CylinderMarker.transform.rotation = Quaternion.FromToRotation (Vector3.up, pos2 - pos1);
		
		// Insantiate it
		l_Cylinders.Add (Instantiate (CylinderMarker) as GameObject);
	}
	
	public void AdjustCylinder (Vector3 pos2, string sphereName)
	{
		Vector3 debugpos1 = Vector3.zero;
		Vector3 debugpos2 = Vector3.zero;
		Vector3 pos1 = Vector3.zero;
		
		if (l_Cylinders.Count == 1) {
			foreach (GameObject m in l_Markers) {//Can check for name or position
				if (sphereName == m.transform.name) {
					pos1 = m.gameObject.transform.position;
				} else {
					pos2 = m.gameObject.transform.position;
				}
			}
			
			// Position the cylinder in local space
			debugpos1 = l_Cylinders [0].transform.position;
			
			l_Cylinders [0].transform.position = (pos2 - pos1) / 2.0f + pos1;
			
			// Scale it
			Vector3 temp = new Vector3 (0.009f, 0.009f, 0.009f);
			temp.y = (pos2 - pos1).magnitude / 2.0f; // div by float 2 to reduce world height of the cylinders. The built-in cylinders have a height of 2.0.
			l_Cylinders [0].transform.localScale = temp;
			
			// Rotate it
			l_Cylinders [0].transform.rotation = Quaternion.FromToRotation (Vector3.up, pos2 - pos1);
			debugpos2 = l_Cylinders [0].transform.position;
		}
	} 
	
	private void HideGUI ()
	{
		//Object Visible style opening closing
		if (GUI.activeSelf == false) {
			Debug.Log ("GUI On");
			GUI.SetActive (true);
			
		} else {
			Debug.Log ("GUI Off");
			GUI.SetActive (false);
		}
	}
}