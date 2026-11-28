namespace NAPS2.EtoForms.Widgets;

// The file that list view items are exported as when dragged outside the application (e.g. to Finder). Save is only
// called if the drop target actually requests the file, and may be called on a background thread.
public record DragOutFile(string FileName, string Extension, Action<string> Save);
