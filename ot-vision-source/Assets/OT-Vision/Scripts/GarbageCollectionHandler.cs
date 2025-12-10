using UnityEngine;
using System.Runtime.InteropServices;
using System;

/// <summary>
/// Initializes a single instance of the Garbage Collection Handler objects for easy read/write of 
/// computer-vision data.
/// </summary>
/// <param name="input_buffer">Input_buffer.</param>
/// <param name="width">Width.</param>
/// <param name="height">Height.</param>
public class GarbageCollectionHandler{

#region GARBAGE COLLECTION
	public byte[] managed_buffer {get; set;}
	public GCHandle pinned_array {get; set;}
	public IntPtr pointer {get; set;}
	public int buffer_size {get; set;}

	public GarbageCollectionHandler(byte[] input_object, int width, int height){

		this.buffer_size = width * height;

		//Garbage Collection Handlers and Pointers
		this.managed_buffer = new byte[this.buffer_size];
		this.pinned_array = GCHandle.Alloc(input_object, GCHandleType.Pinned);
		this.pointer = pinned_array.AddrOfPinnedObject();

		Marshal.Copy(pointer, managed_buffer, 0, buffer_size);
	}

	public void free_buffer(){
		this.pinned_array.Free();
	}
#endregion
}

