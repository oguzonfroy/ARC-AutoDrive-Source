using ETS2LA.Logging;
using Hexa.NET.OpenGL;

namespace ETS2LA.Overlay.AR;

public class ARWindowBuffer
{
	public uint Fbo;

	public uint Texture;

	public int Width;

	public int Height;

	private GL _gl;

	public unsafe ARWindowBuffer(GL gl, int width, int height)
	{
		_gl = gl;
		Width = width;
		Height = height;
		Texture = _gl.GenTexture();
		_gl.BindTexture(GLTextureTarget.Texture2D, Texture);
		_gl.TexImage2D(GLTextureTarget.Texture2D, 0, GLInternalFormat.Rgba, Width, Height, 0, GLPixelFormat.Rgba, GLPixelType.UnsignedByte, null);
		_gl.TexParameteri(GLTextureTarget.Texture2D, GLTextureParameterName.MinFilter, 9729);
		_gl.TexParameteri(GLTextureTarget.Texture2D, GLTextureParameterName.MagFilter, 9729);
		Fbo = _gl.GenFramebuffer();
		_gl.BindFramebuffer(GLFramebufferTarget.Framebuffer, Fbo);
		_gl.FramebufferTexture2D(GLFramebufferTarget.Framebuffer, GLFramebufferAttachment.ColorAttachment0, GLTextureTarget.Texture2D, Texture, 0);
		if (_gl.CheckFramebufferStatus(GLFramebufferTarget.Framebuffer) != GLEnum.FramebufferComplete)
		{
			Logger.Error("Framebuffer is not complete!", "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\AR\\Classes.cs", 134);
		}
		_gl.BindFramebuffer(GLFramebufferTarget.Framebuffer, 0u);
	}
}
