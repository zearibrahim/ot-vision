using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class ApplicationGuidanceHandler
{
	
	private GameObject HelpPanel;
	private GameObject WelcomeInstructions;
	private GameObject ReviewInstructions;
	private Scrollbar HelpScrollbarValue;
	private Text HelpText;

	// Use this for initialization
	public ApplicationGuidanceHandler ()
	{
		Debug.Log (this.ToString () + "has been initiated!");

		HelpPanel = GameObject.FindGameObjectWithTag ("HelpPanel");
		WelcomeInstructions = GameObject.FindGameObjectWithTag ("WelcomeInstructions");
		ReviewInstructions = GameObject.FindGameObjectWithTag ("ReviewInstructions");

		HelpScrollbarValue = HelpPanel.GetComponent<Scrollbar> ();
		HelpScrollbarValue.value = 0.00f;
		HelpScrollbarValue.onValueChanged.AddListener ((float val) => ScrollbarCallback (val));
		HelpText = GameObject.FindGameObjectWithTag ("HelpText").GetComponent<Text> ();

		//load first instructions - need a better solution for this swap..
		HelpText.text = "Weclome to the OT-Vision Alpha Application";
		WelcomeInstructions.SetActive (true);

		ReviewInstructions.SetActive (false);
		HelpPanel.SetActive (false);
	}

	public void _SetPanel ()
	{
		//Object Visible style opening closing
		if (HelpPanel.activeSelf == false) {
			Debug.Log ("Not set");
			HelpPanel.SetActive (true);
			
		} else {
			Debug.Log ("set");
			HelpPanel.SetActive (false);
		}
	}

	void ScrollbarCallback (float value)
	{
		Debug.Log (value);
		if (value == 0.00f) {
			HelpText.text = "Welcome to the OT-Vision Alpha Application";
			ReviewInstructions.SetActive (false);
			WelcomeInstructions.SetActive (true);
		} else if (value == 1.00f) { 
			HelpText.text = "Review your results before moving on !";
			WelcomeInstructions.SetActive (false);
			ReviewInstructions.SetActive (true);

		} 

		/*
		if (value == 0.00f) {HelpText.text = "Weclome to the Digital Measurement App (DM App).";} 
		else if (value == 0.25f) { HelpText.text = "Touch the screen to place a measurement marker.";} 
		else if (value == 0.50f) { HelpText.text = "Adjust the marker by holding down and dragging.";} 
		else if (value == 0.75f) { HelpText.text = "Move around to get a better angle of the measurement.";} 
		else if (value == 1.00f) { 	HelpText.text = "Save your work.";} 
		else {//do nothing
		}
		*/
	}
}
