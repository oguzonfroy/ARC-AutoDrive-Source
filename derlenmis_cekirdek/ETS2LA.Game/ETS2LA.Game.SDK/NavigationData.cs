using System;
using System.Linq;

namespace ETS2LA.Game.SDK;

public class NavigationData
{
	public NavigationEntry[] entries = Array.Empty<NavigationEntry>();

	public bool Contains(ulong nodeUid)
	{
		return entries.Any((NavigationEntry e) => e.nodeUid == nodeUid);
	}

	public int IndexFor(ulong nodeUid)
	{
		for (int i = 0; i < entries.Length; i++)
		{
			if (entries[i].nodeUid == nodeUid)
			{
				return i;
			}
		}
		return -1;
	}
}
