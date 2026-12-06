using System;
using System.Numerics;
using Hexa.NET.OpenGL;

namespace ETS2LA.ML.Vision;

public class RoadMesh : IDisposable
{
	private readonly GL _gl;

	public uint Vao { get; private set; }

	public uint Vbo { get; private set; }

	public int VertexCount { get; private set; }

	public unsafe RoadMesh(GL gl)
	{
		_gl = gl;
		Vao = _gl.GenVertexArray();
		Vbo = _gl.GenBuffer();
		_gl.BindVertexArray(Vao);
		_gl.BindBuffer(GLBufferTargetARB.ArrayBuffer, Vbo);
		_gl.VertexAttribPointer(0u, 3, GLVertexAttribPointerType.Float, normalized: false, 12, null);
		_gl.EnableVertexAttribArray(0u);
		_gl.BindVertexArray(0u);
		_gl.BindBuffer(GLBufferTargetARB.ArrayBuffer, 0u);
	}

	public unsafe void UpdateVertices(ReadOnlySpan<Vector3> vertices)
	{
		VertexCount = vertices.Length;
		if (VertexCount != 0)
		{
			_gl.BindBuffer(GLBufferTargetARB.ArrayBuffer, Vbo);
			fixed (Vector3* data = vertices)
			{
				_gl.BufferData(GLBufferTargetARB.ArrayBuffer, vertices.Length * sizeof(Vector3), data, GLBufferUsageARB.DynamicDraw);
			}
			_gl.BindBuffer(GLBufferTargetARB.ArrayBuffer, 0u);
		}
	}

	public void Draw()
	{
		if (VertexCount != 0)
		{
			_gl.BindVertexArray(Vao);
			_gl.DrawArrays(GLPrimitiveType.Triangles, 0, VertexCount);
			_gl.BindVertexArray(0u);
		}
	}

	public void Dispose()
	{
		if (Vao != 0)
		{
			_gl.DeleteVertexArray(Vao);
		}
		if (Vbo != 0)
		{
			_gl.DeleteBuffer(Vbo);
		}
	}
}
