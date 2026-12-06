using ETS2LA.UI.Shared.Layouts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace ETS2LA.UI.Pages.Settings;

[Layout(typeof(SettingsLayout))]
[Route("/settings")]
public class Settings : ComponentBase
{
	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void OnInitialized()
	{
		Navigation.NavigateTo("/settings/assists", forceLoad: false, replace: true);
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
	}
}
