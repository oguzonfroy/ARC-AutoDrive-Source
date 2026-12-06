using System;
using Hexa.NET.GLFW;
using HexaGen.Runtime;

namespace ETS2LA.Overlay;

internal class BindingsContext : IGLContext, INativeContext, IDisposable
{
	private GLFWwindowPtr window;

	public unsafe nint Handle => (nint)window.Handle;

	public bool IsCurrent => GLFW.GetCurrentContext() == window;

	public BindingsContext(GLFWwindowPtr window)
	{
		this.window = window;
	}

	public void Dispose()
	{
	}

	public unsafe nint GetProcAddress(string procName)
	{
		return (nint)GLFW.GetProcAddress(procName);
	}

	public bool IsExtensionSupported(string extensionName)
	{
		return GLFW.ExtensionSupported(extensionName) != 0;
	}

	public void MakeCurrent()
	{
		GLFW.MakeContextCurrent(window);
	}

	public void SwapBuffers()
	{
		GLFW.SwapBuffers(window);
	}

	public void SwapInterval(int interval)
	{
		GLFW.SwapInterval(interval);
	}

	public unsafe bool TryGetProcAddress(string procName, out nint procAddress)
	{
		procAddress = (nint)GLFW.GetProcAddress(procName);
		return procAddress != 0;
	}
}
