using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace ETS2LA.Telemetry;

public static class HardwareInfo
{
	public static Dictionary<string, object> GetSystemSpecs()
	{
		return new Dictionary<string, object>
		{
			{
				"os.type",
				RuntimeInformation.OSDescription
			},
			{
				"os.architecture",
				RuntimeInformation.OSArchitecture.ToString()
			},
			{
				"process.runtime.version",
				RuntimeInformation.FrameworkDescription
			},
			{
				"device.cpu.cores",
				Environment.ProcessorCount
			},
			{
				"device.ram.gb",
				Math.Round((double)GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1024.0 / 1024.0 / 1024.0, 1)
			}
		};
	}
}
