using System;
using System.Numerics;
using Hexa.NET.OpenGL;

namespace ETS2LA.ML.Vision;

public class VirtualCamera
{
	private readonly byte[] _pixelBuffer;

	private readonly object _pixelLock = new object();

	public uint FramebufferId { get; private set; }

	public uint TextureId { get; private set; }

	public uint DepthbufferId { get; private set; }

	public int Width { get; private set; }

	public int Height { get; private set; }

	public GL gl { get; private set; }

	public string Name { get; set; } = "";

	public Quaternion Rotation { get; set; } = Quaternion.Identity;

	public Vector3 PositionOffset { get; set; } = Vector3.Zero;

	public float FieldOfView { get; set; } = 90f;

	public VirtualCamera(string name, int width, int height, GL gl, Quaternion rotation = default(Quaternion), Vector3 positionOffset = default(Vector3), float fieldOfView = 90f)
	{
		Name = name;
		Width = width;
		Height = height;
		Rotation = rotation;
		PositionOffset = positionOffset;
		FieldOfView = fieldOfView;
		this.gl = gl;
		_pixelBuffer = new byte[Width * Height * 4];
		InitGLResources();
	}

	private unsafe void InitGLResources()
	{
		FramebufferId = gl.GenFramebuffer();
		gl.BindFramebuffer(GLFramebufferTarget.Framebuffer, FramebufferId);
		TextureId = gl.GenTexture();
		gl.BindTexture(GLTextureTarget.Texture2D, TextureId);
		gl.TexImage2D(GLTextureTarget.Texture2D, 0, GLInternalFormat.Rgba8, Width, Height, 0, GLPixelFormat.Rgba, GLPixelType.UnsignedByte, null);
		gl.TexParameteri(GLTextureTarget.Texture2D, GLTextureParameterName.MinFilter, 9729);
		gl.TexParameteri(GLTextureTarget.Texture2D, GLTextureParameterName.MagFilter, 9729);
		gl.FramebufferTexture2D(GLFramebufferTarget.Framebuffer, GLFramebufferAttachment.ColorAttachment0, GLTextureTarget.Texture2D, TextureId, 0);
		DepthbufferId = gl.GenRenderbuffer();
		gl.BindRenderbuffer(GLRenderbufferTarget.Renderbuffer, DepthbufferId);
		gl.RenderbufferStorage(GLRenderbufferTarget.Renderbuffer, GLInternalFormat.DepthComponent24, Width, Height);
		gl.FramebufferRenderbuffer(GLFramebufferTarget.Framebuffer, GLFramebufferAttachment.DepthAttachment, GLRenderbufferTarget.Renderbuffer, DepthbufferId);
		GLEnum gLEnum = gl.CheckFramebufferStatus(GLFramebufferTarget.Framebuffer);
		if (gLEnum != GLEnum.FramebufferComplete)
		{
			throw new Exception($"Framebuffer failed to initialize! Status: {gLEnum}");
		}
		gl.BindFramebuffer(GLFramebufferTarget.Framebuffer, 0u);
	}

	public Matrix4x4 GetViewProjectionMatrix(Vector3 truckPos, Quaternion truckRot)
	{
		Vector3 position = truckPos + Vector3.Transform(PositionOffset, truckRot);
		Matrix4x4.Invert(Matrix4x4.CreateFromQuaternion(truckRot * Rotation) * Matrix4x4.CreateTranslation(position), out var result);
		Matrix4x4 matrix4x = Matrix4x4.CreatePerspectiveFieldOfView((float)Math.PI / 180f * FieldOfView, (float)Width / (float)Height, 0.1f, 1000f);
		matrix4x.M11 *= -1f;
		return result * matrix4x;
	}

	public void BeginRender()
	{
		gl.BindFramebuffer(GLFramebufferTarget.Framebuffer, FramebufferId);
		gl.Viewport(0, 0, Width, Height);
		gl.Enable(GLEnableCap.DepthTest);
		gl.DepthFunc(GLDepthFunction.Lequal);
		gl.ClearColor(0f, 0f, 0f, 1f);
		gl.Clear((GLClearBufferMask)16640u);
	}

	public unsafe void EndRender()
	{
		lock (_pixelLock)
		{
			fixed (byte* pixelBuffer = _pixelBuffer)
			{
				gl.ReadPixels(0, 0, Width, Height, GLPixelFormat.Rgba, GLPixelType.UnsignedByte, pixelBuffer);
			}
		}
		gl.Disable(GLEnableCap.DepthTest);
		gl.BindFramebuffer(GLFramebufferTarget.Framebuffer, 0u);
	}

	public byte[] GetPixelData(byte[]? targetBuffer = null)
	{
		int num = Width * Height * 4;
		if (targetBuffer == null || targetBuffer.Length < num)
		{
			targetBuffer = new byte[num];
		}
		lock (_pixelLock)
		{
			Buffer.BlockCopy(_pixelBuffer, 0, targetBuffer, 0, num);
			return targetBuffer;
		}
	}
}
