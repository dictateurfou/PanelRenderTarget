using Sandbox;
using Sandbox.UI;
using System.Collections.Generic;
using System.Linq;

namespace PanelRenderTarget;

public class TargetRootPanel : RootPanel
{

	public Rect FixedBounds { get; set; } = new Rect( 0, 0, 1280, 720 );
	public float FixedScale { get; set; } = 1f;

	public new Vector2 MousePosition { get; set; }

	public MouseVisibility MouseVisibility { get; set; } = MouseVisibility.Hidden;

	public override void Tick()
	{
		base.Tick();
		if ( MouseVisibility == MouseVisibility.Visible && Mouse.Visibility != MouseVisibility.Visible )
		{
			Mouse.Visibility = MouseVisibility.Visible;
		}
	}

	public override void OnDeleted()
	{
		base.OnDeleted();
		if ( MouseVisibility == MouseVisibility.Visible )
		{
			Mouse.Visibility = MouseVisibility.Auto;
		}
	}

	protected override void UpdateBounds( Rect rect )
	{
		PanelBounds = FixedBounds;
	}

	protected override void UpdateScale( Rect screenSize )
	{
		Scale = FixedScale;
	}

	protected override void OnChildAdded( Panel child )
	{
		base.OnChildAdded( child );

		// Native popups normally attach directly to FindPopupPanel(), this root.
		if ( child is not BasePopup popup )
			return;

		popup.StayOpen = true;

		if ( popup is Popup menu && menu.PopupSource is DropDown )
		{
			menu.AddEventListener( "onclick", e =>
			{
				if ( !menu.IsValid() || menu.IsDeleting || !e.Target.IsValid() )
					return;

				// The option's own click handler runs before the event reaches its menu.
				// This also closes the menu when the selected value did not change.
				if ( e.Target.AncestorsAndSelf.OfType<Button>().Any( button => button.Parent == menu ) )
					menu.Delete();
			} );
		}
	}

	/// <summary>Close local popups. Returns true when the click closed its own popup button's menu.</summary>
	public bool CloseLocalPopups( Panel clickedPanel )
	{
		if ( !clickedPanel.IsValid() || clickedPanel.FindRootPanel() != this )
			return false;

		bool closedSourcePopup = false;
		var keep = new HashSet<BasePopup>();
		var pending = new Stack<Panel>();
		if ( clickedPanel.IsValid() && clickedPanel.FindRootPanel() == this )
			pending.Push( clickedPanel );

		while ( pending.Count > 0 )
		{
			foreach ( var popup in pending.Pop().AncestorsAndSelf.OfType<BasePopup>() )
			{
				if ( popup.FindRootPanel() != this || !keep.Add( popup ) )
					continue;

				if ( popup is Popup menu && menu.PopupSource.IsValid()
					&& menu.PopupSource.FindRootPanel() == this )
					pending.Push( menu.PopupSource );
			}
		}

		foreach ( var popup in Descendants.OfType<BasePopup>().ToArray() )
		{
			if ( popup.IsValid() && !popup.IsDeleting && popup.FindRootPanel() == this && !keep.Contains( popup ) )
			{
				if ( popup is Popup menu && menu.PopupSource is PopupButton source
					&& clickedPanel.IsValid() && clickedPanel.AncestorsAndSelf.Contains( source ) )
					closedSourcePopup = true;

				popup.Delete();
			}
		}

		return closedSourcePopup;
	}
}
