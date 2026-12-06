using System;
using ETS2LA.Notifications;
using ETS2LA.Translations;
using TruckLib.ScsMap;

namespace ETS2LA.Game.Data;

public class MapData : Map
{
	protected override bool PostProcessItem(MapItem item)
	{
		DataFidelity dataFidelity = DataSettings.Current.DataFidelity;
		switch (dataFidelity)
		{
		case DataFidelity.Low:
			if (!(item is Prefab) && !(item is Road))
			{
				return false;
			}
			break;
		case DataFidelity.Medium:
			if (typeof(IgnoredItemTypes).GetEnumNames().Contains(item.ItemType.ToString()))
			{
				return false;
			}
			break;
		case DataFidelity.High:
			if (item.ItemType.ToString() != "Model" && typeof(IgnoredItemTypes).GetEnumNames().Contains(item.ItemType.ToString()))
			{
				return false;
			}
			break;
		}
		if (item is Prefab prefab)
		{
			if (dataFidelity < DataFidelity.High && !prefab.ShowInUiMap)
			{
				return false;
			}
			if (dataFidelity < DataFidelity.Extreme)
			{
				PrefabNode[] prefabNodes = prefab.PrefabNodes;
				for (int i = 0; i < prefabNodes.Length; i++)
				{
					prefabNodes[i].Terrain = null;
				}
			}
		}
		else if (item is Road road)
		{
			if (dataFidelity < DataFidelity.High && !road.ShowInUiMap)
			{
				return false;
			}
			if (dataFidelity < DataFidelity.Extreme)
			{
				road.Left.Terrain = null;
				road.Right.Terrain = null;
			}
		}
		return true;
	}

	protected override void OnSectorLoading(Sector sector, int index, int total)
	{
		NotificationHandler.Current.SendNotification(new Notification
		{
			Id = "ETS2LA.Game.Parsing",
			Title = T._("Parsing Map Data"),
			Content = T._("Parsing sector {0} of {1}...", index + 1, total),
			IsProgressIndeterminate = false,
			Progress = (float)(index + 1) / (float)total * 100f,
			CloseAfter = 0f
		});
	}
}
