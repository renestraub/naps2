using CoreAnimation;
using Eto.Drawing;
using Eto.Mac;
using Eto.Mac.Forms.Controls;

namespace NAPS2.EtoForms.Mac;

public class ListViewItem : NSCollectionViewItem
{
    // For image items, the selection border is drawn around the image (with a small gap) rather than over it, similar
    // to the Photos app. This is the space reserved on each side of the image for that.
    public const int SELECTION_INSET = SELECTION_BORDER_WIDTH + SELECTION_GAP;
    private const int SELECTION_BORDER_WIDTH = 4;
    private const int SELECTION_GAP = 3;

    private readonly Image? _itemImage;
    private readonly string? _label;
    private readonly bool _checkbox;
    private readonly Action<bool>? _checkedChanged;
    private readonly Action _onActivate;
    private bool _selected;
    private readonly ColorScheme _colorScheme;
    private NSImageView? _imageView;
    private NSView? _selectionView;

    public ListViewItem(Image? itemImage, string? label, bool checkbox, ColorScheme colorScheme,
        Action<bool>? checkedChanged, bool selected, Action onActivate)
    {
        _itemImage = itemImage;
        _label = label;
        _checkbox = checkbox;
        _checkedChanged = checkedChanged;
        _selected = selected;
        _colorScheme = colorScheme;
        _onActivate = onActivate;
    }

    public override void LoadView()
    {
        if (_checkbox)
        {
            // Note we can't use NSButton.CreateCheckbox due to https://github.com/xamarin/xamarin-macios/issues/17635
            var button = new NSButton
            {
                Title = _label!,
                State = _selected ? NSCellStateValue.On : NSCellStateValue.Off
            };
            button.SetButtonType(NSButtonType.Switch);
            button.WithAction(() => _checkedChanged!(button.State == NSCellStateValue.On));
            View = button;
        }
        else if (_label != null)
        {
            var image = _itemImage.ToNS();
            // Resize high-dpi images so they render correctly on retina displays
            image.Size = new CGSize(image.Size.Width / 2, image.Size.Height / 2);
            _imageView = new NSImageView
            {
                Image = image
            };
            var stack = NSStackView.FromViews(new NSView[]
            {
                _imageView,
                new EtoLabel
                {
                    StringValue = _label,
                    PreferredMaxLayoutWidth = 90,
                    Alignment = NSTextAlignment.Center
                }
            });
            stack.SetHuggingPriority(500, NSLayoutConstraintOrientation.Horizontal);
            stack.EdgeInsets = new NSEdgeInsets(4, 4, 4, 4);
            stack.Orientation = NSUserInterfaceLayoutOrientation.Vertical;
            stack.Alignment = NSLayoutAttribute.CenterX;
            View = stack;
        }
        else
        {
            // The outer view draws the selection border, the image is inset by SELECTION_INSET and keeps its own
            // (unselected) border
            var size = new CGSize(100, 100);
            _selectionView = new NSView(new CGRect(CGPoint.Empty, size)) { WantsLayer = true };
            _imageView = new NSImageView(new CGRect(SELECTION_INSET, SELECTION_INSET,
                size.Width - 2 * SELECTION_INSET, size.Height - 2 * SELECTION_INSET))
            {
                WantsLayer = true,
                Layer = new CALayer
                {
                    MasksToBounds = true,
                    Contents = _itemImage.ToCG()
                },
                AutoresizingMask = NSViewResizingMask.WidthSizable | NSViewResizingMask.HeightSizable
            };
            _selectionView.AddSubview(_imageView);
            View = _selectionView;
        }
        View.WantsLayer = true;
        UpdateViewForSelectedState();

        if (!_checkbox)
        {
            View.AddGestureRecognizer(new NSClickGestureRecognizer(_onActivate)
            {
                NumberOfClicksRequired = 2,
                DelaysPrimaryMouseButtonEvents = false
            });
        }
    }

    public override bool Selected
    {
        get => _selected;
        set
        {
            _selected = value;
            UpdateViewForSelectedState();
        }
    }

    private void UpdateViewForSelectedState()
    {
        if (_checkbox) return;
        if (_selectionView != null)
        {
            var selectionLayer = _selectionView.Layer!;
            selectionLayer.BorderWidth = Selected ? SELECTION_BORDER_WIDTH : 0;
            selectionLayer.CornerRadius = SELECTION_BORDER_WIDTH;
            selectionLayer.BorderColor = NSColor.SelectedContentBackground.ToCG();
            var imageLayer = _imageView!.Layer!;
            imageLayer.BorderWidth = 1;
            imageLayer.BorderColor = _colorScheme.BorderColor.ToCG();
            return;
        }
        var layer = View.Layer!;
        layer.BorderWidth = Selected ? 3 : 0;
        layer.CornerRadius = 4;
        layer.BorderColor = Selected ? NSColor.SelectedContentBackground.ToCG() : _colorScheme.BorderColor.ToCG();
    }
}