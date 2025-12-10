/*
#   Description:
#	The following class provides an Encapsulated Structure for the Measurement Items according
#	to the 2D Measurement Guidance Leaflet. The items are the 5 common items of fall-hazards.			  
#	A single instantiation of the Handler class is required and can store many instances of each Strucure 
*/
using System;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class MeasurementGuidanceItemsHandler
{
	private List<MeasurementItemsObject> MeasurementItemsList;
	public static bool isMenuActive;
	private static GameObject GuidancePanel;
	private static GameObject GuidanceButton;
	private static GameObject b_openMenu;
	private static Animator anim ;
	private static string isOpen = "Open";

	private static Sprite I_Empty;
	private static Sprite I_PopFossa;
	private static Sprite I_BathHeigth;
	private static Sprite I_BathInternalWidth;
	private static Sprite I_BathExternalWidth;
	private static Sprite I_BathLength;
	private static Sprite I_ToiletHeightA;
	private static Sprite I_ToiletHeightB;
	private static Sprite I_BedHeight;
	private static Sprite I_StairsLength;
	private static Sprite I_ChairHeight;
	private static Sprite I_ChairDepth;
	private static Sprite I_ChairWidth;

	private static Text Item_Text;
	private static Image Item_Image;

	private static String path = "logo/";
	
	public MeasurementGuidanceItemsHandler ()
	{
		GuidanceButton = GameObject.FindGameObjectWithTag ("MeasurementGuidanceImage");

		//Load Resources
		I_Empty = Resources.Load < Sprite > (path + "g-book");
		I_BathHeigth = Resources.Load < Sprite > (path + "g-bath");
		I_BathInternalWidth = Resources.Load < Sprite > (path + "g-bath");
		I_BathExternalWidth = Resources.Load < Sprite > (path + "g-bath");
		I_BathLength = Resources.Load < Sprite > (path + "g-bath");
		I_ToiletHeightA = Resources.Load < Sprite > (path + "g-toilet");
		I_ToiletHeightB = Resources.Load < Sprite > (path + "g-toilet");
		I_BedHeight = Resources.Load < Sprite > (path + "g-bed");
		I_StairsLength = Resources.Load < Sprite > (path + "g-stairs");
		I_ChairHeight = Resources.Load < Sprite > (path + "g-chair");
		I_ChairDepth = Resources.Load < Sprite > (path + "g-chair");
		I_ChairWidth = Resources.Load < Sprite > (path + "g-chair");

		MeasurementItemsList = new List<MeasurementItemsObject> ();
		MeasurementItemsList.Add (new MeasurementItemsObject (0, "Item", "Measurement", 0.00f, I_Empty));
		MeasurementItemsList.Add (new MeasurementItemsObject (1, "Bath", "Height", 0.00f, I_BathHeigth));
		MeasurementItemsList.Add (new MeasurementItemsObject (2, "Bath", "Internal Width", 0.00f, I_BathInternalWidth));
		MeasurementItemsList.Add (new MeasurementItemsObject (3, "Bath", "External Width", 0.00f, I_BathExternalWidth));
		MeasurementItemsList.Add (new MeasurementItemsObject (4, "Bath", "Length", 0.00f, I_BathLength));
		MeasurementItemsList.Add (new MeasurementItemsObject (5, "Toilet", "Height A", 0.00f, I_ToiletHeightA));
		MeasurementItemsList.Add (new MeasurementItemsObject (6, "Toilet", "Height B", 0.00f, I_ToiletHeightB));
		MeasurementItemsList.Add (new MeasurementItemsObject (7, "Bed", "Height", 0.00f, I_BedHeight));
		MeasurementItemsList.Add (new MeasurementItemsObject (8, "Stairs", "Length", 0.00f, I_StairsLength));
		MeasurementItemsList.Add (new MeasurementItemsObject (9, "Chair", "Height", 0.00f, I_ChairHeight));
		MeasurementItemsList.Add (new MeasurementItemsObject (10, "Chair", "Depth", 0.00f, I_ChairDepth));
		MeasurementItemsList.Add (new MeasurementItemsObject (11, "Chair", "Width", 0.00f, I_ChairWidth));

		//Anim
		//GuidancePanel = GameObject.FindGameObjectWithTag ("MeasurementItemGuidancePanel");
		//GuidancePanel.SetActive(false);
		//b_openMenu = GameObject.FindGameObjectWithTag ("b_openMenuTag");
		//BookPanel = FindObjectOfType<AnimationController>();
		//anim = GuidancePanel.GetComponent<Animator> ();
		//isMenuActive = anim.GetBool ("isDrawerOpen");
	}


	public float UpdateMeasurementValue (int itemKey, float newValue)
	{
		float result;
		Debug.Log ("Updating " + itemKey + " " + MeasurementItemsList [itemKey].m_MeasurementItem + " " +
			MeasurementItemsList [itemKey].m_MeasurementItemPoint2point
			+ " with " + newValue);
		MeasurementItemsList [itemKey].m_MeasurementValue = newValue;
		return result = (MeasurementItemsList [itemKey].m_MeasurementValue * 100.0f);
	}

	public string[] GetMeasurementItem (int itemIDForQuery)
	{
		string[] result = null;
		for (int i = 0; i < MeasurementItemsList.Count; i++) {
			if (MeasurementItemsList [i].m_ID == itemIDForQuery) {
				result = new string[]{ MeasurementItemsList [i].m_ID.ToString (),
			MeasurementItemsList [i].m_MeasurementItem,
			MeasurementItemsList [i].m_MeasurementItemPoint2point,

				// *100.0f from mm to cm. F2 for 2 dp.
			(MeasurementItemsList [i].m_MeasurementValue * 100.0f).ToString ("F2")};

				GuidanceButton.GetComponent<Image> ().sprite = MeasurementItemsList [i].m_MeasurementItemImage;

				Debug.Log (GuidanceButton.name);
				return result;
			
			}
		}
		return null;
	}

	//Inner Class <-- change to struct
	private class MeasurementItemsObject
	{

		public int m_ID { get; set; }
		public string m_MeasurementItem { get; set; }
		public string m_MeasurementItemPoint2point { get; set; }
		public float m_MeasurementValue { get; set; } //result is in metres (m)
		public Sprite m_MeasurementItemImage;

		public MeasurementItemsObject (int ItemID, String MeasurementItem,
                               string MeasurementItemPoint2point,
                               float MeasurementValue,
                               Sprite MeasurementItemImage)
		{

			this.m_ID = ItemID;
			this.m_MeasurementItem = MeasurementItem;
			this.m_MeasurementItemPoint2point = MeasurementItemPoint2point;
			this.m_MeasurementValue = MeasurementValue;
			this.m_MeasurementItemImage = MeasurementItemImage;
		}

	}
	/* TEMPORARY - ANIMATION SHOULD NOT BE HERE */
	public void _SetPanel ()
	{
		//Object Visible style opening closing
		if (GuidancePanel.activeSelf == false) {
			Debug.Log ("Not set");
			GuidancePanel.SetActive (true);

		} else {
			Debug.Log ("set");
			GuidancePanel.SetActive (false);
		}

		//Animation Style opening closing
		/*
	if (anim != null) {
		//Menu not open
		if (anim.GetBool (isOpen) == false) 
		{
			anim.Play ("OpenB");
			anim.SetBool (isOpen, true);
			isMenuActive = anim.GetBool (isOpen);
			//b_openMenu.SetActive (false);
		} 
		//Menu is open
		else if(anim.GetBool (isOpen) == true)
		{
			anim.Play ("CloseB");
			anim.SetBool (isOpen, false);
			
			//b_openMenu.SetActive (true);
			isMenuActive = anim.GetBool (isOpen);
			
		}
	}
	*/
	}

}



