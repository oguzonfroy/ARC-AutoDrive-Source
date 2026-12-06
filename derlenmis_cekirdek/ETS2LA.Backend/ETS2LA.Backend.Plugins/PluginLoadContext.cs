using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;

namespace ETS2LA.Backend.Plugins;

public sealed class PluginLoadContext : AssemblyLoadContext
{
	private readonly AssemblyDependencyResolver _resolver;

	private readonly string _pluginDirectoryPath;

	private readonly string _mainAssemblyName;

	public PluginLoadContext(string mainAssemblyPath, string pluginDirectoryPath)
		: base(isCollectible: true)
	{
		_resolver = new AssemblyDependencyResolver(mainAssemblyPath);
		_pluginDirectoryPath = pluginDirectoryPath;
		_mainAssemblyName = Path.GetFileNameWithoutExtension(mainAssemblyPath);
	}

	protected override Assembly? Load(AssemblyName assemblyName)
	{
		string text = _resolver.ResolveAssemblyToPath(assemblyName);
		if (text != null)
		{
			return LoadFromAssemblyPath(text);
		}
		string name = assemblyName.Name;
		if (!string.IsNullOrWhiteSpace(name))
		{
			string text2 = Path.Combine(_pluginDirectoryPath, name + ".dll");
			if (File.Exists(text2))
			{
				return LoadFromAssemblyPath(text2);
			}
		}
		if (ShouldResolveFromDefaultContext(assemblyName.Name))
		{
			Assembly assembly = AssemblyLoadContext.Default.Assemblies.FirstOrDefault((Assembly a) => string.Equals(a.GetName().Name, assemblyName.Name, StringComparison.OrdinalIgnoreCase));
			if (assembly != null)
			{
				return assembly;
			}
		}
		return null;
	}

	protected override nint LoadUnmanagedDll(string unmanagedDllName)
	{
		string text = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
		if (text != null)
		{
			return LoadUnmanagedDllFromPath(text);
		}
		return IntPtr.Zero;
	}

	private bool ShouldResolveFromDefaultContext(string? assemblyName)
	{
		if (string.IsNullOrWhiteSpace(assemblyName))
		{
			return false;
		}
		if (string.Equals(assemblyName, _mainAssemblyName, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (!assemblyName.StartsWith("System.", StringComparison.OrdinalIgnoreCase) && !assemblyName.StartsWith("Microsoft.", StringComparison.OrdinalIgnoreCase) && !assemblyName.StartsWith("ETS2LA.", StringComparison.OrdinalIgnoreCase) && !string.Equals(assemblyName, "System", StringComparison.OrdinalIgnoreCase) && !string.Equals(assemblyName, "mscorlib", StringComparison.OrdinalIgnoreCase))
		{
			return string.Equals(assemblyName, "netstandard", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}
}
