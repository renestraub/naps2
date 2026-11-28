using Eto.Drawing;
using Eto.Forms;

namespace NAPS2.EtoForms.Widgets;

public abstract class ListViewBehavior<T> where T : notnull
{
    protected ListViewBehavior(ColorScheme colorScheme)
    {
        ColorScheme = colorScheme;
    }

    public ColorScheme ColorScheme { get; }

    public bool MultiSelect { get; protected set; }
        
    public bool ShowLabels { get; protected set; }

    public virtual bool ShowPageNumbers => false;

    public bool ScrollOnDrag { get; protected set; }

    public bool UseHandCursor { get; protected set; }

    public bool Checkboxes { get; protected set; }

    public virtual string GetLabel(T item) => throw new NotSupportedException();

    public virtual Image GetImage(IListView<T> listView, T item) => throw new NotSupportedException();

    public virtual bool AllowDragDrop => false;

    public virtual bool AllowFileDrop => false;

    public virtual string CustomDragDataType => throw new NotSupportedException();

    public virtual byte[] SerializeCustomDragData(T[] items) => throw new NotSupportedException();

    public virtual byte[] MergeCustomDragData(byte[][] dataItems) => throw new NotSupportedException();

    public virtual DragEffects GetCustomDragEffect(byte[] data) => throw new NotSupportedException();

    // Dragging items outside the application as a file is currently only implemented on Mac
    public virtual bool AllowDragOutFiles => false;

    // The items are in display order and are all exported as a single file
    public virtual DragOutFile GetDragOutFile(T[] items) => throw new NotSupportedException();
}