using System;
using System.Numerics;
using Hexa.NET.OpenGL;

namespace ETS2LA.ML.Vision;

public class SolidColor : IDisposable
{
	private readonly GL _gl;

	private const string VertexShaderSource = "\n        #version 330 core\n        layout (location = 0) in vec3 aPos;\n\n        uniform mat4 uViewProjection;\n\n        void main()\n        {\n            gl_Position = uViewProjection * vec4(aPos, 1.0);\n        }\n    ";

	private const string FragmentShaderSource = "\n        #version 330 core\n        out vec4 FragColor;\n        uniform vec4 uColor;\n\n        void main()\n        {\n            FragColor = uColor;\n        }\n    ";

	public uint Handle { get; private set; }

	public SolidColor(GL gl)
	{
		_gl = gl;
		uint shader = CompileShader(GLShaderType.VertexShader, "\n        #version 330 core\n        layout (location = 0) in vec3 aPos;\n\n        uniform mat4 uViewProjection;\n\n        void main()\n        {\n            gl_Position = uViewProjection * vec4(aPos, 1.0);\n        }\n    ");
		uint shader2 = CompileShader(GLShaderType.FragmentShader, "\n        #version 330 core\n        out vec4 FragColor;\n        uniform vec4 uColor;\n\n        void main()\n        {\n            FragColor = uColor;\n        }\n    ");
		Handle = _gl.CreateProgram();
		_gl.AttachShader(Handle, shader);
		_gl.AttachShader(Handle, shader2);
		_gl.LinkProgram(Handle);
		_gl.DeleteShader(shader);
		_gl.DeleteShader(shader2);
	}

	private uint CompileShader(GLShaderType type, string source)
	{
		uint num = _gl.CreateShader(type);
		_gl.ShaderSource(num, source);
		_gl.CompileShader(num);
		return num;
	}

	public void Use()
	{
		_gl.UseProgram(Handle);
	}

	public void End()
	{
		_gl.UseProgram(0u);
	}

	public unsafe void SetViewProjection(Matrix4x4 matrix)
	{
		int uniformLocation = _gl.GetUniformLocation(Handle, "uViewProjection");
		_gl.UniformMatrix4fv(uniformLocation, 1, transpose: false, (float*)(&matrix));
	}

	public unsafe void SetColor(Vector4 color)
	{
		int uniformLocation = _gl.GetUniformLocation(Handle, "uColor");
		_gl.Uniform4fv(uniformLocation, 1, (float*)(&color));
	}

	public void Dispose()
	{
		if (Handle != 0)
		{
			_gl.DeleteProgram(Handle);
			Handle = 0u;
		}
	}
}
