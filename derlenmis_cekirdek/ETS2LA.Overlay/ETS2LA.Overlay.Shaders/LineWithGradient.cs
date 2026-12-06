using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using Hexa.NET.OpenGL;

namespace ETS2LA.Overlay.Shaders;

public class LineWithGradient : IDisposable
{
	[StructLayout(LayoutKind.Sequential, Pack = 1)]
	public struct LineVertex
	{
		public Vector2 ScreenPos;

		public Vector2 UV;

		public Vector4 Color;

		public float Feather;
	}

	private readonly GL gl;

	private uint vao;

	private uint vbo;

	private uint ebo;

	private readonly List<LineVertex> vertices = new List<LineVertex>();

	private readonly List<uint> indices = new List<uint>();

	private const string VertexShaderSource = "\n#version 150\nin vec2 aPos;\nin vec2 aUV;\nin vec4 aColor;\nin float aFeather;\n\nnoperspective out vec2 FragUV;\nout vec4 FragColor;\n\nvoid main()\n{\n    FragUV = aUV;\n    // Hardware automatically interpolates aColor smoothly across the quad surface\n    FragColor = aColor; \n    gl_Position = vec4(aPos, 0.0, 1.0);\n}";

	private const string FragmentShaderSource = "\n#version 150\nnoperspective in vec2 FragUV;\nin vec4 FragColor;\n\nout vec4 FinalColor;\n\nvoid main()\n{\n    float u = FragUV.x; // -1.0 (Outer Core) to +1.0 (Inner Edge)\n\n    // 1. Crisp outer core line\n    float coreLine = 1.0 - smoothstep(-1.0, -0.75, u);\n\n    // 2. Soft asymmetric inward light bleed\n    float glowDist = clamp((u + 0.75) / 1.75, 0.0, 1.0);\n    float innerGlow = pow(1.0 - glowDist, 2.2) * 0.65;\n\n    float totalAlpha = clamp(coreLine + innerGlow, 0.0, 1.0);\n\n    // 3. Distance fadeout along full line (FragUV.y)\n    float distanceFade = 1.0 - smoothstep(0.7, 1.0, FragUV.y);\n\n    // Pop the brightness on the crisp outer edge\n    vec3 finalRGB = FragColor.rgb + vec3(0.35) * coreLine;\n\n    FinalColor = vec4(finalRGB, FragColor.a * totalAlpha * distanceFade);\n}";

	public uint ProgramID { get; private set; }

	public LineWithGradient(GL openGL)
	{
		gl = openGL;
		ProgramID = CompileProgram("\n#version 150\nin vec2 aPos;\nin vec2 aUV;\nin vec4 aColor;\nin float aFeather;\n\nnoperspective out vec2 FragUV;\nout vec4 FragColor;\n\nvoid main()\n{\n    FragUV = aUV;\n    // Hardware automatically interpolates aColor smoothly across the quad surface\n    FragColor = aColor; \n    gl_Position = vec4(aPos, 0.0, 1.0);\n}", "\n#version 150\nnoperspective in vec2 FragUV;\nin vec4 FragColor;\n\nout vec4 FinalColor;\n\nvoid main()\n{\n    float u = FragUV.x; // -1.0 (Outer Core) to +1.0 (Inner Edge)\n\n    // 1. Crisp outer core line\n    float coreLine = 1.0 - smoothstep(-1.0, -0.75, u);\n\n    // 2. Soft asymmetric inward light bleed\n    float glowDist = clamp((u + 0.75) / 1.75, 0.0, 1.0);\n    float innerGlow = pow(1.0 - glowDist, 2.2) * 0.65;\n\n    float totalAlpha = clamp(coreLine + innerGlow, 0.0, 1.0);\n\n    // 3. Distance fadeout along full line (FragUV.y)\n    float distanceFade = 1.0 - smoothstep(0.7, 1.0, FragUV.y);\n\n    // Pop the brightness on the crisp outer edge\n    vec3 finalRGB = FragColor.rgb + vec3(0.35) * coreLine;\n\n    FinalColor = vec4(finalRGB, FragColor.a * totalAlpha * distanceFade);\n}");
		InitGLBuffers();
	}

	private unsafe void InitGLBuffers()
	{
		vao = gl.GenVertexArray();
		vbo = gl.GenBuffer();
		ebo = gl.GenBuffer();
		gl.BindVertexArray(vao);
		gl.BindBuffer(GLBufferTargetARB.ArrayBuffer, vbo);
		gl.BindBuffer(GLBufferTargetARB.ElementArrayBuffer, ebo);
		int stride = sizeof(LineVertex);
		gl.EnableVertexAttribArray(0u);
		gl.VertexAttribPointer(0u, 2, GLVertexAttribPointerType.Float, normalized: false, stride, null);
		gl.EnableVertexAttribArray(1u);
		gl.VertexAttribPointer(1u, 2, GLVertexAttribPointerType.Float, normalized: false, stride, (void*)8);
		gl.EnableVertexAttribArray(2u);
		gl.VertexAttribPointer(2u, 4, GLVertexAttribPointerType.Float, normalized: false, stride, (void*)16);
		gl.EnableVertexAttribArray(3u);
		gl.VertexAttribPointer(3u, 1, GLVertexAttribPointerType.Float, normalized: false, stride, (void*)32);
		gl.BindVertexArray(0u);
		gl.BindBuffer(GLBufferTargetARB.ArrayBuffer, 0u);
		gl.BindBuffer(GLBufferTargetARB.ElementArrayBuffer, 0u);
	}

	public void AddGlowQuad(Vector2 outerStart, Vector2 innerStart, Vector2 innerEnd, Vector2 outerEnd, Vector4 startColor, Vector4 endColor, float progressStart, float progressEnd, float transparentValue = 0f)
	{
		uint count = (uint)vertices.Count;
		vertices.Add(new LineVertex
		{
			ScreenPos = outerStart,
			UV = new Vector2(-1f, progressStart),
			Color = startColor,
			Feather = transparentValue
		});
		vertices.Add(new LineVertex
		{
			ScreenPos = innerStart,
			UV = new Vector2(1f, progressStart),
			Color = startColor,
			Feather = transparentValue
		});
		vertices.Add(new LineVertex
		{
			ScreenPos = innerEnd,
			UV = new Vector2(1f, progressEnd),
			Color = endColor,
			Feather = transparentValue
		});
		vertices.Add(new LineVertex
		{
			ScreenPos = outerEnd,
			UV = new Vector2(-1f, progressEnd),
			Color = endColor,
			Feather = transparentValue
		});
		indices.Add(count);
		indices.Add(count + 1);
		indices.Add(count + 2);
		indices.Add(count);
		indices.Add(count + 2);
		indices.Add(count + 3);
	}

	public unsafe void RenderPass()
	{
		if (vertices.Count != 0 && indices.Count != 0)
		{
			Span<LineVertex> span = CollectionsMarshal.AsSpan(vertices);
			Span<uint> span2 = CollectionsMarshal.AsSpan(indices);
			gl.BindBuffer(GLBufferTargetARB.ArrayBuffer, vbo);
			fixed (LineVertex* data = span)
			{
				gl.BufferData(GLBufferTargetARB.ArrayBuffer, span.Length * sizeof(LineVertex), data, GLBufferUsageARB.StreamDraw);
			}
			gl.BindBuffer(GLBufferTargetARB.ElementArrayBuffer, ebo);
			fixed (uint* data2 = span2)
			{
				gl.BufferData(GLBufferTargetARB.ElementArrayBuffer, span2.Length * 4, data2, GLBufferUsageARB.StreamDraw);
			}
			gl.Disable(GLEnableCap.DepthTest);
			gl.Enable(GLEnableCap.Blend);
			gl.BlendFuncSeparate(GLBlendingFactor.SrcAlpha, GLBlendingFactor.OneMinusSrcAlpha, GLBlendingFactor.One, GLBlendingFactor.OneMinusSrcAlpha);
			gl.UseProgram(ProgramID);
			gl.BindVertexArray(vao);
			gl.DrawElements(GLPrimitiveType.Triangles, indices.Count, GLDrawElementsType.UnsignedInt, null);
			gl.BindVertexArray(0u);
			gl.UseProgram(0u);
			vertices.Clear();
			indices.Clear();
		}
	}

	private uint CompileProgram(string vertSrc, string fragSrc)
	{
		uint shader = gl.CreateShader(GLShaderType.VertexShader);
		gl.ShaderSource(shader, vertSrc);
		gl.CompileShader(shader);
		uint shader2 = gl.CreateShader(GLShaderType.FragmentShader);
		gl.ShaderSource(shader2, fragSrc);
		gl.CompileShader(shader2);
		uint num = gl.CreateProgram();
		gl.AttachShader(num, shader);
		gl.AttachShader(num, shader2);
		gl.LinkProgram(num);
		gl.DeleteShader(shader);
		gl.DeleteShader(shader2);
		return num;
	}

	public void Dispose()
	{
		if (vbo != 0)
		{
			gl.DeleteBuffer(vbo);
		}
		if (ebo != 0)
		{
			gl.DeleteBuffer(ebo);
		}
		if (vao != 0)
		{
			gl.DeleteVertexArray(vao);
		}
		if (ProgramID != 0)
		{
			gl.DeleteProgram(ProgramID);
		}
	}
}
