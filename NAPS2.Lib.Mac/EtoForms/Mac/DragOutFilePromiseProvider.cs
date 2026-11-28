using NAPS2.EtoForms.Widgets;

namespace NAPS2.EtoForms.Mac;

// A file promise for dragging list view items out of the application (e.g. to Finder). It also carries the custom drag
// data so that dragging within (or between instances of) NAPS2 keeps working.
internal class DragOutFilePromiseProvider : NSFilePromiseProvider
{
    private readonly string _customDataType;
    private readonly NSData _customData;

    public DragOutFilePromiseProvider(DragOutFile file, INSFilePromiseProviderDelegate promiseDelegate,
        string customDataType, NSData customData)
        : base(GetUniformTypeIdentifier(file.Extension), promiseDelegate)
    {
        File = file;
        _customDataType = customDataType;
        _customData = customData;
    }

    public DragOutFile File { get; }

    public override string[] GetWritableTypesForPasteboard(NSPasteboard pasteboard)
    {
        return [..base.GetWritableTypesForPasteboard(pasteboard), _customDataType];
    }

    public override NSObject GetPasteboardPropertyListForType(string type)
    {
        return type == _customDataType ? _customData : base.GetPasteboardPropertyListForType(type);
    }

    private static string GetUniformTypeIdentifier(string extension) =>
        extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "public.jpeg",
            ".png" => "public.png",
            ".tif" or ".tiff" => "public.tiff",
            ".pdf" => "com.adobe.pdf",
            _ => "public.data"
        };
}

// Writes the promised files when they're dropped somewhere
internal class DragOutFilePromiseDelegate : NSFilePromiseProviderDelegate
{
    // NSFileWriteUnknownError
    private const int FILE_WRITE_UNKNOWN_ERROR = 512;

    // Writing files involves rendering images, so we don't want to block the main thread
    private readonly NSOperationQueue _queue = new()
    {
        QualityOfService = NSQualityOfService.UserInitiated
    };

    public override string GetFileNameForDestination(NSFilePromiseProvider filePromiseProvider, string fileType)
    {
        var file = ((DragOutFilePromiseProvider) filePromiseProvider).File;
        var fileName = string.Join("_", file.FileName.Split(Path.GetInvalidFileNameChars().Append(':').ToArray()));
        return fileName + file.Extension;
    }

    public override void WritePromiseToUrl(NSFilePromiseProvider filePromiseProvider, NSUrl url,
        Action<NSError?>? completionHandler)
    {
        try
        {
            var file = ((DragOutFilePromiseProvider) filePromiseProvider).File;
            file.Save(url.Path ?? throw new InvalidOperationException("Expected a file URL"));
            completionHandler?.Invoke(null);
        }
        catch (Exception ex)
        {
            Log.ErrorException("Error writing file for drag", ex);
            completionHandler?.Invoke(NSError.FromDomain(NSError.CocoaErrorDomain, FILE_WRITE_UNKNOWN_ERROR));
        }
    }

    public override NSOperationQueue GetOperationQueue(NSFilePromiseProvider filePromiseProvider)
    {
        return _queue;
    }
}
