using UnityEngine;
using System.Collections;
using System;
using System.IO;
using System.Text;
using System.Timers;

public class FileExporter
{
	
	private static string folder_path;
	private static string item_name;
	private const string PNG = ".png";
	private const string OBJ = ".obj";
	
	public static void CreateFolderDirectory (string item)
	{
		Debug.Log ("Here");
		item_name = item;
		
		String dt = DateTime.Now.Day + "." + DateTime.Now.Month + "." + DateTime.Now.Year + 
			" [" + DateTime.Now.Hour + "." + DateTime.Now.Minute + "." + DateTime.Now.Second + "]";
		
		folder_path = Application.persistentDataPath + "/OT-Vision-Images-" + dt;
		System.IO.Directory.CreateDirectory (folder_path);
	}
	
	#region Create .OBJ File
	public static void MeshToFile (MeshFilter mf, Vector3[] pointCloud, int pointCloudCount, string filename)
	{
		bool correctIndices = false;
		StreamWriter sw = new StreamWriter (folder_path + "/" + "#" + filename + OBJ);
		sw.AutoFlush = true;
		
		//Verify indices
		correctIndices = _verifyIndices (mf, pointCloud, pointCloudCount, filename);
		
		if (correctIndices) {
			sw.Write (MeshToString (mf));
			OTVisionHelper.print ("Exporting: " + filename);
		} else {
			OTVisionHelper.print ("Failed to set indices for: " + filename);
		}
		
		mf.mesh.Clear ();
	}
	
	#region Write .OBJ File From Mesh
	private static string MeshToString (MeshFilter mf)
	{
		Mesh m = mf.mesh;
		Material[] mats = mf.GetComponent<Renderer> ().sharedMaterials;
		
		StringBuilder sb = new StringBuilder ();
		
		sb.Append ("g ").Append (mf.name).Append ("\n");
		
		//Vertices
		foreach (Vector3 v in m.vertices) {
			//for (int i = 0; i < m.vertices.Length; i++)
			//Vector3 v = mf.transform.TransformPoint(m.vertices[i]);
			// Include vertex colors as part of vertex point for applications that support it.
			/*	if (m.colors32.Length > 0)
			{
				float r = m.colors32[i].r / 255.0f;
				float g = m.colors32[i].g / 255.0f;
				float b = m.colors32[i].b / 255.0f;
				sb.Append(string.Format("v {0} {1} {2} {3} {4} {5} 1.0\n", v.x, v.y, -v.z, r, g, b));
			}
			else
			{
				sb.Append(string.Format("v {0} {1} {2} 1.0\n", v.x, v.y, -v.z));
			}*/
			
			//negate (v.z) to flip .obj
			sb.Append (string.Format ("v {0} {1} {2}\n", v.x, v.y, -v.z));
		}
		
		//Normals
		sb.Append ("\n");
		foreach (Vector3 n in m.normals) {
			//negate (n.z) to flip .obj
			sb.Append (string.Format ("vn {0} {1} {2}\n", n.x, n.y, -n.z));
		}
		
		//Texture
		sb.Append ("\n");
		foreach (Vector3 uv in m.uv) {
			sb.Append (string.Format ("vt {0} {1}\n", uv.x, uv.y));
		}
		
		//Triangles
		for (int material=0; material < m.subMeshCount; material ++) {
			sb.Append ("\n");
			sb.Append ("usemtl ").Append (mats [material].name).Append ("\n");
			sb.Append ("usemap ").Append (mats [material].name).Append ("\n");
			
			//int[] triangles = m.GetTriangles(material);
			int[] triangles = m.triangles;
			for (int i=0; i<triangles.Length; i+=3) {
				
				int v1 = triangles [i + 2] + 1;
				int v2 = triangles [i + 1] + 1;
				int v3 = triangles [i] + 1;
				
				if (v1 != v2 || v2 != v3) {
					sb.Append (string.Format ("f {0}/{0}/{0} {1}/{1}/{1} {2}/{2}/{2}\n", v1, v2, v3));
				}
				
				//sb.Append(string.Format("f {0}/{0}/{0} {1}/{1}/{1} {2}/{2}/{2}\n", v1, v2, v3));
			}
		}
		return sb.ToString ();
	}
	
	#endregion
	
	#region Verify Indices
	public static bool _verifyIndices (MeshFilter mf, Vector3[] pointCloud, int pointCloudCount, string name)
	{
		int[] indices = new int[pointCloudCount];
		
		if (indices.Length % 3 == 0) {
			//OTVisionHelper.print(name + " triangle indices correct");
			_calculateIndices (mf, pointCloud, pointCloudCount, name);
			return true;
		} else if (indices.Length % 3 != 0) {
			Vector3[] newPointCloud;
			int newPointcloudCount; 
			
			_fixIndices (pointCloud, pointCloudCount, name, out newPointCloud, out newPointcloudCount);
			_calculateIndices (mf, newPointCloud, newPointcloudCount, name);
			return true;
		} else {
			OTVisionHelper.print (name + " something went wrong");
			return false;
		}
	}
	
	private static void _fixIndices (Vector3[] pointCloud, int pointCloudCount, String name,
	                                 out Vector3[] newPointCloud, out int newPointcloudCount)
	{
		//OTVisionHelper.print("Fixing indices for: " + name);
		newPointcloudCount = pointCloudCount;
		
		//Loop until divisible by 3
		while (newPointcloudCount % 3 != 0) {
			newPointcloudCount--;
			
			if (newPointcloudCount % 3 == 0) {
				break;
			}
		}
		
		//Shrink old point cloud to new size
		newPointCloud = new Vector3[newPointcloudCount];
		for (int i = 0; i < newPointcloudCount; i++) {
			newPointCloud [i] = pointCloud [i];
		}
	}
	
	private static void _calculateIndices (MeshFilter mf, Vector3[] pointCloud, int pointCloudCount, String name)
	{
		int[] indices = new int[pointCloudCount];
		
		for (int i = 0; i < pointCloudCount; ++i) {
			indices [i] = i;
		}
		
		mf.mesh.Clear ();
		mf.mesh.vertices = pointCloud;
		mf.mesh.SetIndices (indices, MeshTopology.Triangles, 0);
	}
	#endregion
	#endregion
	
	public static void TextureToFile (Texture2D input, string cv_type)
	{
		input.Apply ();
		byte[] output = input.EncodeToPNG ();
		File.WriteAllBytes (folder_path + "/" + "#" + item_name + "-" + cv_type + PNG, output);
		//OTVisionHelper.print(cv_type + "");
	}
}