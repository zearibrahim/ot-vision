using System;
using System.Collections;
using System.Reflection;
using System.ComponentModel;
using UnityEngine;

/// <summary>
/// OT vision enums.
/// </summary>
public static class OTVisionHelper 
{
	public enum Mode : int 
	{
		/// <summary>
		/// Flag to process Edge-Convolution synchronously
		/// </summary>
		[Description("Processing Edge-Convolution Synchronously")]
		SYNCHRONOUS = 1,

		/// <summary>
		/// Flag to process Edge-Convolution once for Point2Point measurement
		/// </summary>
		[Description("Processing Edge-Convolution Once For Point2Point Measurement")]
		POINT2POINT = 2,

		/// <summary>
		/// Process All Vision Data for 2DTexture Ouput
		/// </summary>
		[Description("Process All Vision Data for 2DTexture Ouput")]
		DATACAPTURE = 3,

		/// <summary>
		/// /// Error Flag/No Vision-Data processing
		/// </summary>
		[Description("Vision Processing Off / Not Defined")]
		NA = -1
	}
	
	public enum EdgeType : int 
	{
		/// <summary>
		/// Single Lined Fine Edges (16384)
		/// </summary>
		[Description("Single Lined Tiny Edges")]
		TINY = 16384,

		/// <summary>
		/// Fine Edges (10240)
		/// </summary>
		[Description(" Very Edges")]
		VERYSMALL = 10240,

		/// <summary>
		/// Fine Edges (5120)
		/// </summary>
		[Description(" Small Edges")]
		SMALL = 5120,

		/// <summary>
		/// Almost Double Lined Edges (1024)
		/// </summary>
		[Description("Almost Double Lined Edges")]
		MEDIUM = 1024,

		/// <summary>
		/// Thick Edges (512)
		/// It is not reccomended to enable this as non-edges may be identified.
		/// </summary>
		[Description("Thick Edges")]
		LARGE = 512
	}
	
	public enum SearchTreshold : int 
	{
		/// <summary>
		/// Error to Handle the Wrong Search Treshold-Type When Attempting To Execute Synchroneous Edge-Detection
		/// </summary>
		[Description("Wrong Search Treshold-Type specified for this Method")]
		NA = -1,

		/// <summary>
		/// 230x230 Search Treshold
		/// </summary>
		[Description("230x230 Search Treshold")]
		LARGE = 230,

		/// <summary>
		/// 100x100 Search Treshold
		/// </summary>
		[Description("100x100 Search Treshold")]
		MEDIUM = 100,

		/// <summary>
		/// 50x50 Search Treshold
		/// </summary>
		[Description("50x50 Search Treshold")]
		SMALL = 50,

		/// <summary>
		/// 10x10 Search Treshold
		/// </summary>
		[Description("10x10 Search Treshold")]
		TINY = 10,

		/// <summary>
		/// Full treshold - 0 pixel distance
		/// </summary>
		[Description("Full Search Treshold")]
		FULL = 0
	}
	
	public enum EdgeLabelType : int 
	{
		/// <summary>
		/// GameObject label for detected edges, must be defined in Unity Label Inspector
		/// </summary>
		[Description("Edge")]
		EDGE = 1,

		/// <summary>
		/// GameObject label for no edges, must be defined in Unity Label Inspector
		/// </summary>
		[Description("NoEdge")]
		NOEDGE = 0,

		/// <summary>
		/// label for when POINT2POINT type returns no result]
		/// </summary>
		[Description("Error")]
		ERROR = -1
	}
	
	public enum GuidanceBookletMeasurementType 
	{
		
	}
	
	/// <summary>
	/// Gets the Enum Descriptor Info
	/// </summary>
	/// <returns>The info.</returns>
	/// <param name="value">Value.</param>
	/// <see cref="https://stackoverflow.com/question/1415140/can-my-enums-have-friendly-names"/>
	public static string GetInfo (this Enum GenericEnum)
	{
		System.Object[] _attr = GenericEnum.GetType().GetField(GenericEnum.ToString()).
			GetCustomAttributes(typeof(DescriptionAttribute), false);
	
		if(_attr.Length>0){
			return ((DescriptionAttribute) _attr[0]).Description;
		}
		else{
			return null;
		}
	}

	public static void print (string msg)
	{
		#if UNITY_EDITOR
		Debug.Log(msg);
		#elif UNITY_ANDROID
		AndroidHelper.ShowAndroidToastMessage(msg);
		#endif
	}
}
